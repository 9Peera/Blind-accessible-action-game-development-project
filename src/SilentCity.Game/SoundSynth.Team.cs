namespace SilentCity.Game;

/// <summary>Phase 2 placeholder sounds: teammates going down and coming back, pins, chat and the radio.</summary>
internal static partial class SoundSynth
{
    private static float[] Downed()
    {
        var r = new Random(900);
        var b = Buf(1.1f);
        AddNoiseBurst(b, r, 0, 14, 0.8f, 60, 900);    // body hits the floor
        AddTone(b, 0, 70, 8, 0.9f, 45);
        AddTone(b, 0.15f, 220, 2.5f, 0.25f, 150);     // a long falling groan of a tone
        return b;
    }

    /// <summary>A downed teammate's call every few seconds: urgent, easy to place.</summary>
    private static float[] HelpCall()
    {
        var b = Buf(0.75f);
        AddTone(b, 0, 740, 9, 0.45f);
        AddTone(b, 0, 1480, 12, 0.12f);
        AddTone(b, 0.18f, 555, 9, 0.45f);
        AddTone(b, 0.36f, 740, 9, 0.45f);
        AddTone(b, 0.54f, 555, 9, 0.4f);
        return b;
    }

    private static float[] ReviveStart()
    {
        var b = Buf(0.5f);
        AddTone(b, 0, 330, 5, 0.4f, 660);
        AddTone(b, 0, 495, 6, 0.15f, 990);
        return b;
    }

    private static float[] ReviveStop()
    {
        var b = Buf(0.35f);
        AddTone(b, 0, 520, 9, 0.4f, 260);
        return b;
    }

    private static float[] ReviveDone()
    {
        var b = Buf(1.0f);
        AddTone(b, 0, 523, 4, 0.3f);
        AddTone(b, 0.08f, 659, 4, 0.3f);
        AddTone(b, 0.16f, 784, 4, 0.3f);
        AddTone(b, 0.24f, 1046, 4, 0.25f);
        return b;
    }

    private static float[] PinDrop()
    {
        var r = new Random(910);
        var b = Buf(0.6f);
        AddNoiseBurst(b, r, 0, 120, 0.5f, 2000, 8000);  // click of the marker
        AddTone(b, 0.01f, 1760, 9, 0.35f);
        AddTone(b, 0.01f, 2640, 12, 0.15f);
        return b;
    }

    /// <summary>The pin keeps chiming where it was dropped.</summary>
    private static float[] PinChime()
    {
        var b = Buf(0.45f);
        var phase = 0f;
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            phase += TwoPi * 1175 / Rate;
            var tremolo = 0.75f + 0.25f * MathF.Sin(t * TwoPi * 14);
            b[i] = MathF.Sin(phase) * MathF.Exp(-t * 8) * MathF.Min(1, t * 400) * tremolo * 0.4f;
        }
        return b;
    }

    private static float[] ChatBlip()
    {
        var b = Buf(0.25f);
        AddTone(b, 0, 1318, 25, 0.3f);
        AddTone(b, 0.08f, 1760, 25, 0.3f);
        return b;
    }

    private static float[] RadioOn()
    {
        var r = new Random(920);
        var b = Buf(0.15f);
        AddNoiseBurst(b, r, 0, 40, 0.35f, 800, 4000);
        AddTone(b, 0, 1200, 40, 0.2f);
        return b;
    }

    private static float[] RadioOff()
    {
        var r = new Random(921);
        var b = Buf(0.2f);
        AddNoiseBurst(b, r, 0, 25, 0.35f, 800, 4000);
        AddTone(b, 0.02f, 900, 40, 0.2f);
        return b;
    }

    private static float[] PlayerJoin()
    {
        var b = Buf(0.4f);
        AddTone(b, 0, 587, 10, 0.35f);
        AddTone(b, 0.12f, 880, 9, 0.35f);
        return b;
    }

    private static float[] PlayerLeave()
    {
        var b = Buf(0.4f);
        AddTone(b, 0, 880, 10, 0.35f);
        AddTone(b, 0.12f, 587, 9, 0.35f);
        return b;
    }

    private static float[] ReadyBlip()
    {
        var b = Buf(0.2f);
        AddTone(b, 0, 1046, 18, 0.35f);
        return b;
    }

    /// <summary>Gear rustling with a teammate's steps.</summary>
    private static float[] Cloth(int seed)
    {
        var r = new Random(930 + seed);
        var b = Buf(0.16f);
        var f = new Svf();
        for (var i = 0; i < b.Length; i++)
        {
            var t = T(i);
            var env = MathF.Sin(MathF.PI * t / 0.16f);
            f.Run((float)(r.NextDouble() * 2 - 1), 2500 + seed * 300, 1.2f);
            b[i] = f.Band * env * env * 0.5f;
        }
        AddTone(b, 0.03f, 2200 + seed * 150, 60, 0.05f); // a buckle
        return b;
    }

    // ------------------------------------------------------------- the open city

    /// <summary>Crossing into another part of the city: a soft wooden knock.</summary>
    private static float[] ZoneTick()
    {
        var b = Buf(0.25f);
        AddTone(b, 0, 392, 18, 0.3f);
        AddTone(b, 0.07f, 294, 18, 0.25f);
        return b;
    }

    /// <summary>Into the shelter: a warm major chord, like a door closing behind you.</summary>
    private static float[] ZoneSafe()
    {
        var b = Buf(1.2f);
        AddTone(b, 0, 262, 3, 0.25f);
        AddTone(b, 0.05f, 330, 3, 0.2f);
        AddTone(b, 0.1f, 392, 3, 0.2f);
        return b;
    }

    /// <summary>Into the arena: a gong.</summary>
    private static float[] ZoneArena()
    {
        var r = new Random(940);
        var b = Buf(1.6f);
        AddTone(b, 0, 110, 2.2f, 0.6f);
        AddTone(b, 0, 167, 2.8f, 0.35f);
        AddTone(b, 0, 296, 3.5f, 0.2f);
        AddNoiseBurst(b, r, 0, 60, 0.3f, 300, 3000);
        return b;
    }

    private static float[] Respawn()
    {
        var b = Buf(0.9f);
        AddTone(b, 0, 220, 4, 0.3f, 440);
        AddTone(b, 0.15f, 660, 5, 0.2f);
        return b;
    }

    private static float[] ArenaKoSound()
    {
        var r = new Random(941);
        var b = Buf(1.0f);
        AddNoiseBurst(b, r, 0, 18, 0.7f, 80, 1200);
        AddTone(b, 0, 98, 6, 0.8f, 60);
        AddTone(b, 0.1f, 880, 6, 0.25f);   // a bell for the score
        AddTone(b, 0.1f, 1320, 7, 0.15f);
        return b;
    }

    /// <summary>The people in the shelter: a soft wooden tap (each at its own pitch).</summary>
    private static float[] SpotChime()
    {
        var r = new Random(942);
        var b = Buf(0.3f);
        AddTone(b, 0, 660, 22, 0.35f);
        AddTone(b, 0, 1320, 30, 0.1f);
        AddNoiseBurst(b, r, 0, 120, 0.15f, 1000, 5000);
        return b;
    }

    private static float[] ContractDone()
    {
        var b = Buf(1.2f);
        AddTone(b, 0, 523, 4, 0.3f);
        AddTone(b, 0.1f, 659, 4, 0.3f);
        AddTone(b, 0.2f, 784, 4, 0.3f);
        AddTone(b, 0.35f, 1046, 3, 0.35f);
        AddTone(b, 0.35f, 1568, 4, 0.12f);
        return b;
    }
}
