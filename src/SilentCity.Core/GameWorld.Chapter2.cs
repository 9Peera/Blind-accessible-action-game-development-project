namespace SilentCity.Core;

/// <summary>
/// Chapter 2 enemies and the Tunnel King.
/// <list type="bullet">
/// <item>Stalker: no footsteps, no cries. It creeps up behind you; you hear its breathing only within 3 m. Sonar finds it.</item>
/// <item>Giant: slow and very tough. It roars, then charges in a straight line; into a wall it is stunned and takes double damage.</item>
/// <item>Rats (swarm): weak and fast, in packs. The shotgun and the sound bomb are made for them.</item>
/// <item>Tai hong ghost: invisible and silent most of the time. It wails where it appears, a few metres away, then rushes you
/// for a few seconds and vanishes again. Only while it is there can it be hit. The old amulet softens it.</item>
/// <item>Tunnel King (boss): walks the tracks. When you are in line with it, the rails start to rumble: it is about to charge
/// down the track. Step into an alcove. Charging into the end of a track stuns it.</item>
/// </list>
/// </summary>
public sealed partial class GameWorld
{
    /// <returns>True when this enemy's behaviour was handled here.</returns>
    private bool UpdateChapter2Enemy(Enemy e, Player? prey, float dist, float dt)
    {
        switch (e.Def.Behavior)
        {
            case "stalker":
                UpdateStalker(e, prey, dist, dt);
                return e.State == EnemyState.Chase;
            case "giant":
                return UpdateGiant(e, prey, dist, dt);
            case "taihong":
                UpdateTaiHong(e, prey, dist, dt);
                return true;
            case "prai":
                UpdatePrai(e, prey, dist, dt);
                return true;
            case "mimic":
                return UpdateMimic(e, dt);
            case "riveter":
                return UpdateRiveter(e, prey, dist, dt);
            case "kahang":
                return UpdateKahang(e, prey, dist, dt);
            default:
                return false;
        }
    }

    // ------------------------------------------------------------------ the stalker

    private void UpdateStalker(Enemy e, Player? prey, float dist, float dt)
    {
        // Breathing is the only thing that gives it away, and only up close.
        if (prey != null && dist <= 3f && e.VocalTimer <= 0)
        {
            Emit(Ev.Breath, e.Pos, source: e);
            e.VocalTimer = Rand(1.2f, 1.8f);
        }
        if (e.State != EnemyState.Chase || prey == null) return;
        // It goes for your back, not your face.
        var behind = prey.Pos + Vec2.FromHeading(prey.Heading + 180) * 0.9f;
        e.Target = Map.CircleFree(behind, e.Def.Radius) ? behind : prey.Pos;
        e.HasTarget = true;
        if (dist <= 6) e.LostTimer = 0;
        UpdateChase(e, dist, dt);
    }

    // ------------------------------------------------------------------ the giant

    private bool UpdateGiant(Enemy e, Player? prey, float dist, float dt)
    {
        e.CallTimer -= dt;
        switch (e.Boss)
        {
            case BossState.Windup:
                e.BossTimer -= dt;
                if (e.BossTimer > 0) return true;
                var dir = prey == null ? Vec2.FromHeading(Rand(0, 360)) : (prey.Pos - e.Pos).Normalized();
                if (dir.Length < 0.5f) dir = Vec2.FromHeading(Rand(0, 360));
                e.ChargeDir = dir;
                e.ChargeLeft = MathF.Min(dist + 3, e.Def.ChargeRange);
                e.ChargeHits.Clear();
                e.Boss = BossState.Charge;
                Emit(Ev.BossCharge, e.Pos, source: e);
                return true;

            case BossState.Charge:
                if (ChargeStep(e, dt, e.Def.ChargeDamage, out var crashed))
                {
                    if (crashed)
                    {
                        e.Boss = BossState.Stunned;
                        e.BossTimer = e.Def.StunSeconds;
                        Emit(Ev.BossStunned, e.Pos, source: e);
                    }
                    else e.Boss = BossState.Dormant;
                    e.CallTimer = Rand(5, 8);
                }
                return true;

            case BossState.Stunned:
                e.BossTimer -= dt;
                if (e.BossTimer <= 0) e.Boss = BossState.Dormant;
                return true;
        }

        // Ordinary hunting, except that from a few metres away it charges.
        if (e.State == EnemyState.Chase && prey != null && e.CallTimer <= 0 && dist is >= 4 and <= 12 &&
            Map.HasLineOfSight(e.Pos, prey.Pos))
        {
            e.Boss = BossState.Windup;
            e.BossTimer = 1.2f;
            Emit(Ev.BossWindup, e.Pos, source: e);
            return true;
        }
        return false;
    }

    /// <summary>Moves a charging enemy one step and hits anyone in the way (once per charge).</summary>
    /// <returns>True when the charge is over; <paramref name="crashed"/> says whether it hit a wall.</returns>
    private bool ChargeStep(Enemy e, float dt, float damage, out bool crashed)
    {
        crashed = false;
        var step = e.Def.ChargeSpeed * dt;
        var newPos = Map.MoveWithCollision(e.Pos, e.ChargeDir * step, e.Def.Radius, out var blocked);
        if (Blocked(e, newPos)) { blocked = true; newPos = e.Pos; }
        var moved = Vec2.Distance(newPos, e.Pos);
        e.Pos = newPos;
        e.ChargeLeft -= moved;
        e.StepAccum += moved;
        if (e.StepAccum >= e.Def.StepEvery)
        {
            e.StepAccum = 0;
            Emit(Ev.EnemyStep, e.Pos, (int)EnemyState.Chase, material: Map.TileAt(e.Pos), source: e);
        }
        foreach (var q in Players.Where(q => q.Active && !Sheltered(q) && !e.ChargeHits.Contains(q.Id) &&
                                             Vec2.Distance(e.Pos, q.Pos) <= e.Def.Radius + 0.55f).ToList())
        {
            e.ChargeHits.Add(q.Id);
            HurtPlayer(q, damage, e);
            if (Phase is WorldPhase.Victory or WorldPhase.Dead) return true;
        }
        if (blocked && moved < step * 0.5f)
        {
            crashed = true;
            return true;
        }
        return e.ChargeLeft <= 0;
    }

    // ------------------------------------------------------------------ the tai hong ghost

    private void UpdateTaiHong(Enemy e, Player? prey, float dist, float dt)
    {
        e.StateTimer -= dt;
        // While it is there, a cold hum follows it; gone, nothing.
        e.LoopGain = e.Hidden ? 0 : 0.9f;
        e.LoopPitch = e.PauseTimer > 0 ? 0.8f : 1.1f;
        if (e.Hidden)
        {
            // Drifting unseen and unheard toward whoever is nearest.
            if (prey != null && dist > 6) MoveToward(e, prey.Pos, e.Def.WanderSpeed, dt);
            if (e.StateTimer > 0 || prey == null || dist > 14) return;
            // Appears a few metres from its prey, where it can be heard.
            for (var attempt = 0; attempt < 12; attempt++)
            {
                var spot = prey.Pos + Vec2.FromHeading(Rand(0, 360)) * Rand(4f, 6f);
                if (!Map.CircleFree(spot, e.Def.Radius) || !Map.HasLineOfSight(prey.Pos, spot) || Blocked(e, spot)) continue;
                e.Pos = spot;
                e.Hidden = false;
                e.State = EnemyState.Chase;
                e.StateTimer = 5f;     // how long it stays
                e.PauseTimer = 0.9f;   // the wail before the rush
                e.AttackCooldown = 0;
                e.Target = prey.Pos;
                e.HasTarget = true;
                Emit(Ev.GhostWail, e.Pos, source: e);
                return;
            }
            e.StateTimer = 1f;
            return;
        }

        // There: rush, strike once, and fade.
        var struck = e.AttackCooldown > 0 && e.Windup <= 0;
        if (e.StateTimer <= 0 || struck || prey == null)
        {
            Vanish(e);
            return;
        }
        if (e.PauseTimer > 0) { e.PauseTimer -= dt; return; }
        if (dist <= e.Def.AttackRange && e.AttackCooldown <= 0)
        {
            e.Windup = e.Def.AttackWindup;
            Emit(Ev.EnemyWindup, e.Pos, source: e);
            return;
        }
        e.Target = prey.Pos;
        MoveToward(e, prey.Pos, e.Def.ChaseSpeed, dt);
    }

    private void Vanish(Enemy e)
    {
        Emit(Ev.GhostVanish, e.Pos, source: e);
        e.Hidden = true;
        e.State = EnemyState.Wander;
        e.Windup = 0;
        e.StateTimer = Rand(7f, 12f);
        // Gone somewhere else entirely.
        if (RandomFloorNear(e.Pos, 10) is { } away) e.Pos = away;
    }

    // ------------------------------------------------------------------ the Tunnel King

    private void UpdateTunnelKing(Enemy e, float dt)
    {
        var p = NearestActive(e.Pos);
        e.AttackCooldown = MathF.Max(0, e.AttackCooldown - dt);
        e.VocalTimer -= dt;
        if (p == null)
        {
            e.LoopGain = 0.3f;
            return;
        }
        var dist = Vec2.Distance(e.Pos, p.Pos);

        switch (e.Boss)
        {
            case BossState.Dormant:
                e.LoopGain = 0.25f;
                e.LoopPitch = 0.7f;
                if (Players.Any(q => q.Active && Vec2.Distance(q.Pos, e.Pos) <= 14 && Map.HasLineOfSight(e.Pos, q.Pos))) WakeBoss(e);
                return;

            case BossState.Windup:
                // The rails rumble louder and higher until it comes.
                e.BossTimer -= dt;
                e.LoopGain = 1;
                e.LoopPitch = 1f + (2.2f - MathF.Max(0, e.BossTimer)) * 0.5f;
                if (e.BossTimer > 0) return;
                e.ChargeLeft = e.Def.ChargeRange;
                e.ChargeHits.Clear();
                e.Boss = BossState.Charge;
                Emit(Ev.BossCharge, e.Pos, source: e);
                return;

            case BossState.Charge:
                e.LoopPitch = 2.2f;
                if (!ChargeStep(e, dt, e.Def.ChargeDamage, out var crashed)) return;
                if (Phase is WorldPhase.Victory or WorldPhase.Dead) return;
                if (crashed)
                {
                    e.Boss = BossState.Stunned;
                    e.BossTimer = e.Def.StunSeconds;
                    e.VocalTimer = 0.6f;
                    e.LoopGain = 0;
                    Emit(Ev.BossStunned, e.Pos, source: e);
                    SayAll(e.Def.TextPrefix + ".stunned", true);
                }
                else
                {
                    e.Boss = BossState.Stalk;
                    e.BossTimer = Rand(4f, 6f);
                }
                return;

            case BossState.Stunned:
                e.BossTimer -= dt;
                e.LoopGain = 0;
                if (e.VocalTimer <= 0)
                {
                    Emit(Ev.EnemyVoice, e.Pos, 0, text: "stunned", source: e);
                    e.VocalTimer = 1.2f;
                }
                if (e.BossTimer > 0) return;
                e.Boss = BossState.Stalk;
                e.BossTimer = Rand(3f, 5f);
                return;
        }

        // Stalk: plods toward you; stamps if you are close; charges when you are in line with it.
        e.BossTimer -= dt;
        e.LoopGain = 0.5f;
        e.LoopPitch = 0.9f;
        if (e.Windup > 0)
        {
            e.Windup -= dt;
            if (e.Windup > 0) return;
            e.AttackCooldown = 2.2f;
            Emit(Ev.Stomp, e.Pos, source: e);
            foreach (var q in Players.Where(q => q.Active && Vec2.Distance(q.Pos, e.Pos) <= 2.8f).ToList())
            {
                HurtPlayer(q, 22, e);
                if (Phase is WorldPhase.Victory or WorldPhase.Dead) return;
            }
            return;
        }
        if (dist <= 2.2f && e.AttackCooldown <= 0)
        {
            e.Windup = 1.0f;
            Emit(Ev.EnemyWindup, e.Pos, source: e);
            return;
        }

        var d = p.Pos - e.Pos;
        var inLine = (MathF.Abs(d.X) < 1.2f || MathF.Abs(d.Y) < 1.2f) && dist is >= 4 and <= 30 && Map.HasLineOfSight(e.Pos, p.Pos);
        if (e.BossTimer <= 0 && inLine)
        {
            // Along the track, toward you.
            e.ChargeDir = MathF.Abs(d.X) >= MathF.Abs(d.Y) ? new Vec2(MathF.Sign(d.X), 0) : new Vec2(0, MathF.Sign(d.Y));
            e.Boss = BossState.Windup;
            e.BossTimer = 2.2f;
            Emit(Ev.BossWindup, e.Pos, source: e);
            Emit(Ev.RailRumble, e.Pos);
            return;
        }
        if (dist > 1.6f) MoveToward(e, p.Pos, e.Def.ChaseSpeed, dt); // close enough to stamp: it stands its ground
    }
}
