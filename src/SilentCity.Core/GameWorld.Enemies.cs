namespace SilentCity.Core;

/// <summary>Enemy AI: the Hollow, the screamer, the crawler and the pob.</summary>
public sealed partial class GameWorld
{
    private void UpdateEnemies(float dt)
    {
        for (var i = 0; i < Enemies.Count; i++)
        {
            var e = Enemies[i];
            if (e.IsBoss)
            {
                UpdateBoss(e, dt);
                if (Phase is WorldPhase.Victory or WorldPhase.Dead) return;
                continue;
            }

            // Enemies go for the nearest player who is still standing.
            var prey = NearestActive(e.Pos);
            var dist = prey == null ? float.MaxValue : Vec2.Distance(e.Pos, prey.Pos);
            e.AttackCooldown = MathF.Max(0, e.AttackCooldown - dt);
            e.SinceHurt += dt;
            e.VocalTimer -= dt;

            if (e.Def.Regen > 0 && e.SinceHurt > 3 && e.Hp < e.MaxHp)
                e.Hp = MathF.Min(e.MaxHp, e.Hp + e.Def.Regen * dt);

            if (e.StunTimer > 0)
            {
                e.StunTimer -= dt;
                continue;
            }

            if (e.State != EnemyState.Chase) e.Alertness = MathF.Max(0, e.Alertness - 0.25f * dt);

            // Close enough to feel you breathing (a crawler's ambush range is wider).
            foreach (var q in Players)
            {
                if (!q.Active || Sheltered(q)) continue;
                var sense = e.Def.ProximitySense * (q.Sneaking ? 0.5f : 1f) * (e.EatTimer > 0 ? 0.5f : 1f);
                if (Vec2.Distance(e.Pos, q.Pos) > sense || !Map.HasLineOfSight(e.Pos, q.Pos)) continue;
                if (e.State != EnemyState.Chase) Alert(e);
                e.Target = q.Pos;
                e.HasTarget = true;
                e.LostTimer = 0;
                break;
            }

            if (e.EatTimer > 0)
            {
                UpdateEating(e, dt);
                continue;
            }

            if (e.VocalTimer <= 0 && !e.Def.Silent)
            {
                var quiet = e.Def.Behavior == "crawler" && e.State == EnemyState.Wander;
                Emit(Ev.EnemyVoice, e.Pos, (int)e.State, text: quiet ? "idle_quiet" : null, source: e);
                e.VocalTimer = e.State == EnemyState.Chase ? Rand(1.8f, 3.5f) : quiet ? Rand(8f, 14f) : Rand(3.5f, 8f);
            }

            if (e.Windup > 0)
            {
                e.Windup -= dt;
                if (e.Windup <= 0)
                {
                    e.AttackCooldown = e.Def.AttackCooldown;
                    var victim = Players
                        .Where(q => q.Active && !Sheltered(q) && Vec2.Distance(e.Pos, q.Pos) <= e.Def.AttackRange + 0.4f)
                        .OrderBy(q => Vec2.Distance(e.Pos, q.Pos)).FirstOrDefault();
                    if (victim != null)
                    {
                        HurtPlayer(victim, Rand(e.Def.DamageMin, e.Def.DamageMax), e);
                        if (Phase is WorldPhase.Victory or WorldPhase.Dead) return;
                    }
                    else
                    {
                        Emit(Ev.EnemyAttackMiss, e.Pos, source: e);
                    }
                }
                continue;
            }

            if (UpdateChapter2Enemy(e, prey, dist, dt)) continue;

            switch (e.State)
            {
                case EnemyState.Chase when e.Def.Behavior == "screamer":
                    UpdateScreamer(e, prey, dist, dt);
                    break;
                case EnemyState.Chase:
                    UpdateChase(e, dist, dt);
                    break;
                case EnemyState.Suspicious:
                    UpdateSuspicious(e, dt);
                    break;
                default:
                    if (e.Def.Behavior == "crawler") break; // lies still, waiting
                    if (e.Def.Behavior == "pob" && UpdateHunger(e, dt)) break;
                    UpdateWander(e, dt);
                    break;
            }
        }

        SeparateEnemies();
    }

    private void UpdateChase(Enemy e, float distToPlayer, float dt)
    {
        e.LostTimer += dt;
        if (distToPlayer <= e.Def.AttackRange && e.AttackCooldown <= 0)
        {
            e.Windup = e.Def.AttackWindup;
            Emit(Ev.EnemyWindup, e.Pos, source: e);
            return;
        }

        if (e.Stuck)
        {
            e.Stuck = false;
            e.PauseTimer = Rand(0.3f, 0.8f);
        }
        if (e.PauseTimer > 0) { e.PauseTimer -= dt; return; }

        var reached = MoveToward(e, e.Target, e.Def.ChaseSpeed, dt);
        if ((reached && e.LostTimer > 5f) || e.LostTimer > 12f)
        {
            // Lost you: search the area.
            e.State = EnemyState.Suspicious;
            e.Alertness = 1.5f;
            e.StateTimer = 8f;
            e.PauseTimer = 1.5f;
        }
    }

    /// <summary>The screamer keeps its distance and calls the others every few seconds.</summary>
    private void UpdateScreamer(Enemy e, Player? prey, float dist, float dt)
    {
        e.CallTimer -= dt;
        if (prey != null && Map.HasLineOfSight(e.Pos, prey.Pos) && dist <= 18) e.LostTimer = 0;
        else e.LostTimer += dt;

        if (e.CallTimer <= 0)
        {
            e.CallTimer = 8;
            Emit(Ev.EnemyAlert, e.Pos, source: e);
            CallEveryone(e);
        }

        if (dist <= e.Def.AttackRange && e.AttackCooldown <= 0)
        {
            e.Windup = e.Def.AttackWindup; // cornered: it scratches
            Emit(Ev.EnemyWindup, e.Pos, source: e);
            return;
        }

        if (e.LostTimer > 15)
        {
            e.State = EnemyState.Suspicious;
            e.Alertness = 1.5f;
            e.StateTimer = 8;
            return;
        }

        e.StateTimer -= dt;
        if (dist < 9 && (e.StateTimer <= 0 || !e.HasTarget))
        {
            // Pick the reachable spot nearby that is furthest from the player.
            Vec2? best = null;
            var bestD = dist;
            for (var k = 0; k < 6; k++)
            {
                if (RandomFloorNear(e.Pos, 5) is not { } c) continue;
                var d = prey == null ? 0 : Vec2.Distance(c, prey.Pos);
                if (d > bestD) { bestD = d; best = c; }
            }
            e.Target = best ?? e.Pos;
            e.HasTarget = true;
            e.StateTimer = 1.5f;
        }
        if (dist < 9 && e.HasTarget && MoveToward(e, e.Target, e.Def.ChaseSpeed, dt)) e.HasTarget = false;
    }

    private void UpdateSuspicious(Enemy e, float dt)
    {
        e.StateTimer -= dt;
        if (e.StateTimer <= 0 && e.Alertness < 1f)
        {
            e.State = EnemyState.Wander;
            e.HasTarget = false;
            return;
        }
        if (e.PauseTimer > 0) { e.PauseTimer -= dt; return; }
        if (e.Stuck)
        {
            e.Stuck = false;
            e.PauseTimer = Rand(0.5f, 1.5f);
            e.Target = RandomFloorNear(e.Pos, 3) ?? e.Target;
            return;
        }

        if (MoveToward(e, e.Target, e.Def.InvestigateSpeed, dt))
        {
            e.PauseTimer = 2.5f;
            e.Target = RandomFloorNear(e.Target, 3) ?? e.Target;
        }
    }

    private void UpdateWander(Enemy e, float dt)
    {
        if (e.PauseTimer > 0) { e.PauseTimer -= dt; return; }
        if (e.Stuck)
        {
            e.Stuck = false;
            e.HasTarget = false;
            e.PauseTimer = Rand(0.5f, 1.5f);
            return;
        }
        if (!e.HasTarget)
        {
            var driftTime = Mode == WorldMode.Survival ? _waveTime : Time;
            var drift = (Phase is WorldPhase.Wave or WorldPhase.Mission or WorldPhase.City) && driftTime > Rules.DriftAfterSeconds &&
                        _rng.NextDouble() < Rules.DriftChance * (Mode == WorldMode.Survival ? 1f : 0.4f);
            var active = Players.Where(q => q.Active && !Sheltered(q)).ToList();
            var toward = drift && active.Count > 0 ? active[_rng.Next(active.Count)].Pos : (Vec2?)null;
            e.Target = (toward is { } t ? RandomFloorNear(t, 5) : RandomFloorNear(e.Pos, 6)) ?? e.Pos;
            e.HasTarget = true;
        }
        if (MoveToward(e, e.Target, e.Def.WanderSpeed, dt))
        {
            e.PauseTimer = Rand(1f, 3f);
            e.HasTarget = false;
        }
    }

    // ------------------------------------------------------------------ the pob

    /// <summary>A wandering pob goes for the nearest corpse. Returns true while it is busy with that.</summary>
    private bool UpdateHunger(Enemy e, float dt)
    {
        if (e.Meal != null && !Corpses.Contains(e.Meal)) e.Meal = null;
        if (e.Meal == null)
        {
            var claimed = Enemies.Where(o => o != e && o.Meal != null).Select(o => o.Meal).ToHashSet();
            e.Meal = Corpses
                .Where(c => !claimed.Contains(c) && Vec2.Distance(c.Pos, e.Pos) <= 14)
                .OrderBy(c => Vec2.Distance(c.Pos, e.Pos))
                .FirstOrDefault();
            if (e.Meal == null) return false;
        }

        if (e.Stuck)
        {
            e.Stuck = false;
            e.Meal = null;
            e.PauseTimer = 1;
            return true;
        }
        if (Vec2.Distance(e.Pos, e.Meal.Pos) <= 0.7f || MoveToward(e, e.Meal.Pos, e.Def.InvestigateSpeed, dt))
        {
            e.EatTimer = 6;
            e.VocalTimer = 0;
        }
        return true;
    }

    private void UpdateEating(Enemy e, float dt)
    {
        e.EatTimer -= dt;
        if (e.VocalTimer <= 0)
        {
            Emit(Ev.EnemyEat, e.Pos, source: e);
            e.VocalTimer = Rand(0.7f, 1.1f);
        }
        if (e.EatTimer > 0) return;

        e.EatTimer = 0;
        if (e.Meal != null) Corpses.Remove(e.Meal);
        e.Meal = null;
        e.Hp = e.MaxHp;
        e.HasTarget = false;
        e.PauseTimer = 1.5f;
        Emit(Ev.EnemyVoice, e.Pos, 0, text: "fed", source: e);
    }

    // ------------------------------------------------------------------ movement

    private Vec2? RandomFloorNear(Vec2 around, int radius)
    {
        var field = Map.DistanceField((int)around.X, (int)around.Y);
        for (var attempt = 0; attempt < 20; attempt++)
        {
            var x = (int)around.X + _rng.Next(-radius, radius + 1);
            var y = (int)around.Y + _rng.Next(-radius, radius + 1);
            if (Map.IsWall(x, y) || GameMap.IsDoorTile(Map[x, y])) continue;
            if (NoEnemyZone(new Vec2(x + 0.5f, y + 0.5f))) continue;
            if (x < 0 || y < 0 || x >= Map.Width || y >= Map.Height || field[y * Map.Width + x] < 0) continue;
            return new Vec2(x + 0.5f, y + 0.5f);
        }
        return null;
    }

    /// <summary>
    /// Shared path-following for enemies and the survivor: straight line when clear, else down the
    /// distance field. Ordinary doors are pushed open on the way. Returns true at the target.
    /// </summary>
    private bool MoveAgent(ref Vec2 pos, ref int[]? field, ref int fieldTile, Vec2 target, float speed, float radius,
                           float dt, out float moved, bool loudDoors)
    {
        moved = 0;
        if (Vec2.Distance(pos, target) < 0.45f) return true;

        Vec2 waypoint;
        if (Map.PathClear(pos, target, radius))
        {
            waypoint = target;
        }
        else
        {
            var tile = Map.TileIndex(target);
            if (field == null || fieldTile != tile)
            {
                field = Map.DistanceField((int)MathF.Floor(target.X), (int)MathF.Floor(target.Y));
                fieldTile = tile;
            }
            if (!Map.TryStepAlongField(field, pos, out waypoint)) waypoint = target;
        }

        var toWaypoint = waypoint - pos;
        var dir = toWaypoint.Normalized();
        if (Map.ClosedDoorTouching(pos + dir * 0.3f, radius) is { } door && Map[door.X, door.Y] == Tile.Door)
        {
            Map.OpenDoor(door.X, door.Y);
            Emit(Ev.DoorOpen, new Vec2(door.X + 0.5f, door.Y + 0.5f), loudDoors ? 1 : 0);
        }

        var stepLen = MathF.Min(speed * dt, toWaypoint.Length);
        var newPos = Map.MoveWithCollision(pos, dir * stepLen, radius, out _);
        moved = Vec2.Distance(newPos, pos);
        pos = newPos;
        return false;
    }

    /// <returns>true when the target has been reached.</returns>
    private bool MoveToward(Enemy e, Vec2 target, float speed, float dt)
    {
        if (Vec2.Distance(e.Pos, target) < 0.45f)
        {
            e.ProgressTimer = 0;
            e.ProgressAnchor = e.Pos;
            return true;
        }

        var pos = e.Pos;
        var field = e.Field;
        var fieldTile = e.FieldTile;
        MoveAgent(ref pos, ref field, ref fieldTile, target, speed, e.Def.Radius, dt, out var moved, true);
        if (Blocked(e, pos) && !Blocked(e, e.Pos))
        {
            // Off limits (the shelter, the arena, a sacred ring, a fire, dry land for a prai): give up on whatever was there.
            e.Stuck = true;
            e.HasTarget = false;
            if (e.State == EnemyState.Chase) { e.State = EnemyState.Suspicious; e.StateTimer = 4; e.Alertness = 1.5f; }
            return false;
        }
        e.Pos = pos;
        e.Field = field;
        e.FieldTile = fieldTile;

        e.ProgressTimer += dt;
        if (e.ProgressTimer >= 1.5f)
        {
            e.Stuck = Vec2.Distance(e.Pos, e.ProgressAnchor) < 0.3f;
            e.ProgressAnchor = e.Pos;
            e.ProgressTimer = 0;
        }

        e.StepAccum += moved;
        if (e.StepAccum >= e.Def.StepEvery)
        {
            e.StepAccum = 0;
            if (!e.Def.Silent) Emit(Ev.EnemyStep, e.Pos, (int)e.State, material: Map.TileAt(e.Pos), source: e);
        }
        return false;
    }

    private void SeparateEnemies()
    {
        for (var i = 0; i < Enemies.Count; i++)
        for (var j = i + 1; j < Enemies.Count; j++)
        {
            var a = Enemies[i];
            var b = Enemies[j];
            if (a.Boss == BossState.Charge || b.Boss == BossState.Charge) continue;
            var d = b.Pos - a.Pos;
            var len = d.Length;
            var min = a.Def.Radius + b.Def.Radius;
            if (len >= min) continue;
            var push = (len < 1e-4f ? new Vec2(1, 0) : d * (1f / len)) * ((min - len) / 2f);
            var na = Map.MoveWithCollision(a.Pos, push * -1f, a.Def.Radius, out _);
            var nb = Map.MoveWithCollision(b.Pos, push, b.Def.Radius, out _);
            if (!Blocked(a, na)) a.Pos = na; // never shoved somewhere it may not go
            if (!Blocked(b, nb)) b.Pos = nb;
        }
    }
}
