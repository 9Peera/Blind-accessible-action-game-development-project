using SilentCity.Core;
namespace SilentCity.Game;

/// <summary>
/// Placeholder sounds generated in code (mono, 44.1 kHz) so Phase 0 runs with no
/// audio assets. Any of them can be replaced by sounds\&lt;name&gt;.wav (16-bit PCM mono).
/// </summary>
internal static partial class SoundSynth
{
    public const int Rate = 44100;

    /// <summary>name → generator. Several generators per name = random variants.</summary>
    public static readonly Dictionary<string, Func<float[]>[]> All = new()
    {
        ["step_floor"] = Variants(3, s => StepTile(s)),
        ["step_wood"] = Variants(3, s => StepWood(s)),
        ["step_water"] = Variants(3, s => StepWater(s)),
        ["step_glass"] = Variants(3, s => StepGlass(s)),
        ["step_metal"] = Variants(2, s => StepMetal(s)),
        ["drag"] = Variants(2, s => Drag(s)),
        ["bump"] = new Func<float[]>[] { Bump },
        ["tick"] = new Func<float[]>[] { Tick },
        ["pistol_fire"] = Variants(2, s => PistolFire(s)),
        ["swing"] = Variants(2, s => Swing(s)),
        ["hit"] = Variants(2, s => Hit(s)),
        ["crit"] = new Func<float[]>[] { Crit },
        ["backstab"] = new Func<float[]>[] { Backstab },
        ["enemy_death"] = Variants(2, s => EnemyDeath(s)),
        ["ricochet"] = Variants(2, s => Ricochet(s)),
        ["dry"] = new Func<float[]>[] { Dry },
        ["reload_start"] = new Func<float[]>[] { ReloadStart },
        ["reload_done"] = new Func<float[]>[] { ReloadDone },
        ["switch"] = new Func<float[]>[] { Switch },
        ["groan"] = Variants(4, s => Groan(s)),
        ["snarl"] = Variants(2, s => Snarl(s)),
        ["sniff"] = new Func<float[]>[] { Sniff },
        ["shriek"] = Variants(2, s => Shriek(s)),
        ["windup"] = new Func<float[]>[] { Windup },
        ["hurt"] = Variants(2, s => Hurt(s)),
        ["heartbeat"] = new Func<float[]>[] { Heartbeat },
        ["sonar_ping"] = new Func<float[]>[] { SonarPing },
        ["sonar_echo"] = new Func<float[]>[] { SonarEcho },
        ["sonar_enemy"] = new Func<float[]>[] { SonarEnemy },
        ["wall_tone"] = new Func<float[]>[] { WallTone },
        ["item_chime"] = new Func<float[]>[] { ItemChime },
        ["pickup"] = new Func<float[]>[] { Pickup },
        ["heal"] = new Func<float[]>[] { Heal },
        ["wave_start"] = new Func<float[]>[] { WaveStart },
        ["wave_clear"] = new Func<float[]>[] { WaveClear },
        ["victory"] = new Func<float[]>[] { Victory },
        ["death"] = new Func<float[]>[] { Death },
        ["ambience"] = new Func<float[]>[] { Ambience },
        // Phase 1
        ["swing_heavy"] = Variants(2, s => SwingHeavy(s)),
        ["shotgun_fire"] = Variants(2, s => ShotgunFire(s)),
        ["crossbow_fire"] = Variants(2, s => CrossbowFire(s)),
        ["stun"] = One(Stun),
        ["screamer_idle"] = Variants(2, s => ScreamerIdle(s)),
        ["screamer_cry"] = Variants(2, s => ScreamerCry(s)),
        ["step_light"] = Variants(3, s => StepLight(s)),
        ["crawler_idle"] = Variants(2, s => CrawlerIdle(s)),
        ["crawler_hiss"] = Variants(2, s => CrawlerHiss(s)),
        ["claws"] = Variants(3, s => Claws(s)),
        ["crawler_lunge"] = One(CrawlerLunge),
        ["pob_idle"] = Variants(2, s => PobIdle(s)),
        ["pob_cackle"] = Variants(2, s => PobCackle(s)),
        ["pob_growl"] = Variants(2, s => PobGrowl(s)),
        ["pob_eat"] = Variants(3, s => PobEat(s)),
        ["step_heavy"] = Variants(2, s => StepHeavy(s)),
        ["pob_death"] = One(PobDeath),
        ["nurse_whisper"] = Variants(3, s => NurseWhisper(s)),
        ["nurse_moan"] = One(NurseMoan),
        ["nurse_scream"] = One(NurseScream),
        ["nurse_windup"] = One(NurseWindup),
        ["nurse_charge"] = One(NurseCharge),
        ["nurse_death"] = One(NurseDeath),
        ["wall_crash"] = One(WallCrash),
        ["cart"] = One(Cart),
        ["door_open"] = Variants(3, s => DoorOpen(s)),
        ["door_locked"] = One(DoorLocked),
        ["door_unlock"] = One(DoorUnlock),
        ["sonar_door"] = One(SonarDoor),
        ["objective_ping"] = One(ObjectivePing),
        ["find_chime"] = One(FindChime),
        ["bag_chime"] = One(BagChime),
        ["item_rare"] = One(ItemRare),
        ["item_legendary"] = One(ItemLegendary),
        ["beacon"] = One(Beacon),
        ["survivor_call"] = One(SurvivorCall),
        ["generator_start"] = One(GeneratorStart),
        ["generator_loop"] = One(GeneratorLoop),
        ["generator_done"] = One(GeneratorDone),
        ["stage_complete"] = One(StageComplete),
        ["progress"] = One(Progress),
        ["stim"] = One(Stim),
        ["battery_swap"] = One(BatterySwap),
        ["too_heavy"] = One(TooHeavy),
        ["menu_move"] = One(MenuMove),
        ["menu_select"] = One(MenuSelect),
        ["menu_back"] = One(MenuBack),
        ["menu_edge"] = One(MenuEdge),
        ["hub_ambience"] = One(HubAmbience),
        // Mouse
        ["lock_on"] = One(LockOn),
        ["compass_tick"] = One(CompassTick),
        ["compass_north"] = One(CompassNorth),
        ["mouse_grab"] = One(MouseGrab),
        ["mouse_release"] = One(MouseRelease),
        // Team play and online
        ["downed"] = One(Downed),
        ["help_call"] = One(HelpCall),
        ["revive_start"] = One(ReviveStart),
        ["revive_stop"] = One(ReviveStop),
        ["revive_done"] = One(ReviveDone),
        ["pin_drop"] = One(PinDrop),
        ["pin_chime"] = One(PinChime),
        ["chat"] = One(ChatBlip),
        ["radio_on"] = One(RadioOn),
        ["radio_off"] = One(RadioOff),
        ["player_join"] = One(PlayerJoin),
        ["player_leave"] = One(PlayerLeave),
        ["ready"] = One(ReadyBlip),
        ["cloth"] = Variants(3, Cloth),
        // The open city
        ["zone"] = One(ZoneTick),
        ["zone_safe"] = One(ZoneSafe),
        ["zone_arena"] = One(ZoneArena),
        ["respawn"] = One(Respawn),
        ["arena_ko"] = One(ArenaKoSound),
        ["spot_chime"] = One(SpotChime),
        ["contract_done"] = One(ContractDone),
        // Chapter 2: the subway
        ["rifle_fire"] = Variants(2, RifleFire),
        ["smg_fire"] = Variants(3, SmgFire),
        ["stalker_breath"] = Variants(2, StalkerBreath),
        ["stalker_inhale"] = One(StalkerInhale),
        ["stalker_death"] = One(StalkerDeath),
        ["giant_groan"] = Variants(2, GiantGroan),
        ["giant_roar"] = One(GiantRoar),
        ["giant_step"] = Variants(3, GiantStep),
        ["giant_death"] = One(GiantDeath),
        ["rat_squeak"] = Variants(3, RatSqueak),
        ["rat_patter"] = Variants(2, RatPatter),
        ["rat_bite"] = One(RatBite),
        ["rat_death"] = One(RatDeath),
        ["ghost_hum"] = One(GhostHum),
        ["ghost_wail"] = One(GhostWail),
        ["ghost_vanish"] = One(GhostVanish),
        ["ghost_windup"] = One(GhostWindup),
        ["ghost_death"] = One(GhostDeath),
        ["rail_rumble"] = One(RailRumble),
        ["rail_rumble_near"] = One(RailRumbleNear),
        ["king_roar"] = One(KingRoar),
        ["king_horn"] = One(KingHorn),
        ["king_groan"] = One(KingGroan),
        ["king_death"] = One(KingDeath),
        ["stomp"] = One(Stomp),
        ["device_place"] = One(DevicePlace),
        ["lure_beep"] = One(LureBeep),
        ["bomb_tick"] = One(BombTick),
        ["explosion"] = One(Explosion),
        ["subway_ambience"] = One(SubwayAmbience),
        // Chapter 3: the floating market
        ["prai_bubbles"] = Variants(2, s => PraiBubbles(s)),
        ["prai_hiss"] = Variants(2, s => PraiHiss(s)),
        ["prai_surface"] = One(PraiSurface),
        ["prai_dive"] = One(PraiDive),
        ["prai_death"] = One(PraiDeath),
        ["krasue_hum"] = One(KrasueHum),
        ["krasue_cackle"] = Variants(2, s => KrasueCackle(s)),
        ["krasue_shriek"] = One(KrasueShriek),
        ["krasue_death"] = One(KrasueDeath),
        ["mimic_reveal"] = One(MimicReveal),
        ["khlong_bubbles"] = One(KhlongBubbles),
        ["khlong_scream"] = One(KhlongScream),
        ["khlong_grab"] = One(KhlongGrab),
        ["khlong_moan"] = Variants(2, s => KhlongMoan(s)),
        ["khlong_death"] = One(KhlongDeath),
        ["flame_fire"] = Variants(2, s => FlameFire(s)),
        ["fire_crackle"] = Variants(2, s => FireCrackle(s)),
        ["saisin_chime"] = One(SaiSinChime),
        ["holy_splash"] = One(HolySplash),
        ["canal_ambience"] = One(CanalAmbience),
        // Chapter 4: the industrial estate
        ["riveter_mutter"] = Variants(2, s => RiveterMutter(s)),
        ["riveter_alert"] = One(RiveterAlert),
        ["riveter_aim"] = One(RiveterAim),
        ["riveter_death"] = One(RiveterDeath),
        ["rivet_fire"] = One(RivetFire),
        ["rivet_whiz"] = One(RivetWhiz),
        ["rivet_wall"] = Variants(2, s => RivetWall(s)),
        ["rivet_hit"] = One(RivetHit),
        ["kahang_wings"] = One(KahangWings),
        ["kahang_grunt"] = Variants(2, s => KahangGrunt(s)),
        ["kahang_cry"] = One(KahangCry),
        ["kahang_dive"] = One(KahangDive),
        ["kahang_land"] = One(KahangLand),
        ["kahang_rise"] = One(KahangRise),
        ["kahang_death"] = One(KahangDeath),
        ["pusom_hum"] = One(PuSomHum),
        ["pusom_intro"] = One(PuSomIntro),
        ["pusom_groan"] = Variants(2, s => PuSomGroan(s)),
        ["pusom_death"] = One(PuSomDeath),
        ["pusom_step"] = Variants(2, s => PuSomStep(s)),
        ["pusom_slam"] = One(PuSomSlam),
        ["arc_charge"] = One(ArcCharge),
        ["arc_strike"] = One(ArcStrike),
        ["power_down"] = One(PowerDown),
        ["pylon_hum"] = One(PylonHum),
        ["pylon_cut"] = One(PylonCut),
        ["pylon_off"] = One(PylonOff),
        ["pylon_on"] = One(PylonOn),
        ["arc_fire"] = Variants(2, s => ArcFire(s)),
        ["arc_zap"] = One(ArcZap),
        ["mine_armed"] = One(MineArmed),
        ["mine_beep"] = One(MineBeep),
        ["mine_shock"] = One(MineShock),
        ["steam_warn"] = One(SteamWarn),
        ["steam_blast"] = One(SteamBlast),
        ["factory_ambience"] = One(FactoryAmbience),
        // Chapter 5: the broadcast tower
        ["listener_click"] = Variants(2, s => ListenerClick(s)),
        ["listener_shriek"] = One(ListenerShriek),
        ["listener_death"] = One(ListenerDeath),
        ["pret_whistle"] = Variants(2, s => PretWhistle(s)),
        ["pret_wail"] = One(PretWail),
        ["pret_step"] = Variants(2, s => PretStep(s)),
        ["pret_reach"] = One(PretReach),
        ["pret_death"] = One(PretDeath),
        ["announcer_drone"] = One(AnnouncerDrone),
        ["announcer_voice"] = One(AnnouncerVoice),
        ["announcer_echo"] = One(AnnouncerEcho),
        ["announcer_intro"] = One(AnnouncerIntro),
        ["announcer_glitch"] = Variants(2, s => AnnouncerGlitch(s)),
        ["announcer_broadcast"] = One(AnnouncerBroadcast),
        ["announcer_death"] = One(AnnouncerDeath),
        ["sonic_charge"] = One(SonicCharge),
        ["sonic_blast"] = One(SonicBlast),
        ["sonic_fire"] = Variants(2, s => SonicFire(s)),
        ["static_burst"] = One(StaticBurst),
        ["broadcast_blare"] = One(BroadcastBlare),
        ["speaker_crackle"] = Variants(2, s => SpeakerCrackle(s)),
        ["speaker_off"] = One(SpeakerOff),
        ["tower_ambience"] = One(TowerAmbience),
        ["morning_ambience"] = One(MorningAmbience),
    };

    private static Func<float[]>[] One(Func<float[]> make) => new[] { make };

    /// <summary>Sounds that loop must start and end without a click.</summary>
    public static readonly HashSet<string> Loops = new() { "wall_tone", "ambience", "cart", "generator_loop", "hub_ambience", "ghost_hum", "rail_rumble", "subway_ambience", "krasue_hum", "khlong_bubbles", "canal_ambience", "kahang_wings", "pusom_hum", "factory_ambience", "announcer_drone", "tower_ambience", "morning_ambience" };

    private static Func<float[]>[] Variants(int count, Func<int, float[]> make) =>
        Enumerable.Range(0, count).Select(i => (Func<float[]>)(() => make(i + 1))).ToArray();

    // ------------------------------------------------------------- building blocks

    private static float[] Buf(float seconds) => new float[(int)(seconds * Rate)];

    private static float T(int i) => i / (float)Rate;

    private const float TwoPi = MathF.PI * 2f;

    /// <summary>State-variable filter; cutoff can change every sample.</summary>
    private sealed class Svf
    {
        private float _low, _band;
        public float High, Band, Low;

        public void Run(float input, float cutoff, float q = 0.7f)
        {
            var f = 2f * MathF.Sin(MathF.PI * MathF.Min(cutoff, Rate / 6f) / Rate);
            _low += f * _band;
            var high = input - _low - (1f / q) * _band;
            _band += f * high;
            Low = _low; Band = _band; High = high;
        }
    }

    private static void AddTone(float[] b, float start, float freq, float decay, float gain, float freqEnd = -1)
    {
        var s0 = (int)(start * Rate);
        var phase = 0f;
        for (var i = s0; i < b.Length; i++)
        {
            var t = T(i - s0);
            var f = freqEnd > 0 ? freq + (freqEnd - freq) * MathF.Min(1, t / (T(b.Length - s0) + 1e-6f)) : freq;
            phase += TwoPi * f / Rate;
            var env = MathF.Exp(-t * decay) * MathF.Min(1, t * 400);
            b[i] += MathF.Sin(phase) * env * gain;
        }
    }

    private static void AddNoiseBurst(float[] b, Random r, float start, float decay, float gain, float lowCut, float highCut)
    {
        var s0 = (int)(start * Rate);
        var hp = new Svf();
        var lp = new Svf();
        for (var i = s0; i < b.Length; i++)
        {
            var t = T(i - s0);
            var env = MathF.Exp(-t * decay) * MathF.Min(1, t * 2000);
            hp.Run((float)(r.NextDouble() * 2 - 1), lowCut);
            lp.Run(hp.High, highCut);
            b[i] += lp.Low * env * gain;
        }
    }

    private static float Saw(float phase) => 2f * (phase / TwoPi - MathF.Floor(phase / TwoPi + 0.5f));

    // ------------------------------------------------------------- footsteps

    private static float[] StepTile(int seed)
    {
        var r = new Random(10 + seed);
        var b = Buf(0.09f);
        AddNoiseBurst(b, r, 0, 70, 0.9f, 900, 6000);
        AddTone(b, 0, 140 + seed * 10, 60, 0.5f);
        return b;
    }

    private static float[] StepWood(int seed)
    {
        var r = new Random(20 + seed);
        var b = Buf(0.16f);
        AddTone(b, 0, 95 + seed * 8, 32, 0.9f);
        AddNoiseBurst(b, r, 0, 45, 0.5f, 150, 1400);
        AddTone(b, 0.01f, 420 + seed * 30, 50, 0.12f); // board creak
        return b;
    }

    private static float[] StepWater(int seed)
    {
        var r = new Random(30 + seed);
        var b = Buf(0.32f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            var env = MathF.Min(1, t * 60) * MathF.Exp(-t * 11);
            f.Run((float)(r.NextDouble() * 2 - 1), 500 + 2200 * MathF.Exp(-t * 8), 1.5f);
            b[i] = f.Band * env * 1.4f;
        }
        for (var k = 0; k < 4; k++) AddTone(b, 0.03f + (float)r.NextDouble() * 0.18f, 500 + r.Next(600), 70, 0.15f);
        return b;
    }

    private static float[] StepGlass(int seed)
    {
        var r = new Random(40 + seed);
        var b = Buf(0.26f);
        for (var k = 0; k < 9; k++)
            AddNoiseBurst(b, r, (float)r.NextDouble() * 0.15f, 220, 0.6f, 2500, 9000);
        for (var k = 0; k < 4; k++)
            AddTone(b, (float)r.NextDouble() * 0.12f, 3200 + r.Next(3000), 45, 0.18f);
        return b;
    }

    private static float[] StepMetal(int seed)
    {
        var b = Buf(0.4f);
        AddTone(b, 0, 110, 40, 0.6f);
        AddTone(b, 0, 410 + seed * 20, 11, 0.3f);
        AddTone(b, 0, 1130 + seed * 40, 14, 0.18f);
        AddTone(b, 0, 2380, 18, 0.1f);
        return b;
    }

    private static float[] Drag(int seed)
    {
        var r = new Random(50 + seed);
        var b = Buf(0.38f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            var env = MathF.Sin(MathF.PI * t / 0.38f);
            f.Run((float)(r.NextDouble() * 2 - 1), 350 + 150 * MathF.Sin(t * 40), 0.9f);
            b[i] = f.Low * env * 1.2f;
        }
        return b;
    }

    private static float[] Bump()
    {
        var r = new Random(60);
        var b = Buf(0.18f);
        AddTone(b, 0, 70, 30, 0.9f);
        AddNoiseBurst(b, r, 0, 60, 0.4f, 60, 600);
        return b;
    }

    private static float[] Tick()
    {
        var b = Buf(0.04f);
        AddTone(b, 0, 2000, 160, 0.4f);
        return b;
    }

    // ------------------------------------------------------------- weapons

    private static float[] PistolFire(int seed)
    {
        var r = new Random(70 + seed);
        var b = Buf(0.55f);
        AddNoiseBurst(b, r, 0, 28, 1.0f, 200, 7000);
        AddNoiseBurst(b, r, 0, 9, 0.35f, 60, 900); // room tail
        AddTone(b, 0, 75, 16, 0.9f, 45);
        AddTone(b, 0, 1800 + seed * 100, 90, 0.2f); // mechanical click
        return b;
    }

    private static float[] Swing(int seed)
    {
        var r = new Random(80 + seed);
        var b = Buf(0.26f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            var env = MathF.Pow(MathF.Sin(MathF.PI * t / 0.26f), 2);
            f.Run((float)(r.NextDouble() * 2 - 1), 600 + 2600 * t / 0.26f, 2.5f);
            b[i] = f.Band * env * 1.6f;
        }
        return b;
    }

    private static float[] Hit(int seed)
    {
        var r = new Random(90 + seed);
        var b = Buf(0.25f);
        AddTone(b, 0, 160 + seed * 15, 25, 0.8f, 70);
        AddNoiseBurst(b, r, 0, 35, 0.6f, 100, 1800);
        return b;
    }

    private static float[] Crit()
    {
        var r = new Random(95);
        var b = Buf(0.35f);
        AddNoiseBurst(b, r, 0, 60, 0.7f, 2000, 8000); // bone crack
        AddTone(b, 0, 180, 22, 0.8f, 60);
        AddTone(b, 0.02f, 900, 30, 0.2f, 500);
        return b;
    }

    private static float[] Backstab()
    {
        var r = new Random(97);
        var b = Buf(0.5f);
        AddTone(b, 0, 2600, 14, 0.35f);
        AddTone(b, 0, 3900, 18, 0.2f);
        AddNoiseBurst(b, r, 0.03f, 25, 0.6f, 100, 1400);
        AddTone(b, 0.03f, 130, 15, 0.7f, 60);
        return b;
    }

    private static float[] EnemyDeath(int seed)
    {
        var r = new Random(100 + seed);
        var b = Buf(1.1f);
        var f = new Svf();
        var phase = 0f;
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            var freq = 130 - 80 * t / 0.8f + 4 * MathF.Sin(t * 30);
            phase += TwoPi * MathF.Max(40, freq) / Rate;
            var env = t < 0.8f ? MathF.Min(1, t * 20) * (1 - t / 0.8f) : 0;
            f.Run(Saw(phase) + (float)(r.NextDouble() - 0.5) * 0.6f, 700, 1.2f);
            b[i] = f.Low * env * 0.9f;
        }
        AddTone(b, 0.8f, 60, 14, 0.9f);
        AddNoiseBurst(b, r, 0.8f, 20, 0.5f, 60, 500);
        return b;
    }

    private static float[] Ricochet(int seed)
    {
        var b = Buf(0.5f);
        var phase = 0f;
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            var freq = 3200 - 1800 * t / 0.5f + 120 * MathF.Sin(t * 70);
            phase += TwoPi * freq / Rate;
            b[i] = MathF.Sin(phase) * MathF.Exp(-t * 7) * MathF.Min(1, t * 500) * 0.4f;
        }
        AddNoiseBurst(b, new Random(110 + seed), 0, 80, 0.5f, 1500, 7000);
        return b;
    }

    private static float[] Dry()
    {
        var b = Buf(0.06f);
        AddTone(b, 0, 3000, 200, 0.5f);
        AddTone(b, 0, 900, 150, 0.3f);
        return b;
    }

    private static float[] ReloadStart()
    {
        var r = new Random(120);
        var b = Buf(0.6f);
        AddTone(b, 0, 1400, 120, 0.4f);
        AddNoiseBurst(b, r, 0, 90, 0.4f, 1000, 5000);
        AddNoiseBurst(b, r, 0.25f, 40, 0.25f, 400, 3000); // magazine slides out
        return b;
    }

    private static float[] ReloadDone()
    {
        var r = new Random(121);
        var b = Buf(0.45f);
        AddTone(b, 0, 900, 90, 0.5f);
        AddNoiseBurst(b, r, 0, 100, 0.5f, 800, 5000);
        AddTone(b, 0.2f, 1700, 110, 0.5f); // slide racked
        AddNoiseBurst(b, r, 0.2f, 120, 0.5f, 1500, 7000);
        return b;
    }

    private static float[] Switch()
    {
        var r = new Random(122);
        var b = Buf(0.22f);
        AddNoiseBurst(b, r, 0, 60, 0.4f, 300, 3000);
        AddTone(b, 0.1f, 1200, 100, 0.3f);
        return b;
    }

    // ------------------------------------------------------------- the Hollow

    private static float[] Voice(Random r, float seconds, Func<float, float> pitch, Func<float, float> env,
                                 float formant, float breath, float gain)
    {
        var b = Buf(seconds);
        var f1 = new Svf();
        var f2 = new Svf();
        var phase = 0f;
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            phase += TwoPi * pitch(t) / Rate;
            var src = Saw(phase) * 0.8f + (float)(r.NextDouble() * 2 - 1) * breath;
            f1.Run(src, formant, 3f);
            f2.Run(src, formant * 2.6f, 4f);
            b[i] = (f1.Band + f2.Band * 0.5f) * env(t) * gain;
        }
        return b;
    }

    private static float[] Groan(int seed)
    {
        var r = new Random(200 + seed);
        var basePitch = 62 + seed * 7;
        var len = 1.3f + seed * 0.15f;
        return Voice(r, len,
            t => basePitch + 6 * MathF.Sin(t * 5.5f) + 10 * MathF.Sin(t * 1.3f + seed),
            t => MathF.Min(1, t * 4) * MathF.Min(1, (len - t) * 3) * (0.7f + 0.3f * MathF.Sin(t * 9)),
            480 + seed * 40, 0.5f, 1.6f);
    }

    private static float[] Snarl(int seed)
    {
        var r = new Random(210 + seed);
        return Voice(r, 0.8f,
            t => 110 + seed * 12 + 25 * MathF.Sin(t * 23),
            t => MathF.Min(1, t * 15) * MathF.Min(1, (0.8f - t) * 6),
            850, 0.9f, 1.4f);
    }

    private static float[] Sniff()
    {
        var r = new Random(220);
        var b = Buf(0.9f);
        foreach (var start in new[] { 0f, 0.18f, 0.36f })
        {
            var f = new Svf();
            var s0 = (int)(start * Rate);
            for (var i = s0; i < s0 + (int)(0.12f * Rate) && i < b.Length; i++)
            {
                var t = T(i - s0);
                f.Run((float)(r.NextDouble() * 2 - 1), 2400, 2f);
                b[i] += f.Band * MathF.Sin(MathF.PI * t / 0.12f) * 1.4f;
            }
        }
        var growl = Voice(r, 0.4f, t => 85 - 10 * t, t => MathF.Sin(MathF.PI * t / 0.4f), 420, 0.5f, 1.0f);
        for (var i = 0; i < growl.Length; i++) b[(int)(0.5f * Rate) + i] += growl[i];
        return b;
    }

    private static float[] Shriek(int seed)
    {
        var r = new Random(230 + seed);
        return Voice(r, 1.1f,
            t => 280 + 700 * MathF.Min(1, t / 0.35f) + 60 * MathF.Sin(t * 41),
            t => MathF.Min(1, t * 12) * MathF.Min(1, (1.1f - t) * 3),
            1700 + seed * 150, 1.0f, 1.3f);
    }

    private static float[] Windup()
    {
        var r = new Random(240);
        var b = Buf(0.65f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            f.Run((float)(r.NextDouble() * 2 - 1), 700 + 2600 * t / 0.65f, 3f);
            b[i] = f.Band * MathF.Pow(t / 0.65f, 1.5f) * 1.8f; // rising inhale
        }
        var v = Voice(r, 0.65f, t => 70 + 90 * t, t => t / 0.65f, 600, 0.4f, 0.7f);
        for (var i = 0; i < b.Length; i++) b[i] += v[i];
        return b;
    }

    // ------------------------------------------------------------- player

    private static float[] Hurt(int seed)
    {
        var r = new Random(300 + seed);
        var b = Buf(0.45f);
        AddTone(b, 0, 90, 18, 1.0f, 50);
        AddNoiseBurst(b, r, 0, 30, 0.6f, 80, 1200);
        var grunt = Voice(r, 0.3f, t => 140 - 40 * t + seed * 10, t => MathF.Sin(MathF.PI * t / 0.3f), 700, 0.3f, 0.6f);
        for (var i = 0; i < grunt.Length; i++) b[(int)(0.04f * Rate) + i] += grunt[i];
        return b;
    }

    private static float[] Heartbeat()
    {
        var b = Buf(0.45f);
        AddTone(b, 0, 52, 22, 1.0f, 40);
        AddTone(b, 0.17f, 48, 26, 0.75f, 38);
        return b;
    }

    private static float[] Heal()
    {
        var b = Buf(0.9f);
        AddTone(b, 0, 523, 5, 0.25f);
        AddTone(b, 0.12f, 659, 5, 0.25f);
        AddTone(b, 0.24f, 784, 4, 0.25f);
        return b;
    }

    // ------------------------------------------------------------- navigation

    private static float[] SonarPing()
    {
        var b = Buf(0.3f);
        AddTone(b, 0, 1500, 14, 0.7f, 1350);
        return b;
    }

    private static float[] SonarEcho()
    {
        var b = Buf(0.11f);
        AddTone(b, 0, 1400, 40, 0.6f);
        return b;
    }

    private static float[] SonarEnemy()
    {
        // Wobbling, lower and rougher than a wall echo: "something alive".
        var b = Buf(0.22f);
        var phase = 0f;
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            phase += TwoPi * (520 + 80 * MathF.Sin(t * 120)) / Rate;
            var sq = MathF.Sign(MathF.Sin(phase)) * 0.4f + MathF.Sin(phase) * 0.4f;
            b[i] = sq * MathF.Exp(-t * 14) * MathF.Min(1, t * 400) * 0.6f;
        }
        return b;
    }

    private static float[] WallTone()
    {
        // Exactly 1 s with whole cycles everywhere, so it loops without a click.
        var b = Buf(1f);
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            var am = 0.8f + 0.2f * MathF.Sin(TwoPi * 4 * t);
            b[i] = (MathF.Sin(TwoPi * 180 * t) * 0.6f + MathF.Sin(TwoPi * 360 * t) * 0.2f) * am * 0.6f;
        }
        return b;
    }

    private static float[] ItemChime()
    {
        var b = Buf(0.6f);
        AddTone(b, 0, 1760, 7, 0.35f);
        AddTone(b, 0, 2640, 9, 0.2f);
        AddTone(b, 0.07f, 2093, 8, 0.25f);
        return b;
    }

    private static float[] Pickup()
    {
        var b = Buf(0.5f);
        AddTone(b, 0, 880, 10, 0.35f);
        AddTone(b, 0.08f, 1109, 10, 0.35f);
        AddTone(b, 0.16f, 1319, 8, 0.35f);
        return b;
    }

    // ------------------------------------------------------------- game flow

    private static float[] WaveStart()
    {
        var r = new Random(400);
        var b = Buf(2.6f);
        var f = new Svf();
        float p1 = 0, p2 = 0;
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            p1 += TwoPi * 55 / Rate;
            p2 += TwoPi * 58.3f / Rate; // dissonant beating
            var env = MathF.Min(1, t / 0.9f) * MathF.Min(1, (2.6f - t) / 0.8f);
            f.Run(Saw(p1) + Saw(p2) + (float)(r.NextDouble() - 0.5) * 0.2f, 300 + 500 * env, 1.2f);
            b[i] = f.Low * env * 0.7f;
        }
        return b;
    }

    private static float[] WaveClear()
    {
        var b = Buf(1.3f);
        AddTone(b, 0, 392, 3.5f, 0.3f);
        AddTone(b, 0.25f, 523, 3f, 0.3f);
        return b;
    }

    private static float[] Victory()
    {
        var b = Buf(2.8f);
        var notes = new[] { 523f, 659f, 784f, 1047f };
        for (var k = 0; k < notes.Length; k++) AddTone(b, k * 0.22f, notes[k], 2.2f, 0.25f);
        AddTone(b, 0.9f, 523, 1.2f, 0.15f);
        AddTone(b, 0.9f, 784, 1.2f, 0.15f);
        return b;
    }

    private static float[] Death()
    {
        var r = new Random(410);
        var b = Buf(3f);
        var f = new Svf();
        float p1 = 0, p2 = 0;
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            p1 += TwoPi * (220 * MathF.Exp(-t * 0.8f)) / Rate;
            p2 += TwoPi * (227 * MathF.Exp(-t * 0.85f)) / Rate;
            var env = MathF.Min(1, t * 10) * MathF.Max(0, 1 - t / 3f);
            f.Run(Saw(p1) + Saw(p2) + (float)(r.NextDouble() - 0.5) * 0.5f, 900, 1f);
            b[i] = f.Low * env * 0.6f;
        }
        return b;
    }

    private static float[] Ambience()
    {
        // 8 s of wind and distant rumble with a crossfaded seam.
        var r = new Random(500);
        const float seconds = 8f;
        var fade = (int)(0.5f * Rate);
        var raw = new float[(int)(seconds * Rate) + fade];
        var wind = new Svf();
        var rumble = new Svf();
        for (var i = 0; i < raw.Length; i++)
        {
            var t = T(i);
            var n = (float)(r.NextDouble() * 2 - 1);
            wind.Run(n, 500 + 350 * MathF.Sin(t * 0.7f) + 200 * MathF.Sin(t * 1.9f), 2f);
            rumble.Run(n, 70, 0.8f);
            var gust = 0.55f + 0.45f * MathF.Sin(t * 0.45f) * MathF.Sin(t * 1.1f);
            raw[i] = wind.Band * gust * 0.5f + rumble.Low * 1.2f;
        }
        var b = new float[(int)(seconds * Rate)];
        for (var i = 0; i < b.Length; i++)
        {
            b[i] = raw[i];
            if (i < fade)
            {
                var w = i / (float)fade;
                b[i] = raw[i] * w + raw[b.Length + i] * (1 - w);
            }
        }
        return b;
    }

    // ------------------------------------------------------------- output

    public static short[] ToPcm16(float[] samples, float peak = 0.9f)
    {
        var max = 1e-6f;
        foreach (var s in samples) max = MathF.Max(max, MathF.Abs(s));
        var scale = peak / max;
        var pcm = new short[samples.Length];
        for (var i = 0; i < samples.Length; i++)
            pcm[i] = (short)Math.Clamp(samples[i] * scale * 32767f, short.MinValue, short.MaxValue);
        return pcm;
    }

    /// <summary>Reads a WAV (PCM 8/16/24/32-bit or float, any channels: mixed down to mono, HRTF needs mono).</summary>
    public static (short[] Pcm, int Rate)? ReadWav(string path) =>
        Wav.Read(path, out _) is { } w ? (Wav.ToPcm16(w.Samples), w.Info.Rate) : null;
}
