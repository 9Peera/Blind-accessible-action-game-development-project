namespace SilentCity.Core;

public enum WorldMode { Survival, Mission, City }

/// <summary>
/// The whole simulation of one level, for one or more players. Platform-free: it never plays sound
/// or speaks; it emits <see cref="GameEvent"/>s that a client turns into audio and speech.
/// Split over several files: this one (setup, players, weapons, items, hearing, spoken info),
/// GameWorld.Team.cs (going down, revives, pins), GameWorld.Enemies.cs, GameWorld.Boss.cs and
/// GameWorld.Mission.cs.
/// </summary>
public sealed partial class GameWorld
{
    private readonly Random _rng;
    private int _nextId = 1;
    private float _phaseTimer;
    private float _waveTime;

    public GameData Data { get; }
    /// <summary>Default language (each player can have their own).</summary>
    public Localization L { get; set; }
    public GameMap Map { get; }
    public Rules Rules => Data.Rules;
    public WorldMode Mode { get; }

    public List<Player> Players { get; } = new();
    /// <summary>The first player: the one at the keyboard in single player, and in tests.</summary>
    public Player Player => LocalId == 1 || Players.Count < 2 ? Players[0] : PlayerById(LocalId) ?? Players[0];
    /// <summary>The player this computer plays (a client's mirror of an online mission: its own id).</summary>
    public int LocalId { get; set; } = 1;
    public List<Enemy> Enemies { get; } = new();
    public List<WorldItem> Items { get; } = new();
    public List<Corpse> Corpses { get; } = new();
    public List<Pin> Pins { get; } = new();
    public List<GameEvent> Events { get; } = new();

    public WorldPhase Phase { get; private set; }
    public int Wave { get; private set; }
    public float Time { get; private set; }
    public int Kills { get; private set; }

    /// <summary>Aim assist of the first player (single player setting).</summary>
    public int AimAssist
    {
        get => Players.Count > 0 ? Player.AimAssist : 1;
        set { foreach (var p in Players) p.AimAssist = value; }
    }

    /// <summary>More than one player started this level: going down replaces dying.</summary>
    public bool TeamPlay => Players.Count > 1;

    /// <summary>Survival mode on data.Map with the default loadout (Phase 0 game, tests).</summary>
    public GameWorld(GameData data, Localization localization, int seed = 1234)
    {
        Data = data;
        L = localization;
        Map = data.Map;
        Mode = WorldMode.Survival;
        _rng = new Random(seed);
        Reset();
    }

    private GameWorld(GameData data, Localization localization, GameMap map, int seed, WorldMode mode = WorldMode.Mission)
    {
        Data = data;
        L = localization;
        Map = map;
        Mode = mode;
        _rng = new Random(seed);
    }

    // ------------------------------------------------------------------ setup

    /// <summary>Restarts the survival mode.</summary>
    public void Reset()
    {
        if (Mode != WorldMode.Survival) throw new InvalidOperationException("Only the survival mode restarts in place.");
        Players.Clear();
        AddPlayer(Loadout.Survival(Data), new PlayerInfo());
        Enemies.Clear();
        Items.Clear();
        Corpses.Clear();
        Pins.Clear();
        Events.Clear();
        Map.ResetDoors();
        foreach (var p in Map.Marker('a')) AddItem("ammo_pistol", Data.Item("ammo_pistol").PickupAmount, p);
        foreach (var p in Map.Marker('h')) AddItem("medkit", 1, p);
        foreach (var p in Map.Marker('b')) AddItem("battery", 1, p);

        Wave = 0;
        Kills = 0;
        Time = 0;
        Phase = WorldPhase.Countdown;
        _phaseTimer = Rules.FirstWaveDelay;
    }

    private Player AddPlayer(Loadout loadout, PlayerInfo info, int? id = null)
    {
        var pr = Rules.Player;
        var p = new Player
        {
            Id = id ?? Players.Count + 1,
            Name = info.Name,
            Lang = info.Lang,
            AimAssist = info.AimAssist,
            ClientMoves = info.ClientMoves,
            Pos = StartPosition(Players.Count),
            Heading = 0,
            Hp = pr.MaxHp,
            MaxHp = pr.MaxHp,
            Battery = pr.StartBattery,
            Bag = loadout.Backpack,
            Charm = loadout.Charm,
        };
        foreach (var (def, stats) in loadout.Weapons)
        {
            var w = new WeaponState { Def = def, Stats = stats };
            if (def.Ammo != null) w.Mag = p.Bag.Remove(def.Ammo, stats.MagSize);
            p.Weapons.Add(w);
        }
        // Start with the first gun that has ammo, else the first weapon.
        var gun = p.Weapons.FindIndex(w => w.Def.Ammo != null && w.Mag > 0);
        p.WeaponIndex = Mode == WorldMode.Survival
            ? Math.Clamp(Rules.StartWeaponIndex, 0, p.Weapons.Count - 1)
            : Math.Max(0, gun);
        Players.Add(p);
        return p;
    }

    /// <summary>Teammates start on free tiles around the start point.</summary>
    private Vec2 StartPosition(int index)
    {
        var start = Map.PlayerStart;
        if (index == 0) return start;
        var offsets = new[] { (1, 0), (0, 1), (-1, 0), (0, -1), (1, 1), (-1, 1), (1, -1), (-1, -1) };
        var free = offsets.Select(o => new Vec2(start.X + o.Item1, start.Y + o.Item2))
            .Where(v => Map.CircleFree(v, 0.3f) && Map.HasLineOfSight(start, v)).ToList();
        return free.Count == 0 ? start : free[(index - 1) % free.Count];
    }

    /// <summary>No waves; used by tests and free-roam.</summary>
    public void EnterSandbox()
    {
        Phase = WorldPhase.Sandbox;
        Enemies.Clear();
    }

    public Enemy SpawnEnemy(Vec2 pos, string enemyId = "hollow")
    {
        var def = Data.Enemies[enemyId];
        // Water spirits only ever live in the water.
        if (def.Behavior == "prai" && !IsWater(pos) && NearestWater(pos, 12) is { } water) pos = water;
        var e = new Enemy
        {
            Id = _nextId++,
            Def = def,
            Pos = pos,
            Hp = def.MaxHp,
            MaxHp = def.MaxHp,
            VocalTimer = Rand(0.5f, 3f),
            OrbitSign = _rng.Next(2) == 0 ? -1 : 1,
        };
        Enemies.Add(e);
        return e;
    }

    public WorldItem AddItem(string itemId, int amount, Vec2 pos, Inventory? contents = null)
    {
        var rarity = Data.Items.TryGetValue(itemId, out var def) ? def.Rarity : 0;
        var item = new WorldItem { Id = _nextId++, ItemId = itemId, Amount = amount, Pos = pos, Rarity = rarity, Contents = contents };
        Items.Add(item);
        return item;
    }

    /// <summary>Puts the players' gun magazines back into their bags (end of a mission).</summary>
    public void ReturnMagazines()
    {
        foreach (var p in Players) ReturnMagazines(p);
    }

    private static void ReturnMagazines(Player p)
    {
        foreach (var w in p.Weapons)
        {
            if (w.Def.Ammo == null || w.Mag <= 0) continue;
            p.Bag.Add(w.Def.Ammo, w.Mag);
            w.Mag = 0;
        }
    }

    public Player? PlayerById(int id) => Players.FirstOrDefault(p => p.Id == id);

    public IEnumerable<Player> ActivePlayers => Players.Where(p => p.Active);

    /// <summary>The nearest player who can be attacked, or null when everyone is down.</summary>
    public Player? NearestActive(Vec2 pos) =>
        Players.Where(p => p.Active && !Sheltered(p)).OrderBy(p => Vec2.Distance(p.Pos, pos)).FirstOrDefault();

    // ------------------------------------------------------------------ helpers

    private float Rand(float min, float max) => min + (float)_rng.NextDouble() * (max - min);

    private void Emit(Ev type, Vec2 pos, float value = 0, float delay = 0,
                      Tile material = Tile.Floor, string? text = null, Enemy? source = null, Player? from = null, float? height = null) =>
        Events.Add(new GameEvent(type, pos, value, delay, material, text,
            Source: source?.Def.Id, Height: height ?? source?.Def.SoundHeight ?? 0, From: from?.Id ?? 0));

    /// <summary>Text for one player (single player: the only one).</summary>
    public void Announce(Player to, string text, bool interrupt = false, string? key = null) =>
        Events.Add(new GameEvent(Ev.Announce, to.Pos, Text: text, Interrupt: interrupt, Key: key, To: to.Id));

    /// <summary>Single player convenience: text for the first player.</summary>
    public void Announce(string text, bool interrupt = false, string? key = null) => Announce(Player, text, interrupt, key);

    public Localization Loc(Player p) => p.Lang ?? L;

    private void Say(Player p, string key, bool interrupt, params object[] args) =>
        Announce(p, Loc(p).T(key, args.Select(a => a is LocKey k ? Loc(p).T(k.Key) : a).ToArray()), interrupt, key);

    /// <summary>The same message to everyone still in the mission, each in their own language.</summary>
    private void SayAll(string key, bool interrupt, params object[] args)
    {
        foreach (var p in Players.Where(p => !p.Left)) Say(p, key, interrupt, args);
    }

    /// <summary>A text key used as an argument: translated per player.</summary>
    private readonly record struct LocKey(string Key);

    public string RelativeDirection(Player p, Vec2 target)
    {
        var rel = Angles.Bearing(p.Pos, target) - p.Heading;
        return Loc(p).T(DirKeys[Angles.Sector8(rel)]);
    }

    public string RelativeDirection(Vec2 target) => RelativeDirection(Player, target);

    public string Compass(Player p, float heading) => Loc(p).T(CompassKeys[Angles.Sector8(heading)]);

    private static readonly string[] DirKeys =
        { "dir.front", "dir.frontRight", "dir.right", "dir.backRight", "dir.back", "dir.backLeft", "dir.left", "dir.frontLeft" };

    private static readonly string[] CompassKeys =
        { "compass.n", "compass.ne", "compass.e", "compass.se", "compass.s", "compass.sw", "compass.w", "compass.nw" };

    private static string TileKey(Tile t) => "tile." + t.ToString().ToLowerInvariant();

    private static string StateKey(Enemy e) =>
        e.EatTimer > 0 ? "state.eating" : e.StunTimer > 0 ? "state.stunned" : "state." + e.State.ToString().ToLowerInvariant();

    private static int Metres(float d) => Math.Max(1, (int)MathF.Round(d));

    public string ItemName(Player p, string id) => Data.Items.TryGetValue(id, out var d) ? Loc(p).T(d.NameKey) : id;

    // ------------------------------------------------------------------ update

    /// <summary>Single player: one frame with the first player's input.</summary>
    public void Update(float dt, PlayerInput input)
    {
        Player.Input = input;
        Update(dt);
    }

    /// <summary>One frame; each player's <see cref="Player.Input"/> is used and then cleared.</summary>
    public void Update(float dt)
    {
        if (Phase is WorldPhase.Victory or WorldPhase.Dead) return;
        Time += dt;
        _waveTime += dt;
        foreach (var p in Players.ToList())
        {
            var input = p.Input;
            p.Input = default;
            if (!p.InPlay) continue;
            if (p.Downed) UpdateDowned(p, dt);
            else UpdatePlayer(p, dt, input);
            if (Phase is WorldPhase.Victory or WorldPhase.Dead) return;
        }
        UpdateRevives(dt);
        UpdateEnemies(dt);
        UpdateProjectiles(dt);
        if (Phase is WorldPhase.Victory or WorldPhase.Dead) return;
        UpdateDevices(dt);
        if (Phase is WorldPhase.Victory or WorldPhase.Dead) return;
        if (Mode == WorldMode.Mission) UpdateMission(dt);
        else if (Mode == WorldMode.City) UpdateCity(dt);
        else UpdateSurvival(dt);
        Corpses.RemoveAll(c => Time - c.Time > Rules.CorpseSeconds);
        Pins.RemoveAll(pin => Time > pin.Until);
    }

    private void UpdateSurvival(float dt)
    {
        switch (Phase)
        {
            case WorldPhase.Countdown:
            case WorldPhase.Break:
                _phaseTimer -= dt;
                if (_phaseTimer <= 0) StartWave(Wave + 1);
                break;

            case WorldPhase.Wave when Enemies.Count == 0:
                if (Wave >= Rules.Waves.Length)
                {
                    Phase = WorldPhase.Victory;
                    Emit(Ev.Victory, Player.Pos);
                    SayAll("victory", true, Rules.Waves.Length, Kills);
                }
                else
                {
                    Phase = WorldPhase.Break;
                    _phaseTimer = Rules.WaveBreakSeconds;
                    Emit(Ev.WaveCleared, Player.Pos);
                    SayAll("wave.cleared", false, Wave, (int)Rules.WaveBreakSeconds);
                }
                break;
        }
    }

    private void StartWave(int number)
    {
        Wave = number;
        Phase = WorldPhase.Wave;
        _waveTime = 0;
        var count = Rules.Waves[number - 1];
        for (var i = 0; i < count; i++) SpawnAtFarPoint("hollow");
        Emit(Ev.WaveStart, Player.Pos, number);
        SayAll("wave.start", true, number, count);
    }

    private Enemy? SpawnAtFarPoint(string type, bool alerted = false)
    {
        if (Map.SpawnPoints.Count == 0) return null;
        var players = Players.Where(p => p.InPlay).Select(p => p.Pos).DefaultIfEmpty(Map.PlayerStart).ToList();
        var far = Map.SpawnPoints
            .Where(s => players.All(pp => Vec2.Distance(s, pp) >= Rules.MinSpawnDistance))
            .ToList();
        if (far.Count == 0) far = Map.SpawnPoints.ToList();

        var basePos = far[_rng.Next(far.Count)];
        var pos = basePos;
        for (var attempt = 0; attempt < 6; attempt++)
        {
            var jitter = new Vec2(Rand(-0.6f, 0.6f), Rand(-0.6f, 0.6f));
            if (Map.CircleFree(basePos + jitter, 0.3f)) { pos = basePos + jitter; break; }
        }
        var e = SpawnEnemy(pos, type);
        if (alerted && NearestActive(pos) is { } target)
        {
            e.State = EnemyState.Chase;
            e.Alertness = 3;
            e.Target = target.Pos;
            e.HasTarget = true;
        }
        return e;
    }

    // ------------------------------------------------------------------ players

    private void UpdatePlayer(Player p, float dt, PlayerInput input)
    {
        var pr = Rules.Player;

        p.FireCooldown = MathF.Max(0, p.FireCooldown - dt);
        p.BumpCooldown = MathF.Max(0, p.BumpCooldown - dt);

        if (p.StimTimer > 0)
        {
            p.StimTimer -= dt;
            if (p.StimTimer <= 0) { Emit(Ev.StimEnd, p.Pos, from: p); Say(p, "stim.end", false); }
        }

        if (p.ReloadTimer > 0)
        {
            p.ReloadTimer -= dt;
            if (p.ReloadTimer <= 0) FinishReload(p);
        }

        // Turning (a client that moves itself also turns itself; the server only takes its heading)
        if (!p.ClientMoves) ApplyTurning(p, dt, input);
        else if (input.HasPose) p.Heading = Angles.Normalize360(input.PoseHeading);

        // Actions
        if (input.SwitchTo > 0) SwitchToSlot(p, input.SwitchTo);
        if (input.FaceNearest && !p.ClientMoves) FaceNearest(p);
        if (input.Reload) StartReload(p, true);
        if (input.Fire || (input.FireHeld && p.Weapons.Count > 0 && p.Current.Def.Auto)) Fire(p);
        if (input.Sonar) Sonar(p);
        if (input.Heal) Heal(p);
        if (input.Interact) Interact(p);
        if (input.Pin) DropPin(p);
        if (!p.Active || Phase is WorldPhase.Victory or WorldPhase.Dead) return;

        if (p.ClientMoves) ApplyClientPose(p, dt, input);
        else MovePlayer(p, dt, input);
    }

    private void ApplyTurning(Player p, float dt, PlayerInput input)
    {
        if (input.Snap != 0)
        {
            p.Heading = Angles.Normalize360(MathF.Round(p.Heading / 45f) * 45f + 45f * input.Snap);
            Emit(Ev.TurnSnap, p.Pos, from: p);
            Announce(p, Compass(p, p.Heading), true);
        }
        else if (input.Turn != 0)
        {
            p.Heading = Angles.Normalize360(p.Heading + input.Turn * Rules.Player.TurnSpeed * dt);
        }
        if (input.TurnDegrees != 0) p.Heading = Angles.Normalize360(p.Heading + input.TurnDegrees);
    }

    private void MovePlayer(Player p, float dt, PlayerInput input)
    {
        PlayerInput unused = default;
        MoveCore(p, dt, input, false, ref unused);
    }

    /// <param name="predict">A client moving its own player: no noise and no doors here; what
    /// happened is written into <paramref name="report"/> for the server instead.</param>
    private void MoveCore(Player p, float dt, PlayerInput input, bool predict, ref PlayerInput report)
    {
        var pr = Rules.Player;
        p.Sneaking = input.Sneak;
        var mode = input.Sneak ? 0 : input.Run ? 2 : 1;
        var speed = SpeedFor(p, mode);
        if (input.Move < 0) speed *= 0.75f;

        var dir = Vec2.FromHeading(p.Heading) * input.Move + Vec2.FromHeading(p.Heading + 90) * input.Strafe;
        if (dir.Length < 1e-4f) return;

        var delta = dir.Normalized() * (speed * dt);
        var newPos = Map.MoveWithCollision(p.Pos, delta, pr.Radius, out var blocked);
        var moved = Vec2.Distance(newPos, p.Pos);
        p.Pos = newPos;

        if (blocked && moved < delta.Length * 0.5f && p.BumpCooldown <= 0)
        {
            p.BumpCooldown = 0.5f;
            var ahead = p.Pos + dir.Normalized() * 0.3f;
            if (Map.ClosedDoorTouching(ahead, pr.Radius) is { } door)
            {
                if (predict) { report.DoorX = door.X; report.DoorY = door.Y; }
                else PlayerAtDoor(p, door.X, door.Y);
            }
            else
            {
                Emit(Ev.PlayerBump, p.Pos + dir.Normalized() * (pr.Radius + 0.15f), from: p);
                if (predict) report.Bumped = true;
                else MakeNoise(p.Pos, Rules.Noise.Bump, fromPlayer: true);
            }
        }
        Footsteps(p, moved, mode, noise: !predict);
    }

    public float SpeedFor(Player p, int mode)
    {
        var pr = Rules.Player;
        var speed = mode switch { 0 => pr.SneakSpeed, 2 => pr.RunSpeed, _ => pr.WalkSpeed };
        return p.StimTimer > 0 ? speed * pr.StimSpeed : speed;
    }

    /// <summary>
    /// Online: the client moved itself. Accept the reported position if it is reachable in the time
    /// that passed (with some slack for network jitter), then make the footstep noise here.
    /// </summary>
    private void ApplyClientPose(Player p, float dt, PlayerInput input)
    {
        var pr = Rules.Player;
        if (input.HasPose)
        {
            p.Heading = Angles.Normalize360(input.PoseHeading);
            p.Sneaking = input.MoveMode == 0;
            var target = input.Pose;
            var allowed = SpeedFor(p, 2) * MathF.Max(dt, 0.05f) * 2.5f + 0.35f;
            var d = Vec2.Distance(p.Pos, target);
            if (d <= allowed && Map.CircleFree(target, pr.Radius * 0.8f) && Map.HasLineOfSight(p.Pos, target))
            {
                p.Pos = target;
                Footsteps(p, d, Math.Clamp(input.MoveMode, 0, 2));
            }
        }
        if (input.Bumped && p.BumpCooldown <= 0)
        {
            p.BumpCooldown = 0.5f;
            Emit(Ev.PlayerBump, p.Pos + Vec2.FromHeading(p.Heading) * (pr.Radius + 0.15f), from: p);
            MakeNoise(p.Pos, Rules.Noise.Bump, fromPlayer: true);
        }
        if (input.HasDoor && Vec2.Distance(new Vec2(input.DoorX + 0.5f, input.DoorY + 0.5f), p.Pos) <= 1.6f &&
            GameMap.IsDoorTile(Map[input.DoorX, input.DoorY]) && !Map.IsDoorOpen(input.DoorX, input.DoorY))
        {
            PlayerAtDoor(p, input.DoorX, input.DoorY);
        }
    }

    private void Footsteps(Player p, float moved, int mode, bool noise = true)
    {
        p.StepAccum += moved;
        if (p.StepAccum < Rules.Player.StepDistance) return;
        p.StepAccum = 0;
        var material = Map.TileAt(p.Pos);
        Emit(Ev.PlayerStep, p.Pos, mode, material: material, from: p);
        if (!noise) return;

        var n = Rules.Noise;
        var radius = mode switch { 0 => n.Sneak, 2 => n.Run, _ => n.Walk };
        radius *= material switch
        {
            Tile.Glass => n.GlassMultiplier,
            Tile.Water => n.WaterMultiplier,
            _ => 1f,
        };
        MakeNoise(p.Pos, radius, fromPlayer: true);
    }

    private void PlayerAtDoor(Player p, int x, int y)
    {
        var centre = new Vec2(x + 0.5f, y + 0.5f);
        if (Map[x, y] == Tile.LockedDoor)
        {
            // Any teammate's keycard will do; the one who walks into the door uses theirs first.
            var keyItem = Mission?.KeyItem ?? "keycard";
            var holder = p.Bag.Has(keyItem) ? p : Players.FirstOrDefault(q => q.InPlay && q.Bag.Has(keyItem));
            if (holder != null && holder.Bag.Remove(keyItem, 1) == 1)
            {
                Map.OpenDoor(x, y);
                Emit(Ev.DoorUnlocked, centre, from: p);
                Say(p, "door.unlocked", true);
                MakeNoise(centre, Rules.Noise.Door, fromPlayer: true);
            }
            else
            {
                Emit(Ev.DoorLocked, centre, from: p);
                Say(p, "door.locked", true);
            }
            return;
        }
        Map.OpenDoor(x, y);
        Emit(Ev.DoorOpen, centre, from: p);
        MakeNoise(centre, Rules.Noise.Door * (p.Sneaking ? 0.4f : 1f), fromPlayer: true);
    }

    /// <summary>Keys 1-5 are fixed slots: knife, bat, pistol, shotgun, crossbow.</summary>
    private void SwitchToSlot(Player p, int slot)
    {
        var index = p.Weapons.FindIndex(w => w.Def.Slot == slot);
        if (index < 0) { Say(p, "weapon.notOwned", true, slot); return; }
        if (index == p.WeaponIndex) return;
        p.WeaponIndex = index;
        p.ReloadTimer = 0;
        p.FireCooldown = 0.35f;
        Emit(Ev.WeaponSwitch, p.Pos, from: p);
        Announce(p, WeaponName(p, p.Current), true);
    }

    private string WeaponName(Player p, WeaponState w) =>
        w.Stats.Level > 1 ? Loc(p).T("weapon.withLevel", Loc(p).T(w.Def.NameKey), w.Stats.Level) : Loc(p).T(w.Def.NameKey);

    private void StartReload(Player p, bool userAsked)
    {
        var w = p.Current;
        if (w.Def.Ammo == null || p.ReloadTimer > 0) return;
        if (w.Mag >= w.Stats.MagSize)
        {
            if (userAsked) Say(p, "reload.full", true);
            return;
        }
        if (p.Reserve(w) <= 0)
        {
            Say(p, "ammo.none", true);
            return;
        }
        p.ReloadTimer = w.Stats.ReloadTime;
        Emit(Ev.Reload, p.Pos, text: w.Def.Id, from: p);
        MakeNoise(p.Pos, Rules.Noise.Reload, fromPlayer: true);
    }

    private void FinishReload(Player p)
    {
        var w = p.Current;
        if (w.Def.Ammo != null) w.Mag += p.Bag.Remove(w.Def.Ammo, w.Stats.MagSize - w.Mag);
        p.ReloadTimer = 0;
        Emit(Ev.ReloadDone, p.Pos, text: w.Def.Id, from: p);
    }

    private void Fire(Player p)
    {
        var w = p.Current;
        if (p.FireCooldown > 0 || p.ReloadTimer > 0) return;

        if (w.Def.Melee)
        {
            p.FireCooldown = w.Def.Cooldown;
            Emit(Ev.MeleeSwing, p.Pos, text: w.Def.FireSound, from: p);
            MakeNoise(p.Pos, w.Stats.Noise, fromPlayer: true);
            if (Mode == WorldMode.City && TryHitPlayers(p, w, melee: true)) return;
            var target = FindTargets(p, w.Def.Range, AimCone(p, w), 1).FirstOrDefault();
            if (target == null) return;
            if (w.Def.SilentKill && CanBackstab(target))
            {
                Emit(Ev.Backstab, target.Pos, source: target);
                Kill(target, p);
                return;
            }
            DamageEnemy(target, w.Stats.Damage, crit: false, p);
            if (w.Def.StunSeconds > 0 && Enemies.Contains(target) && !target.IsBoss)
            {
                target.StunTimer = w.Def.StunSeconds;
                target.Windup = 0;
                Emit(Ev.EnemyStunned, target.Pos, source: target);
            }
            return;
        }

        if (w.Mag <= 0)
        {
            p.FireCooldown = 0.3f;
            Emit(Ev.DryFire, p.Pos, from: p);
            if (p.Reserve(w) > 0) StartReload(p, false);
            else Say(p, "ammo.none", true);
            return;
        }

        w.Mag--;
        p.FireCooldown = w.Def.Cooldown;
        Emit(Ev.WeaponFire, p.Pos, text: w.Def.FireSound, value: w.Stats.Noise < w.Def.Noise ? 1 : 0, from: p);
        MakeNoise(p.Pos, w.Stats.Noise, fromPlayer: true);
        if (Mode == WorldMode.City && TryHitPlayers(p, w, melee: false)) return;

        var targets = FindTargets(p, w.Def.Range, AimCone(p, w), Math.Max(1, w.Def.MaxTargets));
        Vec2 hitPoint;
        if (targets.Count > 0)
        {
            var first = true;
            foreach (var t in targets)
            {
                var d = Vec2.Distance(p.Pos, t.Pos);
                var falloff = d <= w.Def.FalloffStart ? 1f
                    : 1f - (1f - w.Def.FalloffMin) * Math.Clamp((d - w.Def.FalloffStart) / MathF.Max(0.1f, w.Def.Range - w.Def.FalloffStart), 0, 1);
                var crit = first && _rng.NextDouble() < w.Def.CritChance;
                DamageEnemy(t, w.Stats.Damage * falloff * (crit ? 2 : 1), crit, p);
                if (w.Def.StunSeconds > 0 && Enemies.Contains(t) && !t.IsBoss)
                {
                    t.StunTimer = w.Def.StunSeconds;
                    t.Windup = 0;
                }
                first = false;
            }
            hitPoint = targets[0].Pos;
            if (w.Def.ChainCount > 0) ChainArc(p, w, targets[0]);
            if (w.Def.LeavesFire) MaybeStartFire(p, hitPoint);
        }
        else
        {
            var dist = Map.Raycast(p.Pos, p.Heading, w.Def.Range);
            hitPoint = p.Pos + Vec2.FromHeading(p.Heading) * MathF.Max(0, dist - 0.3f);
            Emit(Ev.WeaponMiss, p.Pos + Vec2.FromHeading(p.Heading) * MathF.Max(0, dist - 0.1f),
                 dist < w.Def.Range ? dist : -1, text: w.Def.Id, from: p);
            if (w.Def.LeavesFire) MaybeStartFire(p, hitPoint);
        }

        if (w.Def.RecoverChance > 0 && w.Def.Ammo != null && _rng.NextDouble() < w.Def.RecoverChance &&
            !Map.IsWallAt(hitPoint))
        {
            var bolt = AddItem(w.Def.Ammo, 1, hitPoint);
            Emit(Ev.ItemDropped, bolt.Pos, bolt.Rarity, 0.4f);
        }
    }

    private bool CanBackstab(Enemy e)
    {
        if (e.IsBoss) return false;
        if (e.EatTimer > 0 || e.StunTimer > 0) return true;
        return !e.Def.BackstabImmune && e.State != EnemyState.Chase;
    }

    /// <summary>Melee uses the weapon's swing arc; guns the aim-assist cone (or the weapon's spread if wider).</summary>
    public float AimCone(Player p, WeaponState w) =>
        w.Def.Melee ? w.Def.Cone : MathF.Max(Rules.AimAssistCones[Math.Clamp(p.AimAssist, 0, Rules.AimAssistCones.Length - 1)], w.Def.Cone);

    public float AimCone(WeaponState w) => AimCone(Player, w);

    /// <summary>What this player's current weapon would hit right now (drives the lock-on tone).</summary>
    public Enemy? AimTarget(Player p)
    {
        if (!p.Active || p.Weapons.Count == 0) return null;
        var w = p.Current;
        return FindTargets(p, w.Def.Range, AimCone(p, w), 1).FirstOrDefault();
    }

    public Enemy? AimTarget() => AimTarget(Player);

    /// <summary>Enemies inside the cone, in range and with line of sight, best first.</summary>
    public List<Enemy> FindTargets(Player p, float range, float cone, int max)
    {
        return Enemies
            .Where(e => !e.Hidden)
            .Select(e => (e, d: Vec2.Distance(p.Pos, e.Pos),
                          diff: MathF.Abs(Angles.Normalize180(Angles.Bearing(p.Pos, e.Pos) - p.Heading))))
            .Where(x => x.d <= range + x.e.Def.Radius && (x.diff <= cone / 2f || x.d <= 0.6f) &&
                        Map.HasLineOfSight(p.Pos, x.e.Pos))
            .OrderBy(x => x.diff + x.d * 0.5f)
            .Take(max)
            .Select(x => x.e)
            .ToList();
    }

    public List<Enemy> FindTargets(float range, float cone, int max) => FindTargets(Player, range, cone, max);

    public Enemy? FindTarget(float range, float cone) => FindTargets(Player, range, cone, 1).FirstOrDefault();

    private void DamageEnemy(Enemy e, float damage, bool crit, Player by)
    {
        // Bosses barely feel hits while they move; stunned (against a wall) they take double.
        if (e.IsBoss) damage *= (e.Boss == BossState.Stunned ? 2f : e.Def.BossArmor) * BossShield(e) * AnnouncerScale(e);
        else if (e.Boss == BossState.Stunned) damage *= 2f; // a giant that ran into a wall
        e.Hp -= damage;
        e.SinceHurt = 0;
        if (e.Def.Behavior == "nangkhlong" && e.Boss == BossState.Windup) e.Alertness += damage;
        if (e.Hp <= 0)
        {
            Emit(Ev.WeaponKill, e.Pos, source: e);
            Kill(e, by);
            return;
        }
        Emit(crit ? Ev.WeaponCrit : Ev.WeaponHit, e.Pos, source: e);
        if (e.EatTimer > 0) { e.EatTimer = 0; e.Meal = null; }
        if (e.IsBoss)
        {
            OnBossHurt(e);
            return;
        }
        if (e.State != EnemyState.Chase) Alert(e);
        e.Target = by.Pos;
        e.HasTarget = true;
        e.LostTimer = 0;
    }

    private void Kill(Enemy e, Player by)
    {
        Enemies.Remove(e);
        Kills++;
        if (by.Result != null) by.Result.Kills++;
        if (Mode == WorldMode.City) Tally.Add(new CityTally(by.Id, "kill", e.Def.Id, 1));
        Emit(Ev.EnemyDeath, e.Pos, delay: 0.08f, source: e);
        if (!e.IsBoss) Corpses.Add(new Corpse { Pos = e.Pos, Time = Time });
        if (e.IsBoss) OnBossKilled(e, by);

        if (Mode == WorldMode.Survival)
        {
            var roll = _rng.NextDouble();
            var drop = roll < 0.35 ? "ammo_pistol" : roll < 0.45 ? "battery" : roll < 0.55 ? "medkit" : null;
            if (drop != null) DropItem(drop, drop == "ammo_pistol" ? 6 : 1, e.Pos);
            return;
        }
        if (e.Def.Loot != null && _rng.NextDouble() < e.Def.LootChance && RollLoot(e.Def.Loot) is { } loot)
            DropItem(loot.Item, loot.Amount, e.Pos);
    }

    private void DropItem(string id, int amount, Vec2 pos)
    {
        var item = AddItem(id, amount, pos);
        Emit(Ev.ItemDropped, item.Pos, item.Rarity, 0.6f);
    }

    public (string Item, int Amount)? RollLoot(string table)
    {
        if (!Data.Loot.TryGetValue(table, out var entries) || entries.Count == 0) return null;
        var total = entries.Sum(e => e.Weight);
        var roll = _rng.Next(total);
        foreach (var e in entries)
        {
            if (roll < e.Weight) return (e.Item, _rng.Next(e.Min, e.Max + 1));
            roll -= e.Weight;
        }
        return null;
    }

    // ------------------------------------------------------------------ gear

    private void Sonar(Player p)
    {
        if (p.Battery < Rules.Player.SonarCost)
        {
            if (p.Bag.Remove("battery", 1) == 1)
            {
                p.Battery = MathF.Min(100, p.Battery + Rules.Player.BatteryCharge);
                Emit(Ev.BatteryUsed, p.Pos, from: p);
                Say(p, "battery.swapped", true, (int)p.Battery);
            }
            else
            {
                Say(p, "battery.empty", true);
                return;
            }
        }
        p.Battery -= Rules.Player.SonarCost;
        Emit(Ev.SonarPing, p.Pos, from: p);
        MakeNoise(p.Pos, Rules.Noise.Sonar, fromPlayer: true);

        // Echoes are only for the one who pinged.
        var range = Rules.SonarRange;
        for (var i = 0; i < 8; i++)
        {
            var angle = p.Heading + i * 45f;
            var d = Map.Raycast(p.Pos, angle, range, out var hx, out var hy);
            if (d >= range - 0.01f) continue; // open space: no echo returns
            var hit = p.Pos + Vec2.FromHeading(angle) * MathF.Max(0.1f, d - 0.05f);
            Events.Add(new GameEvent(Ev.SonarEcho, hit, d, EchoDelay(d), Text: GameMap.IsDoorTile(Map[hx, hy]) ? "door" : "wall", To: p.Id));
        }
        foreach (var e in Enemies.Where(e => !e.Hidden))
        {
            var d = Vec2.Distance(p.Pos, e.Pos);
            if (d <= range && Map.HasLineOfSight(p.Pos, e.Pos))
                Events.Add(new GameEvent(Ev.SonarEnemyEcho, e.Pos, d, EchoDelay(d), Source: e.Def.Id, Height: e.Def.SoundHeight, To: p.Id));
        }
    }

    private static float EchoDelay(float distance) => 0.12f + distance * 0.045f;

    /// <summary>H: a bandage for small wounds, otherwise a medkit.</summary>
    private void Heal(Player p)
    {
        if (p.Hp >= p.MaxHp) { Say(p, "medkit.full", true); return; }
        var missing = p.MaxHp - p.Hp;
        var hasBandage = p.Bag.Has("bandage");
        var hasMedkit = p.Bag.Has("medkit");
        if (!hasBandage && !hasMedkit) { Say(p, "medkit.none", true); return; }
        UseItem(p, hasBandage && (missing <= Rules.Player.BandageHeal + 5 || !hasMedkit) ? "bandage" : "medkit");
    }

    /// <summary>Single player: the bag menu.</summary>
    public bool UseItem(string id) => UseItem(Player, id);

    /// <summary>Uses a consumable from the bag (also called by the in-mission bag menu).</summary>
    public bool UseItem(Player p, string id)
    {
        if (!p.Active || !p.Bag.Has(id)) { Say(p, "item.none", true); return false; }
        switch (id)
        {
            case "medkit":
            case "bandage":
                if (p.Hp >= p.MaxHp) { Say(p, "medkit.full", true); return false; }
                p.Bag.Remove(id, 1);
                p.Hp = MathF.Min(p.MaxHp, p.Hp + (id == "medkit" ? Rules.Player.MedkitHeal : Rules.Player.BandageHeal));
                if (p.Hp > 30) p.LowHealthWarned = false;
                Emit(Ev.Heal, p.Pos, id == "medkit" ? 1 : 0, from: p);
                Say(p, "medkit.used", true, (int)p.Hp);
                return true;
            case "stim":
                p.Bag.Remove(id, 1);
                p.StimTimer = Rules.Player.StimSeconds;
                Emit(Ev.StimStart, p.Pos, from: p);
                Say(p, "stim.start", true, (int)Rules.Player.StimSeconds);
                return true;
            case "battery":
                if (p.Battery >= 100) { Say(p, "battery.full", true); return false; }
                p.Bag.Remove(id, 1);
                p.Battery = MathF.Min(100, p.Battery + Rules.Player.BatteryCharge);
                Emit(Ev.BatteryUsed, p.Pos, from: p);
                Say(p, "battery.swapped", true, (int)p.Battery);
                return true;
            case "lure":
            case "sound_bomb":
                return PlaceDevice(p, id);
            case "holy_water":
                return ThrowHolyWater(p);
            case "saisin":
                return TieSaiSin(p);
            case "shock_mine":
                return PlaceMine(p);
            default:
                Say(p, "item.cantUse", true);
                return false;
        }
    }

    /// <summary>E: revive a teammate, talk to the survivor, start the generator, or pick up the nearest item.</summary>
    private void Interact(Player p)
    {
        if (TryStartRevive(p)) return;
        if (TryMissionInteract(p)) return;
        var near = Items
            .Where(i => Vec2.Distance(i.Pos, p.Pos) <= Rules.PickupRange)
            .OrderBy(i => IsObjective(i) ? 0 : 1)
            .ThenBy(i => Vec2.Distance(i.Pos, p.Pos))
            .ToList();
        if (near.Count == 0) { Say(p, "pickup.none", true); return; }
        // The nearest thing that fits in the bag; if nothing fits, say why.
        PickUp(p, near.FirstOrDefault(i => Fits(p, i)) ?? near[0]);
    }

    private bool IsObjective(WorldItem i) =>
        i.Contents != null || (Data.Items.TryGetValue(i.ItemId, out var d) && d.Category is "quest" or "tape" or "blueprint" or "charm");

    private bool Fits(Player p, WorldItem i)
    {
        if (i.Contents != null || !Data.Items.TryGetValue(i.ItemId, out var def) || def.Weight <= 0) return true;
        return p.Bag.Weight(Data) + def.Weight * i.Amount <= Rules.Player.CarryCapacity;
    }

    private void PickUp(Player p, WorldItem item)
    {
        var l = Loc(p);
        if (item.Contents != null)
        {
            Items.Remove(item);
            foreach (var (id, n) in item.Contents.Items)
            {
                p.Bag.Add(id, n);
                p.Result?.Gains.Add(id, n);
                if (Mode == WorldMode.City && !InSafeZone(p.Pos)) p.CityGains.Add(id, n);
            }
            if (p.Result != null) p.Result.BagRecovered = true;
            Emit(Ev.ItemPickup, item.Pos, 2, from: p);
            Say(p, "bag.recovered", true);
            return;
        }

        var def = Data.Item(item.ItemId);
        if (!Fits(p, item))
        {
            Emit(Ev.TooHeavy, item.Pos, from: p);
            Say(p, "pickup.tooHeavy", true, l.T(def.NameKey));
            return;
        }

        Items.Remove(item);
        p.Bag.Add(item.ItemId, item.Amount);
        p.Result?.Gains.Add(item.ItemId, item.Amount);
        if (Mode == WorldMode.City)
        {
            if (!InSafeZone(p.Pos)) p.CityGains.Add(item.ItemId, item.Amount);
            Tally.Add(new CityTally(p.Id, "collect", item.ItemId, item.Amount));
        }
        Emit(Ev.ItemPickup, item.Pos, def.Rarity, from: p);

        var text = item.Amount > 1
            ? l.T("pickup.items", l.T(def.NameKey), item.Amount)
            : l.T("pickup.item", l.T(def.NameKey));
        switch (def.Category)
        {
            case "tape": text += ". " + l.T("pickup.tapeHint"); break;
            case "blueprint": text += ". " + l.T("pickup.blueprintHint"); break;
            case "charm": text += ". " + l.T("pickup.charmHint"); break;
        }
        if (def.Rarity >= 3) text = l.T("pickup.legendary") + ". " + text;
        Announce(p, text, true);

        if (def.Category == "quest") OnQuestItem(p, item.ItemId);
    }

    /// <summary>Q: turn to the nearest enemy you can see (not the ones the radar can't place).</summary>
    public Enemy? NearestVisibleEnemy(Player p) =>
        Enemies
            .Where(e => !e.Def.RadarHidden && !e.Hidden && Map.HasLineOfSight(p.Pos, e.Pos) && Vec2.Distance(p.Pos, e.Pos) <= 20)
            .OrderBy(e => Vec2.Distance(p.Pos, e.Pos))
            .FirstOrDefault();

    private void FaceNearest(Player p)
    {
        var target = NearestVisibleEnemy(p);
        if (target == null) { Say(p, "face.none", true); return; }
        p.Heading = Angles.Bearing(p.Pos, target.Pos);
        Emit(Ev.TurnSnap, p.Pos, from: p);
        Say(p, "face.done", true, new LocKey(target.Def.NameKey), Metres(Vec2.Distance(p.Pos, target.Pos)));
    }

    private void HurtPlayer(Player p, float damage, Enemy? from)
    {
        if (!p.Active) return;
        if (from != null && from.Def.Ghost && p.Charm != null) damage *= Rules.Player.AmuletGhostDamage;
        p.Hp -= damage;
        Emit(Ev.PlayerHurt, p.Pos, MathF.Max(0, p.Hp), from: p);
        if (p.Hp <= 0)
        {
            p.Hp = 0;
            if ((TeamPlay && Mode == WorldMode.Mission) || Mode == WorldMode.City)
            {
                GoDown(p);
                return;
            }
            Phase = WorldPhase.Dead;
            Emit(Ev.PlayerDied, p.Pos, from: p);
            if (Mode == WorldMode.Survival) Say(p, "died", true, Math.Max(1, Wave), Kills);
            else OnTeamFailed();
        }
        else if (p.Hp <= 30 && !p.LowHealthWarned)
        {
            p.LowHealthWarned = true;
            Emit(Ev.LowHealth, p.Pos, from: p);
            Say(p, "lowHealth", false);
        }
    }

    // ------------------------------------------------------------------ hearing

    /// <summary>
    /// Something made a sound. Enemies inside its radius (reduced through walls) react.
    /// Player noise builds alertness: ≥1 suspicious, ≥3 chase. A loud noise close by alerts at once.
    /// </summary>
    public void MakeNoise(Vec2 pos, float radius, bool fromPlayer, Enemy? source = null)
    {
        if (fromPlayer && NoEnemyZone(pos)) return; // the shelter's walls and the arena keep their noise in
        foreach (var e in Enemies.ToList())
        {
            if (e == source || e.Def.Behavior == "taihong") continue; // ghosts keep their own time
            var d = Vec2.Distance(e.Pos, pos);
            var hearing = e.Def.Hearing * (e.EatTimer > 0 ? 0.4f : 1f);
            var effective = radius * hearing *
                            (Map.HasLineOfSight(e.Pos, pos) ? 1f : Rules.Noise.WallDamping);
            if (d > effective) continue;

            if (e.IsBoss)
            {
                if (fromPlayer && e.Boss == BossState.Dormant) WakeBoss(e);
                continue;
            }

            if (!fromPlayer)
            {
                if (e.State == EnemyState.Wander)
                {
                    e.Alertness = MathF.Max(e.Alertness, 1f);
                    Suspect(e, pos);
                }
                continue;
            }

            if (e.State == EnemyState.Chase)
            {
                e.Target = pos;
                e.HasTarget = true;
                e.LostTimer = 0;
                continue;
            }

            var loudAndClose = radius >= 15 && d <= radius * 0.5f;
            e.Alertness += loudAndClose ? 3f : 0.5f + 0.8f * (1f - d / effective);

            if (e.Alertness >= 3f)
            {
                Alert(e);
                e.Target = pos;
                e.HasTarget = true;
            }
            else if (e.Alertness >= 1f)
            {
                Suspect(e, pos);
            }
        }
    }

    private void Suspect(Enemy e, Vec2 pos)
    {
        if (e.State == EnemyState.Wander)
        {
            e.State = EnemyState.Suspicious;
            e.PauseTimer = 0.6f; // stops to listen before moving
            if (e.EatTimer <= 0) Emit(Ev.EnemySuspicious, e.Pos, source: e);
        }
        e.StateTimer = 8f;
        if (e.EatTimer > 0) return; // keeps eating unless it is sure
        e.Target = pos;
        e.HasTarget = true;
    }

    private void Alert(Enemy e)
    {
        if (e.State == EnemyState.Chase || e.IsBoss) return;
        e.State = EnemyState.Chase;
        e.Alertness = 3f;
        e.LostTimer = 0;
        e.PauseTimer = 0;
        e.EatTimer = 0;
        e.Meal = null;
        e.VocalTimer = Rand(1.5f, 3f);
        if (e.Def.Silent) return; // the stalker gives nothing away
        Emit(Ev.EnemyAlert, e.Pos, source: e);
        // Its cry draws the others in.
        MakeNoise(e.Pos, e.Def.CallRadius, fromPlayer: false, source: e);
        if (e.Def.Behavior == "screamer")
        {
            e.CallTimer = 8;
            CallEveryone(e);
        }
    }

    /// <summary>The screamer's cry: everything in range comes hunting the nearest player.</summary>
    private void CallEveryone(Enemy caller)
    {
        if (NearestActive(caller.Pos) is not { } prey) return;
        foreach (var other in Enemies)
        {
            if (other == caller || other.IsBoss || other.Def.Behavior == "taihong") continue;
            if (Vec2.Distance(other.Pos, caller.Pos) > caller.Def.CallRadius) continue;
            other.Target = prey.Pos;
            other.HasTarget = true;
            if (other.State != EnemyState.Chase)
            {
                other.State = EnemyState.Chase;
                other.Alertness = 3;
                other.LostTimer = 0;
                other.EatTimer = 0;
                other.Meal = null;
            }
        }
    }

    // ------------------------------------------------------------------ spoken info

    public string DescribeSurroundings() => DescribeSurroundings(Player);

    public string DescribeSurroundings(Player p)
    {
        var l = Loc(p);
        var parts = new List<string>();

        var enemies = Enemies
            .Where(e => !e.Def.RadarHidden && !e.Hidden)
            .Select(e => (e, d: Vec2.Distance(p.Pos, e.Pos)))
            .Where(x => x.d <= Rules.RadarRange)
            .OrderBy(x => x.d)
            .ToList();
        if (enemies.Count > 0)
        {
            parts.Add(l.T("radar.enemyCount", enemies.Count));
            foreach (var (e, d) in enemies)
            {
                var line = l.T("radar.enemy", l.T(e.Def.NameKey), RelativeDirection(p, e.Pos), Metres(d), l.T(StateKey(e)));
                if (!Map.HasLineOfSight(p.Pos, e.Pos)) line += " " + l.T("radar.behindWall");
                parts.Add(line);
            }
        }
        if (Enemies.Any(e => e.Def.RadarHidden && e.Boss != BossState.Dormant && Vec2.Distance(p.Pos, e.Pos) <= 25))
            parts.Add(l.T("radar.presence"));
        // A ghost between its rushes can't be placed, only felt.
        if (Enemies.Any(e => e.Hidden && e.Def.Behavior != "kahang" && Vec2.Distance(p.Pos, e.Pos) <= 7))
            parts.Add(l.T("radar.ghostCold"));
        // Something circling overhead can be placed roughly by its wings.
        foreach (var k in Enemies.Where(e => e.Hidden && e.Def.Behavior == "kahang" && Vec2.Distance(p.Pos, e.Pos) <= 12).Take(2))
            parts.Add(l.T("radar.overhead", RelativeDirection(p, k.Pos), Metres(Vec2.Distance(p.Pos, k.Pos))));

        foreach (var mate in Players.Where(q => q != p && q.Downed && Vec2.Distance(q.Pos, p.Pos) <= 25))
            parts.Add(l.T("radar.downed", mate.Name, RelativeDirection(p, mate.Pos), Metres(Vec2.Distance(p.Pos, mate.Pos))));
        foreach (var mate in Players.Where(q => q != p && !q.Downed && q.InPlay && Vec2.Distance(q.Pos, p.Pos) <= 10)
                     .OrderBy(q => Vec2.Distance(q.Pos, p.Pos)).Take(4))
            parts.Add(l.T("radar.player", mate.Name, RelativeDirection(p, mate.Pos), Metres(Vec2.Distance(p.Pos, mate.Pos))));
        if (Mode == WorldMode.City)
        {
            foreach (var (marker, id) in ShelterSpots)
            foreach (var spot in Map.Marker(marker).Where(m => Vec2.Distance(m, p.Pos) <= 12 && Map.HasLineOfSight(p.Pos, m)))
                parts.Add(l.T("radar.spot", l.T("spot." + id), RelativeDirection(p, spot), Metres(Vec2.Distance(p.Pos, spot))));
        }

        if (Survivor is { } s && Vec2.Distance(p.Pos, s.Pos) <= 15)
            parts.Add(l.T(s.Following ? "radar.survivorFollowing" : "radar.survivor", RelativeDirection(p, s.Pos), Metres(Vec2.Distance(p.Pos, s.Pos))));
        if (Generator is { } g && Vec2.Distance(p.Pos, g) <= 15)
            parts.Add(l.T("radar.generator", RelativeDirection(p, g), Metres(Vec2.Distance(p.Pos, g))));
        foreach (var pylon in Pylons.Where(d => Vec2.Distance(p.Pos, d.Pos) <= 20).OrderBy(d => Vec2.Distance(p.Pos, d.Pos)))
            parts.Add(l.T(pylon.Phase > 0 ? "radar.pylonOn" : "radar.pylonOff", RelativeDirection(p, pylon.Pos), Metres(Vec2.Distance(p.Pos, pylon.Pos))));
        foreach (var sp in Speakers.Where(d => Vec2.Distance(p.Pos, d.Pos) <= 20).OrderBy(d => Vec2.Distance(p.Pos, d.Pos)).Take(4))
            parts.Add(l.T(sp.Phase > 0 ? "radar.speakerOn" : "radar.speakerOff", RelativeDirection(p, sp.Pos), Metres(Vec2.Distance(p.Pos, sp.Pos))));
        foreach (var vent in Devices.Where(d => d.Kind == "vent" && Vec2.Distance(p.Pos, d.Pos) <= 6).OrderBy(d => Vec2.Distance(p.Pos, d.Pos)).Take(3))
            parts.Add(l.T("radar.vent", RelativeDirection(p, vent.Pos), Metres(Vec2.Distance(p.Pos, vent.Pos))));

        foreach (var item in Items
                     .Select(i => (i, d: Vec2.Distance(p.Pos, i.Pos)))
                     .Where(x => x.d <= 10)
                     .OrderBy(x => x.d)
                     .Take(5))
        {
            var name = item.i.Contents != null ? l.T("item.lostBag") : ItemName(p, item.i.ItemId);
            parts.Add(l.T("radar.item", name, RelativeDirection(p, item.i.Pos), Metres(item.d)));
        }

        foreach (var door in NearbyDoors(p.Pos, 5).Take(3))
            parts.Add(l.T("radar.door", l.T(door.Key), RelativeDirection(p, door.Pos), Metres(Vec2.Distance(p.Pos, door.Pos))));

        if (Map.Exits.Count > 0)
        {
            var exit = Map.Exits.OrderBy(x => Vec2.Distance(p.Pos, x)).First();
            var d = Vec2.Distance(p.Pos, exit);
            if (d <= 15) parts.Add(l.T("radar.exit", RelativeDirection(p, exit), Metres(d)));
        }

        return parts.Count == 0 ? l.T("radar.nothing") : string.Join(", ", parts);
    }

    private IEnumerable<(Vec2 Pos, string Key)> NearbyDoors(Vec2 p, float range)
    {
        int r = (int)MathF.Ceiling(range);
        var found = new List<(Vec2 Pos, string Key, float D)>();
        for (var y = (int)p.Y - r; y <= (int)p.Y + r; y++)
        for (var x = (int)p.X - r; x <= (int)p.X + r; x++)
        {
            var t = Map[x, y];
            if (!GameMap.IsDoorTile(t)) continue;
            var c = new Vec2(x + 0.5f, y + 0.5f);
            var d = Vec2.Distance(p, c);
            if (d > range) continue;
            var key = Map.IsDoorOpen(x, y) ? "door.open" : t == Tile.LockedDoor ? "door.lockedState" : "door.closed";
            found.Add((c, key, d));
        }
        return found.OrderBy(f => f.D).Select(f => (f.Pos, f.Key));
    }

    public string DescribePosition() => DescribePosition(Player);

    public string DescribePosition(Player p)
    {
        var text = Loc(p).T("position", (int)p.Pos.X, (int)p.Pos.Y, Compass(p, p.Heading), Loc(p).T(TileKey(Map.TileAt(p.Pos))));
        return ZoneAt(p.Pos) is { } zone ? Loc(p).T(zone.NameKey) + ". " + text : text;
    }

    public string DescribeStatus() => DescribeStatus(Player);

    public string DescribeStatus(Player p)
    {
        var l = Loc(p);
        var w = p.Current;
        var weapon = w.Def.Ammo == null
            ? WeaponName(p, w)
            : l.T("status.gun", WeaponName(p, w), w.Mag, p.Reserve(w));
        var extra = Phase switch
        {
            WorldPhase.Wave => l.T("status.wave", Wave, Enemies.Count),
            WorldPhase.Countdown or WorldPhase.Break => l.T("status.break", Wave + 1),
            WorldPhase.Mission => l.T("status.weight", MathF.Round(p.Bag.Weight(Data), 1), (int)Rules.Player.CarryCapacity),
            _ => "",
        };
        var text = l.T("status", (int)MathF.Ceiling(p.Hp), weapon, (int)p.Battery,
            p.Bag.Count("medkit"), p.Bag.Count("bandage"), extra);
        return p.Downed ? l.T("team.youAreDown", (int)MathF.Ceiling(p.DownTimer)) + ". " + text : text;
    }
}

/// <summary>Who a player is, for setting up a level.</summary>
public sealed class PlayerInfo
{
    public string Name { get; init; } = "";
    public Localization? Lang { get; init; }
    public int AimAssist { get; init; } = 1;
    /// <summary>Online: the client moves itself and reports its position.</summary>
    public bool ClientMoves { get; init; }
}
