namespace SilentCity.Game;

/// <summary>Phase 3e placeholder sounds: the broadcast tower, the listeners, the pret, the Announcer and the morning.</summary>
internal static partial class SoundSynth
{
    /// <summary>A PA voice: syllables of a talking voice squeezed through a small horn speaker.</summary>
    private static float[] PaVoice(int seed, float seconds, float pitch, float bright)
    {
        var r = new Random(seed);
        var b = Buf(seconds);
        var syll = (int)(seconds * 4.5f);
        for (var k = 0; k < syll; k++)
        {
            var at = 0.05f + k * (seconds - 0.2f) / syll;
            var len = 0.12f + (float)r.NextDouble() * 0.08f;
            var p0 = pitch * (0.9f + 0.25f * (float)r.NextDouble());
            var v = Voice(r, len, t => p0 - 20 * t, t => MathF.Sin(MathF.PI * t / len), 900 + 600 * (float)r.NextDouble(), 0.6f, 0.9f);
            var start = (int)(at * Rate);
            for (var i = 0; i < v.Length && start + i < b.Length; i++) b[start + i] += v[i];
        }
        // the horn: band-limited and a little overdriven
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            f.Run(b[i], 1600 * bright, 1.2f);
            b[i] = MathF.Tanh(f.Band * 3f) * 0.6f;
        }
        return b;
    }

    // ------------------------------------------------------------- the listeners

    private static float[] ListenerClick(int seed)
    {
        // tongue clicks: sharp, dry, in a little burst (they echolocate)
        var r = new Random(5000 + seed);
        var b = Buf(0.9f);
        var n = 3 + seed;
        for (var k = 0; k < n; k++)
        {
            var at = k * (0.11f + 0.03f * seed);
            AddNoiseBurst(b, r, at, 400, 0.9f, 2500, 9000);
            AddTone(b, at, 2100 + 300 * seed, 300, 0.3f);
        }
        return b;
    }

    private static float[] ListenerShriek()
    {
        var r = new Random(5010);
        var b = Voice(r, 0.8f, t => 700 + 600 * t, t => MathF.Min(1, t * 20) * MathF.Max(0, 1 - t / 0.8f), 2200, 0.9f, 1f);
        var c = ListenerClick(0);
        for (var i = 0; i < c.Length && i < b.Length; i++) b[i] += c[i] * 0.5f;
        return b;
    }

    private static float[] ListenerDeath()
    {
        var r = new Random(5020);
        var b = Voice(r, 1.0f, t => 400 - 250 * t, t => MathF.Min(1, t * 15) * MathF.Max(0, 1 - t), 1500, 1.0f, 0.9f);
        AddNoiseBurst(b, r, 0.2f, 30, 0.3f, 3000, 9000); // headphones' static, cut off
        return b;
    }

    // ------------------------------------------------------------- the pret

    private static float[] PretWhistle(int seed)
    {
        // a thin high whistle through a tiny mouth, from far above
        var b = Buf(1.4f);
        var phase = 0f;
        var r = new Random(5100 + seed);
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            phase += TwoPi * (2600 + 300 * seed + 120 * MathF.Sin(t * 9)) / Rate;
            b[i] = (MathF.Sin(phase) * 0.3f + Noise(r) * 0.03f) * MathF.Sin(MathF.PI * t / 1.4f);
        }
        return b;
    }

    private static float[] PretWail()
    {
        var r = new Random(5110);
        var b = Voice(r, 2.0f, t => 120 + 30 * MathF.Sin(t * 3), t => MathF.Min(1, t * 3) * MathF.Max(0, 1 - t / 2f), 500, 1.6f, 0.9f);
        var w = PretWhistle(1);
        for (var i = 0; i < w.Length && i < b.Length; i++) b[i] += w[i] * 0.7f;
        return b;
    }

    private static float[] PretStep(int seed)
    {
        var r = new Random(5120 + seed);
        var b = Buf(0.6f);
        AddNoiseBurst(b, r, 0, 18, 0.7f, 50, 700);
        AddTone(b, 0, 45 + 5 * seed, 14, 0.6f);
        return b;
    }

    private static float[] PretReach()
    {
        // the long arm swinging down: a heavy whoosh from high to low
        var r = new Random(5130);
        var b = Buf(1.0f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            f.Run(Noise(r), 1800 - 1400 * t, 1.5f);
            b[i] = f.Band * MathF.Sin(MathF.PI * t) * 1.2f;
        }
        return b;
    }

    private static float[] PretDeath()
    {
        var r = new Random(5140);
        var b = Voice(r, 2.6f, t => 140 - 80 * t / 2.6f, t => MathF.Min(1, t * 5) * MathF.Max(0, 1 - t / 2.6f), 450, 1.5f, 1f);
        AddNoiseBurst(b, r, 1.8f, 4, 0.6f, 40, 900); // it falls, a long way
        return b;
    }

    // ------------------------------------------------------------- the Announcer

    private static float[] AnnouncerDrone()
    {
        // a carrier hum with a slow wow; whole cycles in 2 s
        var b = Buf(2f);
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            b[i] = MathF.Sin(TwoPi * 80 * t + 0.8f * MathF.Sin(TwoPi * 1.5f * t)) * 0.3f + MathF.Sin(TwoPi * 160 * t) * 0.12f +
                   MathF.Sin(TwoPi * 1000 * t) * 0.03f * (0.5f + 0.5f * MathF.Sin(TwoPi * 4 * t));
        }
        return StartAtPeak(b);
    }

    private static float[] AnnouncerVoice() => PaVoice(5200, 1.6f, 150, 1.2f);

    private static float[] AnnouncerEcho()
    {
        // the same words, thinner and smeared: a copy, not the source
        var v = PaVoice(5200, 1.6f, 150, 0.7f);
        var b = Buf(2.0f);
        for (var i = 0; i < v.Length; i++)
        {
            b[i] += v[i] * 0.6f;
            var d = i + (int)(0.09f * Rate);
            if (d < b.Length) b[d] += v[i] * 0.35f;
        }
        var f = new Svf();
        for (var i = 0; i < b.Length; i++) { f.Run(b[i], 1100, 0.8f); b[i] = f.High * 0.9f; }
        return b;
    }

    private static float[] AnnouncerIntro()
    {
        var r = new Random(5210);
        var b = Buf(3.0f);
        AddNoiseBurst(b, r, 0, 3, 0.4f, 300, 6000);   // every speaker switching on
        AddTone(b, 0.1f, 1000, 1.2f, 0.25f);           // the old station chime
        AddTone(b, 0.5f, 800, 1.2f, 0.25f);
        AddTone(b, 0.9f, 1200, 1.2f, 0.25f);
        var v = PaVoice(5211, 1.5f, 140, 1.1f);
        for (var i = 0; i < v.Length && i + (int)(1.4f * Rate) < b.Length; i++) b[i + (int)(1.4f * Rate)] += v[i];
        return b;
    }

    private static float[] AnnouncerGlitch(int seed)
    {
        var r = new Random(5220 + seed);
        var v = PaVoice(5230 + seed, 0.9f, 120 + 40 * seed, 1f);
        // chopped up: stutters and drop-outs
        var b = Buf(0.9f);
        var src = 0;
        for (var i = 0; i < b.Length; i++)
        {
            if (i % 1800 == 0 && r.NextDouble() < 0.4) src = Math.Max(0, src - 1800);
            b[i] = (i / 900) % 5 == 4 ? Noise(r) * 0.2f : v[Math.Min(src, v.Length - 1)];
            src++;
        }
        return b;
    }

    private static float[] AnnouncerBroadcast()
    {
        var r = new Random(5240);
        var b = PaVoice(5241, 2.2f, 170, 1.4f);
        AddCrackle(b, r, 0, 2.2f, 0.4f, 0.004f);
        for (var i = 0; i < b.Length; i++) b[i] = MathF.Tanh(b[i] * 2.2f) * 0.8f;
        return b;
    }

    private static float[] AnnouncerDeath()
    {
        var r = new Random(5250);
        var v = PaVoice(5251, 2.0f, 150, 1f);
        var b = Buf(4.0f);
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            var slow = (int)(i * MathF.Max(0.2f, 1 - t / 3f));    // the tape slowing to a stop
            b[i] = (slow < v.Length ? v[slow] : 0) * MathF.Max(0, 1 - t / 3.2f) + Noise(r) * 0.15f * MathF.Max(0, 1 - MathF.Abs(t - 2.8f));
        }
        return b;
    }

    private static float[] SonicCharge()
    {
        // the warning: a pressure tone that swells and rises for 1.5 s
        var b = Buf(1.5f);
        var phase = 0f;
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            phase += TwoPi * (90 + 260 * t * t) / Rate;
            var env = t / 1.5f;
            b[i] = (MathF.Sin(phase) * 0.5f + MathF.Sin(phase * 3) * 0.15f) * env;
        }
        return b;
    }

    private static float[] SonicBlast()
    {
        var r = new Random(5260);
        var b = Buf(1.2f);
        AddTone(b, 0, 70, 4, 1.0f, 35);
        AddNoiseBurst(b, r, 0, 6, 0.9f, 80, 5000);
        for (var i = 0; i < b.Length; i++) b[i] = MathF.Tanh(b[i] * 1.8f);
        return b;
    }

    private static float[] SonicFire(int seed)
    {
        var r = new Random(5270 + seed);
        var b = Buf(0.8f);
        AddTone(b, 0, 220 + 20 * seed, 8, 0.7f, 60);
        AddTone(b, 0, 440 + 40 * seed, 12, 0.3f, 120);
        AddNoiseBurst(b, r, 0, 25, 0.4f, 200, 3000);
        return b;
    }

    private static float[] StaticBurst()
    {
        var r = new Random(5280);
        var b = Buf(0.7f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            f.Run(Noise(r), 3000, 0.7f);
            b[i] = (f.Band + f.High * 0.3f) * MathF.Min(1, t * 50) * MathF.Max(0, 1 - t / 0.7f) * 0.9f;
        }
        return b;
    }

    // ------------------------------------------------------------- PA speakers

    private static float[] BroadcastBlare()
    {
        // three seconds of the broadcast from a pole speaker: chime, then a distorted voice
        var r = new Random(5300);
        var b = Buf(3f);
        AddTone(b, 0, 1000, 2f, 0.3f);
        AddTone(b, 0.3f, 800, 2f, 0.3f);
        var v = PaVoice(5301, 2.3f, 160, 1.3f);
        for (var i = 0; i < v.Length && i + (int)(0.6f * Rate) < b.Length; i++) b[i + (int)(0.6f * Rate)] += v[i] * 1.2f;
        AddCrackle(b, r, 0, 3f, 0.2f, 0.002f);
        for (var i = 0; i < b.Length; i++) b[i] = MathF.Tanh(b[i] * 1.6f) * 0.85f;
        return b;
    }

    private static float[] SpeakerCrackle(int seed)
    {
        var r = new Random(5310 + seed);
        var b = Buf(0.5f);
        AddCrackle(b, r, 0, 0.5f, 0.5f, 0.006f);
        for (var i = 0; i < b.Length; i++) b[i] += MathF.Sin(TwoPi * 50 * T(i)) * 0.04f * MathF.Sin(MathF.PI * T(i) / 0.5f);
        return b;
    }

    private static float[] SpeakerOff()
    {
        // feedback squeal cut off by a pop
        var b = Buf(1.0f);
        var phase = 0f;
        var r = new Random(5320);
        for (var i = 0; i < (int)(0.6f * Rate); i++)
        {
            var t = T(i);
            phase += TwoPi * (1800 + 900 * t) / Rate;
            b[i] = MathF.Sin(phase) * 0.35f * MathF.Min(1, t * 8);
        }
        AddNoiseBurst(b, r, 0.6f, 60, 0.9f, 100, 4000);
        return b;
    }

    private static float[] TowerAmbience()
    {
        // wind around a tall building, cables tapping, a far carrier hum
        var r = new Random(5400);
        var f = new Svf();
        var b = Seamless(8f, i =>
        {
            var t = T(i);
            f.Run(Noise(r), 400 + 250 * MathF.Sin(t * 0.8f), 1.5f);
            return f.Band * 0.25f * (0.6f + 0.4f * MathF.Sin(t * 0.5f)) + MathF.Sin(TwoPi * 120 * t) * 0.012f;
        });
        foreach (var at in new[] { 0.9f, 1.2f, 3.6f, 5.1f, 5.3f, 7.0f })
            AddClang(b, at, 900 + r.Next(400), 20, 0.06f);
        return b;
    }

    private static float[] MorningAmbience()
    {
        // birds, a breeze, and once a temple bell far away
        var r = new Random(5500);
        var f = new Svf();
        var b = Seamless(8f, i =>
        {
            f.Run(Noise(r), 600, 0.7f);
            return f.Low * 0.12f;
        });
        for (var k = 0; k < 14; k++)
        {
            var at = 0.2f + (float)r.NextDouble() * 7.2f;
            var f0 = 2600 + r.Next(1800);
            var start = (int)(at * Rate);
            var len = (int)(0.09f * Rate);
            var phase = 0f;
            for (var i = 0; i < len && start + i < b.Length; i++)
            {
                var t = i / (float)Rate;
                phase += TwoPi * (f0 + 900 * MathF.Sin(t * 60)) / Rate;
                b[start + i] += MathF.Sin(phase) * 0.12f * MathF.Sin(MathF.PI * i / len);
            }
        }
        AddTone(b, 2.0f, 330, 0.6f, 0.15f);
        AddTone(b, 2.0f, 330 * 2.76f, 1.0f, 0.06f);
        return b;
    }
}
