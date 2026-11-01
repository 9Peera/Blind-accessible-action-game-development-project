using SilentCity.Core;
using SilentCity.Core.Net;
using static SilentCity.Game.OpenAL;

namespace SilentCity.Game;

/// <summary>
/// Push-to-talk voice: the microphone through OpenAL capture (16 kHz mono, µ-law, 40 ms packets),
/// and one streaming 3D source per teammate. Out loud (V) comes from where the speaker stands;
/// the radio (Z) sounds in your ear, thinner, from anywhere on the map.
/// </summary>
internal sealed class VoiceChat : IDisposable
{
    public const int SampleRate = 16000;
    private const int PacketSamples = 640; // 40 ms

    private sealed class Speaker
    {
        public uint Source;
        public readonly Queue<uint> Free = new();
        public double LastHeard;
        public float Hp, Lp; // radio filter state
        public float PrevIn;
    }

    private IntPtr _mic;
    private bool _micFailed;
    private readonly short[] _captureBuf = new short[PacketSamples * 8];
    private readonly List<short> _pending = new();
    private readonly Dictionary<int, Speaker> _speakers = new();
    private double _clock;

    /// <summary>0 = not talking, 1 = out loud, 2 = radio.</summary>
    public int Talking { get; private set; }
    /// <summary>Called with each encoded packet while talking.</summary>
    public Action<bool, byte[]>? Send { get; set; }
    public float Volume { get; set; } = 1f;

    /// <returns>False when there is no microphone.</returns>
    public bool SetTalking(int mode)
    {
        if (mode == Talking) return true;
        if (mode != 0 && !OpenMic()) return false;
        if (Talking != 0 && mode == 0)
        {
            alcCaptureStop(_mic);
            Flush(Talking == 2, final: true);
        }
        if (Talking == 0 && mode != 0)
        {
            DrainCapture(discard: true);
            _pending.Clear();
            alcCaptureStart(_mic);
        }
        Talking = mode;
        return true;
    }

    private bool OpenMic()
    {
        if (_mic != IntPtr.Zero) return true;
        if (_micFailed) return false;
        try
        {
            _mic = alcCaptureOpenDevice(null, SampleRate, AL_FORMAT_MONO16, SampleRate / 2);
        }
        catch (EntryPointNotFoundException)
        {
            _mic = IntPtr.Zero;
        }
        _micFailed = _mic == IntPtr.Zero;
        return !_micFailed;
    }

    private int DrainCapture(bool discard)
    {
        if (_mic == IntPtr.Zero) return 0;
        var count = new int[1];
        alcGetIntegerv(_mic, ALC_CAPTURE_SAMPLES, 1, count);
        var total = 0;
        while (count[0] > 0)
        {
            var n = Math.Min(count[0], _captureBuf.Length);
            alcCaptureSamples(_mic, _captureBuf, n);
            if (!discard) for (var i = 0; i < n; i++) _pending.Add(_captureBuf[i]);
            count[0] -= n;
            total += n;
        }
        return total;
    }

    private void Flush(bool radio, bool final)
    {
        DrainCapture(discard: false);
        while (_pending.Count >= PacketSamples || (final && _pending.Count > 0))
        {
            var n = Math.Min(PacketSamples, _pending.Count);
            var packet = new byte[n];
            for (var i = 0; i < n; i++) packet[i] = MuLaw.Encode(_pending[i]);
            _pending.RemoveRange(0, n);
            Send?.Invoke(radio, packet);
        }
    }

    public void Update(double dt)
    {
        _clock += dt;
        if (Talking != 0) Flush(Talking == 2, final: false);

        foreach (var (id, s) in _speakers.ToList())
        {
            Recycle(s);
            if (_clock - s.LastHeard > 30)
            {
                alSourceStop(s.Source);
                Recycle(s);
                alDeleteSources(1, new[] { s.Source });
                if (s.Free.Count > 0) alDeleteBuffers(s.Free.Count, s.Free.ToArray());
                _speakers.Remove(id);
            }
        }
    }

    private static void Recycle(Speaker s)
    {
        alGetSourcei(s.Source, AL_BUFFERS_PROCESSED, out var done);
        if (done <= 0) return;
        var ids = new uint[done];
        alSourceUnqueueBuffers(s.Source, done, ids);
        foreach (var b in ids) s.Free.Enqueue(b);
    }

    /// <summary>A packet from a teammate. <paramref name="pos"/> null = in your ear (radio, or no position known).</summary>
    public void Play(int speakerId, byte[] mulaw, bool radio, Vec2? pos)
    {
        if (!_speakers.TryGetValue(speakerId, out var s))
        {
            var src = new uint[1];
            alGenSources(1, src);
            s = new Speaker { Source = src[0] };
            alSourcef(s.Source, AL_REFERENCE_DISTANCE, 2f);
            alSourcef(s.Source, AL_ROLLOFF_FACTOR, 1.2f);
            alSourcef(s.Source, AL_MAX_DISTANCE, 40f);
            _speakers[speakerId] = s;
        }
        s.LastHeard = _clock;
        Recycle(s);

        var pcm = MuLaw.Decode(mulaw);
        if (radio) RadioFilter(s, pcm);

        uint buffer;
        if (s.Free.Count > 0) buffer = s.Free.Dequeue();
        else
        {
            var ids = new uint[1];
            alGenBuffers(1, ids);
            buffer = ids[0];
        }
        alBufferData(buffer, AL_FORMAT_MONO16, pcm, pcm.Length * 2, SampleRate);

        if (pos is { } p)
        {
            alSourcei(s.Source, AL_SOURCE_RELATIVE, 0);
            alSource3f(s.Source, AL_POSITION, p.X, 1.6f, p.Y);
        }
        else
        {
            alSourcei(s.Source, AL_SOURCE_RELATIVE, 1);
            alSource3f(s.Source, AL_POSITION, 0, 0, -0.3f);
        }
        alSourcef(s.Source, AL_GAIN, Math.Clamp(Volume * (radio ? 0.8f : 1f), 0f, 1f));
        alSourceQueueBuffers(s.Source, 1, new[] { buffer });

        // A little buffered before starting (or restarting after a gap) keeps it from stuttering.
        alGetSourcei(s.Source, AL_SOURCE_STATE, out var state);
        alGetSourcei(s.Source, AL_BUFFERS_QUEUED, out var queued);
        if (state != AL_PLAYING && queued >= 2) alSourcePlay(s.Source);
    }

    /// <summary>Band-limits the radio (≈300–3000 Hz) with a touch of grit, so it is told apart from voices in the room.</summary>
    private static void RadioFilter(Speaker s, short[] pcm)
    {
        const float hpA = 0.89f;  // ~300 Hz high-pass at 16 kHz
        const float lpA = 0.55f;  // ~3 kHz low-pass
        for (var i = 0; i < pcm.Length; i++)
        {
            float x = pcm[i];
            s.Hp = hpA * (s.Hp + x - s.PrevIn);
            s.PrevIn = x;
            s.Lp += lpA * (s.Hp - s.Lp);
            var y = Math.Clamp(s.Lp * 1.6f, -24000f, 24000f);
            pcm[i] = (short)y;
        }
    }

    public void Dispose()
    {
        if (_mic != IntPtr.Zero)
        {
            alcCaptureStop(_mic);
            alcCaptureCloseDevice(_mic);
            _mic = IntPtr.Zero;
        }
        foreach (var s in _speakers.Values)
        {
            alSourceStop(s.Source);
            Recycle(s);
            alDeleteSources(1, new[] { s.Source });
            if (s.Free.Count > 0) alDeleteBuffers(s.Free.Count, s.Free.ToArray());
        }
        _speakers.Clear();
    }
}
