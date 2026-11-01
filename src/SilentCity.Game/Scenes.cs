namespace SilentCity.Game;

[Flags]
internal enum KeyMods { None = 0, Shift = 1, Ctrl = 2, Alt = 4 }

/// <summary>One screen. Only the top scene of the stack gets updates and keys.</summary>
internal interface IScene
{
    /// <summary>Pushed onto the stack.</summary>
    void Enter();
    /// <summary>Removed from the stack.</summary>
    void Leave();
    /// <summary>Another scene was pushed on top.</summary>
    void Pause();
    /// <summary>The scene on top was removed.</summary>
    void Resume();
    void Update(float dt);
    void Key(int vk, KeyMods mods);
    /// <summary>A mouse button was pressed: 0 left, 1 right, 2 middle, 3 back side, 4 forward side.</summary>
    void MouseButton(int button) { }
    /// <summary>Wheel notches: positive = away from you.</summary>
    void MouseWheel(int notches) { }
    /// <summary>True while this scene wants the mouse captured (hidden and turning the player).</summary>
    bool WantsMouse => false;
    /// <summary>True for text fields: keys become characters (<see cref="Char"/>) and Backspace reaches the scene.</summary>
    bool WantsText => false;
    /// <summary>A typed character (text fields only).</summary>
    void Char(char c) { }
    /// <summary>Something happened online (room changes, mission end…), after the app's own handling.</summary>
    void NetNote(SilentCity.Core.Net.ClientNote note) { }
}

internal sealed class MenuItem
{
    public required Func<string> Label { get; init; }
    /// <summary>Enter (and Space).</summary>
    public Action? Activate { get; init; }
    /// <summary>Left / Right (−1 / +1), for settings.</summary>
    public Action<int>? Adjust { get; init; }

    public static MenuItem Of(string label, Action? activate = null) => new() { Label = () => label, Activate = activate };
}

internal sealed class Menu
{
    /// <summary>Spoken when the menu opens.</summary>
    public required string Title { get; init; }
    /// <summary>To recognise a menu that is open (e.g. replace it rather than stack another).</summary>
    public string? Tag { get; init; }
    /// <summary>Optional text key spoken after the title (a recorded voice line can replace it).</summary>
    public string? IntroKey { get; init; }
    public string? Intro { get; init; }
    /// <summary>Rebuilt whenever the menu opens or something changes.</summary>
    public required Func<List<MenuItem>> Build { get; init; }
    /// <summary>Escape: null closes this menu.</summary>
    public Action? OnEscape { get; init; }
    public List<MenuItem> Items { get; set; } = new();
    public int Index { get; set; }
}

/// <summary>
/// A stack of accessible list menus. Up/Down move, Home/End jump, Enter activates, Left/Right adjust,
/// Escape goes back. Every move speaks "label, n of m".
/// </summary>
internal sealed class MenuScene : IScene
{
    private const int VK_RETURN = 0x0D, VK_ESCAPE = 0x1B, VK_SPACE = 0x20, VK_END = 0x23, VK_HOME = 0x24,
        VK_LEFT = 0x25, VK_UP = 0x26, VK_RIGHT = 0x27, VK_DOWN = 0x28, VK_F1 = 0x70;

    private readonly GameApp _app;
    private readonly Stack<Menu> _stack = new();
    private readonly Menu _root;

    /// <summary>Escape on the root menu (null = stay).</summary>
    public Action? OnRootEscape { get; init; }
    /// <summary>Ambience to play while this scene is on top (null = keep).</summary>
    public string? Ambience { get; init; }
    /// <summary>Spoken once when the scene is first shown, before the menu.</summary>
    public string? Greeting { get; set; }
    /// <summary>Names the screen ("room", "lobby") so the app knows where it is.</summary>
    public string? Tag { get; init; }
    /// <summary>Online notes while this menu is on top (lobby and room screens).</summary>
    public Action<SilentCity.Core.Net.ClientNote>? OnNet { get; init; }
    /// <summary>Extra keys for this screen (return true when handled).</summary>
    public Func<int, KeyMods, bool>? OnKey { get; init; }

    public void NetNote(SilentCity.Core.Net.ClientNote note) => OnNet?.Invoke(note);

    /// <summary>The root menu's items changed (someone joined…): rebuild it without moving or speaking.</summary>
    public void RefreshRoot()
    {
        if (_stack.Count == 0) return;
        _root.Items = _root.Build();
        _root.Index = Math.Clamp(_root.Index, 0, Math.Max(0, _root.Items.Count - 1));
    }

    public bool AtRoot => _stack.Count == 1;

    public MenuScene(GameApp app, Menu root)
    {
        _app = app;
        _root = root;
    }

    public Menu Current => _stack.Peek();

    public void Enter()
    {
        if (Ambience != null) _app.SetAmbience(Ambience);
        _root.Items = _root.Build();
        _root.Index = Math.Clamp(_root.Index, 0, Math.Max(0, _root.Items.Count - 1));
        _stack.Clear();
        _stack.Push(_root);
        if (Greeting != null) _app.Say(Greeting);
        AnnounceMenu(interrupt: Greeting == null);
        Greeting = null;
    }

    public void Leave() { }

    public void Pause() { }

    public void Resume()
    {
        if (Ambience != null) _app.SetAmbience(Ambience);
        Refresh();
        AnnounceMenu(interrupt: false);
    }

    public void Update(float dt) { }

    public void Open(Menu menu)
    {
        menu.Items = menu.Build();
        menu.Index = 0;
        _stack.Push(menu);
        _app.Audio.PlayRelative("menu_select", gain: 0.6f);
        AnnounceMenu(interrupt: true);
    }

    /// <summary>Rebuilds the current menu (labels may have changed), keeping the cursor.</summary>
    public void Refresh()
    {
        var m = Current;
        m.Items = m.Build();
        m.Index = Math.Clamp(m.Index, 0, Math.Max(0, m.Items.Count - 1));
    }

    /// <param name="interrupt">False after an action, so its spoken result is not cut off.</param>
    public void Back(bool interrupt = true)
    {
        if (_stack.Count > 1)
        {
            _stack.Pop();
            Refresh();
            _app.Audio.PlayRelative("menu_back", gain: 0.6f);
            _app.Say(ItemText(), interrupt);
        }
        else
        {
            OnRootEscape?.Invoke();
        }
    }

    private void AnnounceMenu(bool interrupt)
    {
        var m = Current;
        var head = m.Title;
        if (m.Intro != null) head += ". " + m.Intro;
        if (m.IntroKey != null)
        {
            _app.Say(head, interrupt);
            _app.SayKey(m.IntroKey, interrupt: false);
            _app.Say(ItemText(), interrupt: false);
            return;
        }
        _app.Say(head + ". " + ItemText(), interrupt);
    }

    private string ItemText()
    {
        var m = Current;
        if (m.Items.Count == 0) return _app.L.T("menu.empty");
        return _app.L.T("menu.position", m.Items[m.Index].Label(), m.Index + 1, m.Items.Count);
    }

    private void Move(int to)
    {
        var m = Current;
        if (m.Items.Count == 0) return;
        var clamped = Math.Clamp(to, 0, m.Items.Count - 1);
        if (clamped == m.Index && to != m.Index) _app.Audio.PlayRelative("menu_edge", gain: 0.5f);
        else _app.Audio.PlayRelative("menu_move", gain: 0.4f);
        m.Index = clamped;
        _app.Say(ItemText());
    }

    /// <summary>Left click selects, right click goes back.</summary>
    public void MouseButton(int button)
    {
        if (button == 0) Key(VK_RETURN, KeyMods.None);
        else if (button == 1) Key(VK_ESCAPE, KeyMods.None);
    }

    /// <summary>The wheel moves through the list.</summary>
    public void MouseWheel(int notches)
    {
        if (_stack.Count == 0 || notches == 0) return;
        Move(Current.Index - notches);
    }

    public void Key(int vk, KeyMods mods)
    {
        if (OnKey?.Invoke(vk, mods) == true) return;
        var m = Current;
        switch (vk)
        {
            case VK_UP: Move(m.Index - 1); break;
            case VK_DOWN: Move(m.Index + 1); break;
            case VK_HOME: Move(0); break;
            case VK_END: Move(m.Items.Count - 1); break;
            case VK_LEFT:
            case VK_RIGHT:
                if (m.Items.Count == 0 || m.Items[m.Index].Adjust is not { } adjust) break;
                adjust(vk == VK_RIGHT ? 1 : -1);
                if (_stack.Count > 0 && Current == m) { Refresh(); _app.Audio.PlayRelative("menu_move", gain: 0.4f); _app.Say(m.Items[m.Index].Label()); }
                break;
            case VK_RETURN:
            case VK_SPACE:
                if (m.Items.Count == 0) break;
                var item = m.Items[m.Index];
                if (item.Activate != null)
                {
                    item.Activate();
                    // The action may have opened a menu or left the scene; if not, labels may have changed.
                    if (_stack.Count > 0 && Current == m) Refresh();
                }
                else if (item.Adjust != null)
                {
                    item.Adjust(1);
                    if (_stack.Count > 0 && Current == m) { Refresh(); _app.Say(m.Items[m.Index].Label()); }
                }
                else
                {
                    _app.Say(item.Label());
                }
                break;
            case VK_ESCAPE:
                if (m.OnEscape != null) m.OnEscape();
                else Back();
                break;
            case VK_F1:
                _app.Say(_app.L.T("help.menu"));
                break;
        }
    }
}
