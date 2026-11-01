using System.Text;

namespace SilentCity.Core;

/// <summary>What a WAV file holds.</summary>
public sealed record WavInfo(int Channels, int Rate, int Bits, bool Float, int Frames)
{
    public double Seconds => Rate > 0 ? Frames / (double)Rate : 0;
}

/// <summary>
/// Reading and writing WAV files without any library. Reads PCM 8, 16, 24 and 32-bit, 32/64-bit float,
/// and WAVE_FORMAT_EXTENSIBLE (what most recorders and editors write). Channels are mixed down to mono,
/// because every sound in the game is placed in 3D (HRTF needs mono).
/// </summary>
public static class Wav
{
    private const short FormatPcm = 1, FormatFloat = 3, FormatExtensible = unchecked((short)0xFFFE);

    /// <summary>Mono samples in -1..1 and the sample rate, or null (with the reason) when it can't be read.</summary>
    public static (float[] Samples, WavInfo Info)? Read(string path, out string? error)
    {
        error = null;
        try
        {
            using var br = new BinaryReader(File.OpenRead(path));
            return Read(br, out error);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or EndOfStreamException)
        {
            error = ex.Message;
            return null;
        }
    }

    public static (float[] Samples, WavInfo Info)? Read(BinaryReader br, out string? error)
    {
        error = null;
        if (br.BaseStream.Length < 12 || Encoding.ASCII.GetString(br.ReadBytes(4)) != "RIFF") { error = "not a RIFF file"; return null; }
        br.ReadInt32();
        if (Encoding.ASCII.GetString(br.ReadBytes(4)) != "WAVE") { error = "not a WAVE file"; return null; }

        int channels = 0, rate = 0, bits = 0;
        var isFloat = false;
        while (br.BaseStream.Position + 8 <= br.BaseStream.Length)
        {
            var id = Encoding.ASCII.GetString(br.ReadBytes(4));
            var size = br.ReadInt32();
            if (size < 0) { error = "broken chunk size"; return null; }
            var next = br.BaseStream.Position + size + (size & 1);
            if (id == "fmt ")
            {
                var format = br.ReadInt16();
                channels = br.ReadInt16();
                rate = br.ReadInt32();
                br.ReadInt32();
                br.ReadInt16();
                bits = br.ReadInt16();
                if (format == FormatExtensible && size >= 40)
                {
                    br.ReadInt16();           // extension size
                    br.ReadInt16();           // valid bits
                    br.ReadInt32();           // channel mask
                    format = br.ReadInt16();  // the first two bytes of the sub-format GUID are the real format
                }
                if (format == FormatFloat) isFloat = true;
                else if (format != FormatPcm) { error = $"compressed WAV (format {format}): save it as PCM or float"; return null; }
                if (channels < 1 || rate < 1000 || bits is not (8 or 16 or 24 or 32 or 64) || (isFloat && bits is not (32 or 64)))
                {
                    error = $"unsupported layout: {channels} channels, {rate} Hz, {bits} bit";
                    return null;
                }
            }
            else if (id == "data")
            {
                if (channels == 0) { error = "data before format"; return null; }
                var bytesPer = bits / 8;
                var available = (int)Math.Min(size, br.BaseStream.Length - br.BaseStream.Position);
                var frames = available / (bytesPer * channels);
                var samples = new float[frames];
                var raw = br.ReadBytes(frames * bytesPer * channels);
                var o = 0;
                for (var f = 0; f < frames; f++)
                {
                    var sum = 0.0;
                    for (var c = 0; c < channels; c++, o += bytesPer) sum += Sample(raw, o, bits, isFloat);
                    samples[f] = (float)(sum / channels);
                }
                return (samples, new WavInfo(channels, rate, bits, isFloat, frames));
            }
            br.BaseStream.Seek(next, SeekOrigin.Begin);
        }
        error = "no audio data";
        return null;
    }

    private static double Sample(byte[] b, int o, int bits, bool isFloat)
    {
        if (isFloat) return bits == 32 ? BitConverter.ToSingle(b, o) : BitConverter.ToDouble(b, o);
        return bits switch
        {
            8 => (b[o] - 128) / 128.0,
            16 => BitConverter.ToInt16(b, o) / 32768.0,
            24 => ((b[o] | (b[o + 1] << 8) | ((sbyte)b[o + 2] << 16))) / 8388608.0,
            _ => BitConverter.ToInt32(b, o) / 2147483648.0,
        };
    }

    /// <summary>Writes 16-bit PCM mono.</summary>
    public static void Write16(string path, float[] samples, int rate)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        using var bw = new BinaryWriter(File.Create(path));
        bw.Write("RIFF"u8.ToArray());
        bw.Write(36 + samples.Length * 2);
        bw.Write("WAVE"u8.ToArray());
        bw.Write("fmt "u8.ToArray());
        bw.Write(16);
        bw.Write((short)1);
        bw.Write((short)1);
        bw.Write(rate);
        bw.Write(rate * 2);
        bw.Write((short)2);
        bw.Write((short)16);
        bw.Write("data"u8.ToArray());
        bw.Write(samples.Length * 2);
        foreach (var s in samples) bw.Write((short)Math.Round(Math.Clamp(s, -1f, 1f) * 32767));
    }

    public static short[] ToPcm16(float[] samples)
    {
        var pcm = new short[samples.Length];
        for (var i = 0; i < samples.Length; i++) pcm[i] = (short)Math.Round(Math.Clamp(samples[i], -1f, 1f) * 32767);
        return pcm;
    }
}

/// <summary>
/// Preparing a recording for the game: resample, trim the silence, fade the edges, set the level, and
/// (for loops) blend the tail into the head so it loops without a click.
/// </summary>
public static class AudioPrep
{
    public const int GameRate = 44100;

    /// <summary>Windowed-sinc resampling (good enough for sound effects and voice).</summary>
    public static float[] Resample(float[] input, int from, int to)
    {
        if (from == to || input.Length == 0) return (float[])input.Clone();
        var ratio = (double)to / from;
        var outLen = (int)Math.Round(input.Length * ratio);
        var output = new float[outLen];
        var cutoff = Math.Min(1.0, ratio);   // low-pass when going down
        const int half = 16;
        for (var i = 0; i < outLen; i++)
        {
            var center = i / ratio;
            var start = (int)Math.Floor(center) - half + 1;
            double sum = 0, wsum = 0;
            for (var j = start; j < start + 2 * half; j++)
            {
                if (j < 0 || j >= input.Length) continue;
                var x = (center - j) * cutoff;
                var sinc = Math.Abs(x) < 1e-9 ? 1 : Math.Sin(Math.PI * x) / (Math.PI * x);
                var window = 0.5 + 0.5 * Math.Cos(Math.PI * (center - j) / half);
                var w = sinc * Math.Max(0, window);
                sum += input[j] * w;
                wsum += w;
            }
            output[i] = wsum > 1e-9 ? (float)(sum / wsum) : 0;
        }
        return output;
    }

    public static float Peak(float[] s)
    {
        var p = 0f;
        foreach (var v in s) p = MathF.Max(p, MathF.Abs(v));
        return p;
    }

    public static float Rms(float[] s)
    {
        if (s.Length == 0) return 0;
        double sum = 0;
        foreach (var v in s) sum += v * v;
        return (float)Math.Sqrt(sum / s.Length);
    }

    public static float Db(float linear) => linear <= 1e-9f ? -200f : 20f * MathF.Log10(linear);

    /// <summary>Seconds of near-silence (below <paramref name="thresholdDb"/>) at the start and the end.</summary>
    public static (float Head, float Tail) SilentEdges(float[] s, int rate, float thresholdDb = -50f)
    {
        var t = MathF.Pow(10, thresholdDb / 20f);
        var first = Array.FindIndex(s, v => MathF.Abs(v) > t);
        if (first < 0) return (s.Length / (float)rate, 0);
        var last = Array.FindLastIndex(s, v => MathF.Abs(v) > t);
        return (first / (float)rate, (s.Length - 1 - last) / (float)rate);
    }

    /// <summary>Cuts silence off both ends, keeping a little room so nothing starts abruptly.</summary>
    public static float[] Trim(float[] s, int rate, float thresholdDb = -50f, float keepHead = 0.005f, float keepTail = 0.05f)
    {
        var t = MathF.Pow(10, thresholdDb / 20f);
        var first = Array.FindIndex(s, v => MathF.Abs(v) > t);
        if (first < 0) return s;
        var last = Array.FindLastIndex(s, v => MathF.Abs(v) > t);
        first = Math.Max(0, first - (int)(keepHead * rate));
        last = Math.Min(s.Length - 1, last + (int)(keepTail * rate));
        return s[first..(last + 1)];
    }

    public static void Fade(float[] s, int rate, float inSeconds = 0.003f, float outSeconds = 0.01f)
    {
        var fi = Math.Min(s.Length, (int)(inSeconds * rate));
        for (var i = 0; i < fi; i++) s[i] *= i / (float)fi;
        var fo = Math.Min(s.Length, (int)(outSeconds * rate));
        for (var i = 0; i < fo; i++) s[s.Length - 1 - i] *= i / (float)fo;
    }

    /// <summary>Scales to a peak level (dBFS).</summary>
    public static void NormalizePeak(float[] s, float peakDb)
    {
        var p = Peak(s);
        if (p < 1e-6f) return;
        var g = MathF.Pow(10, peakDb / 20f) / p;
        for (var i = 0; i < s.Length; i++) s[i] *= g;
    }

    /// <summary>Speech: brings the loudness (RMS of the voiced parts) to a target, never letting the peak pass -1 dBFS.</summary>
    public static void NormalizeSpeech(float[] s, int rate, float targetRmsDb = -20f)
    {
        var block = Math.Max(1, rate / 20);
        var loud = new List<float>();
        for (var i = 0; i + block <= s.Length; i += block)
        {
            var r = Rms(s[i..(i + block)]);
            if (Db(r) > -45) loud.Add(r);
        }
        if (loud.Count == 0) return;
        var level = MathF.Sqrt(loud.Average(r => r * r));
        var g = MathF.Pow(10, targetRmsDb / 20f) / level;
        var peak = Peak(s) * g;
        var ceiling = MathF.Pow(10, -1f / 20f);
        if (peak > ceiling) g *= ceiling / peak;
        for (var i = 0; i < s.Length; i++) s[i] *= g;
    }

    /// <summary>Blends the last <paramref name="seconds"/> into the start so the loop has no seam.</summary>
    public static float[] MakeLoop(float[] s, int rate, float seconds = 0.25f)
    {
        var n = Math.Min((int)(seconds * rate), s.Length / 3);
        if (n < 2) return s;
        var len = s.Length - n;
        var o = new float[len];
        for (var i = 0; i < len; i++)
        {
            o[i] = s[i];
            if (i < n)
            {
                // equal-power crossfade of the tail into the head
                var w = i / (float)n;
                o[i] = s[i] * MathF.Sin(w * MathF.PI / 2) + s[len + i] * MathF.Cos(w * MathF.PI / 2);
            }
        }
        return o;
    }

    /// <summary>
    /// Whether the loop point clicks: the step from the last sample back to the first, compared with the
    /// steps the sound makes anyway (noise and hiss jump around a lot; a pure hum hardly at all).
    /// </summary>
    public static bool SeamClicks(float[] s)
    {
        if (s.Length < 100) return false;
        var steps = new float[s.Length - 1];
        for (var i = 1; i < s.Length; i++) steps[i - 1] = MathF.Abs(s[i] - s[i - 1]);
        Array.Sort(steps);
        var typical = steps[(int)(steps.Length * 0.99)];
        var seam = MathF.Abs(s[0] - s[^1]);
        return seam > MathF.Max(1.5f * typical, 0.02f * Peak(s));
    }

    /// <summary>How hard the loop point clicks: the jump from the last sample to the first, against the peak.</summary>
    public static float SeamJump(float[] s)
    {
        var p = Peak(s);
        return s.Length < 2 || p < 1e-6f ? 0 : MathF.Abs(s[0] - s[^1]) / p;
    }
}
