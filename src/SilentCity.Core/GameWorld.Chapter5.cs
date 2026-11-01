namespace SilentCity.Core;

/// <summary>
/// Chapter 5, the central broadcast tower.
/// <list type="bullet">
/// <item>PA speakers ('F'): every 12 s they blare the broadcast for 3 s, and every enemy within 14 m is driven straight
/// at the nearest player. Hold E at one for 2 s to rip out its wires. Mission 17 is about silencing all of them.</item>
/// <item>Listeners: blind, they hunt only by sound and click their tongues to find their way. Sneak and they lose you.
/// (Data only: very sharp hearing, almost no sense of you up close.)</item>
/// <item>Pret: a towering hungry ghost with long arms. Slow, tough, reaches far. Holy water makes it reel.</item>
/// <item>The Announcer (boss): first only a voice in the booth's speakers ('E'). It speaks from one speaker, and the
/// others echo it a moment later: shoot the one you heard first, while it's there. At half health it comes down into
/// the room: a slow walker that blasts a cone of sound in front of it. Get out of the cone, then hit it while it
/// recovers.</item>
/// </list>
/// </summary>
public sealed partial class GameWorld
{
    public const float SpeakerCycle = 12f;
    public const float SpeakerBlareAt = 9f;
    public const float SpeakerRange = 14f;
    public const float SpeakerCutSeconds = 2f;
    public const float SpeakerReach = 1.8f;
    public const float AnnouncerWindow = 4f;
    public const float AnnouncerEchoDelay = 0.35f;
    public const float BlastRange = 11f;
    public const float BlastCone = 80f;

    private void SetupChapter5Map()
    {
        var offset = 0f;
        foreach (var pos in Map.Marker('F'))
        {
            Devices.Add(new Device { Id = _nextId++, Kind = "speaker", Pos = pos, Timer = float.MaxValue, Phase = 1, Clock = offset % SpeakerCycle });
            offset += 4.1f;
        }
        foreach (var pos in Map.Marker('E'))
            Devices.Add(new Device { Id = _nextId++, Kind = "booth", Pos = pos, Timer = float.MaxValue, Phase = 1 });
    }

    public IEnumerable<Device> Speakers => Devices.Where(d => d.Kind == "speaker");
    public int SpeakersLive => Speakers.Count(d => d.Phase > 0);
    public int SpeakersTotal => Speakers.Count();

    // ------------------------------------------------------------------ PA speakers

    private bool UpdateChapter5Device(Device d, float dt)
    {
        switch (d.Kind)
        {
            case "speaker":
                UpdateSpeaker(d, dt);
                return true;
            case "booth":
                if (d.NextBeep <= 0)
                {
                    d.NextBeep = 2.5f;
                    Emit(Ev.DeviceBeep, d.Pos, text: "booth");
                }
                return true;
            default:
                return false;
        }
    }

    private void UpdateSpeaker(Device d, float dt)
    {
        if (d.Phase <= 0) return;
        var before = d.Clock;
        d.Clock = (d.Clock + dt) % SpeakerCycle;
        var wrapped = d.Clock < before;
        if ((before < SpeakerBlareAt && d.Clock >= SpeakerBlareAt) || (wrapped && SpeakerBlareAt >= before))
        {
            // The broadcast: everything nearby is driven at you.
            Emit(Ev.Broadcast, d.Pos);
            foreach (var e in Enemies.Where(e => !e.IsBoss && !e.Hidden && Vec2.Distance(e.Pos, d.Pos) <= SpeakerRange))
            {
                if (NearestActive(e.Pos) is not { } target) break;
                if (e.State != EnemyState.Chase) Alert(e);
                e.Target = target.Pos;
                e.HasTarget = true;
                e.LostTimer = 0;
            }
        }
        else if (d.NextBeep <= 0 && d.Clock < SpeakerBlareAt)
        {
            // A live speaker crackles quietly between broadcasts, so you can find it.
            d.NextBeep = 2f;
            Emit(Ev.DeviceBeep, d.Pos, text: "speaker");
        }

        if (d.User == 0) return;
        var p = PlayerById(d.User);
        if (p is not { Active: true } || Vec2.Distance(p.Pos, d.Pos) > SpeakerReach)
        {
            if (p != null) Say(p, "speaker.stopped", true);
            d.User = 0;
            d.Progress = 0;
            return;
        }
        d.Progress += dt;
        if (d.Progress < SpeakerCutSeconds) return;
        d.Phase = 0;
        d.User = 0;
        Emit(Ev.SpeakerOff, d.Pos, SpeakersLive, from: p);
        var left = SpeakersLive;
        SayAll(left > 0 ? "speaker.off" : "speaker.allOff", true, left);
        if (Stage?.Type == "silence" && left == 0) CompleteStage();
    }

    private bool TryCutSpeaker(Player p)
    {
        var s = Speakers.Where(d => d.Phase > 0 && Vec2.Distance(d.Pos, p.Pos) <= SpeakerReach)
            .OrderBy(d => Vec2.Distance(d.Pos, p.Pos)).FirstOrDefault();
        if (s == null) return false;
        if (s.User == p.Id) return true;
        if (s.User != 0 && PlayerById(s.User) is { Active: true }) return false;
        s.User = p.Id;
        s.Progress = 0;
        Emit(Ev.PylonCut, s.Pos, 0, from: p);
        Say(p, "speaker.cutting", true, (int)SpeakerCutSeconds);
        return true;
    }

    // ------------------------------------------------------------------ the Announcer

    private void SetupAnnouncer(Enemy e)
    {
        e.Hidden = true;
        e.LoopGain = 0;
    }

    private List<Device> Booths => Devices.Where(d => d.Kind == "booth").ToList();

    private void UpdateAnnouncer(Enemy e, float dt)
    {
        var p = NearestActive(e.Pos);
        e.AttackCooldown = MathF.Max(0, e.AttackCooldown - dt);
        var phase2 = e.Summoned25; // (its own flag: summons set Summoned50)

        if (e.Boss == BossState.Dormant)
        {
            if (Players.Any(q => q.Active && Vec2.Distance(q.Pos, e.Pos) <= 12)) WakeBoss(e);
            e.Hidden = true;
            e.LoopGain = 0;
            e.BossTimer = 3;
            return;
        }

        // Half health: it comes down out of the speakers.
        if (!phase2 && e.Hp <= e.MaxHp * 0.5f)
        {
            e.Summoned25 = true;
            e.Hidden = false;
            e.Boss = BossState.Stunned;
            e.BossTimer = 2.5f;
            if (Map.Marker('B').Count > 0) e.Pos = Map.Marker('B')[0];
            e.LoopGain = 1;
            Emit(Ev.BossSummon, e.Pos, 9, source: e);
            SayAll("announcer.phase2", true);
            return;
        }

        if (!phase2) UpdateAnnouncerVoice(e, dt);
        else if (p != null) UpdateAnnouncerBody(e, p, dt);
    }

    /// <summary>Phase 1: a voice in the speakers. Echoes come a moment after the real one.</summary>
    private void UpdateAnnouncerVoice(Enemy e, float dt)
    {
        e.BossTimer -= dt;
        e.LoopGain = 0;
        if (e.Boss == BossState.Stunned)
        {
            // There, in that speaker, for a few seconds.
            if (e.BossTimer > 0) return;
            // Too slow: it broadcasts, and the listeners come.
            Emit(Ev.BossCharge, e.Pos, 0, text: "broadcast", source: e);
            foreach (var q in Players.Where(q => q.Active).ToList())
            {
                HurtPlayer(q, 8, e);
                if (Phase is WorldPhase.Victory or WorldPhase.Dead) return;
            }
            if (Enemies.Count(x => !x.IsBoss) < 4 + 2 * Math.Max(0, Players.Count(q => q.InPlay) - 1))
                for (var i = 0; i < 2; i++) SpawnAtFarPoint(i == 0 ? "listener" : "hollow", alerted: true);
            e.Hidden = true;
            e.Boss = BossState.Stalk;
            e.BossTimer = Rand(2.5f, 3.5f);
            return;
        }
        if (e.BossTimer > 0) return;

        var booths = Booths;
        if (booths.Count == 0) return;
        var choices = booths.Where(b => Vec2.Distance(b.Pos, e.Pos) > 0.5f).ToList();
        if (choices.Count == 0) choices = booths;
        var real = choices[_rng.Next(choices.Count)];
        e.Pos = real.Pos;
        e.Hidden = false;
        e.Boss = BossState.Stunned; // "Stunned" here only means: there and open to fire
        e.BossTimer = AnnouncerWindow;
        e.Windup = 0;
        Emit(Ev.AnnouncerVoice, real.Pos, 1, source: e);
        foreach (var echo in booths.Where(b => b != real).OrderBy(_ => _rng.Next()).Take(2))
            Emit(Ev.AnnouncerVoice, echo.Pos, 0, delay: AnnouncerEchoDelay, source: e);
    }

    /// <summary>Phase 2: a slow body that blasts a cone of sound ahead of it.</summary>
    private void UpdateAnnouncerBody(Enemy e, Player p, float dt)
    {
        e.Hidden = false;
        var dist = Vec2.Distance(e.Pos, p.Pos);
        switch (e.Boss)
        {
            case BossState.Stunned:
                e.BossTimer -= dt;
                e.LoopGain = 0.4f;
                if (e.BossTimer > 0) return;
                e.Boss = BossState.Stalk;
                e.BossTimer = Rand(4.5f, 6f);
                return;

            case BossState.Windup:
            {
                e.BossTimer -= dt;
                e.LoopGain = 1.4f;
                if (e.BossTimer > 0) return;
                Emit(Ev.BossCharge, e.Pos, 1, text: "blast", source: e);
                var facing = Angles.Bearing(new Vec2(0, 0), e.ChargeDir);
                foreach (var q in Players.Where(q => q.Active && Vec2.Distance(q.Pos, e.Pos) <= BlastRange &&
                                                     MathF.Abs(Angles.Normalize180(Angles.Bearing(e.Pos, q.Pos) - facing)) <= BlastCone / 2 &&
                                                     Map.HasLineOfSight(e.Pos, q.Pos)).ToList())
                {
                    HurtPlayer(q, e.Def.ChargeDamage, e);
                    if (Phase is WorldPhase.Victory or WorldPhase.Dead) return;
                }
                MakeNoise(e.Pos, 30, fromPlayer: false);
                e.Boss = BossState.Stunned;
                e.BossTimer = e.Def.StunSeconds;
                Emit(Ev.BossStunned, e.Pos, source: e);
                return;
            }

            default:
            {
                e.LoopGain = 1;
                if (e.Windup > 0)
                {
                    e.Windup -= dt;
                    if (e.Windup <= 0)
                    {
                        e.AttackCooldown = 2;
                        if (dist <= 2.2f) HurtPlayer(p, Rand(e.Def.DamageMin, e.Def.DamageMax), e);
                        else Emit(Ev.EnemyAttackMiss, e.Pos, source: e);
                    }
                    return;
                }
                if (dist <= 1.8f && e.AttackCooldown <= 0)
                {
                    e.Windup = 0.7f;
                    Emit(Ev.EnemyWindup, e.Pos, source: e);
                    return;
                }
                e.BossTimer -= dt;
                if (e.BossTimer <= 0 && dist <= BlastRange && Map.HasLineOfSight(e.Pos, p.Pos))
                {
                    e.Boss = BossState.Windup;
                    e.BossTimer = 1.5f;
                    var dir = (p.Pos - e.Pos).Normalized();
                    e.ChargeDir = dir.Length < 0.5f ? new Vec2(1, 0) : dir;
                    Emit(Ev.BossWindup, e.Pos, source: e);
                    return;
                }
                if (dist > 2) MoveToward(e, p.Pos, e.Def.ChaseSpeed, dt);
                return;
            }
        }
    }

    /// <summary>Phase 1: there in the speaker it takes full damage (not double); phase 2 as usual.</summary>
    private float AnnouncerScale(Enemy e) =>
        e.Def.Behavior == "announcer" && !e.Summoned25 && e.Boss == BossState.Stunned ? 0.5f : 1f;
}
