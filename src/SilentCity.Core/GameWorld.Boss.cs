namespace SilentCity.Core;

/// <summary>
/// The Shadow Nurse. Invisible to the radar; you track her by the squeak of the cart she drags.
/// She circles, rattles the cart (wind-up), then charges in a straight line at where you stood.
/// Step aside: if she hits a wall she is stunned for 3 s and takes double damage.
/// At half health she calls the Hollow and sometimes leaves the cart (only her whisper gives her away);
/// at a quarter she calls a pob.
/// </summary>
public sealed partial class GameWorld
{
    private const float SlashDamage = 15f;

    private void WakeBoss(Enemy e)
    {
        if (e.Boss != BossState.Dormant) return;
        e.Boss = BossState.Stalk;
        e.BossTimer = 4;
        e.LoopGain = 1;
        Emit(Ev.BossIntro, e.Pos, source: e);
        SayAll(e.Def.TextPrefix + ".intro", true);
    }

    private float NextStalkTime(Enemy e)
    {
        var frac = e.Hp / e.MaxHp;
        return frac > 0.5f ? Rand(5.5f, 7f) : Rand(3.8f, 5f);
    }

    private void UpdateBoss(Enemy e, float dt)
    {
        if (e.Def.Behavior == "tunnelking")
        {
            UpdateTunnelKing(e, dt);
            return;
        }
        if (e.Def.Behavior == "nangkhlong")
        {
            UpdateNangKhlong(e, dt);
            return;
        }
        if (e.Def.Behavior == "pusom")
        {
            UpdatePuSom(e, dt);
            return;
        }
        if (e.Def.Behavior == "announcer")
        {
            UpdateAnnouncer(e, dt);
            return;
        }
        // She hunts whoever is nearest and still standing; with nobody standing she waits.
        var p = NearestActive(e.Pos);
        if (p == null)
        {
            e.LoopGain = e.Boss == BossState.Dormant ? 0.4f : 0.6f;
            return;
        }
        var dist = Vec2.Distance(e.Pos, p.Pos);
        e.AttackCooldown = MathF.Max(0, e.AttackCooldown - dt);
        e.VocalTimer -= dt;

        switch (e.Boss)
        {
            case BossState.Dormant:
                e.LoopGain = 0.4f;
                e.LoopPitch = 0.8f;
                if (Players.Any(q => q.Active && Vec2.Distance(q.Pos, e.Pos) <= 12 && Map.HasLineOfSight(e.Pos, q.Pos))) WakeBoss(e);
                return;

            case BossState.Stalk:
                UpdateStalk(e, p, dist, dt);
                return;

            case BossState.Windup:
                e.BossTimer -= dt;
                e.LoopGain = 1;
                e.LoopPitch = 1.8f;
                if (e.BossTimer > 0) return;
                var dir = (p.Pos - e.Pos).Normalized();
                if (dir.Length < 0.5f) dir = Vec2.FromHeading(Rand(0, 360));
                e.ChargeDir = dir;
                e.ChargeLeft = MathF.Min(dist + 3, e.Def.ChargeRange);
                e.ChargeHits.Clear();
                e.Boss = BossState.Charge;
                Emit(Ev.BossCharge, e.Pos, source: e);
                return;

            case BossState.Charge:
            {
                var step = e.Def.ChargeSpeed * dt;
                var newPos = Map.MoveWithCollision(e.Pos, e.ChargeDir * step, e.Def.Radius, out var blocked);
                var moved = Vec2.Distance(newPos, e.Pos);
                e.Pos = newPos;
                e.ChargeLeft -= moved;
                e.LoopPitch = 2f;

                // Anyone in her path is hit, once per charge.
                foreach (var q in Players.Where(q => q.Active && !e.ChargeHits.Contains(q.Id) && Vec2.Distance(e.Pos, q.Pos) <= 0.85f).ToList())
                {
                    e.ChargeHits.Add(q.Id);
                    HurtPlayer(q, e.Def.ChargeDamage, e);
                    if (Phase is WorldPhase.Victory or WorldPhase.Dead) return;
                }
                if (blocked && moved < step * 0.5f)
                {
                    e.Boss = BossState.Stunned;
                    e.BossTimer = e.Def.StunSeconds;
                    e.VocalTimer = 0.6f;
                    e.LoopGain = 0;
                    Emit(Ev.BossStunned, e.Pos, source: e);
                    SayAll(e.Def.TextPrefix + ".stunned", true);
                    return;
                }
                if (e.ChargeLeft <= 0)
                {
                    e.Boss = BossState.Stalk;
                    e.BossTimer = NextStalkTime(e);
                }
                return;
            }

            case BossState.Stunned:
                e.BossTimer -= dt;
                e.LoopGain = 0;
                if (e.VocalTimer <= 0)
                {
                    Emit(Ev.EnemyVoice, e.Pos, 0, text: "stunned", source: e);
                    e.VocalTimer = 1.1f;
                }
                if (e.BossTimer > 0) return;
                e.Boss = BossState.Stalk;
                e.BossTimer = NextStalkTime(e);
                e.CartAbandoned = e.Summoned50 && _rng.NextDouble() < 0.5;
                if (e.CartAbandoned) SayAll("boss.cartLeft", false);
                return;
        }
    }

    private void UpdateStalk(Enemy e, Player p, float dist, float dt)
    {
        e.BossTimer -= dt;
        e.LoopGain = e.CartAbandoned ? 0 : 1;
        e.LoopPitch = 1;

        if (e.CartAbandoned && e.VocalTimer <= 0)
        {
            Emit(Ev.BossWhisper, e.Pos, source: e);
            e.VocalTimer = Rand(1.6f, 2.8f);
        }

        // Too close: a quick slash.
        if (e.Windup > 0)
        {
            e.Windup -= dt;
            if (e.Windup <= 0)
            {
                e.AttackCooldown = 1.5f;
                if (dist <= 2f) HurtPlayer(p, SlashDamage, e);
                else Emit(Ev.EnemyAttackMiss, e.Pos, source: e);
            }
            return;
        }
        if (dist <= 1.6f && e.AttackCooldown <= 0)
        {
            e.Windup = 0.5f;
            Emit(Ev.EnemyWindup, e.Pos, source: e);
            return;
        }

        var sees = Map.HasLineOfSight(e.Pos, p.Pos);
        if (e.BossTimer <= 0 && sees && dist <= 14)
        {
            e.Boss = BossState.Windup;
            e.BossTimer = 1.3f;
            Emit(Ev.BossWindup, e.Pos, source: e);
            return;
        }

        // Circle the player at about 6.5 m (or close in when out of sight).
        e.StateTimer -= dt;
        if (e.StateTimer <= 0 || !e.HasTarget)
        {
            e.StateTimer = 0.5f;
            var desired = p.Pos; // out of sight or far away: close in
            if (sees && dist <= 11)
            {
                var away = (e.Pos - p.Pos).Normalized();
                if (away.Length < 0.5f) away = new Vec2(1, 0);
                var baseAngle = Angles.Bearing(new Vec2(0, 0), away);
                // First free spot on the circle, trying the preferred side first.
                foreach (var radius in new[] { 6.5f, 4.5f })
                foreach (var turn in new[] { 35f, 70f, 0f, -35f, -70f })
                {
                    var candidate = p.Pos + Vec2.FromHeading(baseAngle + e.OrbitSign * turn) * radius;
                    if (!Map.CircleFree(candidate, e.Def.Radius + 0.1f) || !Map.HasLineOfSight(e.Pos, candidate)) continue;
                    desired = candidate;
                    goto found;
                }
                found: ;
            }
            e.Target = desired;
            e.HasTarget = true;
        }
        if (e.Stuck)
        {
            e.Stuck = false;
            e.OrbitSign *= -1;
            e.HasTarget = false;
        }
        MoveToward(e, e.Target, e.Def.ChaseSpeed, dt);
    }

    private void OnBossHurt(Enemy e)
    {
        if (e.Boss == BossState.Dormant) WakeBoss(e);
        var frac = e.Hp / e.MaxHp;
        for (var i = 0; i < e.Def.Summons.Count; i++)
        {
            var s = e.Def.Summons[i];
            if (e.SummonsDone.Contains(i) || frac > s.At) continue;
            e.SummonsDone.Add(i);
            e.Summoned50 = true; // after the first call the nurse may leave her cart
            Emit(Ev.BossSummon, e.Pos, i, source: e);
            if (s.Key.Length > 0) SayAll(s.Key, true);
            for (var k = 0; k < s.Count; k++) SpawnAtFarPoint(s.Type, alerted: true);
        }
    }

    /// <summary>
    /// The mission ends with her, so her spoils go straight into bags: everyone still in the mission
    /// gets the amulet, the one who finished her gets the rest.
    /// </summary>
    private void OnBossKilled(Enemy e, Player by)
    {
        SayAll(e.Def.TextPrefix + ".dead", true);
        var loot = new List<(string Item, int Amount)>();
        if (e.Def.Loot != null)
            for (var i = 0; i < 3; i++)
                if (RollLoot(e.Def.Loot) is { } l) loot.Add(l);
        foreach (var p in Players.Where(q => q.InPlay))
        {
            var spoils = new List<(string Item, int Amount)>();
            if (e.Def.Spoils != null) spoils.Add((e.Def.Spoils, 1));
            if (p == by) spoils.AddRange(loot);
            if (spoils.Count == 0) continue;
            foreach (var (item, amount) in spoils)
            {
                p.Bag.Add(item, amount);
                p.Result?.Gains.Add(item, amount);
            }
            Events.Add(new GameEvent(Ev.ItemPickup, p.Pos, 3, 1.2f, From: p.Id));
            Say(p, e.Def.TextPrefix + ".spoils", false, string.Join(", ", spoils.Select(sp => Loc(p).T("hub.amount", ItemName(p, sp.Item), sp.Amount))));
        }
    }
}
