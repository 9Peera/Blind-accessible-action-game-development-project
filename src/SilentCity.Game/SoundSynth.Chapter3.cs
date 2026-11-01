namespace SilentCity.Game;

/// <summary>Phase 3c placeholder sounds: the floating market, its spirits, the flamethrower and the charms.</summary>
internal static partial class SoundSynth
{
    private static float Noise(Random r) => (float)(r.NextDouble() * 2 - 1);

    /// <summary>A few bubbles rising from under the water: short upward chirps.</summary>
    private static void AddBubbles(float[] b, Random r, float from, float to, int count, float gain, float low = 300, float high = 900)
    {
        for (var k = 0; k < count; k++)
        {
            var at = from + (float)r.NextDouble() * (to - from);
            var f = low + (float)r.NextDouble() * (high - low);
            var start = (int)(at * Rate);
            var len = (int)(0.06f * Rate);
            var phase = 0f;
            for (var i = 0; i < len && start + i < b.Length; i++)
            {
                var t = i / (float)Rate;
                phase += TwoPi * f * (1 + 6 * t) / Rate; // a bubble's pitch rises as it closes
                b[start + i] += MathF.Sin(phase) * MathF.Exp(-t * 55) * gain;
            }
        }
    }

    /// <summary>
    /// Rotates an exactly periodic loop so it starts on its loudest sample, where the wave is flat:
    /// the step from the last sample back to the first is then as small as it gets.
    /// </summary>
    private static float[] StartAtPeak(float[] b)
    {
        var at = 0;
        for (var i = 1; i < b.Length; i++) if (MathF.Abs(b[i]) > MathF.Abs(b[at])) at = i;
        var o = new float[b.Length];
        for (var i = 0; i < b.Length; i++) o[i] = b[(at + i) % b.Length];
        return o;
    }

    // ------------------------------------------------------------- prai (water spirit)

    private static float[] PraiBubbles(int seed)
    {
        var r = new Random(3000 + seed);
        var b = Buf(1.2f);
        AddBubbles(b, r, 0, 1.1f, 9, 0.35f, 220, 600);
        return b;
    }

    private static float[] PraiHiss(int seed)
    {
        var r = new Random(3010 + seed);
        var b = Buf(0.9f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            f.Run(Noise(r), 2600 + 900 * MathF.Sin(t * 30), 3f);
            b[i] = f.Band * MathF.Min(1, t * 12) * MathF.Max(0, 1 - t / 0.9f) * 1.4f;
        }
        var v = Voice(r, 0.9f, t => 150 - 40 * t, t => MathF.Min(1, t * 8) * (1 - t / 0.9f), 700, 1.6f, 0.5f);
        for (var i = 0; i < b.Length; i++) b[i] += v[i];
        return b;
    }

    private static float[] PraiSurface()
    {
        // water breaking: a splash, a gasp of air, then a drawn-out wet moan
        var r = new Random(3020);
        var b = Buf(1.8f);
        AddNoiseBurst(b, r, 0, 9, 0.9f, 300, 5000);
        AddBubbles(b, r, 0, 0.3f, 8, 0.4f, 300, 900);
        var v = Voice(r, 1.5f, t => 260 - 90 * t + 20 * MathF.Sin(t * 41), t => MathF.Min(1, t * 3) * MathF.Max(0, 1 - t / 1.5f), 900, 1.2f, 0.8f);
        for (var i = 0; i < v.Length && i + (int)(0.25f * Rate) < b.Length; i++) b[i + (int)(0.25f * Rate)] += v[i];
        return b;
    }

    private static float[] PraiDive()
    {
        var r = new Random(3030);
        var b = Buf(1.2f);
        AddNoiseBurst(b, r, 0, 7, 0.7f, 200, 2500);
        AddTone(b, 0.02f, 180, 9, 0.5f, 60); // the gulp of water closing
        AddBubbles(b, r, 0.15f, 1.1f, 7, 0.25f, 200, 500);
        return b;
    }

    private static float[] PraiDeath()
    {
        var r = new Random(3040);
        var b = Voice(r, 1.6f, t => 300 - 180 * t, t => MathF.Min(1, t * 10) * MathF.Max(0, 1 - t / 1.6f), 800, 1.3f, 0.9f);
        AddBubbles(b, r, 0.3f, 1.5f, 14, 0.3f, 200, 700);
        return b;
    }

    // ------------------------------------------------------------- krasue (floating head)

    private static float[] KrasueHum()
    {
        // A wet, high warble that floats above head height; every cycle fits the 2 s loop.
        var b = Buf(2f);
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            var wobble = 0.6f + 0.4f * MathF.Sin(TwoPi * 3f * t);
            b[i] = (MathF.Sin(TwoPi * 520f * t + 2f * MathF.Sin(TwoPi * 6f * t)) * 0.25f +
                    MathF.Sin(TwoPi * 783.5f * t) * 0.1f + MathF.Sin(TwoPi * 1040f * t) * 0.05f) * wobble;
        }
        return StartAtPeak(b);
    }

    private static float[] KrasueCackle(int seed)
    {
        var r = new Random(3100 + seed);
        var b = Buf(1.3f);
        var n = 5 + seed;
        for (var k = 0; k < n; k++)
        {
            var at = 0.05f + k * 0.2f;
            var v = Voice(r, 0.15f, t => 620 + 140 * seed - 300 * t, t => MathF.Sin(MathF.PI * t / 0.15f), 1800, 0.6f, 0.7f);
            var start = (int)(at * Rate);
            for (var i = 0; i < v.Length && start + i < b.Length; i++) b[start + i] += v[i];
        }
        return b;
    }

    private static float[] KrasueShriek()
    {
        var r = new Random(3110);
        return Voice(r, 1.1f, t => 900 + 500 * MathF.Sin(MathF.PI * t / 1.1f) + 40 * MathF.Sin(t * 70),
            t => MathF.Min(1, t * 20) * MathF.Max(0, 1 - t / 1.1f), 2400, 0.9f, 1.0f);
    }

    private static float[] KrasueDeath()
    {
        var r = new Random(3120);
        var b = Voice(r, 1.4f, t => 1000 - 700 * t, t => MathF.Min(1, t * 15) * MathF.Max(0, 1 - t / 1.4f), 2000, 1f, 0.9f);
        AddNoiseBurst(b, r, 1.0f, 12, 0.4f, 100, 1500); // it drops to the ground
        return b;
    }

    // ------------------------------------------------------------- mimic

    private static float[] MimicReveal()
    {
        // The borrowed voice slides down into something that was never human.
        var r = new Random(3200);
        var b = Voice(r, 1.4f, t => t < 0.4f ? 300 : 300 - 230 * MathF.Min(1, (t - 0.4f) * 1.5f) + 30 * MathF.Sin(t * 90),
            t => MathF.Min(1, t * 10) * MathF.Max(0, 1 - t / 1.4f), 900, 1.4f, 1.0f);
        AddNoiseBurst(b, r, 0.4f, 6, 0.4f, 80, 900);
        return b;
    }

    // ------------------------------------------------------------- Nang Khlong

    private static float[] KhlongBubbles()
    {
        var r = new Random(3300);
        var f = new Svf();
        var b = Seamless(4f, i =>
        {
            f.Run(Noise(r), 140, 1.2f);
            return f.Low * 0.6f;
        });
        AddBubbles(b, r, 0.05f, 3.6f, 22, 0.35f, 160, 480);
        return b;
    }

    private static float[] KhlongScream()
    {
        var r = new Random(3310);
        var b = Voice(r, 2.0f, t => 340 + 300 * MathF.Sin(MathF.PI * t / 2f) + 30 * MathF.Sin(t * 50),
            t => MathF.Min(1, t * 5) * MathF.Max(0, 1 - t / 2f), 1400, 1.3f, 1.1f);
        AddNoiseBurst(b, r, 0, 5, 0.5f, 300, 4000); // water pouring off her
        return b;
    }

    private static float[] KhlongGrab()
    {
        var r = new Random(3320);
        var b = Buf(1.2f);
        AddNoiseBurst(b, r, 0, 10, 1.0f, 200, 6000);
        AddTone(b, 0, 90, 8, 0.8f, 40);
        AddBubbles(b, r, 0.1f, 1.1f, 12, 0.35f, 200, 700);
        return b;
    }

    private static float[] KhlongMoan(int seed)
    {
        var r = new Random(3330 + seed);
        return Voice(r, 1.8f, t => 170 + 25 * seed + 30 * MathF.Sin(t * 4), t => MathF.Sin(MathF.PI * t / 1.8f), 650, 1.5f, 0.8f);
    }

    private static float[] KhlongDeath()
    {
        var r = new Random(3340);
        var b = Voice(r, 3.0f, t => 420 - 330 * t / 3f, t => MathF.Min(1, t * 6) * MathF.Max(0, 1 - t / 3f), 1100, 1.2f, 1.0f);
        AddNoiseBurst(b, r, 1.6f, 2, 0.5f, 100, 1800);
        AddBubbles(b, r, 1.5f, 2.9f, 25, 0.3f, 150, 500);
        return b;
    }

    // ------------------------------------------------------------- flamethrower, fire and charms

    private static float[] FlameFire(int seed)
    {
        // short so it can repeat while the trigger is held: a roar with a low whoosh
        var r = new Random(3400 + seed);
        var b = Buf(0.22f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            f.Run(Noise(r), 700 + 300 * seed, 0.8f);
            b[i] = (f.Low * 1.4f + f.Band * 0.6f) * MathF.Min(1, t * 60) * MathF.Min(1, (0.22f - t) * 25);
        }
        return b;
    }

    private static float[] FireCrackle(int seed)
    {
        var r = new Random(3420 + seed);
        var b = Buf(0.45f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++) { f.Run(Noise(r), 400, 0.7f); b[i] = f.Low * 0.35f; }
        for (var k = 0; k < 6; k++) AddNoiseBurst(b, r, (float)r.NextDouble() * 0.4f, 120, 0.35f, 1500, 7000);
        return b;
    }

    private static float[] SaiSinChime()
    {
        // a small temple bell: inharmonic partials, long ring
        var b = Buf(1.6f);
        AddTone(b, 0, 1320, 2.2f, 0.35f);
        AddTone(b, 0, 1320 * 2.76f, 4f, 0.15f);
        AddTone(b, 0, 1320 * 5.4f, 7f, 0.07f);
        return b;
    }

    private static float[] HolySplash()
    {
        var r = new Random(3440);
        var b = Buf(1.2f);
        AddNoiseBurst(b, r, 0, 11, 0.8f, 600, 7000);
        AddNoiseBurst(b, r, 0.05f, 18, 0.4f, 2000, 9000); // drops scattering
        // the hiss of the spirit burning
        var f = new Svf();
        for (var i = (int)(0.1f * Rate); i < b.Length; i++)
        {
            var t = T(i) - 0.1f;
            f.Run(Noise(r), 5000, 2f);
            b[i] += f.Band * MathF.Exp(-t * 3) * 0.4f;
        }
        AddTone(b, 0.05f, 2640, 3f, 0.12f);
        return b;
    }

    private static float[] CanalAmbience()
    {
        // lapping water on wooden posts, a far frog, wind in the reeds
        var r = new Random(3500);
        var f = new Svf();
        var g = new Svf();
        var b = Seamless(8f, i =>
        {
            var t = T(i);
            var n = Noise(r);
            f.Run(n, 260 + 120 * MathF.Sin(t * 1.3f), 0.8f);
            g.Run(n, 3500, 0.5f);
            var lap = 0.5f + 0.5f * MathF.Sin(t * 2.1f) * MathF.Sin(t * 0.9f);
            return f.Low * 0.45f * lap + g.High * 0.004f * (0.6f + 0.4f * MathF.Sin(t * 0.37f));
        });
        foreach (var at in new[] { 1.1f, 1.35f, 5.2f, 5.42f, 7.2f })
            AddTone(b, at, 180 + r.Next(40), 22, 0.15f, 140); // frog croaks
        AddBubbles(b, r, 0.2f, 7.6f, 8, 0.08f, 300, 800);
        return b;
    }
}
