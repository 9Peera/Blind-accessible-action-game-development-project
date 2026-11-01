namespace SilentCity.Core;

/// <summary>Missions: stages, objectives, the survivor, the generator, reinforcements and the beacon.</summary>
public sealed partial class GameWorld
{
    private List<StageDef> _stages = new();
    private float _reinforceTimer;
    private float _defendWaveTimer;
    private float _extractWaitTimer;
    private int _defendCallouts;
    private int _reinforceMax;

    public MissionDef? Mission { get; private set; }
    public bool Scavenge { get; private set; }
    /// <summary>The first player's result (single player).</summary>
    public MissionResult? Result => Players.Count > 0 ? Player.Result : null;
    public int StageIndex { get; private set; }
    public StageDef? Stage => StageIndex < _stages.Count ? _stages[StageIndex] : null;
    public Survivor? Survivor { get; private set; }
    public Vec2? Generator { get; private set; }
    public bool GeneratorRunning { get; private set; }
    public bool DefendActive { get; private set; }
    public float DefendLeft { get; private set; }
    public bool BossSpawned { get; private set; }

    /// <summary>Single player.</summary>
    /// <param name="alreadyHas">True for tapes and blueprints the player already found (they are not placed again).</param>
    public static GameWorld ForMission(GameData data, Localization l, MissionDef mission, Loadout loadout,
                                       bool scavenge, LostBag? bag, Func<string, bool> alreadyHas, int seed) =>
        ForMission(data, l, mission, new List<(Loadout, PlayerInfo)> { (loadout, new PlayerInfo()) }, scavenge, bag, alreadyHas, seed);

    /// <summary>A mission for a team (online) or one player. The lost bag only appears in single player.</summary>
    public static GameWorld ForMission(GameData data, Localization l, MissionDef mission, List<(Loadout Loadout, PlayerInfo Info)> team,
                                       bool scavenge, LostBag? bag, Func<string, bool> alreadyHas, int seed)
    {
        var world = new GameWorld(data, l, data.GetMap(mission.Map).Clone(), seed);
        world.SetupMission(mission, team, scavenge, team.Count == 1 ? bag : null, alreadyHas);
        return world;
    }

    private void SetupMission(MissionDef m, List<(Loadout Loadout, PlayerInfo Info)> team, bool scavenge, LostBag? bag, Func<string, bool> alreadyHas)
    {
        Map.ResetDoors();
        foreach (var (loadout, info) in team)
        {
            var p = AddPlayer(loadout, info);
            p.Result = new MissionResult { MissionId = m.Id, Map = m.Map, Scavenge = scavenge };
        }
        Mission = m;
        Scavenge = scavenge;
        _stages = scavenge
            ? new List<StageDef> { new() { Type = "extract", TextKey = "stage.scavenge" } }
            : m.Stages;
        StageIndex = 0;
        Phase = WorldPhase.Mission;
        Time = 0;

        // More players: more enemies, a tougher boss.
        var extra = Math.Max(0, team.Count - 1);
        var enemyScale = 1 + Rules.Team.EnemyScale * extra;

        var lootChance = Math.Min(1f, m.LootChance + (scavenge ? 0.15f : 0f));
        foreach (var pos in Map.Marker('l'))
        {
            if (_rng.NextDouble() < lootChance && RollLoot(m.Loot) is { } loot) AddItem(loot.Item, loot.Amount, pos);
        }

        // The keycard is always there, so locked rooms can be looted on replays too.
        foreach (var pos in Map.Marker('K')) AddItem(m.KeyItem, 1, pos);

        if (!scavenge)
        {
            var collect = _stages.FirstOrDefault(s => s.Type == "collect");
            if (collect?.Item != null)
                foreach (var pos in Map.Marker('O')) AddItem(collect.Item, 1, pos);
            if (_stages.Any(s => s.Type == "rescue") && Map.Marker('S').Count > 0)
                Survivor = new Survivor { Pos = Map.Marker('S')[0], CallTimer = 3 };
            if (_stages.Any(s => s.Type == "defend") && Map.Marker('G').Count > 0)
                Generator = Map.Marker('G')[0];
            if (_stages.Any(s => s.Type == "boss") && Map.Marker('B').Count > 0)
            {
                var boss = SpawnEnemy(Map.Marker('B')[0], Data.Enemies.ContainsKey(m.Boss) ? m.Boss : "nurse");
                boss.MaxHp = boss.Hp = boss.Def.MaxHp * (1 + Rules.Team.BossHpScale * extra);
                boss.LoopGain = 0.4f;
                if (boss.Def.Behavior == "nangkhlong") SetupNangKhlong(boss);
                if (boss.Def.Behavior == "announcer") SetupAnnouncer(boss);
                BossSpawned = true;
            }
        }

        if (m.Tape != null && !alreadyHas(m.Tape))
            foreach (var pos in Map.Marker('T')) AddItem(m.Tape, 1, pos);
        if (m.Blueprint != null && !alreadyHas(m.Blueprint))
            foreach (var pos in Map.Marker('U')) AddItem(m.Blueprint, 1, pos);
        if (bag != null && bag.Map == m.Map && !bag.Items.IsEmpty)
            AddItem("lost_bag", 1, new Vec2(bag.X, bag.Y), bag.Items.Clone());

        SetupChapter4Map();
        SetupChapter5Map();

        // Enemies spread over the spawn points, never right next to the start.
        var groups = scavenge && m.ScavengeEnemies.Count > 0 ? m.ScavengeEnemies : m.Enemies;
        var points = Map.SpawnPoints.Where(s => Vec2.Distance(s, Map.PlayerStart) >= Rules.MinSpawnDistance).ToList();
        if (points.Count == 0) points = Map.SpawnPoints.ToList();
        var order = points.OrderBy(_ => _rng.Next()).ToList();
        var next = 0;
        foreach (var g in groups)
        {
            var count = (int)MathF.Round(g.Count * enemyScale);
            for (var i = 0; i < count && order.Count > 0; i++)
            {
                var basePos = order[next++ % order.Count];
                var jitter = new Vec2(Rand(-0.4f, 0.4f), Rand(-0.4f, 0.4f));
                SpawnEnemy(Map.CircleFree(basePos + jitter, 0.3f) ? basePos + jitter : basePos, g.Type);
            }
        }

        if (!scavenge && _stages.Any(s => s.Type == "survive")) SetupSurvive(team.Count);

        _reinforceTimer = m.Reinforce?.Every ?? 0;
        _reinforceMax = (int)MathF.Round((m.Reinforce?.MaxAlive ?? 0) * enemyScale);
        foreach (var p in Players)
        {
            Say(p, "mission.start", true, new LocKey(m.TitleKey));
            Announce(p, DescribeObjective(p));
        }
    }

    // ------------------------------------------------------------------ update

    private void UpdateMission(float dt)
    {
        UpdateSurvivor(dt);
        UpdateDefend(dt);
        if (Phase != WorldPhase.Mission) return;

        if (Mission?.Reinforce is { } r && !DefendActive)
        {
            _reinforceTimer -= dt;
            if (_reinforceTimer <= 0)
            {
                _reinforceTimer = r.Every;
                if (Enemies.Count(e => !e.IsBoss) < _reinforceMax && r.Types.Count > 0)
                    SpawnAtFarPoint(r.Types[_rng.Next(r.Types.Count)]);
            }
        }

        switch (Stage?.Type)
        {
            case "boss" when BossSpawned && !Enemies.Any(e => e.IsBoss):
                CompleteStage();
                break;
            case "extract":
                CheckExtract(dt);
                break;
            case "survive":
                UpdateSurvive(dt);
                break;
        }
    }

    private bool AtExit(Player p) => Map.Exits.Any(x => Vec2.Distance(x, p.Pos) <= (TeamPlay ? 1.6f : 1.0f));

    /// <summary>Everyone still in the mission must be standing at the exit (with the survivor, if any).</summary>
    private void CheckExtract(float dt)
    {
        _extractWaitTimer -= dt;
        var team = Players.Where(p => p.InPlay).ToList();
        var waiting = team.Where(p => p.Active && AtExit(p)).ToList();
        if (waiting.Count == 0) return;

        string? why = null;
        object[] args = Array.Empty<object>();
        if (team.Any(p => p.Downed)) why = "extract.waitDowned";
        else if (team.Any(p => !AtExit(p)))
        {
            why = "extract.waitTeam";
            args = new object[] { string.Join(", ", team.Where(p => !AtExit(p)).Select(p => p.Name)) };
        }
        else if (Survivor is { Following: true } s && waiting.All(p => Vec2.Distance(s.Pos, p.Pos) > 5)) why = "extract.waitSurvivor";

        if (why == null)
        {
            CompleteStage();
            return;
        }
        if (_extractWaitTimer > 0) return;
        _extractWaitTimer = 5;
        foreach (var p in waiting) Say(p, why, true, args);
    }

    private void CompleteStage()
    {
        StageIndex++;
        Emit(Ev.StageComplete, Player.Pos);
        if (StageIndex >= _stages.Count)
        {
            CompleteMission();
            return;
        }
        foreach (var p in Players.Where(p => !p.Left)) Announce(p, DescribeObjective(p), true);
    }

    /// <summary>The team made it: everyone still connected succeeds (even if they bled out).</summary>
    private void CompleteMission()
    {
        Phase = WorldPhase.Victory;
        foreach (var p in Players.Where(p => !p.Left))
        {
            ReturnMagazines(p);
            if (p.Result != null) p.Result.Success = true;
        }
        Emit(Ev.MissionComplete, Player.Pos);
        if (Scavenge || Mission == null) SayAll("mission.scavengeDone", true);
        else SayAll(Mission.CompleteKey, true);
    }

    private void OnTeamFailed()
    {
        if (Surviving)
        {
            EndSurvive();
            return;
        }
        foreach (var p in Players.Where(p => !p.Left))
        {
            ReturnMagazines(p);
            if (p.Result == null) continue;
            p.Result.Success = false;
            p.Result.DeathPos = p.Pos;
        }
        SayAll("mission.failed", true);
    }

    /// <summary>Single player: leave from the pause menu; counts as not making it back.</summary>
    public void AbandonMission()
    {
        if (Mode != WorldMode.Mission || Phase is WorldPhase.Victory or WorldPhase.Dead) return;
        if (TeamPlay)
        {
            RemovePlayer(Player.Id);
            return;
        }
        Phase = WorldPhase.Dead;
        OnTeamFailed();
    }

    /// <summary>Objectives count across the whole team.</summary>
    public int TeamCount(string itemId) => Players.Where(p => !p.Left).Sum(p => p.Bag.Count(itemId));

    private void OnQuestItem(Player picker, string id)
    {
        if (Stage is not { Type: "collect" } s || s.Item != id) return;
        var have = TeamCount(id);
        Emit(Ev.ObjectiveProgress, picker.Pos, have, from: picker);
        if (have >= s.Count) CompleteStage();
        else
            foreach (var p in Players.Where(p => !p.Left))
                Say(p, p == picker ? "objective.progress" : "objective.progressBy", false, have, s.Count, picker.Name);
    }

    // ------------------------------------------------------------------ interactions

    private bool TryMissionInteract(Player p)
    {
        if (Mode != WorldMode.Mission) return false;
        if (TryCutPylon(p)) return true;
        if (TryCutSpeaker(p)) return true;

        if (Survivor is { Following: false } s && Vec2.Distance(s.Pos, p.Pos) <= 1.8f && Map.HasLineOfSight(s.Pos, p.Pos))
        {
            s.Following = true;
            s.Leader = p.Id;
            Emit(Ev.SurvivorFound, s.Pos, from: p);
            SayAll("survivor.found", true);
            if (Stage?.Type == "rescue") CompleteStage();
            return true;
        }

        if (Stage is { Type: "defend" } st && !DefendActive && !GeneratorRunning && Generator is { } g &&
            Vec2.Distance(g, p.Pos) <= 2f)
        {
            DefendActive = true;
            GeneratorRunning = true;
            DefendLeft = st.Seconds;
            _defendWaveTimer = 2;
            _defendCallouts = 0;
            Emit(Ev.GeneratorStart, g, from: p);
            SayAll("generator.start", true, (int)st.Seconds);
            MakeNoise(g, 20, fromPlayer: true);
            return true;
        }
        return false;
    }

    private void UpdateDefend(float dt)
    {
        if (!DefendActive || Stage is not { Type: "defend" } st) return;
        DefendLeft -= dt;
        _defendWaveTimer -= dt;
        if (_defendWaveTimer <= 0 && DefendLeft > 5)
        {
            _defendWaveTimer = st.WaveEvery;
            var scale = 1 + Rules.Team.EnemyScale * Math.Max(0, Players.Count(p => p.InPlay) - 1);
            foreach (var w in st.Waves)
                for (var i = 0; i < (int)MathF.Round(w.Count * scale); i++) SpawnAtFarPoint(w.Type, alerted: true);
        }
        if (_defendCallouts == 0 && DefendLeft <= 30 && st.Seconds > 35) { _defendCallouts = 1; SayAll("generator.left", false, 30); }
        if (_defendCallouts <= 1 && DefendLeft <= 10) { _defendCallouts = 2; SayAll("generator.left", false, 10); }
        if (DefendLeft > 0) return;

        DefendActive = false;
        Emit(Ev.GeneratorDone, Generator ?? Player.Pos);
        SayAll("generator.done", true);
        CompleteStage();
    }

    /// <summary>The survivor follows whoever found them, or the nearest player if that one is down.</summary>
    private Player? SurvivorLeader(Survivor s) =>
        PlayerById(s.Leader) is { Active: true } leader ? leader : NearestActive(s.Pos);

    private void UpdateSurvivor(float dt)
    {
        if (Survivor is not { } s) return;
        s.CallTimer -= dt;

        if (!s.Following)
        {
            // Calls for help now and then, so you can find them by ear.
            if (s.CallTimer <= 0)
            {
                Emit(Ev.SurvivorCall, s.Pos, 0);
                s.CallTimer = Rand(7f, 10f);
            }
            return;
        }

        if (SurvivorLeader(s) is not { } p) return;
        var dist = Vec2.Distance(s.Pos, p.Pos);
        if (dist > 14)
        {
            if (s.CallTimer <= 0)
            {
                Emit(Ev.SurvivorCall, s.Pos, 1);
                Say(p, "survivor.wait", false);
                s.CallTimer = 6;
            }
            return;
        }
        if (dist <= 1.8f) return;

        var pos = s.Pos;
        var field = s.Field;
        var tile = s.FieldTile;
        MoveAgent(ref pos, ref field, ref tile, p.Pos, 2.4f, 0.25f, dt, out var moved, false);
        s.Pos = pos;
        s.Field = field;
        s.FieldTile = tile;
        s.StepAccum += moved;
        if (s.StepAccum >= 0.8f)
        {
            s.StepAccum = 0;
            Emit(Ev.SurvivorStep, s.Pos, material: Map.TileAt(s.Pos));
        }
    }

    // ------------------------------------------------------------------ guidance

    /// <summary>Single player: where the objective beacon should sound from, or null.</summary>
    public Vec2? BeaconTarget =>
        Mode == WorldMode.City ? CityHome()
        : Remote ? RemoteBeacon : Players.Count > 0 ? BeaconFor(Player) : null;

    /// <summary>In the city the beacon leads home to the shelter's gate (silent once inside).</summary>
    private Vec2? CityHome() =>
        _city == null || Players.Count == 0 || InSafeZone(Player.Pos) ? null : new Vec2(_city.Home[0] + 0.5f, _city.Home[1] + 0.5f);

    /// <summary>Where this player's objective beacon should sound from, or null.</summary>
    public Vec2? BeaconFor(Player p)
    {
        if (Mode != WorldMode.Mission || Phase != WorldPhase.Mission || Stage is not { } s || !p.InPlay) return null;
        switch (s.Type)
        {
            case "collect":
                return Items.Where(i => i.ItemId == s.Item).OrderBy(i => Vec2.Distance(i.Pos, p.Pos)).Select(i => (Vec2?)i.Pos).FirstOrDefault();
            case "rescue":
                if (Survivor == null) return null;
                // Locked in: point at the keycard first (unless someone on the team has it).
                var keyItem = Mission?.KeyItem ?? "keycard";
                var key = Items.FirstOrDefault(i => i.ItemId == keyItem);
                if (key != null && TeamCount(keyItem) == 0 && !SurvivorReachable(p)) return key.Pos;
                return Survivor.Pos;
            case "defend":
                return DefendActive ? null : Generator;
            case "boss":
                // Against Pu Som the beacon leads to the nearest pylon still humming.
                if (Enemies.Any(e => e.Def.Behavior == "pusom" && e.Boss != BossState.Dormant))
                    return Pylons.Where(d => d.Phase > 0).OrderBy(d => Vec2.Distance(d.Pos, p.Pos)).Select(d => (Vec2?)d.Pos).FirstOrDefault();
                return Enemies.FirstOrDefault(e => e.IsBoss && e.Boss == BossState.Dormant)?.Pos;
            case "extract":
                return Map.Exits.Count == 0 ? null : Map.Exits.OrderBy(x => Vec2.Distance(x, p.Pos)).First();
            case "silence":
                return Speakers.Where(d => d.Phase > 0).OrderBy(d => Vec2.Distance(d.Pos, p.Pos)).Select(d => (Vec2?)d.Pos).FirstOrDefault();
        }
        return null;
    }

    private bool SurvivorReachable(Player p)
    {
        if (Survivor == null) return false;
        var seen = Map.Reachable(p.Pos, lockedDoorsOpen: false);
        return seen[Map.TileIndex(Survivor.Pos)];
    }

    public string DescribeObjective() => DescribeObjective(Player);

    public string DescribeObjective(Player p)
    {
        var l = Loc(p);
        if (Mode == WorldMode.Survival) return DescribeStatus(p);
        if (Stage is not { } s) return l.T("objective.done");
        var text = s.Type switch
        {
            "collect" => l.T(s.TextKey, TeamCount(s.Item ?? ""), s.Count),
            "defend" when DefendActive => l.T("objective.defending", (int)MathF.Ceiling(DefendLeft)),
            "survive" => DescribeSurvive(l),
            "silence" => l.T(s.TextKey, SpeakersTotal - SpeakersLive, SpeakersTotal),
            _ => l.T(s.TextKey),
        };
        if (BeaconFor(p) is { } t)
            text += ". " + l.T("objective.where", RelativeDirection(p, t), Metres(Vec2.Distance(p.Pos, t)));
        return text;
    }
}
