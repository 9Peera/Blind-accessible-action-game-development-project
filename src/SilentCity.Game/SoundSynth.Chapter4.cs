namespace SilentCity.Game;

/// <summary>Phase 3d placeholder sounds: the industrial estate, the riveter, the kahang, Pu Som, the arc gun and the yard.</summary>
internal static partial class SoundSynth
{
    /// <summary>A struck piece of steel: a few inharmonic partials ringing down.</summary>
    private static void AddClang(float[] b, float start, float freq, float decay, float gain)
    {
        AddTone(b, start, freq, decay, gain * 0.5f);
        AddTone(b, start, freq * 2.32f, decay * 1.6f, gain * 0.3f);
        AddTone(b, start, freq * 3.91f, decay * 2.4f, gain * 0.18f);
        AddTone(b, start, freq * 5.6f, decay * 3.5f, gain * 0.1f);
    }

    /// <summary>A crackle of electricity: random clicks and buzz.</summary>
    private static void AddCrackle(float[] b, Random r, float start, float length, float gain, float density = 0.002f)
    {
        var s = (int)(start * Rate);
        var n = (int)(length * Rate);
        for (var i = 0; i < n && s + i < b.Length; i++)
        {
            var t = i / (float)Rate;
            var env = MathF.Sin(MathF.PI * t / length);
            if (r.NextDouble() < density) b[s + i] += (float)(r.NextDouble() * 2 - 1) * gain * env * 2;
            b[s + i] += MathF.Sign(MathF.Sin(TwoPi * 100 * t)) * 0.05f * gain * env;
        }
    }

    // ------------------------------------------------------------- the riveter

    private static float[] RiveterMutter(int seed)
    {
        var r = new Random(4000 + seed);
        return Voice(r, 1.2f, t => 110 + 15 * MathF.Sin(t * 9) + seed * 12, t => MathF.Sin(MathF.PI * t / 1.2f) * (0.6f + 0.4f * MathF.Sin(t * 23)), 600, 1.2f, 0.7f);
    }

    private static float[] RiveterAlert()
    {
        var r = new Random(4010);
        var b = Voice(r, 0.9f, t => 160 + 90 * MathF.Min(1, t * 4), t => MathF.Min(1, t * 15) * MathF.Max(0, 1 - t / 0.9f), 900, 1f, 1f);
        AddClang(b, 0.1f, 520, 9, 0.4f);
        return b;
    }

    private static float[] RiveterAim()
    {
        // the tell: two mechanical clacks and a rising whine as the gun charges
        var r = new Random(4020);
        var b = Buf(0.8f);
        AddNoiseBurst(b, r, 0.0f, 120, 0.8f, 1500, 7000);
        AddClang(b, 0.0f, 900, 40, 0.5f);
        AddNoiseBurst(b, r, 0.28f, 120, 0.8f, 1500, 7000);
        AddClang(b, 0.28f, 1000, 40, 0.5f);
        for (var i = (int)(0.3f * Rate); i < b.Length; i++)
        {
            var t = T(i) - 0.3f;
            b[i] += MathF.Sin(TwoPi * (600 + 1600 * t) * t) * 0.18f * (t / 0.5f);
        }
        return b;
    }

    private static float[] RiveterDeath()
    {
        var r = new Random(4030);
        var b = Voice(r, 1.1f, t => 140 - 70 * t, t => MathF.Min(1, t * 12) * MathF.Max(0, 1 - t / 1.1f), 700, 1.3f, 0.9f);
        AddClang(b, 0.7f, 380, 6, 0.5f); // the gun hits the floor
        return b;
    }

    private static float[] RivetFire()
    {
        var r = new Random(4040);
        var b = Buf(0.5f);
        AddNoiseBurst(b, r, 0, 70, 1.0f, 600, 8000);  // pneumatic bang
        AddTone(b, 0, 180, 30, 0.6f, 70);
        AddNoiseBurst(b, r, 0.02f, 18, 0.3f, 3000, 9000); // hiss of air
        return b;
    }

    private static float[] RivetWhiz()
    {
        // short so it can be played every few frames along the rivet's path: a whistling hiss
        var r = new Random(4050);
        var b = Buf(0.12f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            f.Run(Noise(r), 3200, 6f);
            b[i] = (f.Band * 0.6f + MathF.Sin(TwoPi * 2400 * t) * 0.25f) * MathF.Sin(MathF.PI * t / 0.12f);
        }
        return b;
    }

    private static float[] RivetWall(int seed)
    {
        var r = new Random(4060 + seed);
        var b = Buf(0.7f);
        AddNoiseBurst(b, r, 0, 90, 0.7f, 1000, 8000);
        AddClang(b, 0, 1400 + 300 * seed, 10, 0.6f);
        return b;
    }

    private static float[] RivetHit()
    {
        var r = new Random(4070);
        var b = Buf(0.4f);
        AddNoiseBurst(b, r, 0, 60, 1.0f, 200, 3000);
        AddTone(b, 0, 120, 25, 0.8f, 60);
        return b;
    }

    // ------------------------------------------------------------- the kahang

    private static float[] KahangWings()
    {
        // two big baskets beating the air: a whoomp-whoomp at 2.5 beats a second, exactly 4 beats in the loop
        var r = new Random(4100);
        var b = Buf(1.6f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            var phase = (t * 2.5f) % 1f;
            var env = phase < 0.35f ? MathF.Sin(MathF.PI * phase / 0.35f) : 0;
            f.Run(Noise(r), 260 + 300 * env, 0.9f);
            b[i] = f.Low * env * 1.6f + f.Band * env * 0.4f;
        }
        return b;
    }

    private static float[] KahangGrunt(int seed)
    {
        var r = new Random(4110 + seed);
        return Voice(r, 0.7f, t => 95 + 20 * seed + 10 * MathF.Sin(t * 30), t => MathF.Sin(MathF.PI * t / 0.7f), 500, 1.4f, 0.8f);
    }

    private static float[] KahangCry()
    {
        var r = new Random(4120);
        return Voice(r, 1.0f, t => 200 + 160 * MathF.Sin(MathF.PI * t), t => MathF.Min(1, t * 10) * MathF.Max(0, 1 - t), 1100, 1.1f, 1f);
    }

    private static float[] KahangDive()
    {
        // the warning: a whistle that falls (from high above, coming down at you)
        var b = Buf(1.0f);
        var phase = 0f;
        var r = new Random(4130);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            phase += TwoPi * (2200 - 1500 * t) / Rate;
            f.Run(Noise(r), 1800 - 900 * t, 2f);
            b[i] = (MathF.Sin(phase) * 0.35f + f.Band * 0.4f) * MathF.Min(1, t * 6) * (0.5f + 0.5f * t);
        }
        return b;
    }

    private static float[] KahangLand()
    {
        var r = new Random(4140);
        var b = Buf(0.8f);
        AddNoiseBurst(b, r, 0, 14, 1.0f, 80, 1500);   // a heavy thump, baskets scraping
        AddTone(b, 0, 70, 12, 0.8f, 45);
        AddNoiseBurst(b, r, 0.12f, 8, 0.3f, 1500, 5000);
        return b;
    }

    private static float[] KahangRise()
    {
        var r = new Random(4150);
        var b = Buf(0.9f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            var beat = MathF.Max(0, MathF.Sin(TwoPi * 4 * t));
            f.Run(Noise(r), 300 + 400 * t, 0.9f);
            b[i] = f.Low * beat * 1.8f * (1 - t / 0.9f * 0.5f);
        }
        return b;
    }

    private static float[] KahangDeath()
    {
        var r = new Random(4160);
        var b = Voice(r, 1.4f, t => 260 - 180 * t, t => MathF.Min(1, t * 10) * MathF.Max(0, 1 - t / 1.4f), 900, 1.2f, 1f);
        AddNoiseBurst(b, r, 0.9f, 10, 0.5f, 100, 2000);
        return b;
    }

    // ------------------------------------------------------------- Pu Som and the yard

    private static float[] PuSomHum()
    {
        // mains hum with harmonics, every cycle fits the 1 s loop
        var b = Buf(1f);
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            b[i] = MathF.Sin(TwoPi * 50 * t) * 0.3f + MathF.Sin(TwoPi * 100 * t) * 0.22f + MathF.Sin(TwoPi * 150 * t) * 0.12f +
                   MathF.Sin(TwoPi * 250 * t) * 0.06f * (0.6f + 0.4f * MathF.Sin(TwoPi * 3 * t));
        }
        return StartAtPeak(b);
    }

    private static float[] PuSomIntro()
    {
        var r = new Random(4200);
        var b = Voice(r, 2.4f, t => 70 + 20 * MathF.Sin(t * 2), t => MathF.Min(1, t * 2) * MathF.Max(0, 1 - t / 2.4f), 400, 1.6f, 1.1f);
        AddCrackle(b, r, 0.2f, 2f, 0.4f);
        return b;
    }

    private static float[] PuSomGroan(int seed)
    {
        var r = new Random(4210 + seed);
        return Voice(r, 1.6f, t => 60 + 10 * seed + 8 * MathF.Sin(t * 5), t => MathF.Sin(MathF.PI * t / 1.6f), 350, 1.8f, 0.9f);
    }

    private static float[] PuSomDeath()
    {
        var r = new Random(4220);
        var b = Voice(r, 3.2f, t => 90 - 50 * t / 3.2f, t => MathF.Min(1, t * 4) * MathF.Max(0, 1 - t / 3.2f), 380, 1.5f, 1f);
        AddCrackle(b, r, 0, 1.5f, 0.6f, 0.004f);
        return b;
    }

    private static float[] PuSomStep(int seed)
    {
        var r = new Random(4230 + seed);
        var b = Buf(0.5f);
        AddNoiseBurst(b, r, 0, 25, 0.8f, 60, 900);
        AddTone(b, 0, 55 + 6 * seed, 18, 0.7f);
        return b;
    }

    private static float[] PuSomSlam()
    {
        var r = new Random(4240);
        var b = Buf(1.2f);
        AddNoiseBurst(b, r, 0, 8, 1.0f, 40, 1200);
        AddTone(b, 0, 48, 5, 1f, 30);
        AddClang(b, 0.02f, 300, 5, 0.4f);
        return b;
    }

    private static float[] ArcCharge()
    {
        // the warning: a crackle that builds and rises for 1.4 s
        var r = new Random(4250);
        var b = Buf(1.4f);
        var phase = 0f;
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            phase += TwoPi * (120 + 500 * t) / Rate;
            var env = t / 1.4f;
            b[i] = MathF.Sign(MathF.Sin(phase)) * 0.12f * env;
            if (r.NextDouble() < 0.001 + 0.01 * env) b[i] += Noise(r) * 0.9f * env;
        }
        return b;
    }

    private static float[] ArcStrike()
    {
        var r = new Random(4260);
        var b = Buf(1.0f);
        AddNoiseBurst(b, r, 0, 20, 1.0f, 300, 10000);
        AddCrackle(b, r, 0, 0.6f, 0.8f, 0.01f);
        AddTone(b, 0, 90, 6, 0.7f, 40);
        return b;
    }

    private static float[] PowerDown()
    {
        var b = Buf(1.6f);
        var phase = 0f;
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            phase += TwoPi * (200 * MathF.Pow(1 - t / 1.6f, 2) + 20) / Rate;
            b[i] = (MathF.Sin(phase) * 0.4f + MathF.Sin(phase * 2) * 0.2f) * (1 - t / 1.6f);
        }
        return b;
    }

    private static float[] PylonHum()
    {
        // one buzzing pulse: where a live pylon stands
        var b = Buf(0.7f);
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            var env = MathF.Sin(MathF.PI * t / 0.7f);
            b[i] = (MathF.Sin(TwoPi * 100 * t) * 0.3f + MathF.Sign(MathF.Sin(TwoPi * 200 * t)) * 0.06f + MathF.Sin(TwoPi * 300 * t) * 0.1f) * env;
        }
        return b;
    }

    private static float[] PylonCut()
    {
        var r = new Random(4280);
        var b = Buf(0.4f);
        AddNoiseBurst(b, r, 0, 40, 0.6f, 2000, 9000);  // sparks from the cutters
        AddCrackle(b, r, 0, 0.3f, 0.5f, 0.01f);
        return b;
    }

    private static float[] PylonOff()
    {
        var r = new Random(4290);
        var b = PowerDown();
        AddClang(b, 0, 600, 4, 0.5f);
        AddNoiseBurst(b, r, 0, 30, 0.6f, 2000, 9000);
        return b;
    }

    private static float[] PylonOn()
    {
        var b = Buf(1.4f);
        var phase = 0f;
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            phase += TwoPi * (30 + 120 * (t / 1.4f)) / Rate;
            b[i] = (MathF.Sin(phase) * 0.4f + MathF.Sin(phase * 2) * 0.2f) * MathF.Min(1, t * 3);
        }
        return b;
    }

    // ------------------------------------------------------------- the arc gun, the mine, steam

    private static float[] ArcFire(int seed)
    {
        var r = new Random(4300 + seed);
        var b = Buf(0.6f);
        AddNoiseBurst(b, r, 0, 25, 0.9f, 1500, 10000);
        AddCrackle(b, r, 0, 0.4f, 0.8f, 0.012f);
        var phase = 0f;
        for (var i = 0; i < (int)(0.3f * Rate); i++)
        {
            var t = T(i);
            phase += TwoPi * (1800 - 2500 * t) / Rate;
            b[i] += MathF.Sin(phase) * 0.25f * (1 - t / 0.3f);
        }
        return b;
    }

    private static float[] ArcZap()
    {
        var r = new Random(4320);
        var b = Buf(0.3f);
        AddNoiseBurst(b, r, 0, 35, 0.7f, 2500, 10000);
        AddCrackle(b, r, 0, 0.25f, 0.6f, 0.015f);
        return b;
    }

    private static float[] MineArmed()
    {
        var b = Buf(0.5f);
        AddTone(b, 0, 1200, 20, 0.3f);
        AddTone(b, 0.15f, 1600, 20, 0.3f);
        AddTone(b, 0.3f, 2000, 20, 0.3f);
        return b;
    }

    private static float[] MineBeep()
    {
        var b = Buf(0.2f);
        AddTone(b, 0, 2000, 40, 0.25f);
        return b;
    }

    private static float[] MineShock()
    {
        var r = new Random(4340);
        var b = Buf(1.3f);
        AddNoiseBurst(b, r, 0, 10, 1.0f, 200, 10000);
        AddCrackle(b, r, 0, 1.0f, 0.9f, 0.012f);
        AddTone(b, 0, 80, 6, 0.8f, 40);
        return b;
    }

    private static float[] SteamWarn()
    {
        // pressure building: a hiss that rises for 1.5 s
        var r = new Random(4350);
        var b = Buf(1.5f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            f.Run(Noise(r), 1500 + 3000 * t / 1.5f, 3f);
            b[i] = f.Band * (0.1f + 0.7f * t / 1.5f);
        }
        return b;
    }

    private static float[] SteamBlast()
    {
        var r = new Random(4360);
        var b = Buf(1.5f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            f.Run(Noise(r), 2500, 0.6f);
            b[i] = (f.High * 0.4f + f.Band * 0.6f) * MathF.Min(1, t * 30) * MathF.Min(1, (1.5f - t) * 4) * 1.4f;
        }
        return b;
    }

    private static float[] FactoryAmbience()
    {
        // distant machinery: a low drone, a slow pump, and now and then steel knocking far away
        var r = new Random(4400);
        var f = new Svf();
        var b = Seamless(8f, i =>
        {
            var t = T(i);
            f.Run(Noise(r), 90, 0.8f);
            var pump = 0.6f + 0.4f * MathF.Sin(TwoPi * 0.5f * t);
            return f.Low * 0.5f * pump + MathF.Sin(TwoPi * 60 * t) * 0.02f;
        });
        foreach (var (at, freq) in new[] { (1.3f, 320f), (3.9f, 260f), (6.1f, 410f), (6.4f, 380f) })
            AddClang(b, at, freq, 3, 0.12f);
        return b;
    }
}
