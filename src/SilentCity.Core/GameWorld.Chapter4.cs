namespace SilentCity.Core;

/// <summary>
/// Chapter 4, the industrial estate.
/// <list type="bullet">
/// <item>Riveter: keeps its distance and fires rivets. A clack-clack wind-up, then the rivet whistles toward where you
/// stood: step aside. Up close it swings its gun.</item>
/// <item>Kahang: a flying spirit (wings of winnowing baskets). It circles overhead out of reach, then dives at where you
/// stand with a falling whistle. Step out of the way; after the dive it is on the ground for a moment: hit it then.</item>
/// <item>Steam vents ('J' on the map): a quiet spell, a rising hiss, then a scalding blast for a second and a half.
/// They burn enemies too.</item>
/// <item>Arc gun: chains to more enemies close to the first, stunning them briefly.</item>
/// <item>Shock mine: put it down; the first enemy to step near sets it off.</item>
/// <item>Pu Som (boss): the guardian of the transformer yard, shielded while any of the four pylons ('Y') hums.
/// Hold E at a pylon to cut it. Every so often he walks to a dead pylon and wakes it again. His arc strikes whoever is
/// nearest within 9 m in plain sight: break the line of sight when you hear him charging.</item>
/// </list>
/// </summary>
public sealed partial class GameWorld
{
    public const float RivetSpeed = 10f;
    public const float RivetHitRadius = 0.45f;
    public const float RivetRange = 18f;
    public const float VentRadius = 1.1f;
    public const float MineArm = 1.5f;
    public const float MineTrigger = 1.2f;
    public const float MineRadius = 2.2f;
    public const float MineDamage = 90f;
    public const float MineSeconds = 90f;
    public const float PylonCutSeconds = 3f;
    public const float PylonReach = 1.8f;
    public const float PylonShieldScale = 0.1f;

    public List<Projectile> Projectiles { get; } = new();

    // ------------------------------------------------------------------ setup

    /// <summary>Steam vents and pylons are devices that belong to the map.</summary>
    private void SetupChapter4Map()
    {
        var phase = 0f;
        foreach (var pos in Map.Marker('J'))
        {
            // Staggered so the vents don't all blow at once.
            Devices.Add(new Device { Id = _nextId++, Kind = "vent", Pos = pos, Timer = float.MaxValue, Phase = phase % 6f });
            phase += 2.3f;
        }
        foreach (var pos in Map.Marker('Y'))
            Devices.Add(new Device { Id = _nextId++, Kind = "pylon", Pos = pos, Timer = float.MaxValue, Phase = 1 });
    }

    public IEnumerable<Device> Pylons => Devices.Where(d => d.Kind == "pylon");
    public int PylonsPowered => Pylons.Count(d => d.Phase > 0);

    // ------------------------------------------------------------------ the riveter

    private bool UpdateRiveter(Enemy e, Player? prey, float dist, float dt)
    {
        if (e.State != EnemyState.Chase || prey == null) return false;
        var sees = Map.HasLineOfSight(e.Pos, prey.Pos);
        e.CallTimer -= dt;

        // Winding up a shot: the clack gives it away.
        if (e.Boss == BossState.Windup)
        {
            e.BossTimer -= dt;
            if (e.BossTimer > 0) return true;
            e.Boss = BossState.Dormant;
            e.CallTimer = Rand(3.2f, 4.4f);
            var dir = (e.ChargeDir - e.Pos).Normalized();
            if (dir.Length < 0.5f) return true;
            Projectiles.Add(new Projectile
            {
                Id = _nextId++, Pos = e.Pos + dir * (e.Def.Radius + 0.1f), Dir = dir, Speed = RivetSpeed,
                Left = RivetRange, Damage = Rand(e.Def.DamageMin, e.Def.DamageMax), Source = e.Def.Id,
            });
            Emit(Ev.ProjectileFire, e.Pos, source: e);
            MakeNoise(e.Pos, 10, fromPlayer: false);
            return true;
        }

        if (dist <= e.Def.AttackRange) return false; // up close: an ordinary swing
        if (sees && dist <= 14) e.LostTimer = 0;

        if (sees && dist <= 14 && e.CallTimer <= 0)
        {
            e.Boss = BossState.Windup;
            e.BossTimer = 0.8f;
            e.ChargeDir = prey.Pos; // where you stood when it took aim (Target is the chase's to change)
            Emit(Ev.EnemyWindup, e.Pos, text: "aim", source: e);
            return true;
        }

        // Keep a working distance: back off when you come close, come closer when you're far or hidden.
        if (sees && dist < 5)
        {
            var away = e.Pos + (e.Pos - prey.Pos).Normalized() * 2;
            if (Map.CircleFree(away, e.Def.Radius)) MoveToward(e, away, e.Def.ChaseSpeed, dt);
            return true;
        }
        if (sees && dist <= 11) return true; // holding position, gun up
        e.Target = prey.Pos;
        e.HasTarget = true;
        return false; // the ordinary chase brings it closer
    }

    private void UpdateProjectiles(float dt)
    {
        for (var i = Projectiles.Count - 1; i >= 0; i--)
        {
            var pr = Projectiles[i];
            var travel = pr.Speed * dt;
            var hit = false;
            // Small steps so nothing is skipped over.
            for (var s = 0f; s < travel && !hit; s += 0.25f)
            {
                var step = MathF.Min(0.25f, travel - s);
                var next = pr.Pos + pr.Dir * step;
                pr.Left -= step;
                if (Map.IsWallAt(next) || pr.Left <= 0)
                {
                    Emit(Ev.ProjectileHit, pr.Pos, text: pr.Left <= 0 ? "drop" : "wall");
                    hit = true;
                    break;
                }
                pr.Pos = next;
                var victim = Players.FirstOrDefault(p => p.Active && !Sheltered(p) && Vec2.Distance(p.Pos, pr.Pos) <= RivetHitRadius);
                if (victim != null)
                {
                    Emit(Ev.ProjectileHit, pr.Pos, text: "player");
                    HurtPlayer(victim, pr.Damage, null);
                    hit = true;
                    if (Phase is WorldPhase.Victory or WorldPhase.Dead) { Projectiles.Clear(); return; }
                }
            }
            if (hit) { Projectiles.RemoveAt(i); continue; }
            pr.WhizTimer -= dt;
            if (pr.WhizTimer <= 0)
            {
                pr.WhizTimer = 0.08f;
                Emit(Ev.Projectile, pr.Pos, height: 1.4f);
            }
        }
    }

    // ------------------------------------------------------------------ the kahang

    private const float KahangHeight = 3.2f;

    private bool UpdateKahang(Enemy e, Player? prey, float dist, float dt)
    {
        if (e.State != EnemyState.Chase || prey == null)
        {
            // Nobody to hunt: it comes down and walks.
            if (e.Hidden && e.Boss != BossState.Charge) Land(e, 0);
            e.LoopGain = 0;
            return false;
        }

        switch (e.Boss)
        {
            case BossState.Dormant:
            case BossState.Stunned when e.BossTimer <= 0:
                // Take off.
                e.Boss = BossState.Stalk;
                e.BossTimer = Rand(3.5f, 5.5f);
                e.Hidden = true;
                e.LoopGain = 1;
                e.ChargeLeft = Angles.Bearing(prey.Pos, e.Pos);
                Emit(Ev.KahangRise, e.Pos, source: e);
                return true;

            case BossState.Stunned:
                // On the ground after a dive: open to blows.
                e.BossTimer -= dt;
                e.LoopGain = 0;
                return true;

            case BossState.Stalk:
            {
                // Circle overhead, about 5 m from its prey.
                e.BossTimer -= dt;
                e.LoopGain = 1;
                e.ChargeLeft += e.OrbitSign * 50 * dt;
                var want = prey.Pos + Vec2.FromHeading(e.ChargeLeft) * 5;
                FlyToward(e, want, 4.5f, dt);
                if (e.BossTimer <= 0 && Vec2.Distance(e.Pos, prey.Pos) <= 9 && Map.HasLineOfSight(e.Pos, prey.Pos))
                {
                    e.Boss = BossState.Windup;
                    e.BossTimer = 1.0f;
                    e.ChargeDir = prey.Pos; // the dive's mark
                    Emit(Ev.EnemyWindup, e.Pos, text: "dive", source: e, height: KahangHeight);
                }
                return true;
            }

            case BossState.Windup:
                e.BossTimer -= dt;
                e.LoopGain = 1.2f;
                if (e.BossTimer > 0) return true;
                e.Boss = BossState.Charge;
                e.ChargeHits.Clear();
                return true;

            case BossState.Charge:
            {
                // The dive: straight at where you stood.
                var before = e.Pos;
                var arrived = FlyToward(e, e.ChargeDir, 14f, dt);
                var stuck = Vec2.Distance(before, e.Pos) < 0.01f;
                foreach (var q in Players.Where(q => q.Active && !Sheltered(q) && !e.ChargeHits.Contains(q.Id) &&
                                                     Vec2.Distance(q.Pos, e.Pos) <= 1.0f).ToList())
                {
                    e.ChargeHits.Add(q.Id);
                    HurtPlayer(q, e.Def.ChargeDamage, e);
                    if (Phase is WorldPhase.Victory or WorldPhase.Dead) return true;
                }
                if (arrived || stuck) Land(e, e.Def.StunSeconds);
                return true;
            }
        }
        return true;
    }

    private void Land(Enemy e, float seconds)
    {
        e.Boss = BossState.Stunned;
        e.BossTimer = seconds;
        e.Hidden = false;
        e.LoopGain = 0;
        Emit(Ev.KahangLand, e.Pos, source: e, height: 0.4f);
    }

    /// <summary>Flying: straight there, no paths, but never into a wall (or into a sacred thread ring).</summary>
    private bool FlyToward(Enemy e, Vec2 target, float speed, float dt)
    {
        var to = target - e.Pos;
        var d = to.Length;
        if (d < 0.3f) return true;
        var step = MathF.Min(d, speed * dt);
        var next = e.Pos + to * (step / d);
        if (!Map.CircleFree(next, e.Def.Radius) || Blocked(e, next))
        {
            e.OrbitSign *= -1;
            return false;
        }
        e.Pos = next;
        return d - step < 0.3f;
    }

    // ------------------------------------------------------------------ the arc gun

    /// <summary>The arc leaps from the first target to the next enemy close by, a little weaker each time.</summary>
    private void ChainArc(Player p, WeaponState w, Enemy first)
    {
        var hit = new HashSet<Enemy> { first };
        var from = first.Pos;
        var damage = w.Stats.Damage;
        for (var hop = 1; hop <= w.Def.ChainCount; hop++)
        {
            var reach = w.Def.ChainRange * (IsWater(from) ? 2 : 1); // water carries it further
            var at = from;
            var next = Enemies
                .Where(e => !e.Hidden && !hit.Contains(e) && Vec2.Distance(e.Pos, at) <= reach && Map.HasLineOfSight(e.Pos, at))
                .OrderBy(e => Vec2.Distance(e.Pos, at)).FirstOrDefault();
            if (next == null) break;
            damage *= 0.7f;
            hit.Add(next);
            Emit(Ev.ArcChain, next.Pos, hop, source: next);
            from = next.Pos;
            DamageEnemy(next, damage, false, p);
            if (Enemies.Contains(next) && !next.IsBoss && w.Def.StunSeconds > 0)
            {
                next.StunTimer = w.Def.StunSeconds;
                next.Windup = 0;
            }
        }
    }

    // ------------------------------------------------------------------ the shock mine

    private bool PlaceMine(Player p)
    {
        var ahead = p.Pos + Vec2.FromHeading(p.Heading) * 1.2f;
        var pos = Map.CircleFree(ahead, 0.2f) && Map.HasLineOfSight(p.Pos, ahead) ? ahead : p.Pos;
        p.Bag.Remove("shock_mine", 1);
        Devices.Add(new Device { Id = _nextId++, Kind = "mine", Pos = pos, Owner = p.Id, Timer = MineSeconds, NextBeep = MineArm });
        Emit(Ev.DevicePlaced, pos, text: "mine", from: p);
        Say(p, "mine.placed", true);
        return true;
    }

    private void TriggerMine(Device d)
    {
        Emit(Ev.Explosion, d.Pos, text: "shock");
        var owner = PlayerById(d.Owner) ?? Players.FirstOrDefault();
        foreach (var e in Enemies.Where(e => !e.Hidden && Vec2.Distance(e.Pos, d.Pos) <= MineRadius && Map.HasLineOfSight(e.Pos, d.Pos)).ToList())
        {
            if (owner != null) DamageEnemy(e, MineDamage, false, owner);
            if (Enemies.Contains(e) && !e.IsBoss)
            {
                e.StunTimer = 3f;
                e.Windup = 0;
            }
        }
        foreach (var q in Players.Where(q => q.Active && Vec2.Distance(q.Pos, d.Pos) <= 1.0f).ToList())
        {
            HurtPlayer(q, 10, null);
            if (Phase is WorldPhase.Victory or WorldPhase.Dead) return;
        }
        MakeNoise(d.Pos, 14, fromPlayer: true);
    }

    // ------------------------------------------------------------------ devices of chapter 4

    private bool UpdateChapter4Device(Device d, float dt)
    {
        switch (d.Kind)
        {
            case "vent":
                UpdateVent(d, dt);
                return true;
            case "pylon":
                UpdatePylon(d, dt);
                return true;
            case "mine":
                if (d.NextBeep > 0) return true; // still arming
                if (d.Phase == 0)
                {
                    d.Phase = 1;
                    Emit(Ev.DeviceBeep, d.Pos, text: "mine_armed");
                }
                if (Enemies.Any(e => !e.Hidden && Vec2.Distance(e.Pos, d.Pos) <= MineTrigger))
                {
                    d.Timer = 0;
                    TriggerMine(d);
                }
                else if (d.Phase > 0 && (int)(d.Timer / 3) != (int)((d.Timer + dt) / 3))
                {
                    Emit(Ev.DeviceBeep, d.Pos, text: "mine");
                }
                return true;
            default:
                return false;
        }
    }

    /// <summary>A 6 s cycle: 3 s quiet, 1.5 s rising hiss, 1.5 s blast.</summary>
    private void UpdateVent(Device d, float dt)
    {
        var before = d.Phase;
        d.Phase = (d.Phase + dt) % 6f;
        bool Crossed(float t) => before < t && d.Phase >= t || (d.Phase < before && t >= before);
        if (Crossed(3f)) Emit(Ev.DeviceBeep, d.Pos, text: "steam_warn");
        if (Crossed(4.5f)) Emit(Ev.DeviceBeep, d.Pos, text: "steam_blast");
        if (d.Phase < 4.5f) return;
        if (d.NextBeep > 0) return;
        d.NextBeep = 0.5f;
        foreach (var e in Enemies.Where(e => !e.Hidden && !e.Def.Ghost && !e.IsBoss && Vec2.Distance(e.Pos, d.Pos) <= VentRadius).ToList())
        {
            var owner = Players.FirstOrDefault();
            if (owner != null) DamageEnemy(e, 15, false, owner);
        }
        foreach (var q in Players.Where(q => q.Active && Vec2.Distance(q.Pos, d.Pos) <= VentRadius).ToList())
        {
            HurtPlayer(q, 6, null);
            if (Phase is WorldPhase.Victory or WorldPhase.Dead) return;
        }
    }

    /// <summary>Venting now (for the radar, the bots and tests).</summary>
    public bool VentBlasting(Vec2 pos) => Devices.Any(d => d.Kind == "vent" && d.Phase >= 4.5f && Vec2.Distance(d.Pos, pos) <= VentRadius);

    // ------------------------------------------------------------------ pylons

    /// <summary>E next to a humming pylon: start cutting it (stay close for a few seconds).</summary>
    private bool TryCutPylon(Player p)
    {
        var pylon = Pylons.Where(d => d.Phase > 0 && Vec2.Distance(d.Pos, p.Pos) <= PylonReach)
            .OrderBy(d => Vec2.Distance(d.Pos, p.Pos)).FirstOrDefault();
        if (pylon == null) return false;
        if (pylon.User == p.Id) return true; // already at it
        if (pylon.User != 0 && PlayerById(pylon.User) is { Active: true }) return false;
        pylon.User = p.Id;
        pylon.Progress = 0;
        Emit(Ev.PylonCut, pylon.Pos, 0, from: p);
        Say(p, "pylon.cutting", true, (int)PylonCutSeconds);
        return true;
    }

    private void UpdatePylon(Device d, float dt)
    {
        if (d.Phase > 0 && d.NextBeep <= 0)
        {
            d.NextBeep = 1.5f;
            Emit(Ev.DeviceBeep, d.Pos, text: "pylon");
        }
        if (d.User == 0) return;
        var p = PlayerById(d.User);
        if (p is not { Active: true } || Vec2.Distance(p.Pos, d.Pos) > PylonReach || d.Phase <= 0)
        {
            if (p != null && d.Phase > 0) Say(p, "pylon.stopped", true);
            d.User = 0;
            d.Progress = 0;
            return;
        }
        var before = d.Progress;
        d.Progress += dt;
        if ((int)before != (int)d.Progress && d.Progress < PylonCutSeconds) Emit(Ev.PylonCut, d.Pos, (int)d.Progress, from: p);
        if (d.Progress < PylonCutSeconds) return;
        d.Phase = 0;
        d.User = 0;
        d.Progress = 0;
        Emit(Ev.PylonOff, d.Pos, PylonsPowered, from: p);
        var left = PylonsPowered;
        SayAll(left > 0 ? "pylon.off" : "pylon.allOff", true, left);
        if (left == 0 && Enemies.FirstOrDefault(e => e.Def.Behavior == "pusom") is { } boss && boss.Boss != BossState.Dormant)
        {
            boss.Boss = BossState.Stunned;
            boss.BossTimer = boss.Def.StunSeconds;
            boss.Windup = 0;
            Emit(Ev.BossStunned, boss.Pos, source: boss);
        }
    }

    // ------------------------------------------------------------------ Pu Som

    private void UpdatePuSom(Enemy e, float dt)
    {
        var p = NearestActive(e.Pos);
        e.LoopGain = PylonsPowered > 0 ? 1 : 0.35f;
        e.LoopPitch = 0.8f + 0.1f * PylonsPowered;
        if (p == null) return;
        var dist = Vec2.Distance(e.Pos, p.Pos);
        e.AttackCooldown = MathF.Max(0, e.AttackCooldown - dt);
        e.CallTimer -= dt; // until he goes to wake a pylon

        switch (e.Boss)
        {
            case BossState.Dormant:
                if (Players.Any(q => q.Active && Vec2.Distance(q.Pos, e.Pos) <= 12 && Map.HasLineOfSight(e.Pos, q.Pos))) WakeBoss(e);
                e.CallTimer = 35;
                return;

            case BossState.Stunned:
                e.BossTimer -= dt;
                if (e.VocalTimer <= 0) { Emit(Ev.EnemyVoice, e.Pos, 0, text: "stunned", source: e); e.VocalTimer = 1.2f; }
                e.VocalTimer -= dt;
                if (e.BossTimer > 0) return;
                e.Boss = BossState.Stalk;
                e.BossTimer = 3;
                return;

            case BossState.Windup:
            {
                // The arc builds up; it strikes whoever is nearest and in plain sight when it lets go.
                e.BossTimer -= dt;
                if (e.BossTimer > 0) return;
                e.Boss = BossState.Stalk;
                e.BossTimer = e.Hp / e.MaxHp > 0.5f ? Rand(6f, 7.5f) : Rand(4.5f, 5.5f);
                var victim = Players.Where(q => q.Active && !Sheltered(q) && Vec2.Distance(q.Pos, e.Pos) <= 9 && Map.HasLineOfSight(e.Pos, q.Pos))
                    .OrderBy(q => Vec2.Distance(q.Pos, e.Pos)).FirstOrDefault();
                Emit(Ev.BossCharge, victim?.Pos ?? e.Pos, victim == null ? 0 : 1, source: e);
                if (victim != null) HurtPlayer(victim, e.Def.ChargeDamage, e);
                return;
            }

            case BossState.Charge:
            {
                // Walking to a dead pylon to wake it.
                var dead = Pylons.Where(d => d.Phase <= 0).OrderBy(d => Vec2.Distance(d.Pos, e.Pos)).FirstOrDefault();
                if (dead == null) { e.Boss = BossState.Stalk; return; }
                if (Vec2.Distance(e.Pos, dead.Pos) <= 1.5f)
                {
                    dead.Phase = 1;
                    dead.User = 0;
                    dead.Progress = 0;
                    Emit(Ev.PylonOn, dead.Pos, PylonsPowered);
                    SayAll("pusom.repower", true, PylonsPowered);
                    e.Boss = BossState.Stalk;
                    e.BossTimer = 2;
                    e.CallTimer = e.Hp / e.MaxHp > 0.5f ? 35 : 25;
                    return;
                }
                MoveToward(e, dead.Pos, e.Def.ChaseSpeed * 1.3f, dt);
                return;
            }

            default:
            {
                // A slam when you're close.
                if (e.Windup > 0)
                {
                    e.Windup -= dt;
                    if (e.Windup <= 0)
                    {
                        e.AttackCooldown = 2;
                        var hit = false;
                        foreach (var q in Players.Where(q => q.Active && Vec2.Distance(q.Pos, e.Pos) <= 2.2f).ToList())
                        {
                            hit = true;
                            HurtPlayer(q, Rand(e.Def.DamageMin, e.Def.DamageMax), e);
                            if (Phase is WorldPhase.Victory or WorldPhase.Dead) return;
                        }
                        Emit(hit ? Ev.Stomp : Ev.EnemyAttackMiss, e.Pos, source: e);
                    }
                    return;
                }
                if (dist <= 1.8f && e.AttackCooldown <= 0)
                {
                    e.Windup = 0.7f;
                    Emit(Ev.EnemyWindup, e.Pos, source: e);
                    return;
                }
                if (e.CallTimer <= 0 && Pylons.Any(d => d.Phase <= 0))
                {
                    e.Boss = BossState.Charge;
                    SayAll("pusom.walks", true);
                    return;
                }
                e.BossTimer -= dt;
                if (e.BossTimer <= 0 && dist <= 12)
                {
                    e.Boss = BossState.Windup;
                    e.BossTimer = 1.4f;
                    Emit(Ev.BossWindup, e.Pos, source: e);
                    return;
                }
                if (dist > 2) MoveToward(e, p.Pos, e.Def.ChaseSpeed, dt);
                return;
            }
        }
    }

    /// <summary>His shield: while any pylon hums, he takes a tenth.</summary>
    private float BossShield(Enemy e) => e.Def.Behavior == "pusom" && PylonsPowered > 0 ? PylonShieldScale : 1f;
}

/// <summary>A rivet in flight.</summary>
public sealed class Projectile
{
    public int Id { get; init; }
    public Vec2 Pos { get; set; }
    public Vec2 Dir { get; init; }
    public float Speed { get; init; }
    public float Left { get; set; }
    public float Damage { get; init; }
    public string? Source { get; init; }
    public float WhizTimer { get; set; }
}
