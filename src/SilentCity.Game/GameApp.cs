using System.Diagnostics;
using SilentCity.Core;
using SilentCity.Core.Net;

namespace SilentCity.Game;

/// <summary>
/// Owns the window, speech, audio, the saved profile and a stack of scenes (menus, missions).
/// Only the top scene gets keys and updates.
/// </summary>
internal sealed class GameApp : IDisposable
{
    private const int VK_BACK = 0x08, VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_MENU = 0x12, VK_PRIOR = 0x21, VK_NEXT = 0x22;

    private readonly GameWindow _window;
    private readonly List<IScene> _scenes = new();
    private readonly bool[] _keys = new bool[256];
    private readonly Queue<int> _pressed = new();
    private readonly bool[] _mouseDown = new bool[5];
    private readonly Queue<int> _mousePresses = new();
    private int _mouseDx;
    private int _wheel;
    private bool _mouseReleasedByUser;
    private uint _ambience;
    private string? _ambienceName;
    private bool _running = true;

    public string DataDir { get; }
    public GameData Data { get; }
    public Localization L { get; private set; }
    public Profile Profile { get; private set; }
    public Hub Hub { get; private set; }
    public bool HasSave { get; private set; }
    public Speech Speech { get; }
    public AudioEngine Audio { get; }
    public MessageLog Log { get; } = new();
    public string SavePath { get; } = ProfileStore.DefaultPath;
    /// <summary>Connected to a server (null when playing offline).</summary>
    public GameClient? Net { get; private set; }
    public VoiceChat Voice { get; }
    private Task<GameClient>? _connecting;
    private Settings Settings => Profile.Settings;

    public GameApp()
    {
        DataDir = GameData.FindDataDir();
        Data = GameData.Load(DataDir);

        var saved = ProfileStore.Load(SavePath);
        HasSave = saved != null;
        Profile = saved ?? Profile.NewGame(Data);
        Hub = new Hub(Data, Profile);
        L = Localization.Load(DataDir, Settings.Language is "th" or "en" ? Settings.Language : "th");
        Speech = new Speech();

        try
        {
            Audio = new AudioEngine(Path.Combine(AppContext.BaseDirectory, "sounds"));
        }
        catch (DllNotFoundException)
        {
            var message = L.T("error.openal");
            Speech.Say(message);
            throw new InvalidOperationException(message);
        }
        Voice = new VoiceChat();
        ApplyVolume();

        _window = new GameWindow(L.T("game.title"));
        _window.KeyDown += (vk, repeat) =>
        {
            if (vk is < 0 or >= 256) return;
            _keys[vk] = true;
            if (!repeat) _pressed.Enqueue(vk);
        };
        _window.KeyUp += vk => { if (vk is >= 0 and < 256) _keys[vk] = false; };
        _window.FocusLost += () =>
        {
            Array.Clear(_keys);
            Array.Clear(_mouseDown);
            _mouseDx = 0;
        };
        _window.MouseMoved += (dx, _) => { if (_window.MouseCaptured) _mouseDx += dx; };
        _window.MouseButton += (button, down) =>
        {
            if (button is < 0 or >= 5) return;
            _mouseDown[button] = down;
            if (down) _mousePresses.Enqueue(button);
        };
        _window.MouseWheel += delta => _wheel += delta;
        _window.CharTyped += c => { if (_scenes.Count > 0 && _scenes[^1].WantsText) _scenes[^1].Char(c); };
    }

    // ------------------------------------------------------------------ loop

    public void Run()
    {
        User32.timeBeginPeriod(1);
        try
        {
            var main = Menus.MainMenu(this);
            main.Greeting = L.T("game.welcome") + ". " + L.T(Audio.HrtfEnabled ? "audio.hrtf.on" : "audio.hrtf.off");
            Push(main);

            var clock = Stopwatch.StartNew();
            var last = 0.0;
            while (_running && _window.IsOpen)
            {
                _window.PumpMessages();
                var now = clock.Elapsed.TotalSeconds;
                var dt = (float)Math.Min(0.05, now - last);
                last = now;

                while (_pressed.Count > 0) RouteKey(_pressed.Dequeue());
                RouteMouse();
                UpdateNet();
                if (_scenes.Count > 0) _scenes[^1].Update(dt);
                // An online mission keeps going under the pause menu and the bag.
                for (var i = 0; i < _scenes.Count - 1; i++)
                    if (_scenes[i] is MissionScene { Online: true } covered) covered.Update(dt);
                _window.TextMode = _scenes.Count > 0 && _scenes[^1].WantsText;
                UpdateMouseCapture();
                Voice.Update(dt);
                Audio.Update(dt);
                Thread.Sleep(5);
            }
        }
        finally
        {
            User32.timeEndPeriod(1);
        }
    }

    private void RouteKey(int vk)
    {
        switch (vk)
        {
            case VK_PRIOR: ReadLog(Log.Previous()); return;
            case VK_NEXT: ReadLog(Log.Next()); return;
            case VK_BACK when _scenes.Count == 0 || !_scenes[^1].WantsText: Speech.Stop(); Audio.StopVoice(); return;
            case VK_SHIFT or VK_CONTROL or VK_MENU: return;
        }
        var mods = (IsDown(VK_SHIFT) ? KeyMods.Shift : 0) | (IsDown(VK_CONTROL) ? KeyMods.Ctrl : 0) | (IsDown(VK_MENU) ? KeyMods.Alt : 0);
        if (_scenes.Count > 0) _scenes[^1].Key(vk, mods);
    }

    public bool IsDown(int vk) => vk is >= 0 and < 256 && _keys[vk];

    // ------------------------------------------------------------------ mouse

    public bool MouseCaptured => _window.MouseCaptured;

    public bool IsMouseDown(int button) => MouseCaptured && button is >= 0 and < 5 && _mouseDown[button];

    /// <summary>Horizontal counts since the last call (only while captured).</summary>
    public int TakeMouseDx()
    {
        var dx = _mouseDx;
        _mouseDx = 0;
        return dx;
    }

    private void RouteMouse()
    {
        var top = _scenes.Count > 0 ? _scenes[^1] : null;
        while (_mousePresses.Count > 0)
        {
            var button = _mousePresses.Dequeue();
            if (top == null || !_window.Focused) continue;
            // In a mission the mouse only acts while captured; menus always take clicks.
            if (top.WantsMouse && !MouseCaptured) continue;
            top.MouseButton(button);
        }
        var notches = _wheel / 120; // touchpads send small deltas: keep the remainder
        _wheel -= notches * 120;
        if (notches != 0 && top != null && (!top.WantsMouse || MouseCaptured)) top.MouseWheel(notches);
    }

    /// <summary>F5 in a mission: give the mouse back (or take it again).</summary>
    public void ToggleMouseRelease()
    {
        _mouseReleasedByUser = !_mouseReleasedByUser;
        if (!Settings.Mouse) _mouseReleasedByUser = false;
    }

    private void UpdateMouseCapture()
    {
        var top = _scenes.Count > 0 ? _scenes[^1] : null;
        var want = Settings.Mouse && _window.Focused && !_mouseReleasedByUser && top?.WantsMouse == true;
        if (want == _window.MouseCaptured)
        {
            if (want) _window.SetMouseCaptured(true); // re-clip: the window may have moved
            return;
        }
        _window.SetMouseCaptured(want);
        _mouseDx = 0;
        Array.Clear(_mouseDown);
        Audio.PlayRelative(want ? "mouse_grab" : "mouse_release", gain: 0.5f);
    }

    public void Quit()
    {
        Speech.Say(L.T("menu.quitting"));
        _running = false;
        _window.Close();
    }

    // ------------------------------------------------------------------ scenes

    public void Push(IScene scene)
    {
        if (_scenes.Count > 0) _scenes[^1].Pause();
        _scenes.Add(scene);
        scene.Enter();
    }

    public void Pop()
    {
        if (_scenes.Count == 0) return;
        var top = _scenes[^1];
        _scenes.RemoveAt(_scenes.Count - 1);
        top.Leave();
        if (_scenes.Count > 0) _scenes[^1].Resume();
    }

    /// <summary>Replaces the whole stack with one scene.</summary>
    public void Reset(IScene scene)
    {
        while (_scenes.Count > 0)
        {
            var top = _scenes[^1];
            _scenes.RemoveAt(_scenes.Count - 1);
            top.Leave();
        }
        Push(scene);
    }

    // ------------------------------------------------------------------ game flow

    public void NewGame()
    {
        var settings = Settings;
        Profile = Profile.NewGame(Data);
        Profile.Settings = settings;
        Hub = new Hub(Data, Profile);
        HasSave = true;
        Save();
        Reset(Menus.Shelter(this));
    }

    public void StartMission(MissionDef mission, bool scavenge)
    {
        var world = GameWorld.ForMission(Data, L, mission, Hub.CreateLoadout(), scavenge, Hub.BagFor(mission.Map),
            Hub.AlreadyFound, Environment.TickCount);
        world.AimAssist = Settings.AimAssist;
        Reset(new MissionScene(this, world));
    }

    public void StartSurvival()
    {
        var world = new GameWorld(Data, L, Environment.TickCount) { AimAssist = Settings.AimAssist };
        Reset(new MissionScene(this, world));
    }

    /// <summary>A mission ended (after the player pressed Enter): apply it and show the results.</summary>
    public void FinishMission(GameWorld world)
    {
        if (world.Result == null) return;
        var chaptersBefore = Hub.ChaptersDone;
        var messages = Hub.ApplyResult(world.Result);
        Save();
        var lines = messages.Select(m => Hub.Format(L, m)).ToList();
        if (Hub.ChaptersDone > chaptersBefore)
            lines.Add(L.Has("chapter." + Hub.ChaptersDone + ".done") ? L.T("chapter." + Hub.ChaptersDone + ".done") : L.T("hub.chapterDone"));
        Reset(Menus.Results(this, world.Result.Success, lines, ending: JustFinishedStory(chaptersBefore)));
    }

    /// <summary>The last chapter was finished just now (not on a replay).</summary>
    private bool JustFinishedStory(int chaptersBefore)
    {
        var last = Data.Missions.Max(m => m.Chapter);
        return chaptersBefore < last && Hub.ChaptersDone >= last;
    }

    public void Save()
    {
        try
        {
            ProfileStore.Save(Profile, SavePath);
            HasSave = true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Say("Save failed: " + ex.Message, interrupt: false);
        }
    }

    // ------------------------------------------------------------------ speech

    public void Say(string text, bool interrupt = true)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        Log.Add(text);
        Speech.Say(text, interrupt);
    }

    /// <summary>Speaks a text key; a recorded line in sounds\voice\&lt;lang&gt;\&lt;key&gt;.wav replaces speech.</summary>
    public void SayKey(string key, bool interrupt = true, params object[] args) => SayLine(L.T(key, args), key, interrupt);

    public void SayLine(string text, string? key, bool interrupt)
    {
        // Only lines that never change can be recorded: a line with numbers or names in it stays with the screen reader.
        if (key != null && L.IsFixed(key) && Audio.PlayVoice(Path.Combine(AppContext.BaseDirectory, "sounds", "voice", L.Code, key + ".wav")))
        {
            if (interrupt) Speech.Stop();
            Log.Add(text);
            return;
        }
        Say(text, interrupt);
    }

    private void ReadLog(string? line) => Speech.Say(line ?? L.T("log.empty"));

    // ------------------------------------------------------------------ settings and sound

    public void SetLanguage(string code)
    {
        Settings.Language = code;
        L = Localization.Load(DataDir, code);
        _window.SetTitle(L.T("game.title"));
    }

    public void ApplyVolume()
    {
        Audio.SetMasterVolume(Settings.MasterVolume / 100f);
        Voice.Volume = Settings.VoiceVolume / 100f;
        if (_ambienceName != null) Audio.SetLoopGain(_ambience, AmbienceGain(_ambienceName));
    }

    private float AmbienceGain(string name) => (name == "hub_ambience" ? 0.3f : 0.3f) * Settings.AmbienceVolume / 100f;

    /// <summary>One background loop at a time (the shelter's radio, the hospital's wind).</summary>
    public void SetAmbience(string? name)
    {
        if (name == _ambienceName) return;
        if (_ambienceName != null) Audio.DestroyLoop(_ambience);
        _ambienceName = name;
        if (name == null) return;
        _ambience = Audio.CreateLoop(name, relative: true);
        Audio.SetLoopGain(_ambience, AmbienceGain(name));
    }

    /// <summary>Quieter ambience while paused.</summary>
    public void DuckAmbience(bool duck)
    {
        if (_ambienceName != null) Audio.SetLoopGain(_ambience, AmbienceGain(_ambienceName) * (duck ? 0.3f : 1f));
    }

    // ------------------------------------------------------------------ online

    /// <summary>Connects in the background; the lobby opens when it succeeds.</summary>
    public void Connect()
    {
        if (_connecting != null || Net != null) return;
        var name = Settings.PlayerName.Trim().Length > 0 ? Settings.PlayerName : Environment.UserName;
        Say(L.T("net.connecting", Settings.ServerAddress));
        _connecting = GameClient.ConnectAsync(Data, L, Settings.ServerAddress, name);
    }

    public void Disconnect()
    {
        Voice.SetTalking(0);
        Net?.Dispose();
        Net = null;
    }

    private void UpdateNet()
    {
        if (_connecting is { IsCompleted: true } task)
        {
            _connecting = null;
            if (task.IsCompletedSuccessfully)
            {
                Net = task.Result;
                Voice.Send = (radio, data) => Net?.Voice(radio, data);
            }
            else
            {
                Audio.PlayRelative("menu_edge", gain: 0.6f);
                Say(L.T("net.connectFailed", Settings.ServerAddress));
            }
        }
        if (Net == null) return;
        Net.L = L;
        Net.Poll();
        while (Net != null && Net.Notes.Count > 0) HandleNote(Net.Notes.Dequeue());
    }

    private void HandleNote(ClientNote note)
    {
        var inMission = _scenes.Any(s => s is MissionScene { Online: true });
        switch (note)
        {
            case WelcomeNote:
                Audio.PlayRelative("player_join", gain: 0.6f);
                Net!.ListRooms();
                Reset(Online.Lobby(this, L.T("net.connected", Net.Name)));
                return;
            case DisconnectedNote:
                Disconnect();
                Audio.PlayRelative("player_leave", gain: 0.7f);
                Say(L.T("net.lost"));
                Reset(HasSave ? Menus.Shelter(this) : Menus.MainMenu(this));
                return;
            case ErrorNote e:
                Audio.PlayRelative("menu_edge", gain: 0.6f);
                Say(L.T(e.Key, e.Arg), interrupt: false);
                break;
            case ChatNote c:
                Audio.PlayRelative("chat", gain: 0.5f);
                var text = c.Chat.QuickKey.Length > 0 ? L.T(c.Chat.QuickKey) : c.Chat.Text;
                Say(L.T("chat.line", c.Chat.From, text), interrupt: false);
                break;
            case VoiceNote v:
            {
                Vec2? pos = null;
                if (!v.Voice.Radio && Net!.Active is { End: null } m && m.World.PlayerById(v.Voice.PlayerId) is { } speaker)
                    pos = speaker.Pos;
                Voice.Play(v.Voice.ConnId, v.Voice.Data, v.Voice.Radio, pos);
                break;
            }
            case MissionStartNote start:
                Voice.SetTalking(0);
                Reset(new MissionScene(this, start.Mission));
                return;
            case CityStartNote city:
                Voice.SetTalking(0);
                Reset(new MissionScene(this, city.City));
                return;
            case BagSyncNote sync:
            {
                // The server's bag becomes the profile's backpack; finds go to the locker.
                var lines = Hub.CitySync(sync.Bag).Select(m => Hub.Format(L, m)).ToList();
                Save();
                if (sync.Leaving)
                {
                    Voice.SetTalking(0);
                    Net!.ListRooms();
                    Reset(Online.Lobby(this, string.Join(". ", lines.Prepend(L.T("city.leftCity")))));
                    return;
                }
                if (lines.Count > 0) { Audio.PlayRelative("pickup", gain: 0.6f); Say(string.Join(". ", lines), interrupt: false); }
                Net!.UpdateLoadout(Profile); // the locker took the finds: the server's bag follows
                break;
            }
            case ContractsNote contracts:
                Hub.ContractsFor(contracts.Day);
                Save();
                break;
            case ContractUpdateNote update:
            {
                var def = Data.Contracts.FirstOrDefault(c => c.Id == update.Id);
                if (def == null) break;
                if (Hub.ContractProgress(update.Id, update.Progress, update.Done) is { } paid)
                {
                    Audio.PlayRelative("contract_done", gain: 0.8f);
                    Say(Hub.Format(L, paid), interrupt: false);
                    Save();
                }
                else if (!update.Done)
                {
                    Audio.PlayRelative("progress", gain: 0.4f);
                    Say(Contracts.Describe(L, def, Profile.Contracts), interrupt: false);
                }
                break;
            }
        }

        // Lobby ⇄ room: follow what the server says (not during a mission or on the results screen).
        if (!inMission && Net != null)
        {
            var roomShown = _scenes.Any(sc => sc is MenuScene { Tag: "room" });
            var lobbyShown = _scenes.Any(sc => sc is MenuScene { Tag: "lobby" });
            if (Net.Room != null && lobbyShown)
            {
                Reset(Online.Room(this));
                return;
            }
            if (Net.Room == null && roomShown)
            {
                Net.ListRooms();
                Reset(Online.Lobby(this, L.T("net.leftRoom")));
                return;
            }
        }
        // Every screen gets a look (the room may be under a text field).
        foreach (var scene in _scenes.ToList()) scene.NetNote(note);
    }

    /// <summary>An online mission ended (after Enter): the server's result goes into the profile.</summary>
    public void FinishOnlineMission(RemoteMission mission)
    {
        if (mission.End is not { } end || mission.Def is not { } def) return;
        var chaptersBefore = Hub.ChaptersDone;
        var messages = Hub.ApplyOnlineResult(def, mission.Start.Scavenge, end);
        Save();
        var lines = messages.Select(m => Hub.Format(L, m)).ToList();
        if (mission.Survival is { } run)
            lines.Insert(0, run.Rank > 0 ? L.T(run.Team ? "survival.rankTeam" : "survival.rankSolo", run.Rank) : L.T("survival.noRank"));
        if (Hub.ChaptersDone > chaptersBefore)
            lines.Add(L.Has("chapter." + Hub.ChaptersDone + ".done") ? L.T("chapter." + Hub.ChaptersDone + ".done") : L.T("hub.chapterDone"));
        Net?.ClearMission();
        Net?.SetReady(false, Profile);
        Reset(Menus.Results(this, end.Success, lines, online: true, ending: JustFinishedStory(chaptersBefore)));
    }

    /// <summary>Where "back" goes from an online result: the room, the lobby, or the shelter if the connection is gone.</summary>
    public void BackOnline()
    {
        if (Net == null) Reset(Menus.Shelter(this));
        else if (Net.Room != null) Reset(Online.Room(this));
        else
        {
            Net.ListRooms();
            Reset(Online.Lobby(this, null));
        }
    }

    public void Dispose()
    {
        Disconnect();
        Voice.Dispose();
        _window.SetMouseCaptured(false);
        Audio.Dispose();
        Speech.Dispose();
        _window.Dispose();
    }
}
