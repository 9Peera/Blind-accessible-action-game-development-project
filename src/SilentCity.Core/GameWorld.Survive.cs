namespace SilentCity.Core;

/// <summary>
/// Online survival (a mission whose one stage is "survive"): endless waves on one map, more and
/// tougher each time, scaled by team size. Between waves the fallen get back up and supplies return.
/// The run ends only when nobody is left standing; what was earned is kept, and the score
/// (waves cleared, kills, time) goes on the weekly leaderboard.
/// </summary>
public sealed partial class GameWorld
{
    private SurvivalDef? _survival;
    private float _surviveTimer;
    private bool _surviveBreak;
    private readonly List<string> _surviveQueue = new();
    private float _surviveSpawnTimer;
    private float _surviveScale = 1;
    private float _surviveWaveTime;
    private float _surviveStragglerTime;

    /// <summary>This mission is the online survival.</summary>
    public bool Surviving => _survival != null;
    /// <summary>The wave being fought (or the next one, during a break).</summary>
    public int SurviveWave { get; private set; }
    public int WavesCleared { get; private set; }
    /// <summary>Enemies of this wave not yet in play.</summary>
    public int SurviveQueued => _surviveQueue.Count;
    /// <summary>The final score, once the run is over.</summary>
    public SurvivalScore? Score { get; private set; }

    private void SetupSurvive(int teamSize)
    {
        _survival = Data.Survival ?? new SurvivalDef();
        _surviveScale = 1 + Rules.Team.EnemyScale * Math.Max(0, teamSize - 1);
        SurviveWave = 0;
        WavesCleared = 0;
        _surviveBreak = true;
        _surviveTimer = _survival.FirstDelay;
        RestockSupplies();
    }

    private void UpdateSurvive(float dt)
    {
        var s = _survival!;
        if (_surviveBreak)
        {
            _surviveTimer -= dt;
            if (_surviveTimer > 0) return;
            StartSurviveWave(SurviveWave + 1);
            return;
        }

        _surviveWaveTime += dt;
        _surviveSpawnTimer -= dt;
        var cap = (int)MathF.Round(s.MaxAlive * _surviveScale);
        if (_surviveQueue.Count > 0 && _surviveSpawnTimer <= 0 && Enemies.Count < cap)
        {
            _surviveSpawnTimer = s.SpawnEvery;
            var type = _surviveQueue[0];
            _surviveQueue.RemoveAt(0);
            SpawnForWave(type);
        }

        // A long wave: whoever is still out there is drawn to the team (nobody waits forever for a straggler).
        if (_surviveWaveTime > 90 && _surviveQueue.Count == 0)
        {
            _surviveWaveTime = 80;
            foreach (var e in Enemies.Where(e => !e.IsBoss && e.State != EnemyState.Chase))
                if (NearestActive(e.Pos) is { } p)
                {
                    e.State = EnemyState.Chase;
                    e.Alertness = 3;
                    e.Target = p.Pos;
                    e.HasTarget = true;
                }
        }

        // Still not over well after that: the last few stragglers (a screamer keeping its distance,
        // a crawler lying low) slip away into the dark, so nobody hunts one for minutes.
        if (_surviveWaveTime > 75 && _surviveQueue.Count == 0 && Enemies.Count is > 0 and <= 3 && _surviveStragglerTime <= 0)
            _surviveStragglerTime = 60;
        if (_surviveStragglerTime > 0)
        {
            _surviveStragglerTime -= dt;
            if (_surviveStragglerTime <= 0 && Enemies.Count <= 3)
            {
                foreach (var e in Enemies) Emit(Ev.GhostVanish, e.Pos, source: e);
                Enemies.Clear();
                SayAll("survival.stragglers", false);
            }
        }

        if (_surviveQueue.Count > 0 || Enemies.Count > 0) return;

        // Wave cleared: a short rest, the fallen get up, supplies come back.
        WavesCleared = SurviveWave;
        _surviveBreak = true;
        _surviveTimer = s.BreakSeconds;
        Emit(Ev.WaveCleared, Player.Pos, SurviveWave);
        foreach (var p in Players.Where(p => !p.Left)) Say(p, "survival.cleared", true, SurviveWave, (int)s.BreakSeconds);
        RaiseTheFallen();
        RestockSupplies();
    }

    private void StartSurviveWave(int number)
    {
        var s = _survival!;
        SurviveWave = number;
        _surviveBreak = false;
        _surviveWaveTime = 0;
        _surviveStragglerTime = 0;
        _surviveSpawnTimer = 0;
        _surviveQueue.Clear();

        var count = (int)MathF.Round((s.BaseCount + s.PerWave * (number - 1)) * _surviveScale);
        var pool = s.Pool.Where(p => p.From <= number && Data.Enemies.ContainsKey(p.Type)).ToList();
        if (pool.Count == 0) pool.Add(new SurvivalSpawn { Type = "hollow" });
        var total = pool.Sum(p => Math.Max(1, p.Weight));
        for (var i = 0; i < count; i++)
        {
            var roll = _rng.Next(total);
            foreach (var p in pool)
            {
                roll -= Math.Max(1, p.Weight);
                if (roll >= 0) continue;
                _surviveQueue.Add(p.Type);
                break;
            }
        }
        var elite = s.EliteEvery > 0 && number % s.EliteEvery == 0 && s.Elites.Count > 0
            ? s.Elites[(number / s.EliteEvery - 1) % s.Elites.Count]
            : null;
        if (elite != null && Data.Enemies.ContainsKey(elite)) _surviveQueue.Insert(0, elite);

        Emit(Ev.WaveStart, Player.Pos, number);
        foreach (var p in Players.Where(p => !p.Left))
        {
            Say(p, "survival.wave", true, number, _surviveQueue.Count);
            if (elite != null) Say(p, "survival.elite", false, new LocKey(Data.Enemies[elite].NameKey));
        }
    }

    /// <summary>Later waves are tougher too, not just bigger.</summary>
    private void SpawnForWave(string type)
    {
        Enemy? e;
        if (Data.Enemies[type].Behavior == "prai")
        {
            // A water spirit needs water: the pond furthest from everyone.
            var water = WaterTiles();
            if (water.Count == 0) return;
            var players = Players.Where(p => p.InPlay).Select(p => p.Pos).ToList();
            var spot = water.OrderByDescending(w => players.Count == 0 ? 0 : players.Min(p => Vec2.Distance(p, w))).Take(6)
                .OrderBy(_ => _rng.Next()).First();
            e = SpawnEnemy(spot, type);
            e.Hidden = true;
        }
        else e = SpawnAtFarPoint(type, alerted: true);
        if (e == null) return;
        var tough = 1 + 0.04f * Math.Max(0, SurviveWave - 1);
        e.MaxHp = e.Hp = e.Def.MaxHp * tough;
    }

    private List<Vec2> WaterTiles()
    {
        var list = new List<Vec2>();
        for (var y = 0; y < Map.Height; y++)
        for (var x = 0; x < Map.Width; x++)
            if (Map[x, y] == Tile.Water) list.Add(new Vec2(x + 0.5f, y + 0.5f));
        return list;
    }

    /// <summary>Between waves: the downed stand up, and those who bled out come back to the start.</summary>
    private void RaiseTheFallen()
    {
        foreach (var p in Players.Where(p => !p.Left && (p.Downed || p.Out)))
        {
            if (p.Out) p.Pos = StartPosition(Players.IndexOf(p));
            p.Out = false;
            p.Downed = false;
            p.Hp = Rules.Player.ReviveHp;
            p.LowHealthWarned = p.Hp <= 30;
            p.ReviverId = 0;
            p.ReviveProgress = 0;
            Emit(Ev.PlayerRevived, p.Pos, from: p);
            Say(p, "survival.backUp", true);
        }
    }

    /// <summary>Each supply spot gets its item back if it was taken (ammo for a gun someone carries).</summary>
    private void RestockSupplies()
    {
        var ammo = Players.Where(p => p.InPlay).SelectMany(p => p.Weapons).Select(w => w.Def.Ammo)
            .OfType<string>().Distinct().Where(Data.Items.ContainsKey).ToList();
        if (ammo.Count == 0) ammo.Add("ammo_pistol");
        foreach (var (letter, pick) in new (char, Func<string>)[]
                 {
                     ('a', () => ammo[_rng.Next(ammo.Count)]),
                     ('h', () => "medkit"),
                     ('b', () => "battery"),
                 })
        {
            foreach (var pos in Map.Marker(letter))
            {
                if (Items.Any(i => Vec2.Distance(i.Pos, pos) < 0.6f)) continue;
                var id = pick();
                AddItem(id, Math.Max(1, Data.Item(id).PickupAmount), pos);
            }
        }
    }

    /// <summary>
    /// Nobody left standing: the run is over. Everyone still connected keeps what they carry and
    /// earns a reward for the waves cleared (it counts as a success, so nothing is lost).
    /// </summary>
    private void EndSurvive()
    {
        var s = _survival!;
        Score = new SurvivalScore(WavesCleared, Kills, (int)Time);
        var reward = new Dictionary<string, int>();
        foreach (var (id, n) in s.RewardPerWave) reward[id] = n * WavesCleared;
        if (s.BonusEvery > 0)
            foreach (var (id, n) in s.Bonus)
                reward[id] = reward.GetValueOrDefault(id) + n * (WavesCleared / s.BonusEvery);
        foreach (var k in reward.Where(kv => kv.Value <= 0).Select(kv => kv.Key).ToList()) reward.Remove(k);

        foreach (var p in Players.Where(p => !p.Left))
        {
            ReturnMagazines(p);
            p.Downed = false;
            foreach (var (id, n) in reward)
            {
                p.Bag.Add(id, n);
                p.Result?.Gains.Add(id, n);
            }
            if (p.Result != null) p.Result.Success = true;
            Say(p, "survival.over", true, WavesCleared, Kills, p.Result?.Kills ?? 0);
            if (reward.Count > 0)
                Say(p, "survival.reward", false,
                    string.Join(", ", reward.Select(kv => Loc(p).T("hub.amount", ItemName(p, kv.Key), kv.Value))));
        }
        Emit(Ev.MissionComplete, Player.Pos);
    }

    private string DescribeSurvive(Localization l) =>
        _surviveBreak
            ? l.T("objective.surviveBreak", SurviveWave + 1, (int)MathF.Ceiling(MathF.Max(0, _surviveTimer)), WavesCleared)
            : l.T("objective.surviveWave", SurviveWave, Enemies.Count + _surviveQueue.Count, Kills);
}

/// <summary>How far a survival run got.</summary>
public sealed record SurvivalScore(int Waves, int Kills, int Seconds);
