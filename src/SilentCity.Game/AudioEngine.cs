using SilentCity.Core;
using static SilentCity.Game.OpenAL;

namespace SilentCity.Game;

/// <summary>
/// 3D audio on OpenAL Soft with HRTF. Map coordinates (X east, Y south) map to
/// OpenAL as (x, height, z) with -z = north, so the listener faces -z at heading 0.
/// </summary>
internal sealed class AudioEngine : IDisposable
{
    private const int PoolSize = 64;

    private readonly IntPtr _device;
    private readonly IntPtr _context;
    private readonly Dictionary<string, List<uint>> _buffers = new();
    /// <summary>Sounds that come from files in sounds\ rather than the synthesised placeholders.</summary>
    private readonly HashSet<string> _recorded = new();
    private readonly uint[] _pool = new uint[PoolSize];
    private readonly double[] _poolStarted = new double[PoolSize];
    private readonly List<uint> _loops = new();
    private readonly List<(double At, Action Play)> _scheduled = new();
    private readonly Random _rng = new();
    private readonly Dictionary<string, uint> _voiceBuffers = new();
    private uint _voiceSource;
    private double _clock;
    private uint _reverbSlot;
    private uint _reverbEffect;
    private string _reverb = "none";

    /// <summary>Reverb is available (OpenAL Soft with EFX).</summary>
    public bool ReverbAvailable => _reverbSlot != 0;
    public string Reverb => _reverb;

    public bool HrtfEnabled { get; }
    public int HrtfStatus { get; }
    public double Clock => _clock;

    public AudioEngine(string soundsDir)
    {
        _device = alcOpenDevice(null);
        if (_device == IntPtr.Zero) throw new InvalidOperationException("No audio output device.");

        _context = alcCreateContext(_device, new[] { ALC_HRTF_SOFT, ALC_TRUE, 0 });
        if (_context == IntPtr.Zero || alcMakeContextCurrent(_context) == 0)
            throw new InvalidOperationException("Could not create an OpenAL context.");

        var value = new int[1];
        alcGetIntegerv(_device, ALC_HRTF_SOFT, 1, value);
        HrtfEnabled = value[0] == ALC_TRUE;
        alcGetIntegerv(_device, ALC_HRTF_STATUS_SOFT, 1, value);
        HrtfStatus = value[0];

        alDistanceModel(AL_INVERSE_DISTANCE_CLAMPED);
        alGenSources(PoolSize, _pool);
        var voice = new uint[1];
        alGenSources(1, voice);
        _voiceSource = voice[0];

        SetupReverb();
        foreach (var src in _pool) SendToReverb(src);
        LoadSounds(soundsDir);
    }

    // ------------------------------------------------------------------ reverb

    private void SetupReverb()
    {
        try
        {
            if (alcIsExtensionPresent(_device, "ALC_EXT_EFX") == 0) return;
            var ids = new uint[1];
            alGenEffects(1, ids);
            _reverbEffect = ids[0];
            alEffecti(_reverbEffect, AL_EFFECT_TYPE, AL_EFFECT_REVERB);
            alGenAuxiliaryEffectSlots(1, ids);
            _reverbSlot = ids[0];
            alAuxiliaryEffectSlotf(_reverbSlot, AL_EFFECTSLOT_GAIN, 0);
            if (alGetError() != 0) { _reverbSlot = 0; _reverbEffect = 0; }
        }
        catch (EntryPointNotFoundException)
        {
            _reverbSlot = 0;
        }
    }

    private void SendToReverb(uint src)
    {
        if (_reverbSlot != 0) alSource3i(src, AL_AUXILIARY_SEND_FILTER, (int)_reverbSlot, 0, AL_FILTER_NULL);
    }

    /// <summary>
    /// The echo of the place: none, room (small rooms), hall (stations, big rooms), tunnel (long, hard, wet),
    /// factory (steel halls).
    /// Every 3D sound goes through it.
    /// </summary>
    public void SetReverb(string preset)
    {
        _reverb = preset;
        if (_reverbSlot == 0) return;
        // density, diffusion, gain, gainHF, decay, decayHF, reflections gain, reflections delay, late gain, late delay, wet
        (float, float, float, float, float, float, float, float, float, float, float) p = preset switch
        {
            "room" => (0.8f, 0.9f, 0.32f, 0.7f, 0.6f, 0.8f, 0.4f, 0.005f, 0.8f, 0.012f, 0.5f),
            "hall" => (1f, 0.9f, 0.32f, 0.6f, 1.9f, 0.7f, 0.3f, 0.02f, 1.1f, 0.03f, 0.6f),
            "tunnel" => (1f, 0.6f, 0.32f, 0.5f, 3.0f, 0.55f, 0.6f, 0.012f, 1.4f, 0.045f, 0.75f),
            // steel halls: bright, ringing, early hard reflections
            "factory" => (1f, 0.5f, 0.32f, 0.85f, 2.4f, 0.95f, 0.7f, 0.015f, 1.2f, 0.035f, 0.7f),
            _ => (1f, 1f, 0, 1, 1, 1, 0, 0, 0, 0, 0),
        };
        alEffectf(_reverbEffect, AL_REVERB_DENSITY, p.Item1);
        alEffectf(_reverbEffect, AL_REVERB_DIFFUSION, p.Item2);
        alEffectf(_reverbEffect, AL_REVERB_GAIN, p.Item3);
        alEffectf(_reverbEffect, AL_REVERB_GAINHF, p.Item4);
        alEffectf(_reverbEffect, AL_REVERB_DECAY_TIME, p.Item5);
        alEffectf(_reverbEffect, AL_REVERB_DECAY_HFRATIO, p.Item6);
        alEffectf(_reverbEffect, AL_REVERB_REFLECTIONS_GAIN, p.Item7);
        alEffectf(_reverbEffect, AL_REVERB_REFLECTIONS_DELAY, p.Item8);
        alEffectf(_reverbEffect, AL_REVERB_LATE_REVERB_GAIN, p.Item9);
        alEffectf(_reverbEffect, AL_REVERB_LATE_REVERB_DELAY, p.Item10);
        // Re-attach so the slot picks up the new settings.
        alAuxiliaryEffectSloti(_reverbSlot, AL_EFFECTSLOT_EFFECT, (int)_reverbEffect);
        alAuxiliaryEffectSlotf(_reverbSlot, AL_EFFECTSLOT_GAIN, p.Item11);
    }

    private void LoadSounds(string soundsDir)
    {
        foreach (var (name, generators) in SoundSynth.All)
        {
            var list = new List<uint>();

            // sounds\name.wav, sounds\name_1.wav, name_2.wav … replace the synthesised placeholder.
            var files = new List<string>();
            if (Directory.Exists(soundsDir))
            {
                var single = Path.Combine(soundsDir, name + ".wav");
                if (File.Exists(single)) files.Add(single);
                files.AddRange(Directory.GetFiles(soundsDir, name + "_*.wav").OrderBy(f => f));
            }
            foreach (var file in files)
            {
                if (SoundSynth.ReadWav(file) is { } wav) list.Add(MakeBuffer(wav.Pcm, wav.Rate));
            }

            if (list.Count > 0) _recorded.Add(name);
            if (list.Count == 0)
            {
                foreach (var make in generators) list.Add(MakeBuffer(SoundSynth.ToPcm16(make()), SoundSynth.Rate));
            }
            _buffers[name] = list;
        }
    }

    private static uint MakeBuffer(short[] pcm, int rate)
    {
        var ids = new uint[1];
        alGenBuffers(1, ids);
        alBufferData(ids[0], AL_FORMAT_MONO16, pcm, pcm.Length * 2, rate);
        return ids[0];
    }

    /// <summary>Whether this sound is a recording (a file in sounds\) rather than the synthesised placeholder.</summary>
    public bool IsRecorded(string name) => _recorded.Contains(name);

    /// <summary>How many versions of a sound there are (the game picks one at random each time).</summary>
    public int VariantCount(string name) => _buffers.TryGetValue(name, out var list) ? list.Count : 0;

    /// <summary>Plays one particular version, in front of the listener (the listening room).</summary>
    public void PlayVariant(string name, int index, float gain = 1f)
    {
        if (!_buffers.TryGetValue(name, out var list) || list.Count == 0) return;
        var src = AcquireSource();
        alSourcei(src, AL_LOOPING, 0);
        alSourcei(src, AL_BUFFER, (int)list[Math.Clamp(index, 0, list.Count - 1)]);
        Place(src, 0, 0, 0, true, gain, 1f);
        alSourcePlay(src);
    }

    private uint PickBuffer(string name) =>
        _buffers.TryGetValue(name, out var list) && list.Count > 0 ? list[_rng.Next(list.Count)] : 0;

    private uint AcquireSource()
    {
        var oldest = 0;
        for (var i = 0; i < PoolSize; i++)
        {
            alGetSourcei(_pool[i], AL_SOURCE_STATE, out var state);
            if (state != AL_PLAYING)
            {
                _poolStarted[i] = _clock;
                return _pool[i];
            }
            if (_poolStarted[i] < _poolStarted[oldest]) oldest = i;
        }
        alSourceStop(_pool[oldest]);
        _poolStarted[oldest] = _clock;
        return _pool[oldest];
    }

    private static void Place(uint src, float x, float y, float z, bool relative, float gain, float pitch)
    {
        alSourcei(src, AL_SOURCE_RELATIVE, relative ? 1 : 0);
        alSource3f(src, AL_POSITION, x, y, z);
        alSourcef(src, AL_GAIN, Math.Clamp(gain, 0f, 1f));
        alSourcef(src, AL_PITCH, Math.Clamp(pitch, 0.25f, 4f));
        alSourcef(src, AL_REFERENCE_DISTANCE, 1.5f);
        alSourcef(src, AL_ROLLOFF_FACTOR, 1.1f);
        alSourcef(src, AL_MAX_DISTANCE, 40f);
    }

    private void Schedule(float delay, Action play)
    {
        if (delay <= 0) play();
        else _scheduled.Add((_clock + delay, play));
    }

    /// <summary>A sound at a point on the map.</summary>
    public void PlayAt(string name, Vec2 pos, float gain = 1f, float pitch = 1f, float delay = 0f, float height = 0f)
    {
        Schedule(delay, () =>
        {
            var buffer = PickBuffer(name);
            if (buffer == 0) return;
            var src = AcquireSource();
            alSourcei(src, AL_LOOPING, 0);
            alSourcei(src, AL_BUFFER, (int)buffer);
            Place(src, pos.X, height, pos.Y, false, gain, pitch);
            alSourcePlay(src);
        });
    }

    /// <summary>A sound attached to the listener; x right, y up, z back (−z = straight ahead).</summary>
    public void PlayRelative(string name, float x = 0, float y = 0, float z = 0, float gain = 1f, float pitch = 1f, float delay = 0f)
    {
        Schedule(delay, () =>
        {
            var buffer = PickBuffer(name);
            if (buffer == 0) return;
            var src = AcquireSource();
            alSourcei(src, AL_LOOPING, 0);
            alSourcei(src, AL_BUFFER, (int)buffer);
            Place(src, x, y, z, true, gain, pitch);
            alSourcePlay(src);
        });
    }

    /// <summary>Starts a looping source (silent until <see cref="SetLoop"/> raises its gain).</summary>
    public uint CreateLoop(string name, bool relative)
    {
        var ids = new uint[1];
        alGenSources(1, ids);
        var src = ids[0];
        alSourcei(src, AL_BUFFER, (int)PickBuffer(name));
        alSourcei(src, AL_LOOPING, 1);
        Place(src, 0, 0, 0, relative, 0, 1);
        if (!relative) SendToReverb(src);
        alSourcePlay(src);
        _loops.Add(src);
        return src;
    }

    public void SetLoop(uint src, Vec2 pos, float gain, float pitch, float height = 0)
    {
        alSource3f(src, AL_POSITION, pos.X, height, pos.Y);
        alSourcef(src, AL_GAIN, Math.Clamp(gain, 0f, 1f));
        alSourcef(src, AL_PITCH, pitch);
    }

    public void SetLoopGain(uint src, float gain) => alSourcef(src, AL_GAIN, Math.Clamp(gain, 0f, 1f));

    public void SetLoopPitch(uint src, float pitch) => alSourcef(src, AL_PITCH, Math.Clamp(pitch, 0.25f, 4f));

    public void DestroyLoop(uint src)
    {
        if (!_loops.Remove(src)) return;
        alSourceStop(src);
        alDeleteSources(1, new[] { src });
    }

    /// <summary>Plays a recorded voice line (one at a time). False when the file is missing or unreadable.</summary>
    public bool PlayVoice(string path)
    {
        if (!_voiceBuffers.TryGetValue(path, out var buffer))
        {
            if (!File.Exists(path) || SoundSynth.ReadWav(path) is not { } wav) return false;
            buffer = MakeBuffer(wav.Pcm, wav.Rate);
            _voiceBuffers[path] = buffer;
        }
        alSourceStop(_voiceSource);
        alSourcei(_voiceSource, AL_BUFFER, (int)buffer);
        Place(_voiceSource, 0, 0, 0, true, 1f, 1f);
        alSourcePlay(_voiceSource);
        return true;
    }

    public void StopVoice() => alSourceStop(_voiceSource);

    public void SetListener(Vec2 pos, float headingDegrees)
    {
        var f = Vec2.FromHeading(headingDegrees); // map (x, y) → AL (x, 0, y)
        alListener3f(AL_POSITION, pos.X, 0, pos.Y);
        alListenerfv(AL_ORIENTATION, new[] { f.X, 0f, f.Y, 0f, 1f, 0f });
    }

    public void SetMasterVolume(float gain) => alListenerf(AL_GAIN, Math.Clamp(gain, 0f, 1f));

    public void Update(double dt)
    {
        _clock += dt;
        for (var i = _scheduled.Count - 1; i >= 0; i--)
        {
            if (_scheduled[i].At > _clock) continue;
            var play = _scheduled[i].Play;
            _scheduled.RemoveAt(i);
            play();
        }
    }

    public void Dispose()
    {
        alSourceStop(_voiceSource);
        alDeleteSources(1, new[] { _voiceSource });
        if (_voiceBuffers.Count > 0) alDeleteBuffers(_voiceBuffers.Count, _voiceBuffers.Values.ToArray());
        foreach (var s in _pool) alSourceStop(s);
        foreach (var s in _loops) alSourceStop(s);
        alDeleteSources(_pool.Length, _pool);
        if (_loops.Count > 0) alDeleteSources(_loops.Count, _loops.ToArray());
        var all = _buffers.Values.SelectMany(b => b).ToArray();
        if (all.Length > 0) alDeleteBuffers(all.Length, all);
        // Sources are gone, so the reverb slot is no longer in use.
        if (_reverbSlot != 0)
        {
            alDeleteAuxiliaryEffectSlots(1, new[] { _reverbSlot });
            alDeleteEffects(1, new[] { _reverbEffect });
        }
        alcMakeContextCurrent(IntPtr.Zero);
        alcDestroyContext(_context);
        alcCloseDevice(_device);
    }
}
