using System.Reflection;

namespace SilentCity.Game;

/// <summary>
/// Speaks through NVDA when it is running (nvdaControllerClient.dll next to the exe),
/// otherwise through Windows SAPI. Re-checks for NVDA so starting it mid-game works.
/// </summary>
internal sealed class Speech : IDisposable
{
    private bool _nvdaDllPresent = true;
    private object? _sapi;
    private Type? _sapiType;
    private DateTime _nextNvdaCheck = DateTime.MinValue;
    private bool _useNvda;

    public string BackendName => _useNvda ? "NVDA" : _sapi != null ? "SAPI" : "none";

    public Speech()
    {
        RefreshBackend(force: true);
    }

    private void RefreshBackend(bool force = false)
    {
        if (!force && DateTime.UtcNow < _nextNvdaCheck) return;
        _nextNvdaCheck = DateTime.UtcNow.AddSeconds(5);

        _useNvda = false;
        if (_nvdaDllPresent)
        {
            try { _useNvda = Nvda.nvdaController_testIfRunning() == 0; }
            catch (DllNotFoundException) { _nvdaDllPresent = false; }
            catch (EntryPointNotFoundException) { _nvdaDllPresent = false; }
        }

        if (!_useNvda && _sapi == null)
        {
            try
            {
                _sapiType = Type.GetTypeFromProgID("SAPI.SpVoice");
                if (_sapiType != null) _sapi = Activator.CreateInstance(_sapiType);
            }
            catch
            {
                _sapi = null;
            }
        }
    }

    public void Say(string text, bool interrupt = true)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        RefreshBackend();
        try
        {
            if (_useNvda)
            {
                if (interrupt) Nvda.nvdaController_cancelSpeech();
                Nvda.nvdaController_speakText(text);
                return;
            }
            // SVSFlagsAsync = 1, SVSFPurgeBeforeSpeak = 2
            SapiSpeak(text, interrupt ? 3 : 1);
        }
        catch
        {
            // Speech must never crash the game.
            _useNvda = false;
        }
    }

    public void Stop()
    {
        try
        {
            if (_useNvda) Nvda.nvdaController_cancelSpeech();
            else SapiSpeak("", 3);
        }
        catch
        {
            // ignore
        }
    }

    private void SapiSpeak(string text, int flags)
    {
        if (_sapi == null || _sapiType == null) return;
        _sapiType.InvokeMember("Speak", BindingFlags.InvokeMethod, null, _sapi, new object[] { text, flags });
    }

    public void Dispose()
    {
        Stop();
        _sapi = null;
    }
}

/// <summary>Everything spoken, for Page Up / Page Down review.</summary>
internal sealed class MessageLog
{
    private readonly List<string> _lines = new();
    private int _cursor = -1;

    public void Add(string text)
    {
        _lines.Add(text);
        if (_lines.Count > 300) _lines.RemoveAt(0);
        _cursor = _lines.Count; // next Page Up reads the latest message
    }

    public string? Previous()
    {
        if (_lines.Count == 0) return null;
        _cursor = Math.Max(0, _cursor - 1);
        return _lines[_cursor];
    }

    public string? Next()
    {
        if (_lines.Count == 0) return null;
        _cursor = Math.Min(_lines.Count - 1, _cursor + 1);
        return _lines[_cursor];
    }

    public string? First()
    {
        if (_lines.Count == 0) return null;
        _cursor = 0;
        return _lines[0];
    }

    public string? Last()
    {
        if (_lines.Count == 0) return null;
        _cursor = _lines.Count - 1;
        return _lines[_cursor];
    }
}
