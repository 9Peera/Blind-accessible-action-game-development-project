namespace SilentCity.Game;

/// <summary>Phase 3b placeholder sounds: the subway, its enemies, the new guns and the devices.</summary>
internal static partial class SoundSynth
{
    /// <summary>A loop that starts and ends without a click: generated a little long, then the tail is faded into the head.</summary>
    private static float[] Seamless(float seconds, Func<int, float> sample)
    {
        var fade = (int)(0.3f * Rate);
        var n = (int)(seconds * Rate);
        var raw = new float[n + fade];
        for (var i = 0; i < raw.Length; i++) raw[i] = sample(i);
        var b = new float[n];
        for (var i = 0; i < n; i++)
        {
            b[i] = raw[i];
            if (i < fade) { var w = i / (float)fade; b[i] = raw[i] * w + raw[n + i] * (1 - w); }
        }
        return b;
    }

    // ------------------------------------------------------------- guns

    private static float[] RifleFire(int seed)
    {
        var r = new Random(1000 + seed);
        var b = Buf(1.4f);
        AddNoiseBurst(b, r, 0, 30, 1.0f, 200, 9000);   // the crack
        AddTone(b, 0, 70, 7, 0.9f, 45);                // the boom
        AddNoiseBurst(b, r, 0.02f, 4, 0.25f, 100, 900); // the long tail in the tunnel
        AddTone(b, 0.5f, 1500, 80, 0.25f);             // the bolt
        AddNoiseBurst(b, r, 0.55f, 90, 0.25f, 1500, 6000);
        return b;
    }

    private static float[] SmgFire(int seed)
    {
        var r = new Random(1010 + seed);
        var b = Buf(0.18f);
        AddNoiseBurst(b, r, 0, 60, 0.8f, 400, 7000);
        AddTone(b, 0, 140 + seed * 10, 40, 0.5f, 90);
        return b;
    }

    // ------------------------------------------------------------- the stalker

    private static float[] StalkerBreath(int seed)
    {
        var r = new Random(1020 + seed);
        var b = Buf(1.3f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            // in… out, wet and slow
            var env = t < 0.55f ? MathF.Sin(MathF.PI * t / 0.55f) * 0.8f : t > 0.65f ? MathF.Sin(MathF.PI * (t - 0.65f) / 0.6f) : 0;
            f.Run((float)(r.NextDouble() * 2 - 1), t < 0.6f ? 900 : 650, 1.8f);
            b[i] = f.Band * env * 0.9f;
        }
        return b;
    }

    private static float[] StalkerInhale()
    {
        var r = new Random(1030);
        var b = Buf(0.9f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            f.Run((float)(r.NextDouble() * 2 - 1), 600 + 2400 * t / 0.9f, 4f);
            b[i] = f.Band * MathF.Pow(t / 0.9f, 2) * 2.2f;
        }
        return b;
    }

    private static float[] StalkerDeath()
    {
        var r = new Random(1040);
        return Voice(r, 0.9f, t => 120 - 60 * t, t => MathF.Min(1, t * 20) * (1 - t / 0.9f), 500, 1.0f, 1.1f);
    }

    // ------------------------------------------------------------- the giant

    private static float[] GiantGroan(int seed)
    {
        var r = new Random(1050 + seed);
        var len = 1.8f;
        return Voice(r, len, t => 42 + 5 * MathF.Sin(t * 3 + seed), t => MathF.Min(1, t * 3) * MathF.Min(1, (len - t) * 2), 300, 0.4f, 2.0f);
    }

    private static float[] GiantRoar()
    {
        var r = new Random(1060);
        var b = Voice(r, 1.4f, t => 55 + 40 * MathF.Min(1, t / 0.4f) + 8 * MathF.Sin(t * 30), t => MathF.Min(1, t * 6) * MathF.Min(1, (1.4f - t) * 2.5f), 380, 1.2f, 2.2f);
        AddNoiseBurst(b, r, 0, 2.5f, 0.25f, 60, 500);
        return b;
    }

    private static float[] GiantStep(int seed)
    {
        var r = new Random(1070 + seed);
        var b = Buf(0.5f);
        AddTone(b, 0, 48 + seed * 4, 9, 1.0f, 35);
        AddNoiseBurst(b, r, 0, 25, 0.5f, 40, 600);
        return b;
    }

    private static float[] GiantDeath()
    {
        var r = new Random(1080);
        var b = Voice(r, 2.0f, t => 70 - 30 * t / 2, t => MathF.Min(1, t * 8) * (1 - t / 2), 320, 0.8f, 2.0f);
        AddTone(b, 1.5f, 50, 6, 1.0f, 35);  // it hits the ground
        AddNoiseBurst(b, r, 1.5f, 10, 0.6f, 40, 800);
        return b;
    }

    // ------------------------------------------------------------- rats

    private static float[] RatSqueak(int seed)
    {
        var b = Buf(0.35f);
        for (var k = 0; k < 2 + seed % 2; k++)
        {
            var start = k * 0.09f;
            var s0 = (int)(start * Rate);
            var phase = 0f;
            for (var i = 0; i < (int)(0.07f * Rate) && s0 + i < b.Length; i++)
            {
                var t = T(i);
                phase += TwoPi * (3200 + seed * 300 + 900 * MathF.Sin(MathF.PI * t / 0.07f)) / Rate;
                b[s0 + i] += MathF.Sin(phase) * MathF.Sin(MathF.PI * t / 0.07f) * 0.3f;
            }
        }
        return b;
    }

    private static float[] RatPatter(int seed)
    {
        var r = new Random(1090 + seed);
        var b = Buf(0.25f);
        for (var k = 0; k < 5; k++) AddNoiseBurst(b, r, k * 0.045f, 300, 0.25f, 2500, 8000);
        return b;
    }

    private static float[] RatBite()
    {
        var r = new Random(1100);
        var b = Buf(0.2f);
        AddNoiseBurst(b, r, 0, 80, 0.6f, 1500, 6000);
        AddTone(b, 0.02f, 3800, 60, 0.3f);
        return b;
    }

    private static float[] RatDeath()
    {
        var b = Buf(0.25f);
        AddTone(b, 0, 4200, 18, 0.35f, 2400);
        return b;
    }

    // ------------------------------------------------------------- the tai hong ghost

    /// <summary>A cold breathy hum while it is there (loop).</summary>
    private static float[] GhostHum()
    {
        // Detuned tones whose cycles all fit the 2 s loop exactly: it beats and wavers, and loops without a seam.
        var b = Buf(2f);
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            var tremolo = 0.65f + 0.35f * MathF.Sin(TwoPi * 1.5f * t);
            b[i] = (MathF.Sin(TwoPi * 220f * t) * 0.3f + MathF.Sin(TwoPi * 221.5f * t) * 0.3f +
                    MathF.Sin(TwoPi * 331f * t) * 0.15f + MathF.Sin(TwoPi * 662.5f * t) * 0.06f) * tremolo;
        }
        return b;
    }

    private static float[] GhostWail()
    {
        var r = new Random(1120);
        var b = Voice(r, 1.6f, t => 420 + 260 * MathF.Sin(MathF.PI * t / 1.6f) + 25 * MathF.Sin(t * 37),
            t => MathF.Min(1, t * 4) * MathF.Min(1, (1.6f - t) * 2), 1300, 1.4f, 1.1f);
        var w = Whisper(r, 1.6f, 4, 0.5f);
        for (var i = 0; i < b.Length; i++) b[i] += w[i];
        return b;
    }

    private static float[] GhostVanish()
    {
        var r = new Random(1130);
        var b = Buf(0.9f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            f.Run((float)(r.NextDouble() * 2 - 1), 3000 - 2600 * t / 0.9f, 5f);
            b[i] = f.Band * (1 - t / 0.9f) * 0.9f; // a falling sigh
        }
        return b;
    }

    private static float[] GhostWindup()
    {
        var r = new Random(1140);
        return Voice(r, 0.55f, t => 300 + 500 * t / 0.55f, t => t / 0.55f, 1600, 1.6f, 1.0f);
    }

    private static float[] GhostDeath()
    {
        var r = new Random(1150);
        var b = Voice(r, 1.4f, t => 600 - 380 * t / 1.4f, t => MathF.Min(1, t * 10) * (1 - t / 1.4f), 1400, 1.0f, 1.0f);
        AddTone(b, 0.2f, 1760, 2.5f, 0.12f); // a bell, far away
        return b;
    }

    // ------------------------------------------------------------- the Tunnel King and the tracks

    /// <summary>The rails humming (loop): its gain and pitch rise as the king winds up.</summary>
    private static float[] RailRumble()
    {
        var r = new Random(1160);
        var f = new Svf();
        return Seamless(2f, i =>
        {
            var t = T(i);
            f.Run((float)(r.NextDouble() * 2 - 1), 90, 1.2f);
            var ring = MathF.Sin(TwoPi * 330 * t) * 0.05f + MathF.Sin(TwoPi * 497 * t) * 0.03f; // the rails sing
            return f.Low * 1.6f + ring * (0.6f + 0.4f * MathF.Sin(TwoPi * 3 * t));
        });
    }

    /// <summary>Under your own feet: the rails start to shake.</summary>
    private static float[] RailRumbleNear()
    {
        var r = new Random(1170);
        var b = Buf(2.2f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            f.Run((float)(r.NextDouble() * 2 - 1), 70 + 60 * t / 2.2f, 1.5f);
            var rattle = MathF.Sin(TwoPi * (18 + 14 * t) * t) > 0.6f ? 0.15f : 0;
            b[i] = (f.Low * 2.0f + rattle * (float)(r.NextDouble() - 0.5)) * (t / 2.2f);
        }
        return b;
    }

    private static float[] KingRoar()
    {
        var r = new Random(1180);
        var b = Voice(r, 2.0f, t => 38 + 25 * MathF.Min(1, t / 0.5f) + 5 * MathF.Sin(t * 26), t => MathF.Min(1, t * 5) * MathF.Min(1, (2 - t) * 2), 260, 1.5f, 2.6f);
        AddNoiseBurst(b, r, 0, 1.5f, 0.3f, 40, 400);
        AddTone(b, 0.1f, 466, 1.2f, 0.06f); // metal groaning with it
        return b;
    }

    /// <summary>A train horn, out of tune: it is coming down the track.</summary>
    private static float[] KingHorn()
    {
        var b = Buf(1.6f);
        foreach (var freq in new[] { 233f, 277f, 349f })
        {
            var phase = 0f;
            for (var i = 0; i < b.Length; i++)
            {
                var t = T(i);
                phase += TwoPi * (freq - 12 * t) / Rate;
                b[i] += Saw(phase) * 0.18f * MathF.Min(1, t * 10) * MathF.Min(1, (1.6f - t) * 4);
            }
        }
        return b;
    }

    private static float[] KingGroan()
    {
        var r = new Random(1190);
        return Voice(r, 1.6f, t => 36 + 4 * MathF.Sin(t * 4), t => MathF.Min(1, t * 4) * MathF.Min(1, (1.6f - t) * 2), 240, 0.6f, 2.4f);
    }

    private static float[] KingDeath()
    {
        var r = new Random(1200);
        var b = Voice(r, 2.6f, t => 50 - 20 * t / 2.6f, t => MathF.Min(1, t * 6) * (1 - t / 2.6f), 260, 1.0f, 2.4f);
        var horn = KingHorn();
        for (var i = 0; i < horn.Length && i + (int)(1.0f * Rate) < b.Length; i++) b[i + (int)(1.0f * Rate)] += horn[i] * 0.6f;
        return b;
    }

    private static float[] Stomp()
    {
        var r = new Random(1210);
        var b = Buf(0.9f);
        AddTone(b, 0, 40, 6, 1.0f, 28);
        AddNoiseBurst(b, r, 0, 12, 0.7f, 40, 1500);
        AddNoiseBurst(b, r, 0.08f, 20, 0.3f, 2000, 7000); // grit raining down
        return b;
    }

    // ------------------------------------------------------------- devices

    private static float[] DevicePlace()
    {
        var r = new Random(1220);
        var b = Buf(0.25f);
        AddNoiseBurst(b, r, 0, 80, 0.5f, 300, 3000);
        AddTone(b, 0.05f, 1800, 60, 0.25f);
        return b;
    }

    /// <summary>The lure: a cheerful two-tone beep that carries.</summary>
    private static float[] LureBeep()
    {
        var b = Buf(0.35f);
        AddTone(b, 0, 1046, 14, 0.45f);
        AddTone(b, 0.12f, 1568, 14, 0.45f);
        return b;
    }

    private static float[] BombTick()
    {
        var b = Buf(0.12f);
        AddTone(b, 0, 2400, 70, 0.5f);
        AddTone(b, 0, 600, 60, 0.3f);
        return b;
    }

    private static float[] Explosion()
    {
        var r = new Random(1230);
        var b = Buf(2.2f);
        AddNoiseBurst(b, r, 0, 4, 1.0f, 40, 6000);
        AddTone(b, 0, 55, 3, 1.0f, 30);
        AddNoiseBurst(b, r, 0.05f, 2, 0.35f, 2000, 8000); // debris
        return b;
    }

    // ------------------------------------------------------------- the subway (loop)

    /// <summary>Dripping water, a far-off rumble, air moving in the tunnels.</summary>
    private static float[] SubwayAmbience()
    {
        var r = new Random(1240);
        var f = new Svf();
        var b = Seamless(8f, i =>
        {
            var t = T(i);
            f.Run((float)(r.NextDouble() * 2 - 1), 120 + 40 * MathF.Sin(t * 0.7f), 0.9f);
            return f.Low * 0.5f + (float)(r.NextDouble() * 2 - 1) * 0.004f;
        });
        // drips
        foreach (var at in new[] { 0.7f, 2.3f, 3.1f, 4.9f, 6.2f, 7.1f })
            AddTone(b, at, 1400 + r.Next(900), 40, 0.2f, 2600);
        return b;
    }
}
