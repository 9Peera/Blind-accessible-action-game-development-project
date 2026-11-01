namespace SilentCity.Core.Net;

/// <summary>Encoding of the game's own types for the wire. Readers validate everything.</summary>
public static class Codec
{
    // ------------------------------------------------------------------ input

    public static void Write(MsgWriter w, PlayerInput i)
    {
        w.Byte((byte)(sbyte)Math.Clamp(i.Move, -1, 1)).Byte((byte)(sbyte)Math.Clamp(i.Strafe, -1, 1));
        var flags = (i.Run ? 1 : 0) | (i.Sneak ? 2 : 0) | (i.Fire ? 4 : 0) | (i.Reload ? 8 : 0) | (i.Sonar ? 16 : 0) |
                    (i.Heal ? 32 : 0) | (i.Interact ? 64 : 0) | (i.Pin ? 128 : 0) | (i.Bumped ? 256 : 0) | (i.HasPose ? 512 : 0) | (i.FireHeld ? 1024 : 0);
        w.Short((short)flags);
        w.Byte((byte)Math.Clamp(i.SwitchTo, 0, 12));
        w.Vec(i.Pose).Float(i.PoseHeading).Byte((byte)Math.Clamp(i.MoveMode, 0, 2));
        w.Short((short)i.DoorX).Short((short)i.DoorY);
    }

    public static PlayerInput ReadInput(MsgReader r)
    {
        var i = new PlayerInput
        {
            Move = Math.Clamp((int)(sbyte)r.Byte(), -1, 1),
            Strafe = Math.Clamp((int)(sbyte)r.Byte(), -1, 1),
        };
        var f = r.Short();
        i.Run = (f & 1) != 0; i.Sneak = (f & 2) != 0; i.Fire = (f & 4) != 0; i.Reload = (f & 8) != 0;
        i.Sonar = (f & 16) != 0; i.Heal = (f & 32) != 0; i.Interact = (f & 64) != 0; i.Pin = (f & 128) != 0;
        i.Bumped = (f & 256) != 0; i.HasPose = (f & 512) != 0; i.FireHeld = (f & 1024) != 0;
        i.SwitchTo = Math.Clamp((int)r.Byte(), 0, 12);
        i.Pose = r.Vec();
        i.PoseHeading = r.Float();
        i.MoveMode = Math.Clamp((int)r.Byte(), 0, 2);
        i.DoorX = Math.Clamp((int)r.Short(), 0, 4000);
        i.DoorY = Math.Clamp((int)r.Short(), 0, 4000);
        return i;
    }

    // ------------------------------------------------------------------ loadout

    public static void Write(MsgWriter w, Profile profile)
    {
        w.Byte((byte)profile.Weapons.Count);
        foreach (var ow in profile.Weapons)
        {
            w.Str(ow.Id).Byte((byte)ow.Level).Byte((byte)ow.Mods.Count);
            foreach (var m in ow.Mods) w.Str(m);
        }
        w.Inv(profile.Backpack).Str(profile.Charm ?? "").Byte((byte)profile.Settings.AimAssist);
    }

    /// <summary>A client's loadout, checked against the game data (unknown ids dropped, levels clamped).</summary>
    public static (Loadout Loadout, int AimAssist) ReadLoadout(MsgReader r, GameData data)
    {
        var weapons = new List<(WeaponDef, WeaponStats)>();
        var n = Math.Min((int)r.Byte(), 10);
        for (var i = 0; i < n; i++)
        {
            var id = r.Str(40);
            var level = Math.Clamp((int)r.Byte(), 1, Hub.MaxLevel);
            var modCount = Math.Min((int)r.Byte(), 5);
            var mods = new List<string>();
            for (var k = 0; k < modCount; k++)
            {
                var m = r.Str(40);
                if (data.Mods.TryGetValue(m, out var mod) && mod.Weapon == id && !mods.Contains(m)) mods.Add(m);
            }
            if (!data.Weapons.TryGetValue(id, out var def) || weapons.Any(x => x.Item1.Id == id)) continue;
            weapons.Add((def, WeaponStats.Of(data, def, level, mods)));
        }
        if (weapons.Count == 0) // everyone has at least the knife
            weapons.Add((data.Weapons["knife"], WeaponStats.Of(data, data.Weapons["knife"], 1, Array.Empty<string>())));

        var bag = new Inventory();
        foreach (var (id, count) in r.Inv().Items)
            if (data.Items.TryGetValue(id, out var def) && def.Category is not ("quest" or "bag")) bag.Add(id, count);
        var charm = r.Str(40);
        var aim = Math.Clamp((int)r.Byte(), 0, 2);

        var loadout = new Loadout
        {
            Backpack = bag,
            Charm = data.Items.TryGetValue(charm, out var c) && c.Category == "charm" ? charm : null,
        };
        loadout.Weapons.AddRange(weapons.OrderBy(x => x.Item1.Slot));
        return (loadout, aim);
    }

    // ------------------------------------------------------------------ events

    public static void Write(MsgWriter w, GameEvent e)
    {
        w.Byte((byte)e.Type).Vec(e.Pos).Float(e.Value).Float(e.Delay).Byte((byte)e.Material)
         .Str(e.Text).Bool(e.Interrupt).Str(e.Source).Float(e.Height).Str(e.Key)
         .Byte((byte)e.From).Byte((byte)e.To);
    }

    public static GameEvent ReadEvent(MsgReader r)
    {
        var type = r.Byte();
        if (!Enum.IsDefined(typeof(Ev), (int)type)) throw new InvalidDataException("Unknown event.");
        var pos = r.Vec();
        var value = r.Float();
        var delay = Math.Clamp(r.Float(), 0, 5);
        var material = r.Byte();
        var text = r.Str(2000);
        var interrupt = r.Bool();
        var source = r.Str(40);
        var height = r.Float();
        var key = r.Str(80);
        var from = r.Byte();
        var to = r.Byte();
        return new GameEvent((Ev)type, pos, value, delay,
            Enum.IsDefined(typeof(Tile), material) ? (Tile)material : Tile.Floor,
            text.Length == 0 ? null : text, interrupt, source.Length == 0 ? null : source, height,
            key.Length == 0 ? null : key, from, to);
    }
}

/// <summary>
/// The world as one player needs it, sent ~20 times a second. Items, doors and the bag change
/// rarely, so they are only sent when they changed (or every 2 s, in case a message went missing).
/// </summary>
public sealed class SnapshotWriter
{
    private byte[]? _items, _doors, _bag;
    private float _lastFull = -99;

    private static byte[] Section(Action<MsgWriter> fill)
    {
        var w = new MsgWriter(Msg.Snapshot);
        fill(w);
        return w.ToArray()[1..]; // without the type byte
    }

    public byte[] Build(GameWorld world, Player me)
    {
        // The city is big: only what is near this player is sent.
        var city = world.Mode == WorldMode.City;
        var range = world.Rules.City.InterestRange;
        bool Near(Vec2 pos) => !city || Vec2.Distance(pos, me.Pos) <= range;
        var players = world.Players.Where(p => p == me || Near(p.Pos)).ToList();
        var enemies = world.Enemies.Where(e => Near(e.Pos)).ToList();
        var items = world.Items.Where(i => Near(i.Pos)).ToList();

        var full = world.Time - _lastFull >= 2;
        if (full) _lastFull = world.Time;

        var itemBytes = Section(w =>
        {
            w.Short((short)items.Count);
            foreach (var i in items) w.Int(i.Id).Str(i.ItemId).Vec(i.Pos).Byte((byte)i.Rarity).Bool(i.Contents != null);
        });
        var doors = Section(w =>
        {
            var open = new List<int>();
            for (var y = 0; y < world.Map.Height; y++)
            for (var x = 0; x < world.Map.Width; x++)
                if (GameMap.IsDoorTile(world.Map[x, y]) && world.Map.IsDoorOpen(x, y)) open.Add(y * world.Map.Width + x);
            w.Short((short)open.Count);
            foreach (var i in open) w.Int(i);
        });
        var bag = Section(w => w.Inv(me.Bag));

        var sendItems = full || _items == null || !itemBytes.AsSpan().SequenceEqual(_items);
        var sendDoors = full || _doors == null || !doors.AsSpan().SequenceEqual(_doors);
        var sendBag = full || _bag == null || !bag.AsSpan().SequenceEqual(_bag);
        if (sendItems) _items = itemBytes;
        if (sendDoors) _doors = doors;
        if (sendBag) _bag = bag;

        var m = new MsgWriter(Msg.Snapshot);
        m.Float(world.Time).Byte((byte)world.Phase).Byte((byte)world.StageIndex);

        m.Byte((byte)players.Count);
        foreach (var p in players)
        {
            var flags = (p.Downed ? 1 : 0) | (p.Out ? 2 : 0) | (p.Left ? 4 : 0) | (p.ReviverId != 0 ? 8 : 0) | (p.ArenaKo ? 16 : 0);
            m.Byte((byte)p.Id).Vec(p.Pos).Float(p.Heading).Float(p.Hp).Byte((byte)flags).Float(p.DownTimer);
        }

        m.Short((short)enemies.Count);
        foreach (var e in enemies)
        {
            var flags = (e.EatTimer > 0 ? 1 : 0) | (e.StunTimer > 0 ? 2 : 0) | (e.Hidden ? 4 : 0);
            m.Int(e.Id).Str(e.Def.Id).Vec(e.Pos).Byte((byte)e.State).Byte((byte)e.Boss).Float(e.LoopGain).Float(e.LoopPitch).Byte((byte)flags);
        }

        m.Short((short)world.Pins.Count);
        foreach (var pin in world.Pins) m.Int(pin.Id).Byte((byte)pin.Owner).Vec(pin.Pos);

        m.Bool(world.Generator.HasValue).Vec(world.Generator ?? default).Bool(world.GeneratorRunning);

        // This player's own state.
        m.Float(me.Hp).Float(me.MaxHp).Float(me.Battery).Float(me.StimTimer).Bool(me.ReloadTimer > 0).Byte((byte)me.WeaponIndex);
        m.Byte((byte)me.Weapons.Count);
        foreach (var wpn in me.Weapons) m.Str(wpn.Def.Id).Byte((byte)wpn.Stats.Level).Short((short)wpn.Mag);
        var beacon = world.BeaconFor(me);
        m.Bool(beacon.HasValue).Vec(beacon ?? default);
        m.Int(world.AimTarget(me)?.Id ?? 0);

        m.Bool(sendItems); if (sendItems) m.Raw(itemBytes);
        m.Bool(sendDoors); if (sendDoors) m.Raw(doors);
        m.Bool(sendBag); if (sendBag) m.Raw(bag);
        return m.ToArray();
    }
}

public static class MsgWriterExtensions
{
    /// <summary>Appends already-encoded bytes (a cached snapshot section).</summary>
    public static MsgWriter Raw(this MsgWriter w, byte[] bytes)
    {
        foreach (var b in bytes) w.Byte(b);
        return w;
    }
}
