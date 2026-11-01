namespace SilentCity.Game;

/// <summary>Phase 1 placeholder sounds: new weapons, enemies, the boss, doors, guidance and menus.</summary>
internal static partial class SoundSynth
{
    // ------------------------------------------------------------- weapons

    private static float[] SwingHeavy(int seed)
    {
        var r = new Random(600 + seed);
        var b = Buf(0.34f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            var env = MathF.Pow(MathF.Sin(MathF.PI * t / 0.34f), 2);
            f.Run((float)(r.NextDouble() * 2 - 1), 300 + 1300 * t / 0.34f, 2f);
            b[i] = f.Band * env * 1.8f;
        }
        return b;
    }

    private static float[] ShotgunFire(int seed)
    {
        var r = new Random(610 + seed);
        var b = Buf(1.0f);
        AddNoiseBurst(b, r, 0, 18, 1.0f, 120, 6000);
        AddNoiseBurst(b, r, 0, 5, 0.35f, 50, 700);
        AddTone(b, 0, 55, 9, 1.0f, 35);
        // pump: slide back and forward
        AddNoiseBurst(b, r, 0.48f, 120, 0.4f, 800, 5000);
        AddTone(b, 0.48f, 900, 90, 0.25f);
        AddNoiseBurst(b, r, 0.62f, 140, 0.45f, 900, 6000);
        AddTone(b, 0.62f, 1300, 100, 0.3f);
        return b;
    }

    private static float[] CrossbowFire(int seed)
    {
        var r = new Random(620 + seed);
        var b = Buf(0.45f);
        AddTone(b, 0, 196 + seed * 6, 14, 0.7f);
        AddTone(b, 0, 392 + seed * 12, 18, 0.35f);
        var f = new Svf();
        var phase = 0f;
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            phase += TwoPi * 98 / Rate;
            f.Run(Saw(phase), 900, 4f);
            b[i] += f.Band * MathF.Exp(-t * 16) * 0.5f;
        }
        AddNoiseBurst(b, r, 0.02f, 25, 0.25f, 2000, 7000); // the bolt flying off
        return b;
    }

    private static float[] Stun()
    {
        var r = new Random(630);
        var b = Buf(0.4f);
        AddTone(b, 0, 320, 14, 0.8f, 180);
        AddNoiseBurst(b, r, 0, 40, 0.5f, 100, 1600);
        AddTone(b, 0.05f, 1800, 12, 0.12f, 1500); // ringing
        return b;
    }

    // ------------------------------------------------------------- screamer, crawler

    private static float[] ScreamerIdle(int seed)
    {
        var r = new Random(700 + seed);
        return Voice(r, 0.9f, t => 330 + 50 * MathF.Sin(t * 17 + seed), t => MathF.Sin(MathF.PI * t / 0.9f), 1400, 0.7f, 1.0f);
    }

    private static float[] ScreamerCry(int seed)
    {
        var r = new Random(710 + seed);
        var b = Voice(r, 1.6f, t => 600 + 800 * MathF.Min(1, t / 0.3f) + 90 * MathF.Sin(t * 47),
            t => MathF.Min(1, t * 15) * MathF.Min(1, (1.6f - t) * 2.5f), 2400 + seed * 200, 1.1f, 1.4f);
        var b2 = Voice(r, 1.6f, t => 1250 + 1500 * MathF.Min(1, t / 0.3f), t => MathF.Min(1, t * 10) * MathF.Min(1, (1.6f - t) * 2.5f), 3600, 0.6f, 0.5f);
        for (var i = 0; i < b.Length; i++) b[i] += b2[i];
        return b;
    }

    private static float[] StepLight(int seed)
    {
        var r = new Random(720 + seed);
        var b = Buf(0.07f);
        AddNoiseBurst(b, r, 0, 90, 0.6f, 1500, 7000);
        AddTone(b, 0, 220 + seed * 20, 90, 0.25f);
        return b;
    }

    private static float[] CrawlerIdle(int seed)
    {
        var r = new Random(730 + seed);
        var b = Buf(1.2f);
        for (var k = 0; k < 9; k++)
            AddTone(b, (float)r.NextDouble() * 1.05f, 1700 + r.Next(900), 260, 0.35f);
        var breath = Voice(r, 1.2f, t => 90, t => 0.3f + 0.3f * MathF.Sin(t * 5), 500, 1.5f, 0.35f);
        for (var i = 0; i < b.Length; i++) b[i] += breath[i];
        return b;
    }

    private static float[] CrawlerHiss(int seed)
    {
        var r = new Random(740 + seed);
        var b = Buf(0.75f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            f.Run((float)(r.NextDouble() * 2 - 1), 4200 + 600 * MathF.Sin(t * 30), 3f);
            var rattle = 0.6f + 0.4f * MathF.Sign(MathF.Sin(TwoPi * 28 * t));
            b[i] = f.Band * MathF.Min(1, t * 30) * MathF.Min(1, (0.75f - t) * 5) * rattle * 1.6f;
        }
        return b;
    }

    private static float[] Claws(int seed)
    {
        var r = new Random(750 + seed);
        var b = Buf(0.28f);
        for (var k = 0; k < 4; k++) AddNoiseBurst(b, r, k * 0.06f + (float)r.NextDouble() * 0.02f, 160, 0.5f, 3500, 9500);
        return b;
    }

    private static float[] CrawlerLunge()
    {
        var r = new Random(760);
        var b = Buf(0.5f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            f.Run((float)(r.NextDouble() * 2 - 1), 2000 + 5000 * t / 0.4f, 3f);
            b[i] = f.Band * MathF.Pow(MathF.Min(1, t / 0.4f), 2) * (t < 0.42f ? 1 : MathF.Exp(-(t - 0.42f) * 40)) * 1.6f;
        }
        AddTone(b, 0.4f, 160, 30, 0.6f, 90); // snap
        return b;
    }

    // ------------------------------------------------------------- the pob

    private static float[] PobIdle(int seed)
    {
        var r = new Random(800 + seed);
        return Voice(r, 1.5f, t => 68 + 6 * MathF.Sin(t * 3 + seed),
            t => MathF.Min(1, t * 4) * MathF.Min(1, (1.5f - t) * 3) * (0.5f + 0.5f * MathF.Max(0, MathF.Sin(t * 6 * MathF.PI))),
            380, 0.8f, 1.6f);
    }

    private static float[] PobCackle(int seed)
    {
        var r = new Random(810 + seed);
        var b = Buf(1.4f);
        for (var k = 0; k < 6; k++)
        {
            var start = k * 0.19f;
            var pitch = 250 - k * 12 + seed * 8;
            var burst = Voice(r, 0.15f, t => pitch + 40 * MathF.Sin(t * 60), t => MathF.Sin(MathF.PI * t / 0.15f), 950, 0.6f, 1.2f);
            var s0 = (int)(start * Rate);
            for (var i = 0; i < burst.Length && s0 + i < b.Length; i++) b[s0 + i] += burst[i];
        }
        return b;
    }

    private static float[] PobGrowl(int seed)
    {
        var r = new Random(820 + seed);
        return Voice(r, 0.9f, t => 58 + 8 * MathF.Sin(t * 13), t => MathF.Min(1, t * 10) * MathF.Min(1, (0.9f - t) * 4), 320, 1.1f, 1.7f);
    }

    private static float[] PobEat(int seed)
    {
        var r = new Random(830 + seed);
        var b = Buf(0.7f);
        var f = new Svf();
        foreach (var start in new[] { 0f, 0.22f, 0.43f })
        {
            var s0 = (int)(start * Rate);
            for (var i = s0; i < s0 + (int)(0.16f * Rate) && i < b.Length; i++)
            {
                var t = T(i - s0);
                f.Run((float)(r.NextDouble() * 2 - 1), 500 + 900 * MathF.Sin(MathF.PI * t / 0.16f), 2.5f);
                b[i] += f.Band * MathF.Sin(MathF.PI * t / 0.16f) * 1.4f;
            }
            AddNoiseBurst(b, r, start + 0.05f, 140, 0.3f, 2500, 7000); // crunch
        }
        return b;
    }

    private static float[] StepHeavy(int seed)
    {
        var r = new Random(840 + seed);
        var b = Buf(0.25f);
        AddTone(b, 0, 60 + seed * 4, 22, 1.0f);
        AddNoiseBurst(b, r, 0, 35, 0.5f, 60, 900);
        return b;
    }

    private static float[] PobDeath()
    {
        var r = new Random(850);
        var b = Voice(r, 1.8f, t => 320 * MathF.Exp(-t * 1.0f) + 60, t => MathF.Min(1, t * 8) * MathF.Max(0, 1 - t / 1.8f), 800, 0.8f, 1.4f);
        AddTone(b, 1.3f, 55, 10, 0.8f);
        return b;
    }

    // ------------------------------------------------------------- the Shadow Nurse

    private static float[] Whisper(Random r, float seconds, float syllables, float gain)
    {
        var b = Buf(seconds);
        var f1 = new Svf();
        var f2 = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            var n = (float)(r.NextDouble() * 2 - 1);
            var formant = 1600 + 900 * MathF.Sin(t * syllables * 1.7f);
            f1.Run(n, formant, 6f);
            f2.Run(n, formant * 1.9f, 7f);
            var syl = MathF.Max(0, MathF.Sin(t * syllables * MathF.PI));
            b[i] = (f1.Band + f2.Band * 0.6f) * syl * MathF.Min(1, (seconds - t) * 4) * gain;
        }
        return b;
    }

    private static float[] NurseWhisper(int seed) => Whisper(new Random(900 + seed), 1.4f, 4.5f + seed, 2.2f);

    private static float[] NurseMoan()
    {
        var r = new Random(910);
        return Voice(r, 1.1f, t => 175 - 25 * t + 8 * MathF.Sin(t * 9), t => MathF.Sin(MathF.PI * t / 1.1f), 720, 0.5f, 1.2f);
    }

    private static float[] NurseScream()
    {
        var r = new Random(920);
        var b = Voice(r, 2.0f, t => 480 + 420 * MathF.Min(1, t / 0.4f) + 70 * MathF.Sin(t * 31),
            t => MathF.Min(1, t * 6) * MathF.Min(1, (2f - t) * 1.5f), 1900, 1.0f, 1.3f);
        AddNoiseBurst(b, r, 0, 2.5f, 0.25f, 1500, 6000);
        return b;
    }

    private static float[] CartClicks(float[] b, Random r, float start, float seconds, Func<float, float> rate, float gain)
    {
        var t = start;
        while (t < start + seconds)
        {
            AddTone(b, t, 2400 + r.Next(800), 220, gain);
            AddTone(b, t, 700 + r.Next(200), 160, gain * 0.6f);
            t += 1f / MathF.Max(1, rate(t - start));
        }
        return b;
    }

    private static float[] NurseWindup()
    {
        var r = new Random(930);
        var b = Buf(1.35f);
        CartClicks(b, r, 0, 1.3f, t => 6 + 22 * t / 1.3f, 0.35f);
        var w = Whisper(r, 1.35f, 9, 1.4f);
        for (var i = 0; i < b.Length; i++) b[i] += w[i] * (T(i) / 1.35f);
        return b;
    }

    private static float[] NurseCharge()
    {
        var r = new Random(940);
        var b = Buf(0.8f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            f.Run((float)(r.NextDouble() * 2 - 1), 400 + 2200 * t / 0.8f, 2f);
            b[i] = f.Band * MathF.Sin(MathF.PI * t / 0.8f) * 1.8f;
        }
        CartClicks(b, r, 0, 0.75f, _ => 30, 0.25f);
        return b;
    }

    private static float[] WallCrash()
    {
        var r = new Random(950);
        var b = Buf(1.0f);
        AddTone(b, 0, 65, 12, 1.0f, 40);
        AddNoiseBurst(b, r, 0, 14, 0.8f, 200, 8000);
        foreach (var f in new[] { 523f, 1187f, 1960f, 2810f }) AddTone(b, 0.01f, f, 6, 0.12f); // the cart's metal
        return b;
    }

    private static float[] NurseDeath()
    {
        var r = new Random(960);
        var b = Voice(r, 2.6f, t => 700 * MathF.Exp(-t * 0.9f) + 90, t => MathF.Min(1, t * 6) * MathF.Max(0, 1 - t / 2.6f), 1500, 0.9f, 1.2f);
        CartClicks(b, r, 0.3f, 2.2f, t => MathF.Max(1.2f, 8 - t * 3.4f), 0.3f); // wheels slowing to a stop
        return b;
    }

    /// <summary>2 s loop: four squeaks of a wobbly wheel over a rolling rumble.</summary>
    private static float[] Cart()
    {
        var r = new Random(970);
        const float seconds = 2f;
        var fade = (int)(0.25f * Rate);
        var raw = new float[(int)(seconds * Rate) + fade];
        var f = new Svf();
        for (var i = 0; i < raw.Length; i++)
        {
            f.Run((float)(r.NextDouble() * 2 - 1), 140, 0.8f);
            raw[i] = f.Low * 1.2f;
        }
        var b = new float[(int)(seconds * Rate)];
        for (var i = 0; i < b.Length; i++)
        {
            b[i] = raw[i];
            if (i < fade) { var w = i / (float)fade; b[i] = raw[i] * w + raw[b.Length + i] * (1 - w); }
        }
        for (var k = 0; k < 4; k++)
        {
            var s0 = (int)((0.05f + k * 0.5f) * Rate);
            var phase = 0f;
            for (var i = 0; i < (int)(0.22f * Rate); i++)
            {
                var t = T(i);
                phase += TwoPi * (1050 + 260 * MathF.Sin(MathF.PI * t / 0.22f) + 30 * MathF.Sin(t * 90)) / Rate;
                b[s0 + i] += MathF.Sin(phase) * MathF.Sin(MathF.PI * t / 0.22f) * 0.45f;
            }
        }
        return b;
    }

    // ------------------------------------------------------------- doors

    private static float[] DoorOpen(int seed)
    {
        var r = new Random(1000 + seed);
        var b = Buf(1.0f);
        var f = new Svf();
        var phase = 0f;
        var stick = 0f;
        for (var i = 0; i < (int)(0.85f * Rate); i++)
        {
            var t = T(i);
            if (r.NextDouble() < 0.004) stick = 1;
            stick *= 0.995f;
            phase += TwoPi * (130 + 70 * MathF.Sin(t * 3.5f + seed) + 40 * stick) / Rate;
            f.Run(Saw(phase), 700 + 400 * MathF.Sin(t * 2), 6f);
            b[i] = f.Band * MathF.Sin(MathF.PI * t / 0.85f) * (0.6f + 0.4f * stick) * 1.3f;
        }
        AddTone(b, 0, 1900, 120, 0.3f); // latch
        AddNoiseBurst(b, r, 0, 140, 0.3f, 1000, 5000);
        return b;
    }

    private static float[] DoorLocked()
    {
        var r = new Random(1010);
        var b = Buf(0.45f);
        foreach (var start in new[] { 0f, 0.09f, 0.18f })
        {
            AddTone(b, start, 1600, 140, 0.4f);
            AddNoiseBurst(b, r, start, 150, 0.35f, 1200, 6000);
        }
        AddTone(b, 0.26f, 90, 30, 0.6f);
        return b;
    }

    private static float[] DoorUnlock()
    {
        var b = Buf(0.6f);
        AddTone(b, 0, 1500, 20, 0.35f);
        AddTone(b, 0.12f, 2000, 20, 0.35f);
        AddTone(b, 0.3f, 110, 25, 0.7f);
        AddTone(b, 0.3f, 1300, 110, 0.3f);
        return b;
    }

    private static float[] SonarDoor()
    {
        var b = Buf(0.14f);
        AddTone(b, 0, 640, 35, 0.6f);
        AddTone(b, 0, 1050, 45, 0.3f);
        return b;
    }

    // ------------------------------------------------------------- guidance and items

    private static float[] ObjectivePing()
    {
        var b = Buf(0.6f);
        AddTone(b, 0, 1320, 7, 0.4f);
        AddTone(b, 0, 1980, 8, 0.25f);
        AddTone(b, 0.12f, 1320, 8, 0.3f);
        return b;
    }

    private static float[] FindChime()
    {
        var b = Buf(0.9f);
        AddTone(b, 0, 1568, 5, 0.3f);
        AddTone(b, 0.09f, 2093, 5, 0.3f);
        AddTone(b, 0.18f, 2637, 5, 0.3f);
        AddTone(b, 0.18f, 3136, 6, 0.12f);
        return b;
    }

    private static float[] BagChime()
    {
        var b = Buf(0.7f);
        AddTone(b, 0, 110, 25, 0.6f);
        AddTone(b, 0.12f, 110, 25, 0.5f);
        AddTone(b, 0.25f, 660, 6, 0.3f);
        AddTone(b, 0.25f, 990, 7, 0.15f);
        return b;
    }

    private static float[] ItemRare()
    {
        var b = Buf(0.8f);
        AddTone(b, 0, 2093, 7, 0.3f);
        AddTone(b, 0.1f, 2637, 7, 0.3f);
        AddTone(b, 0.2f, 2093, 7, 0.2f);
        return b;
    }

    private static float[] ItemLegendary()
    {
        var b = Buf(1.4f);
        foreach (var (f, d) in new[] { (1047f, 0f), (1319f, 0.08f), (1568f, 0.16f), (2093f, 0.24f) })
        {
            AddTone(b, d, f, 2.5f, 0.2f);
            AddTone(b, d, f * 1.003f, 2.5f, 0.15f); // shimmer
        }
        return b;
    }

    private static float[] Beacon()
    {
        var b = Buf(0.3f);
        var phase = 0f;
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            phase += TwoPi * (880 + 12 * MathF.Sin(t * 40)) / Rate;
            b[i] = MathF.Sin(phase) * MathF.Exp(-t * 11) * MathF.Min(1, t * 300) * 0.6f;
        }
        return b;
    }

    private static float[] SurvivorCall()
    {
        var r = new Random(1100);
        var b = Buf(1.2f);
        foreach (var start in new[] { 0f, 0.6f })
        {
            // "hey": a vowel glide, rendered with two formants and blended
            var e = Voice(r, 0.42f, t => 150 - 30 * t, t => MathF.Sin(MathF.PI * t / 0.42f), 550, 0.3f, 1.1f);
            var y = Voice(r, 0.42f, t => 150 - 30 * t, t => MathF.Sin(MathF.PI * t / 0.42f), 1500, 0.3f, 0.8f);
            var s0 = (int)(start * Rate);
            for (var i = 0; i < e.Length && s0 + i < b.Length; i++)
            {
                var w = i / (float)e.Length;
                b[s0 + i] += e[i] * (1 - w) + y[i] * w;
            }
        }
        return b;
    }

    private static float[] GeneratorStart()
    {
        var r = new Random(1200);
        var b = Buf(2.6f);
        var f = new Svf();
        var phase = 0f;
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            var freq = 12 + 38 * MathF.Min(1, t / 2.2f) + (t < 0.6f ? 6 * MathF.Sin(t * 30) : 0);
            phase += TwoPi * freq / Rate;
            f.Run(Saw(phase) + (float)(r.NextDouble() - 0.5) * 0.5f, 400, 1f);
            b[i] = f.Low * MathF.Min(1, t * 3) * 1.4f;
        }
        return b;
    }

    /// <summary>1 s loop of a diesel generator (50 Hz: whole cycles, no click).</summary>
    private static float[] GeneratorLoop()
    {
        var b = Buf(1f);
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            var thump = 0.7f + 0.3f * MathF.Sin(TwoPi * 8 * t);
            b[i] = (MathF.Sin(TwoPi * 50 * t) * 0.5f + MathF.Sin(TwoPi * 100 * t) * 0.3f +
                    MathF.Sin(TwoPi * 150 * t) * 0.15f + MathF.Sin(TwoPi * 400 * t) * 0.05f) * thump;
        }
        return b;
    }

    private static float[] GeneratorDone()
    {
        var b = Buf(1.4f);
        AddTone(b, 0, 784, 3, 0.3f);
        AddTone(b, 0.2f, 1047, 3, 0.3f);
        AddTone(b, 0.4f, 1568, 2.5f, 0.3f);
        return b;
    }

    private static float[] StageComplete()
    {
        var b = Buf(0.8f);
        AddTone(b, 0, 660, 5, 0.35f);
        AddTone(b, 0.14f, 990, 4, 0.35f);
        return b;
    }

    private static float[] Progress()
    {
        var b = Buf(0.35f);
        AddTone(b, 0, 1047, 10, 0.4f);
        AddTone(b, 0.07f, 1568, 10, 0.3f);
        return b;
    }

    private static float[] Stim()
    {
        var r = new Random(1300);
        var b = Buf(1.0f);
        foreach (var s in new[] { 0f, 0.28f, 0.56f })
        {
            AddTone(b, s, 55, 26, 0.9f, 42);
            AddTone(b, s + 0.12f, 50, 30, 0.6f, 40);
        }
        AddNoiseBurst(b, r, 0, 4, 0.2f, 1500, 6000);
        return b;
    }

    private static float[] BatterySwap()
    {
        var b = Buf(0.6f);
        AddTone(b, 0, 2200, 150, 0.4f);
        var phase = 0f;
        for (var i = (int)(0.08f * Rate); i < b.Length; i++)
        {
            var t = T(i) - 0.08f;
            phase += TwoPi * (600 + 2400 * t) / Rate;
            b[i] += MathF.Sin(phase) * MathF.Exp(-t * 5) * 0.2f;
        }
        return b;
    }

    private static float[] TooHeavy()
    {
        var b = Buf(0.5f);
        AddTone(b, 0, 80, 20, 0.8f);
        AddTone(b, 0.05f, 400, 8, 0.25f, 200);
        return b;
    }

    // ------------------------------------------------------------- menus and the shelter

    private static float[] MenuMove()
    {
        var b = Buf(0.04f);
        AddTone(b, 0, 1500, 120, 0.35f);
        return b;
    }

    private static float[] MenuSelect()
    {
        var b = Buf(0.2f);
        AddTone(b, 0, 900, 30, 0.35f);
        AddTone(b, 0.06f, 1350, 30, 0.35f);
        return b;
    }

    private static float[] MenuBack()
    {
        var b = Buf(0.2f);
        AddTone(b, 0, 1350, 30, 0.35f);
        AddTone(b, 0.06f, 900, 30, 0.35f);
        return b;
    }

    private static float[] MenuEdge()
    {
        var b = Buf(0.08f);
        AddTone(b, 0, 300, 60, 0.4f);
        return b;
    }

    /// <summary>8 s loop: radio static and crackle, wind on the roof, a far-off hum.</summary>
    private static float[] HubAmbience()
    {
        var r = new Random(1400);
        const float seconds = 8f;
        var fade = (int)(0.5f * Rate);
        var raw = new float[(int)(seconds * Rate) + fade];
        var radio = new Svf();
        var wind = new Svf();
        for (var i = 0; i < raw.Length; i++)
        {
            var t = T(i);
            var n = (float)(r.NextDouble() * 2 - 1);
            radio.Run(n, 1900, 3f);
            wind.Run(n, 450 + 250 * MathF.Sin(t * 0.6f), 2f);
            var crackle = r.NextDouble() < 0.0006 ? (float)(r.NextDouble() * 2 - 1) * 3 : 0;
            raw[i] = radio.Band * 0.25f * (0.7f + 0.3f * MathF.Sin(t * 0.9f)) + wind.Band * 0.35f +
                     MathF.Sin(TwoPi * 60 * t) * 0.04f + crackle;
        }
        var b = new float[(int)(seconds * Rate)];
        for (var i = 0; i < b.Length; i++)
        {
            b[i] = raw[i];
            if (i < fade) { var w = i / (float)fade; b[i] = raw[i] * w + raw[b.Length + i] * (1 - w); }
        }
        return b;
    }

    // ------------------------------------------------------------- mouse aiming

    /// <summary>A short bright double blip: an enemy is in the line of fire.</summary>
    private static float[] LockOn()
    {
        var b = Buf(0.12f);
        AddTone(b, 0, 1760, 45, 0.35f);
        AddTone(b, 0.045f, 2349, 50, 0.3f);
        return b;
    }

    private static float[] CompassTick()
    {
        var r = new Random(1500);
        var b = Buf(0.03f);
        AddNoiseBurst(b, r, 0, 400, 0.4f, 2500, 8000);
        return b;
    }

    /// <summary>North: a woody double click, easy to tell from the other directions.</summary>
    private static float[] CompassNorth()
    {
        var b = Buf(0.12f);
        AddTone(b, 0, 1200, 90, 0.35f);
        AddTone(b, 0.05f, 1200, 90, 0.35f);
        return b;
    }

    private static float[] MouseGrab()
    {
        var b = Buf(0.18f);
        AddTone(b, 0, 600, 30, 0.3f, 1000);
        return b;
    }

    private static float[] MouseRelease()
    {
        var b = Buf(0.18f);
        AddTone(b, 0, 1000, 30, 0.3f, 600);
        return b;
    }
}
