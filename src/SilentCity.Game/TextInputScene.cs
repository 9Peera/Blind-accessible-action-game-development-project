using System.Text;

namespace SilentCity.Game;

/// <summary>
/// A one-line text field: type, Backspace deletes, Enter accepts, Escape cancels, Up or Down reads it back.
/// NVDA echoes typed characters itself; with SAPI the game says them.
/// </summary>
internal sealed class TextInputScene : IScene
{
    private const int VK_BACK = 0x08, VK_RETURN = 0x0D, VK_ESCAPE = 0x1B, VK_UP = 0x26, VK_DOWN = 0x28, VK_DELETE = 0x2E;

    private readonly GameApp _app;
    private readonly string _prompt;
    private readonly StringBuilder _text;
    private readonly int _max;
    private readonly Action<string> _done;
    private readonly Action? _cancel;

    public TextInputScene(GameApp app, string prompt, string initial, int max, Action<string> done, Action? cancel = null)
    {
        _app = app;
        _prompt = prompt;
        _text = new StringBuilder(initial);
        _max = max;
        _done = done;
        _cancel = cancel;
    }

    public bool WantsText => true;

    public void Enter()
    {
        var current = _text.Length > 0 ? ". " + _app.L.T("text.current", _text.ToString()) : "";
        _app.Say(_prompt + current + ". " + _app.L.T("text.help"));
    }

    public void Leave() { }
    public void Pause() { }
    public void Resume() { }
    public void Update(float dt) { }

    private bool EchoChars => _app.Speech.BackendName != "NVDA";

    public void Char(char c)
    {
        if (_text.Length >= _max)
        {
            _app.Audio.PlayRelative("menu_edge", gain: 0.5f);
            return;
        }
        _text.Append(c);
        if (EchoChars) _app.Speech.Say(c == ' ' ? _app.L.T("text.space") : c.ToString());
    }

    public void Key(int vk, KeyMods mods)
    {
        switch (vk)
        {
            case VK_BACK:
            case VK_DELETE:
                if (_text.Length == 0) { _app.Audio.PlayRelative("menu_edge", gain: 0.5f); break; }
                var removed = _text[^1];
                _text.Length--;
                _app.Speech.Say(removed == ' ' ? _app.L.T("text.space") : removed.ToString());
                break;
            case VK_UP:
            case VK_DOWN:
                _app.Speech.Say(_text.Length == 0 ? _app.L.T("text.empty") : _text.ToString());
                break;
            case VK_RETURN:
                _app.Pop();
                _done(_text.ToString().Trim());
                break;
            case VK_ESCAPE:
                _app.Pop();
                _app.Say(_app.L.T("text.cancelled"), interrupt: false);
                _cancel?.Invoke();
                break;
        }
    }
}
