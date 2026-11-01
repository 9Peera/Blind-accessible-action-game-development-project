namespace SilentCity.Core;

/// <summary>Something a player did in the city that daily contracts count.</summary>
public readonly record struct CityTally(int Player, string Kind, string Target, int Amount);

/// <summary>
/// The open city: up to 32 players share one long-running world. The shelter is safe (no enemies;
/// the shop people are there), the streets have enemies that keep coming back and loot that refills,
/// and in the arena players can fight each other. Players join and leave at any time.
/// </summary>
public sealed partial class GameWorld
{
    private CityDef? _city;
    private float _spawnCheck;
    private readonly Dictionary<int, float> _lootEmptySince = new();
    private List<Vec2> _lootSpots = new();

    public CityDef? City => _city;
    /// <summary>Contract progress made this update (the server turns it into messages).</summary>
    public List<CityTally> Tally { get; } = new();
    /// <summary>Players who just walked into the shelter: their bag goes back to their profile.</summary>
    public List<int> SafeSyncs { get; } = new();

    public static GameWorld ForCity(GameData data, Localization l, int seed)
    {
        var def = data.City ?? throw new InvalidOperationException("data/city.json is missing.");
        var world = new GameWorld(data, l, data.GetMap(def.Map).Clone(), seed, WorldMode.City);
        world._city = def;
        world.Phase = WorldPhase.City;
        world._lootSpots = world.Map.Marker('l').ToList();
        foreach (var spot in world._lootSpots) world.RefillLoot(spot);
        for (var i = 0; i < data.Rules.City.EnemyBase; i++) world.SpawnCityEnemy();
        world.Events.Clear();
        return world;
    }

    /// <summary>The client's mirror of the city: same map, only this player until snapshots arrive.</summary>
    public static GameWorld ForCityClient(GameData data, Localization l, int myId, string myName, Loadout mine)
    {
        var def = data.City ?? throw new InvalidOperationException("data/city.json is missing.");
        var world = new GameWorld(data, l, data.GetMap(def.Map).Clone(), 1, WorldMode.City)
        {
            _city = def,
            Remote = true,
            LocalId = myId,
        };
        world.Phase = WorldPhase.City;
        world.JoinCity(mine, new PlayerInfo { Name = myName, Lang = l }, myId);
        world.Events.Clear();
        return world;
    }

    // ------------------------------------------------------------------ zones

    public CityZone? ZoneAt(Vec2 pos) => _city?.Zones.FirstOrDefault(z => z.Contains(pos));

    public bool InSafeZone(Vec2 pos) => ZoneAt(pos)?.Kind == "safe";

    public bool InArena(Vec2 pos) => ZoneAt(pos)?.Kind == "arena";

    /// <summary>Enemies never go into the shelter or the arena.</summary>
    private bool NoEnemyZone(Vec2 pos) => Mode == WorldMode.City && ZoneAt(pos)?.Kind is "safe" or "arena";

    /// <summary>In the city, a player inside the shelter or the arena is out of the enemies' reach.</summary>
    private bool Sheltered(Player p) => Mode == WorldMode.City && NoEnemyZone(p.Pos);

    // ------------------------------------------------------------------ joining and leaving

    /// <summary>A player walks into the city (at the shelter). Ids are reused once free.</summary>
    public Player JoinCity(Loadout loadout, PlayerInfo info, int? id = null)
    {
        var free = id ?? Enumerable.Range(1, 250).First(i => Players.All(p => p.Id != i));
        var p = AddPlayer(loadout, info, free);
        p.Pos = CityArrival(p.Id);
        p.Zone = ZoneAt(p.Pos)?.Id;
        if (!Remote)
        {
            Say(p, "city.welcome", true, Players.Count);
            foreach (var q in Players.Where(q => q != p && Vec2.Distance(q.Pos, p.Pos) <= Rules.City.NewsRange))
                Say(q, "city.arrived", false, p.Name);
        }
        return p;
    }

    private Vec2 CityArrival(int seed)
    {
        var start = Map.PlayerStart;
        var spots = new List<Vec2> { start };
        for (var dy = -2; dy <= 1; dy++)
        for (var dx = -3; dx <= 3; dx++)
        {
            var v = new Vec2(start.X + dx, start.Y + dy);
            if (Map.CircleFree(v, 0.3f) && InSafeZone(v)) spots.Add(v);
        }
        return spots[seed % spots.Count];
    }

    /// <summary>
    /// A player leaves the city. Inside the shelter nothing is lost. Outside it, what they found since
    /// their last visit is dropped where they stand, for anyone to pick up.
    /// </summary>
    /// <returns>What goes back into their profile's backpack (magazines emptied into it).</returns>
    public Inventory LeaveCity(int id)
    {
        if (PlayerById(id) is not { } p) return new Inventory();
        if (!InSafeZone(p.Pos)) DropCityGains(p);
        ReturnMagazines(p);
        Players.Remove(p);
        foreach (var t in Players.Where(t => t.ReviverId == id)) { t.ReviverId = 0; t.ReviveProgress = 0; }
        Pins.RemoveAll(pin => pin.Owner == id);
        foreach (var q in Players.Where(q => Vec2.Distance(q.Pos, p.Pos) <= Rules.City.NewsRange))
            Say(q, "city.left", false, p.Name);
        return p.Bag;
    }

    /// <summary>The bag as the profile should keep it: with loaded magazines counted back in.</summary>
    public static Inventory BagWithMagazines(Player p)
    {
        var bag = p.Bag.Clone();
        foreach (var w in p.Weapons)
            if (w.Def.Ammo != null && w.Mag > 0) bag.Add(w.Def.Ammo, w.Mag);
        return bag;
    }

    /// <summary>
    /// After shopping (or after the shelter put finds in the locker): weapons and backpack replaced from
    /// the profile. If the player already stepped outside, what they picked up since is kept.
    /// </summary>
    public bool ReplaceLoadout(int id, Loadout loadout)
    {
        if (PlayerById(id) is not { } p) return false;
        var safe = InSafeZone(p.Pos);
        p.Bag.Items.Clear();
        p.Bag.AddAll(loadout.Backpack);
        if (!safe) p.Bag.AddAll(p.CityGains);
        p.Weapons.Clear();
        foreach (var (def, stats) in loadout.Weapons)
        {
            var w = new WeaponState { Def = def, Stats = stats };
            if (def.Ammo != null) w.Mag = p.Bag.Remove(def.Ammo, stats.MagSize);
            p.Weapons.Add(w);
        }
        var gun = p.Weapons.FindIndex(w => w.Def.Ammo != null && w.Mag > 0);
        p.WeaponIndex = Math.Max(0, gun);
        p.ReloadTimer = 0;
        if (safe) p.CityGains.Items.Clear();
        return true;
    }

    private void DropCityGains(Player p)
    {
        var lost = new Inventory();
        foreach (var (item, n) in p.CityGains.Items) lost.Add(item, p.Bag.Remove(item, n));
        p.CityGains.Items.Clear();
        if (lost.IsEmpty) return;
        var bag = AddItem("lost_bag", 1, p.Pos, lost);
        Emit(Ev.ItemDropped, bag.Pos, 2, 0.3f);
    }

    // ------------------------------------------------------------------ update

    private void UpdateCity(float dt)
    {
        var cr = Rules.City;
        foreach (var p in Players)
        {
            if (!p.InPlay) continue;
            var zone = ZoneAt(p.Pos);
            if (zone?.Id == p.Zone) continue;
            var wasSafe = _city!.Zones.FirstOrDefault(z => z.Id == p.Zone)?.Kind == "safe";
            p.Zone = zone?.Id;
            if (zone == null) continue;
            Events.Add(new GameEvent(Ev.ZoneEnter, p.Pos, Text: zone.Kind, To: p.Id));
            var key = zone.Kind switch { "safe" => "zone.enterSafe", "arena" => "zone.enterArena", _ => "zone.enter" };
            Say(p, key, false, new LocKey(zone.NameKey));
            if (zone.Kind == "safe" && !wasSafe && p.Active)
            {
                p.CityGains.Items.Clear();
                SafeSyncs.Add(p.Id);
            }
        }

        // Keep the streets populated, away from everyone.
        _spawnCheck -= dt;
        if (_spawnCheck <= 0)
        {
            _spawnCheck = cr.SpawnCheckSeconds;
            var target = Math.Min(cr.EnemyMax, cr.EnemyBase + (int)MathF.Round(cr.EnemyPerPlayer * Players.Count));
            // A big gap (many players arrived, or a crowd cleared a street) closes a little faster.
            for (var i = 0; i < Math.Min(3, target - Enemies.Count); i++) SpawnCityEnemy();
        }

        // Loot spots fill again a while after they were emptied, when nobody is watching.
        foreach (var spot in _lootSpots)
        {
            var key = Map.TileIndex(spot);
            var has = Items.Any(i => i.Contents == null && Vec2.Distance(i.Pos, spot) < 0.6f);
            if (has) { _lootEmptySince.Remove(key); continue; }
            if (!_lootEmptySince.TryGetValue(key, out var since)) { _lootEmptySince[key] = Time; continue; }
            if (Time - since < cr.LootRespawnSeconds) continue;
            if (Players.Any(p => Vec2.Distance(p.Pos, spot) < 12)) continue;
            RefillLoot(spot);
            _lootEmptySince.Remove(key);
        }
    }

    private void RefillLoot(Vec2 spot)
    {
        if (RollLoot(Rules.City.LootTable) is { } loot) AddItem(loot.Item, loot.Amount, spot);
    }

    private Enemy? SpawnCityEnemy()
    {
        var cr = Rules.City;
        var spots = Map.SpawnPoints
            .Where(s => !NoEnemyZone(s) && Players.All(p => Vec2.Distance(p.Pos, s) >= cr.SpawnDistance))
            .ToList();
        if (spots.Count == 0) return null;
        var total = cr.EnemyKinds.Where(k => Data.Enemies.ContainsKey(k.Key)).Sum(k => k.Value);
        if (total <= 0) return null;
        var roll = _rng.Next(total);
        var kind = "hollow";
        foreach (var (id, weight) in cr.EnemyKinds)
        {
            if (!Data.Enemies.ContainsKey(id)) continue;
            if (roll < weight) { kind = id; break; }
            roll -= weight;
        }
        return SpawnEnemy(spots[_rng.Next(spots.Count)], kind);
    }

    /// <summary>Bled out in the city: back at the shelter; the run's finds stay where you fell.</summary>
    private void RespawnInShelter(Player p)
    {
        DropCityGains(p);
        p.Downed = false;
        p.Out = false;
        p.ReviverId = 0;
        p.ReviveProgress = 0;
        p.Hp = p.MaxHp * 0.5f;
        p.LowHealthWarned = false;
        p.Pos = CityArrival(p.Id + (int)Time);
        p.Zone = ZoneAt(p.Pos)?.Id;
        Emit(Ev.PlayerRespawn, p.Pos, from: p);
        Say(p, "city.respawned", true);
        SafeSyncs.Add(p.Id);
    }

    // ------------------------------------------------------------------ the arena

    /// <summary>Other players this one could hit right now (both inside the arena).</summary>
    public List<Player> FindPlayerTargets(Player p, float range, float cone, int max)
    {
        if (Mode != WorldMode.City || !InArena(p.Pos)) return new List<Player>();
        return Players
            .Where(q => q != p && q.Active && InArena(q.Pos))
            .Select(q => (q, d: Vec2.Distance(p.Pos, q.Pos),
                          diff: MathF.Abs(Angles.Normalize180(Angles.Bearing(p.Pos, q.Pos) - p.Heading))))
            .Where(x => x.d <= range + Rules.Player.Radius && (x.diff <= cone / 2f || x.d <= 0.6f) && Map.HasLineOfSight(p.Pos, x.q.Pos))
            .OrderBy(x => x.diff + x.d * 0.5f)
            .Take(max)
            .Select(x => x.q)
            .ToList();
    }

    /// <summary>The player the lock-on tone points at (arena only).</summary>
    public Player? AimPlayer(Player p)
    {
        if (!p.Active || p.Weapons.Count == 0) return null;
        var w = p.Current;
        return FindPlayerTargets(p, w.Def.Range, AimCone(p, w), 1).FirstOrDefault();
    }

    /// <returns>True when a player was hit (so the shot is used up).</returns>
    private bool TryHitPlayers(Player p, WeaponState w, bool melee)
    {
        var targets = FindPlayerTargets(p, w.Def.Range, AimCone(p, w), melee ? 1 : Math.Max(1, w.Def.MaxTargets));
        if (targets.Count == 0) return false;
        foreach (var q in targets)
        {
            var d = Vec2.Distance(p.Pos, q.Pos);
            var falloff = melee || d <= w.Def.FalloffStart ? 1f
                : 1f - (1f - w.Def.FalloffMin) * Math.Clamp((d - w.Def.FalloffStart) / MathF.Max(0.1f, w.Def.Range - w.Def.FalloffStart), 0, 1);
            HurtInArena(q, w.Stats.Damage * falloff * Rules.City.PvpDamageScale, p);
        }
        return true;
    }

    private void HurtInArena(Player q, float damage, Player by)
    {
        q.Hp -= damage;
        Emit(Ev.ArenaHit, q.Pos, MathF.Max(0, q.Hp), from: q);
        if (q.Hp > 0)
        {
            Say(q, "arena.hit", true, by.Name, (int)MathF.Ceiling(q.Hp));
            return;
        }
        q.Hp = 0;
        q.Downed = true;
        q.ArenaKo = true;
        q.DownTimer = Rules.City.ArenaRespawnSeconds;
        q.ReloadTimer = 0;
        q.ArenaFalls++;
        by.ArenaKos++;
        Emit(Ev.ArenaKo, q.Pos, from: q);
        Say(q, "arena.youKo", true, by.Name, (int)Rules.City.ArenaRespawnSeconds);
        Say(by, "arena.ko", true, q.Name, by.ArenaKos);
        Tally.Add(new CityTally(by.Id, "arena", "", 1));
    }

    private void ArenaRespawn(Player p)
    {
        var spots = Map.Marker('A');
        var others = Players.Where(q => q != p && q.Active && InArena(q.Pos)).Select(q => q.Pos).ToList();
        var spot = spots.Count == 0 ? p.Pos
            : spots.OrderByDescending(s => others.Count == 0 ? 0 : others.Min(o => Vec2.Distance(o, s))).First();
        p.Downed = false;
        p.ArenaKo = false;
        p.Hp = p.MaxHp;
        p.LowHealthWarned = false;
        p.Pos = spot;
        Emit(Ev.PlayerRespawn, p.Pos, from: p);
        Say(p, "arena.back", true);
    }

    // ------------------------------------------------------------------ spoken info

    /// <summary>P in the city: the arena scoreboard, or who is near.</summary>
    public string DescribeCity(Player p)
    {
        var l = Loc(p);
        if (InArena(p.Pos))
        {
            var fighters = Players.Where(q => InArena(q.Pos) || q.ArenaKos > 0).OrderByDescending(q => q.ArenaKos).ThenBy(q => q.ArenaFalls).Take(5)
                .Select(q => l.T("arena.score", q.Name, q.ArenaKos, q.ArenaFalls));
            return l.T("arena.board") + ". " + string.Join(". ", fighters);
        }
        var near = Players.Where(q => q != p && Vec2.Distance(q.Pos, p.Pos) <= 30).OrderBy(q => Vec2.Distance(q.Pos, p.Pos)).Take(6).ToList();
        var head = l.T("city.online", Players.Count);
        if (near.Count == 0) return head + ". " + l.T("city.nobodyNear");
        return head + ". " + string.Join(". ", near.Select(q =>
        {
            var state = q.Downed ? l.T("team.stateDown", (int)MathF.Ceiling(q.DownTimer)) : l.T("team.stateHp", (int)MathF.Ceiling(q.Hp));
            return l.T("team.member", q.Name, state, RelativeDirection(p, q.Pos), Metres(Vec2.Distance(p.Pos, q.Pos)));
        }));
    }

    /// <summary>The people and things in the shelter, by marker letter.</summary>
    public static readonly (char Marker, string Id)[] ShelterSpots =
        { ('R', "red"), ('C', "ton"), ('N', "nid"), ('W', "wit"), ('Q', "locker"), ('M', "board") };

    /// <summary>The shelter spot (shop person, locker, board) within reach, if any.</summary>
    public string? ShelterSpotNear(Vec2 pos, float reach = 1.8f)
    {
        if (Mode != WorldMode.City) return null;
        foreach (var (marker, id) in ShelterSpots)
            if (Map.Marker(marker).Any(m => Vec2.Distance(m, pos) <= reach)) return id;
        return null;
    }
}
