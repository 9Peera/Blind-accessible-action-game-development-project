namespace SilentCity.Core;

/// <summary>
/// Chapter 3, the floating market.
/// <list type="bullet">
/// <item>Prai: a water spirit. It only moves in the water, unseen; you hear its bubbles. Wade in or stand at the edge and it
/// surfaces next to you with a splash and grabs. It can only be hit while it is up.</item>
/// <item>Krasue: a floating head. Ordinary hunting, but it flies (its sounds come from above) with a glowing hum.</item>
/// <item>Mimic: sits still and calls for help in a borrowed voice (the survivor's, or a teammate's call). Walk up to it and it
/// attacks. The sonar shows it for what it is.</item>
/// <item>Nang Khlong (boss): circles the boat under the water (bubbles), surfaces at the edge nearest someone, screams, and
/// drags whoever is within reach. Up, she can be shot; after a grab she lingers and takes double damage.</item>
/// <item>Holy water splashes ghosts (and brings hidden ones up); the sacred thread (sai sin) makes a ring ghosts can't cross;
/// the flamethrower leaves fires that burn and that the living avoid.</item>
/// </list>
/// </summary>
public sealed partial class GameWorld
{
    public const float SaiSinRadius = 3f;
    public const float SaiSinSeconds = 25f;
    public const float HolyRadius = 2.5f;
    public const float HolyDamage = 120f;
    public const float FireSeconds = 5f;
    public const float FireRadius = 1.2f;
    /// <summary>Damage that makes Nang Khlong let go while she rises.</summary>
    public const float FlinchDamage = 120f;

    // ------------------------------------------------------------------ helpers

    public bool IsWater(Vec2 pos) => Map.TileAt(pos) == Tile.Water;

    public Vec2? NearestWater(Vec2 from, int radius)
    {
        Vec2? best = null;
        var bestD = float.MaxValue;
        for (var y = (int)from.Y - radius; y <= (int)from.Y + radius; y++)
        for (var x = (int)from.X - radius; x <= (int)from.X + radius; x++)
        {
            if (Map[x, y] != Tile.Water) continue;
            var c = new Vec2(x + 0.5f, y + 0.5f);
            var d = Vec2.Distance(c, from);
            if (d < bestD) { bestD = d; best = c; }
        }
        return best;
    }

    public bool InSaiSin(Vec2 pos) => Devices.Any(d => d.Kind == "saisin" && Vec2.Distance(d.Pos, pos) <= SaiSinRadius);

    public bool InFire(Vec2 pos) => Devices.Any(d => d.Kind == "fire" && Vec2.Distance(d.Pos, pos) <= FireRadius);

    /// <summary>Where this enemy may not go: the city's safe places, sacred rings (ghosts), fires (the living), dry land (prai).</summary>
    private bool Blocked(Enemy e, Vec2 pos) =>
        NoEnemyZone(pos) ||
        (e.Def.Ghost && InSaiSin(pos)) ||
        (!e.Def.Ghost && !e.IsBoss && InFire(pos) && !InFire(e.Pos)) ||
        (e.Def.Behavior == "prai" && !IsWater(pos));

    // ------------------------------------------------------------------ the prai

    private void UpdatePrai(Enemy e, Player? prey, float dist, float dt)
    {
        e.StateTimer -= dt;
        if (e.Hidden)
        {
            // Unseen in the water, drawn to whoever is near it.
            if (prey != null && dist <= 14 && dist > 1.2f)
            {
                var toward = NearestWater(prey.Pos, 3) ?? prey.Pos;
                MoveToward(e, toward, e.Def.ChaseSpeed, dt);
            }
            else if (e.PauseTimer <= 0 && RandomFloorNear(e.Pos, 4) is { } drift && IsWater(drift))
            {
                MoveToward(e, drift, e.Def.WanderSpeed, dt);
            }
            if (e.StateTimer > 0 || prey == null || dist > 2.2f) return;
            // Up it comes, right beside you.
            e.Hidden = false;
            e.State = EnemyState.Chase;
            e.StateTimer = 4f;
            e.PauseTimer = 0.6f;
            e.AttackCooldown = 0;
            Emit(Ev.GhostWail, e.Pos, source: e);
            return;
        }

        var struck = e.AttackCooldown > 0 && e.Windup <= 0;
        if (e.StateTimer <= 0 || struck || prey == null || dist > 4f)
        {
            Emit(Ev.GhostVanish, e.Pos, source: e);
            e.Hidden = true;
            e.State = EnemyState.Wander;
            e.Windup = 0;
            e.StateTimer = Rand(2.5f, 4f);
            return;
        }
        if (e.PauseTimer > 0) { e.PauseTimer -= dt; return; }
        if (dist <= e.Def.AttackRange && e.AttackCooldown <= 0)
        {
            e.Windup = e.Def.AttackWindup;
            Emit(Ev.EnemyWindup, e.Pos, source: e);
            return;
        }
        if (NearestWater(prey.Pos, 2) is { } edge) MoveToward(e, edge, e.Def.ChaseSpeed, dt);
    }

    // ------------------------------------------------------------------ the mimic

    /// <returns>True while it is still pretending (it does not move).</returns>
    private bool UpdateMimic(Enemy e, float dt)
    {
        if (e.State == EnemyState.Chase) return false; // found out: it hunts like the rest
        e.CallTimer -= dt;
        if (e.CallTimer <= 0)
        {
            e.CallTimer = Rand(6f, 9f);
            // A rescue mission: it borrows the survivor's voice. Otherwise, a teammate's call for help.
            var voice = Survivor is { Following: false } ? "survivor_call" : "help_call";
            Emit(Ev.MimicCall, e.Pos, text: voice, source: e);
        }
        return true;
    }

    // ------------------------------------------------------------------ Nang Khlong

    private Vec2 BossCenter(Enemy e) => Map.Marker('V').Count > 0 ? Map.Marker('V')[0] : e.Target;

    private void UpdateNangKhlong(Enemy e, float dt)
    {
        var center = BossCenter(e);
        var radius = MathF.Max(3f, e.ChargeLeft); // her circle (set when she spawns)
        var p = Players.Where(q => q.Active).OrderBy(q => Vec2.Distance(q.Pos, e.Pos)).FirstOrDefault();
        e.VocalTimer -= dt;

        switch (e.Boss)
        {
            case BossState.Dormant:
                e.Hidden = true;
                e.LoopGain = 0.3f;
                if (Players.Any(q => q.Active && Vec2.Distance(q.Pos, center) <= radius + 1)) WakeBoss(e);
                return;

            case BossState.Stalk:
            {
                // Circling under the water. The bubbles (her loop) give her away.
                e.Hidden = true;
                e.LoopGain = 0.9f;
                e.LoopPitch = 1f;
                e.BossTimer -= dt;
                var angle = Angles.Bearing(center, e.Pos);
                var target = e.StateTimer; // the angle she is heading for
                var speed = e.BossTimer > 0 ? 35f : 110f; // degrees per second: lazy circling, then a dash
                var diff = Angles.Normalize180(target - angle);
                if (e.BossTimer > 0) angle += e.OrbitSign * speed * dt;
                else angle += MathF.Sign(diff) * MathF.Min(MathF.Abs(diff), speed * dt);
                e.Pos = center + Vec2.FromHeading(angle) * radius;
                if (p == null) return;
                if (e.BossTimer > 0)
                {
                    // Aim the next rise at the edge nearest a player.
                    e.StateTimer = Angles.Bearing(center, p.Pos);
                    return;
                }
                if (MathF.Abs(diff) > 6) return;
                // She rises at the water's edge right by her prey.
                if (NearestWater(p.Pos, 4) is { } edge) e.Pos = edge;
                e.Hidden = false;
                e.Boss = BossState.Windup;
                e.BossTimer = 1.6f;
                e.Alertness = 0; // damage taken while she rises (enough of it and she lets go)
                e.LoopGain = 0;
                Emit(Ev.BossWindup, e.Pos, source: e);
                return;
            }

            case BossState.Windup:
                e.BossTimer -= dt;
                if (e.Alertness >= FlinchDamage)
                {
                    // Shot hard enough while rising: she recoils and hangs there, open.
                    e.Boss = BossState.Stunned;
                    e.BossTimer = 3f;
                    Emit(Ev.BossStunned, e.Pos, source: e);
                    SayAll(e.Def.TextPrefix + ".flinch", true);
                    return;
                }
                if (e.BossTimer > 0) return;
                // The grab: everyone within reach of this edge, unless the sacred thread keeps her off.
                Emit(Ev.BossCharge, e.Pos, source: e);
                foreach (var q in Players.Where(q => q.Active && Vec2.Distance(q.Pos, e.Pos) <= 3.2f && !InSaiSin(q.Pos)).ToList())
                {
                    HurtPlayer(q, e.Def.ChargeDamage, e);
                    if (Phase is WorldPhase.Victory or WorldPhase.Dead) return;
                }
                e.Boss = BossState.Stunned; // lingering at the surface: her weak moment
                e.BossTimer = 2.5f;
                return;

            case BossState.Stunned:
                e.Hidden = false;
                e.BossTimer -= dt;
                if (e.VocalTimer <= 0)
                {
                    Emit(Ev.EnemyVoice, e.Pos, 0, text: "stunned", source: e);
                    e.VocalTimer = 1.2f;
                }
                if (e.BossTimer > 0) return;
                Emit(Ev.GhostVanish, e.Pos, source: e);
                e.Boss = BossState.Stalk;
                e.BossTimer = e.Hp / e.MaxHp > 0.5f ? Rand(4.5f, 6f) : Rand(3f, 4.5f);
                if (_rng.NextDouble() < 0.5) e.OrbitSign *= -1;
                return;
        }
    }

    /// <summary>Spawned on 'B': she remembers how far out from the boat's centre she swims.</summary>
    private void SetupNangKhlong(Enemy e)
    {
        var center = BossCenter(e);
        e.ChargeLeft = Vec2.Distance(center, e.Pos);
        e.Hidden = true;
        e.StateTimer = Angles.Bearing(center, e.Pos);
    }

    // ------------------------------------------------------------------ devices: holy water, the sacred thread, fire

    private bool ThrowHolyWater(Player p)
    {
        // A splash a few metres ahead (short of any wall).
        var reach = MathF.Min(5f, MathF.Max(0.5f, Map.Raycast(p.Pos, p.Heading, 5f) - 0.3f));
        var pos = p.Pos + Vec2.FromHeading(p.Heading) * reach;
        p.Bag.Remove("holy_water", 1);
        Emit(Ev.HolySplash, pos, from: p);
        var hit = 0;
        foreach (var e in Enemies.Where(e => e.Def.Ghost && Vec2.Distance(e.Pos, pos) <= HolyRadius).ToList())
        {
            hit++;
            // Hidden spirits are dragged into the open.
            if (e.Def.Behavior == "nangkhlong" && e.Boss == BossState.Stalk)
            {
                e.Boss = BossState.Stunned;
                e.BossTimer = 2.5f;
                Emit(Ev.BossStunned, e.Pos, source: e);
                SayAll(e.Def.TextPrefix + ".stunned", true);
            }
            e.Hidden = false;
            if (e.Def.Behavior is "prai" or "taihong") { e.State = EnemyState.Chase; e.StateTimer = 3f; e.PauseTimer = 0.5f; }
            if (e.Def.Id == "pret") { e.StunTimer = 3f; e.Windup = 0; } // the hungry ghost reels
            DamageEnemy(e, HolyDamage, false, p);
        }
        Say(p, hit > 0 ? "holy.hit" : "holy.miss", true, hit);
        return true;
    }

    private bool TieSaiSin(Player p)
    {
        p.Bag.Remove("saisin", 1);
        var d = new Device { Id = _nextId++, Kind = "saisin", Pos = p.Pos, Owner = p.Id, Timer = SaiSinSeconds };
        Devices.Add(d);
        Emit(Ev.DevicePlaced, d.Pos, text: "saisin", from: p);
        Say(p, "saisin.placed", true, (int)SaiSinSeconds);
        return true;
    }

    /// <summary>The flamethrower sets the ground alight now and then where it reaches.</summary>
    private void MaybeStartFire(Player p, Vec2 at)
    {
        if (_rng.NextDouble() > 0.35 || Map.IsWallAt(at) || IsWater(at)) return;
        if (Devices.Any(d => d.Kind == "fire" && Vec2.Distance(d.Pos, at) < 1.0f)) return;
        Devices.Add(new Device { Id = _nextId++, Kind = "fire", Pos = at, Owner = p.Id, Timer = FireSeconds });
        Emit(Ev.DevicePlaced, at, text: "fire", from: p);
    }

    /// <summary>Fires burn whatever stands in them; the sacred thread chimes softly so you can find your way back into it.</summary>
    private bool UpdateChapter3Device(Device d, float dt)
    {
        switch (d.Kind)
        {
            case "saisin":
                if (d.NextBeep <= 0)
                {
                    d.NextBeep = 3f;
                    Emit(Ev.DeviceBeep, d.Pos, text: "saisin");
                }
                return true;
            case "fire":
                if (d.NextBeep <= 0)
                {
                    d.NextBeep = 0.5f;
                    Emit(Ev.DeviceBeep, d.Pos, text: "fire");
                    var owner = PlayerById(d.Owner) ?? Players.FirstOrDefault();
                    foreach (var e in Enemies.Where(e => !e.Hidden && Vec2.Distance(e.Pos, d.Pos) <= FireRadius).ToList())
                        if (owner != null) DamageEnemy(e, 8, false, owner);
                    foreach (var q in Players.Where(q => q.Active && Vec2.Distance(q.Pos, d.Pos) <= FireRadius * 0.7f).ToList())
                        HurtPlayer(q, 3, null);
                }
                return true;
            default:
                return false;
        }
    }
}
