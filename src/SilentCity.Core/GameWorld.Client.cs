using SilentCity.Core.Net;

namespace SilentCity.Core;

/// <summary>
/// The client's mirror of an online mission. The server runs the real world; this copy holds the map,
/// the players, enemies and items as the last snapshot described them, and moves the local player
/// right away (so walking feels instant) while reporting the position to the server.
/// </summary>
public sealed partial class GameWorld
{
    /// <summary>A mirror of a mission running on a server: never call Update on it.</summary>
    public bool Remote { get; private set; }
    /// <summary>Where the guide beacon is, as the server sees it.</summary>
    public Vec2? RemoteBeacon { get; private set; }
    /// <summary>The server's choice of target (the mirror also works it out itself).</summary>
    public int RemoteAimTarget { get; private set; }

    /// <summary>Builds the mirror: same map, same players (same ids), no enemies or items until the first snapshot.</summary>
    public static GameWorld ForClient(GameData data, Localization l, MissionDef mission, bool scavenge, Loadout mine, MissionStartInfo start)
    {
        var knife = data.Weapons["knife"];
        var team = new List<(Loadout, PlayerInfo)>();
        foreach (var mate in start.Team.OrderBy(t => t.PlayerId))
        {
            Loadout loadout;
            if (mate.PlayerId == start.MyPlayerId) loadout = mine;
            else
            {
                loadout = new Loadout { Backpack = new Inventory() };
                loadout.Weapons.Add((knife, WeaponStats.Of(data, knife, 1, Array.Empty<string>())));
            }
            team.Add((loadout, new PlayerInfo { Name = mate.Name, Lang = l }));
        }
        var world = ForMission(data, l, mission, team, scavenge, null, _ => true, 1);
        world.Remote = true;
        world.LocalId = start.MyPlayerId;
        world.Enemies.Clear();
        world.Items.Clear();
        world.Pins.Clear();
        world.Events.Clear();
        world.Survivor = null;
        return world;
    }

    /// <summary>
    /// Client side, one frame: turn and move the local player now, and return what to send the
    /// server (the actions pressed, plus where the player ended up).
    /// </summary>
    public PlayerInput PredictLocal(float dt, PlayerInput input)
    {
        var p = Player;
        var report = new PlayerInput
        {
            Move = input.Move, Strafe = input.Strafe, Run = input.Run, Sneak = input.Sneak,
            Fire = input.Fire, Reload = input.Reload, Sonar = input.Sonar, Heal = input.Heal,
            Interact = input.Interact, SwitchTo = input.SwitchTo, Pin = input.Pin, FireHeld = input.FireHeld,
        };
        Time += dt;
        p.BumpCooldown = MathF.Max(0, p.BumpCooldown - dt);
        if (p.StimTimer > 0) p.StimTimer = MathF.Max(0, p.StimTimer - dt);

        if (p.Active && Phase is WorldPhase.Mission or WorldPhase.City)
        {
            ApplyTurning(p, dt, input);
            if (input.FaceNearest) FaceNearest(p);
            MoveCore(p, dt, input, true, ref report);
        }
        report.HasPose = true;
        report.Pose = p.Pos;
        report.PoseHeading = p.Heading;
        report.MoveMode = input.Sneak ? 0 : input.Run ? 2 : 1;
        return report;
    }

    /// <summary>Distance at which the server's position for the local player wins over the predicted one.</summary>
    public const float CorrectionDistance = 1.5f;

    /// <summary>Reads a snapshot written by <see cref="SnapshotWriter.Build"/> into this mirror.</summary>
    public void ReadSnapshot(MsgReader r)
    {
        var me = Player;
        Time = MathF.Max(Time, r.Float());
        var phase = r.Byte();
        if (Enum.IsDefined(typeof(WorldPhase), (int)phase)) Phase = (WorldPhase)phase;
        StageIndex = r.Byte();

        int n = r.Byte();
        var seen = new HashSet<int> { me.Id };
        for (var i = 0; i < n; i++)
        {
            var id = r.Byte();
            var pos = r.Vec();
            var heading = r.Float();
            var hp = r.Float();
            var flags = r.Byte();
            var downTimer = r.Float();
            seen.Add(id);
            var p = PlayerById(id);
            if (p == null && Mode == WorldMode.City) p = AddRemotePlayer(id, pos);
            if (p == null) continue;
            p.ArenaKo = (flags & 16) != 0;
            p.Hp = hp;
            p.Downed = (flags & 1) != 0;
            p.Out = (flags & 2) != 0;
            p.Left = (flags & 4) != 0;
            p.ReviverId = (flags & 8) != 0 ? -1 : 0;
            p.DownTimer = downTimer;
            if (p != me || !p.Active || Vec2.Distance(p.Pos, pos) > CorrectionDistance)
            {
                p.Pos = pos;
                if (p != me || !p.Active) p.Heading = heading;
            }
        }

        // In the city, players who walked out of range (or left) are dropped from the mirror.
        if (Mode == WorldMode.City) Players.RemoveAll(p => !seen.Contains(p.Id));

        var known = Enemies.ToDictionary(e => e.Id);
        Enemies.Clear();
        n = r.Short();
        for (var i = 0; i < n; i++)
        {
            var id = r.Int();
            var defId = r.Str(40);
            var pos = r.Vec();
            var state = r.Byte();
            var boss = r.Byte();
            var gain = r.Float();
            var pitch = r.Float();
            var flags = r.Byte();
            if (!Data.Enemies.TryGetValue(defId, out var def)) continue;
            if (!known.TryGetValue(id, out var e) || e.Def != def) e = new Enemy { Id = id, Def = def, Hp = 1, MaxHp = 1 };
            e.Pos = pos;
            e.State = Enum.IsDefined(typeof(EnemyState), (int)state) ? (EnemyState)state : EnemyState.Wander;
            e.Boss = Enum.IsDefined(typeof(BossState), (int)boss) ? (BossState)boss : BossState.Dormant;
            e.LoopGain = Math.Clamp(gain, 0, 2);
            e.LoopPitch = Math.Clamp(pitch, 0.25f, 4);
            e.EatTimer = (flags & 1) != 0 ? 1 : 0;
            e.StunTimer = (flags & 2) != 0 ? 1 : 0;
            e.Hidden = (flags & 4) != 0;
            Enemies.Add(e);
        }

        Pins.Clear();
        n = r.Short();
        for (var i = 0; i < n; i++) Pins.Add(new Pin { Id = r.Int(), Owner = r.Byte(), Pos = r.Vec(), Until = float.MaxValue });

        var hasGen = r.Bool();
        var gen = r.Vec();
        GeneratorRunning = r.Bool();
        Generator = hasGen ? gen : null;

        // My own state.
        me.Hp = r.Float();
        me.MaxHp = r.Float();
        me.Battery = r.Float();
        me.StimTimer = r.Float();
        me.ReloadTimer = r.Bool() ? 1 : 0;
        var weaponIndex = r.Byte();
        n = r.Byte();
        for (var i = 0; i < n; i++)
        {
            var defId = r.Str(40);
            r.Byte(); // level (known from the loadout)
            var mag = r.Short();
            if (me.Weapons.FirstOrDefault(w => w.Def.Id == defId) is { } w) w.Mag = mag;
        }
        if (weaponIndex < me.Weapons.Count) me.WeaponIndex = weaponIndex;
        var hasBeacon = r.Bool();
        var beacon = r.Vec();
        RemoteBeacon = hasBeacon ? beacon : null;
        RemoteAimTarget = r.Int();

        if (r.Bool())
        {
            Items.Clear();
            n = r.Short();
            for (var i = 0; i < n; i++)
            {
                var id = r.Int();
                var itemId = r.Str(40);
                var pos = r.Vec();
                var rarity = r.Byte();
                var bag = r.Bool();
                Items.Add(new WorldItem { Id = id, ItemId = itemId, Pos = pos, Rarity = rarity, Contents = bag ? new Inventory() : null });
            }
        }
        if (r.Bool())
        {
            Map.ResetDoors();
            n = r.Short();
            for (var i = 0; i < n; i++)
            {
                var index = r.Int();
                if (index < 0 || index >= Map.Width * Map.Height) continue;
                Map.OpenDoor(index % Map.Width, index / Map.Width);
            }
        }
        if (r.Bool())
        {
            var bag = r.Inv();
            foreach (var id in me.Bag.Items.Keys.ToList()) me.Bag.Remove(id, int.MaxValue);
            me.Bag.AddAll(bag);
        }
    }

    /// <summary>Names of players in the city (id → name), from the server's roster.</summary>
    public Dictionary<int, string> Roster { get; } = new();

    private Player AddRemotePlayer(int id, Vec2 pos)
    {
        var knife = Data.Weapons["knife"];
        var loadout = new Loadout { Backpack = new Inventory() };
        loadout.Weapons.Add((knife, WeaponStats.Of(Data, knife, 1, Array.Empty<string>())));
        var p = AddPlayer(loadout, new PlayerInfo { Name = Roster.GetValueOrDefault(id, ""), Lang = L }, id);
        p.Pos = pos;
        return p;
    }

    /// <summary>Server events: the local player's own steps and bumps were already played when predicted.</summary>
    public void ReadEvents(MsgReader r)
    {
        int n = r.Short();
        for (var i = 0; i < n; i++)
        {
            var e = Codec.ReadEvent(r);
            if (e.From == LocalId && e.Type is Ev.PlayerStep or Ev.PlayerBump or Ev.TurnSnap) continue;
            Events.Add(e);
        }
    }
}
