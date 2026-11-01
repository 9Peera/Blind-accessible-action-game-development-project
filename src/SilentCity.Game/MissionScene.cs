using SilentCity.Core;
using SilentCity.Core.Net;

namespace SilentCity.Game;

/// <summary>
/// A level being played: a story mission, a scavenge run, the survival mode, or an online mission
/// (then <see cref="World"/> is the client's mirror and the server runs the real thing).
/// </summary>
internal sealed class MissionScene : IScene
{
    private const int VK_TAB = 0x09, VK_RETURN = 0x0D, VK_ESCAPE = 0x1B, VK_SPACE = 0x20,
        VK_END = 0x23, VK_HOME = 0x24, VK_LEFT = 0x25, VK_UP = 0x26, VK_RIGHT = 0x27, VK_DOWN = 0x28,
        VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_MENU = 0x12,
        VK_F1 = 0x70, VK_F3 = 0x72, VK_F4 = 0x73, VK_F5 = 0x74, VK_F6 = 0x75, VK_F9 = 0x78;

    private readonly GameApp _app;
    private readonly Random _rng = new();
    private PlayerInput _oneShots;
    private bool _paused;
    private bool _ended;

    private readonly uint[] _wallLoops = new uint[4];
    private readonly Dictionary<int, uint> _enemyLoops = new();
    private uint? _generatorLoop;
    private double _heartbeatAt;
    private double _beaconAt;
    private readonly Dictionary<int, double> _itemChimeAt = new();
    private readonly MouseTurner _turner = new();
    private int _lockedId = -1;
    private float _lastHeading = float.NaN;
    private readonly RemoteMission? _remote;
    private double _pinChimeAt;
    private bool _lagWarned;

    public GameWorld World { get; }
    /// <summary>Played on a server with a team.</summary>
    public bool Online => _remote != null;
    /// <summary>Walking around the open city.</summary>
    public bool City => World.Mode == WorldMode.City;
    private double _spotChimeAt;
    private bool Survival => World.Mode == WorldMode.Survival;
    private Localization L => _app.L;
    private Settings Settings => _app.Profile.Settings;

    /// <summary>The mouse is captured while playing (not in menus, not after the end).</summary>
    public bool WantsMouse => !_ended;

    public MissionScene(GameApp app, GameWorld world)
    {
        _app = app;
        World = world;
    }

    public MissionScene(GameApp app, RemoteMission mission) : this(app, mission.World)
    {
        _remote = mission;
    }

    // ------------------------------------------------------------------ scene

    public void Enter()
    {
        _app.SetAmbience(World.Mission?.Ambience ?? "ambience");
        _app.Audio.SetReverb(World.Mission?.Reverb ?? (City ? "none" : "room"));
        for (var i = 0; i < _wallLoops.Length; i++) _wallLoops[i] = _app.Audio.CreateLoop("wall_tone", relative: false);
        if (Survival) _app.Say(L.T("game.intro", World.Rules.Waves.Length));
    }

    public void Leave()
    {
        if (Online) _app.Voice.SetTalking(0);
        _app.Audio.SetReverb("none");
        foreach (var loop in _wallLoops) _app.Audio.DestroyLoop(loop);
        foreach (var loop in _enemyLoops.Values) _app.Audio.DestroyLoop(loop);
        _enemyLoops.Clear();
        if (_generatorLoop is { } g) _app.Audio.DestroyLoop(g);
        _generatorLoop = null;
    }

    public void Pause()
    {
        _paused = true;
        if (Online) _app.Voice.SetTalking(0);
        SilenceLoops();
        _app.DuckAmbience(true);
    }

    public void Resume()
    {
        _paused = false;
        _oneShots = default;
        World.L = _app.L; // the language may have changed in the settings
        if (!Online) World.AimAssist = _app.Profile.Settings.AimAssist;
        _app.DuckAmbience(false);
    }

    public void Update(float dt)
    {
        if (_remote != null) UpdateOnline(dt);
        else if (!_paused && !_ended)
        {
            World.Update(dt, BuildInput());
            if (World.Phase is WorldPhase.Victory or WorldPhase.Dead) _ended = true;
        }
        HandleEvents();
        UpdateAimSounds();
        UpdateSoundscape();
    }

    /// <summary>Online: move now, send the input, talk while V (out loud) or Z (radio) is held.</summary>
    private void UpdateOnline(float dt)
    {
        var net = _app.Net;
        if (net == null || net.Active != _remote) return;
        var playing = !_paused && !_ended && _remote!.End == null;
        net.UpdateMission(dt, playing ? BuildInput() : default);
        if (_remote!.End != null) _ended = true;

        var talk = !playing ? 0 : _app.IsDown('Z') ? 2 : _app.IsDown('V') ? 1 : 0;
        if (talk != _app.Voice.Talking)
        {
            var was = _app.Voice.Talking;
            if (!_app.Voice.SetTalking(talk)) { if (talk != 0) _app.Say(L.T("voice.noMic")); }
            else if (talk == 2 || was == 2) _app.Audio.PlayRelative(talk == 2 ? "radio_on" : "radio_off", gain: 0.5f);
        }

        // Say once if the server goes quiet (the connection itself dropping is handled by the app).
        if (_remote.SinceSnapshot > 3 && !_lagWarned) { _lagWarned = true; _app.Say(L.T("net.lag"), interrupt: false); }
        else if (_remote.SinceSnapshot < 1) _lagWarned = false;
    }

    /// <summary>E next to someone in the shelter: their menu (shopping changes the gear the server holds).</summary>
    private void OpenSpot(string spot)
    {
        _app.Audio.PlayRelative("menu_select", gain: 0.6f);
        if (spot == "board")
        {
            _app.Push(new MenuScene(_app, new Menu
            {
                Title = L.T("spot.board"),
                Intro = L.T("city.boardIntro"),
                Build = () => new List<MenuItem>
                {
                    MenuItem.Of(L.T("city.toRooms"), () => { _app.Pop(); _app.Net?.LeaveCity(); }),
                    MenuItem.Of(L.T("menu.back"), _app.Pop),
                },
            }) { OnRootEscape = _app.Pop });
            return;
        }
        _app.Push(Menus.ShelterSpot(_app, spot, () =>
        {
            _app.Save();
            if (_app.Net?.City == _remote) _app.Net?.UpdateLoadout(_app.Profile);
        }));
    }

    /// <summary>J in the city: today's contracts.</summary>
    private string DescribeContracts()
    {
        var net = _app.Net;
        if (net == null || net.ContractIds.Count == 0) return L.T("contract.none");
        var state = _app.Profile.Contracts;
        var lines = net.ContractIds
            .Select(id => _app.Data.Contracts.FirstOrDefault(c => c.Id == id))
            .Where(c => c != null)
            .Select(c => Contracts.Describe(L, c!, state));
        return L.T("contract.today") + ". " + string.Join(". ", lines);
    }

    /// <summary>Bag menu: use an item (online the server does it).</summary>
    public void UseItem(string itemId)
    {
        if (_remote != null) _app.Net?.UseItem(itemId);
        else World.UseItem(itemId);
    }

    private void Ask(QueryKind kind, Func<string> local)
    {
        if (_remote != null) _app.Net?.Query(kind);
        else _app.Say(local());
    }

    public void NetNote(ClientNote note)
    {
        if (note is MissionEndNote end && end.Mission == _remote) _ended = true;
    }

    /// <summary>Lock-on tick when an enemy enters the line of fire; compass click every 45°.</summary>
    private void UpdateAimSounds()
    {
        var p = World.Player;
        if (_paused || _ended || !p.Alive)
        {
            _lockedId = -1;
            _lastHeading = float.NaN;
            return;
        }

        if (Settings.LockTone)
        {
            // An enemy in the line of fire, or (in the arena) another player.
            var target = World.AimTarget();
            var rival = target == null && City ? World.AimPlayer(p) : null;
            var id = target?.Id ?? (rival != null ? -1000 - rival.Id : -1);
            var at = target?.Pos ?? rival?.Pos;
            if (at is { } pos && id != _lockedId)
            {
                var d = Vec2.Distance(p.Pos, pos);
                _app.Audio.PlayRelative("lock_on", 0, 0, -1, 0.55f, 1.5f - Math.Min(d, 20f) / 20f * 0.7f);
            }
            _lockedId = id;
        }

        if (Settings.CompassClicks && !float.IsNaN(_lastHeading))
        {
            var turned = MathF.Abs(Angles.Normalize180(p.Heading - _lastHeading));
            // Big jumps are snaps or "face nearest", which already make their own sound.
            if (turned is > 0 and < 40 && MouseTurner.CompassCrossed(_lastHeading, p.Heading) is var sector and >= 0)
                _app.Audio.PlayRelative(sector == 0 ? "compass_north" : "compass_tick", gain: 0.4f);
        }
        _lastHeading = p.Heading;
    }

    // ------------------------------------------------------------------ input

    private PlayerInput BuildInput()
    {
        bool shift = _app.IsDown(VK_SHIFT), ctrl = _app.IsDown(VK_CONTROL), alt = _app.IsDown(VK_MENU);
        var wasd = Settings.Wasd;
        // Forward: Up arrow, W (WASD layout) or the right mouse button held.
        var forward = _app.IsDown(VK_UP) || (wasd && _app.IsDown('W')) || _app.IsMouseDown(1);
        var back = _app.IsDown(VK_DOWN) || (wasd && _app.IsDown('S'));
        var input = new PlayerInput
        {
            Move = (forward ? 1 : 0) - (back ? 1 : 0),
            Run = shift && !ctrl,
            // Held trigger: automatic weapons keep firing (Space or the left button).
            FireHeld = _app.IsDown(VK_SPACE) || _app.IsMouseDown(0),
            Sneak = ctrl,
        };
        var lr = (_app.IsDown(VK_RIGHT) ? 1 : 0) - (_app.IsDown(VK_LEFT) ? 1 : 0);
        if (alt) input.Strafe = lr;
        else if (!shift) input.Turn = lr;
        if (wasd) input.Strafe += (_app.IsDown('D') ? 1 : 0) - (_app.IsDown('A') ? 1 : 0);
        input.Strafe = Math.Clamp(input.Strafe, -1, 1);

        // Mouse: left and right turn the player.
        _turner.Sensitivity = Settings.MouseSensitivity;
        _turner.Stepped = Settings.SteppedTurning;
        var dx = _app.TakeMouseDx();
        if (_app.MouseCaptured && dx != 0)
        {
            input.TurnDegrees = _turner.Feed(dx);
            if (_turner.LastSteps > 0) _app.Audio.PlayRelative("tick", gain: 0.35f, pitch: 1.3f);
        }

        input.MergeOneShots(_oneShots);
        _oneShots = default;
        return input;
    }

    /// <summary>Left fires, middle sonar, side buttons face the nearest enemy / reload. Right is held to walk.</summary>
    public void MouseButton(int button)
    {
        if (_ended) return;
        switch (button)
        {
            case 0: _oneShots.Fire = true; break;
            case 2: _oneShots.Sonar = true; break;
            case 3: _oneShots.Reload = true; break;       // back side button
            case 4: _oneShots.FaceNearest = true; break;  // forward side button
        }
    }

    /// <summary>The wheel steps through the weapons you own.</summary>
    public void MouseWheel(int notches)
    {
        if (_ended || World.Player.Weapons.Count < 2) return;
        var direction = Math.Sign(notches) * (Settings.InvertWheel ? 1 : -1); // away from you = previous slot
        var slots = World.Player.Weapons.Select(w => w.Def.Slot).OrderBy(s => s).ToList();
        var index = slots.IndexOf(World.Player.Current.Def.Slot);
        _oneShots.SwitchTo = slots[((index + direction) % slots.Count + slots.Count) % slots.Count];
    }

    public void Key(int vk, KeyMods mods)
    {
        if (_ended)
        {
            if (_remote != null && _remote.End == null) { _app.Say(L.T("net.waitResult")); return; }
            if (vk == VK_RETURN || (!Survival && vk == VK_ESCAPE)) EndScreen(vk);
            else if (Survival && vk == VK_ESCAPE) _app.Reset(Menus.MainMenu(_app));
            return;
        }

        switch (vk)
        {
            case VK_ESCAPE: _app.Push(Menus.Pause(_app, this)); return;
            case VK_TAB: _app.Push(Menus.Bag(_app, this)); return;
            case VK_F1:
                _app.Say((City ? L.T("help.city") + ". " : "") + L.T("help") + ". " + L.T("help.mouse") +
                         (Settings.Wasd ? ". " + L.T("help.wasd") : "") + (Online ? ". " + L.T("help.team") : ""));
                return;
            case VK_F3 when Online:
                _app.Say(L.T("net.aimFixed", L.T("aim." + World.Player.AimAssist)));
                return;
            case VK_F3:
                var s = _app.Profile.Settings;
                s.AimAssist = (s.AimAssist + 1) % World.Rules.AimAssistCones.Length;
                World.AimAssist = s.AimAssist;
                _app.Say(L.T("settings.aim", L.T("aim." + s.AimAssist)));
                return;
            case VK_F4: AudioDirectionTest(); return;
            case VK_F5:
                if (!Settings.Mouse) { _app.Say(L.T("settings.mouse", L.T("settings.off"))); return; }
                _app.ToggleMouseRelease();
                _app.Say(L.T(_app.MouseCaptured ? "mouse.released" : "mouse.grabbed"));
                return;
            case VK_HOME: _app.Speech.Say(_app.Log.First() ?? L.T("log.empty")); return;
            case VK_END: _app.Speech.Say(_app.Log.Last() ?? L.T("log.empty")); return;
            case >= VK_F6 and <= VK_F9:
                if (!SilentCity.Game.Online.QuickChatKey(_app, vk)) _app.Say(L.T("net.offlineOnly"));
                return;
            case VK_RETURN when Online:
                _app.Push(new TextInputScene(_app, L.T("chat.prompt"), "", Protocol.MaxChat, text =>
                {
                    if (text.Length > 0) _app.Net?.Chat(text);
                }));
                return;
        }

        var shift = mods.HasFlag(KeyMods.Shift);
        var alt = mods.HasFlag(KeyMods.Alt);
        switch (vk)
        {
            case VK_SPACE: _oneShots.Fire = true; break;
            case 'R': _oneShots.Reload = true; break;
            case 'Q': _oneShots.FaceNearest = true; break;
            case 'F': _oneShots.Sonar = true; break;
            case 'H': _oneShots.Heal = true; break;
            case 'E':
                if (City && World.Player.Active && World.ShelterSpotNear(World.Player.Pos) is { } spot) OpenSpot(spot);
                else _oneShots.Interact = true;
                break;
            case >= '1' and <= '9': _oneShots.SwitchTo = vk - '0'; break;
            case '0': _oneShots.SwitchTo = 10; break;
            case 'L': UseItem("lure"); break;
            case 'K': UseItem("sound_bomb"); break;
            case 'U': UseItem("holy_water"); break;
            case 'Y': UseItem("saisin"); break;
            case 'N': UseItem("shock_mine"); break;
            case 'C': Ask(QueryKind.Surroundings, () => World.DescribeSurroundings()); break;
            case 'T': Ask(QueryKind.Position, () => World.DescribePosition()); break;
            case 'A' when !Settings.Wasd: Ask(QueryKind.Status, () => World.DescribeStatus()); break;
            case 'X' when Settings.Wasd: Ask(QueryKind.Status, () => World.DescribeStatus()); break;
            case 'J' when City: _app.Say(DescribeContracts()); break;
            case 'J': Ask(QueryKind.Objective, () => World.DescribeObjective()); break;
            case 'P': Ask(QueryKind.Team, () => World.DescribeTeam(World.Player)); break;
            case 'G' when Online: _oneShots.Pin = true; break;
            case 'B':
                var st = _app.Profile.Settings;
                st.Beacon = !st.Beacon;
                _app.Say(L.T(st.Beacon ? "beacon.on" : "beacon.off"));
                break;
            case VK_LEFT when shift && !alt: _oneShots.Snap = -1; break;
            case VK_RIGHT when shift && !alt: _oneShots.Snap = 1; break;
        }
    }

    private void EndScreen(int vk)
    {
        if (_remote != null)
        {
            _app.FinishOnlineMission(_remote);
            return;
        }
        if (Survival)
        {
            World.Reset();
            _itemChimeAt.Clear();
            _turner.Reset();
            _ended = false;
            _app.Say(L.T("restart"));
            return;
        }
        _app.FinishMission(World);
    }

    /// <summary>Pause menu: leave the mission (counts as a failure).</summary>
    public void Abandon()
    {
        if (City)
        {
            // The server sends the bag back on the way out; then the app returns to the lobby.
            _app.Pop();
            _app.Net?.LeaveCity();
            return;
        }
        if (_remote != null)
        {
            // Leaving the room ends the mission for you (the server sends the result).
            _app.Pop();
            _app.Net?.LeaveRoom();
            return;
        }
        if (Survival)
        {
            _app.Reset(Menus.MainMenu(_app));
            return;
        }
        World.AbandonMission();
        _app.FinishMission(World);
    }

    private void AudioDirectionTest()
    {
        _app.Say(L.T("audio.test"));
        // Listener-relative: x right, z back. One chime per side, 2 m away.
        _app.Audio.PlayRelative("item_chime", 0, 0, -2, 0.8f, 1f, 1.6f);
        _app.Audio.PlayRelative("item_chime", 2, 0, 0, 0.8f, 1f, 2.4f);
        _app.Audio.PlayRelative("item_chime", 0, 0, 2, 0.8f, 1f, 3.2f);
        _app.Audio.PlayRelative("item_chime", -2, 0, 0, 0.8f, 1f, 4.0f);
    }

    // ------------------------------------------------------------------ events → sound

    private float Vary(float amount = 0.06f) => 1f + ((float)_rng.NextDouble() * 2 - 1) * amount;

    private static string StepSound(Tile t) => "step_" + (t is Tile.Door or Tile.LockedDoor ? "wood" : t.ToString().ToLowerInvariant());

    private string EnemySound(GameEvent e, string role, string fallback) =>
        e.Source != null && World.Data.Enemies.TryGetValue(e.Source, out var def) && def.Sounds.TryGetValue(role, out var name)
            ? name : fallback;

    private void PlayEnemy(GameEvent e, string role, string fallback, float gain = 1f, float pitch = 1f) =>
        _app.Audio.PlayAt(EnemySound(e, role, fallback), e.Pos, gain, pitch * Vary(), e.Delay, e.Height);

    /// <summary>Caused by a teammate (online), not by you or the world.</summary>
    private bool Other(GameEvent e) => e.From != 0 && e.From != World.LocalId;

    /// <summary>Your own sounds are attached to you; a teammate's come from where they are.</summary>
    private void Mine(GameEvent e, string name, float x = 0, float y = 0, float z = 0, float gain = 1f, float pitch = 1f, float delay = 0f)
    {
        if (Other(e)) _app.Audio.PlayAt(name, e.Pos, gain * 0.85f, pitch, delay, 1.2f);
        else _app.Audio.PlayRelative(name, x, y, z, gain, pitch, delay);
    }

    private void HandleEvents()
    {
        var audio = _app.Audio;
        foreach (var e in World.Events)
        {
            switch (e.Type)
            {
                case Ev.Announce:
                    if (e.Text != null) _app.SayLine(e.Text, e.Key, e.Interrupt);
                    break;

                case Ev.PlayerStep:
                    var stepGain = e.Value switch { 0 => 0.22f, 2 => 0.7f, _ => 0.45f };
                    Mine(e, StepSound(e.Material), 0, -1f, 0, stepGain, Vary());
                    if (Other(e)) audio.PlayAt("cloth", e.Pos, stepGain * 0.5f, Vary()); // teammates rustle, so they don't sound like you
                    break;
                case Ev.PlayerBump: audio.PlayAt("bump", e.Pos, 0.8f, Vary()); break;
                case Ev.PlayerHurt: Mine(e, "hurt", gain: 1f, pitch: Vary()); break;
                case Ev.PlayerDied: Mine(e, "death"); break;
                case Ev.TurnSnap: Mine(e, "tick", gain: 0.5f); break;
                case Ev.LowHealth: if (!Other(e)) _heartbeatAt = 0; break;

                case Ev.EnemyStep:
                    audio.PlayAt(StepSound(e.Material), e.Pos, 0.6f, 0.8f * Vary(), height: e.Height);
                    PlayEnemy(e, "step", "drag", e.Value >= (int)EnemyState.Chase ? 0.55f : 0.35f);
                    break;
                case Ev.EnemyVoice:
                    switch (e.Text)
                    {
                        case "idle_quiet": PlayEnemy(e, "idle", "groan", 0.35f); break;
                        case "fed": PlayEnemy(e, "fed", "groan"); break;
                        case "stunned": PlayEnemy(e, "stunned", "groan"); break;
                        default:
                            if (e.Value >= (int)EnemyState.Chase) PlayEnemy(e, "chase", "snarl");
                            else PlayEnemy(e, "idle", "groan", 0.85f, e.Value >= (int)EnemyState.Suspicious ? 1.12f : 1f);
                            break;
                    }
                    break;
                case Ev.EnemySuspicious: PlayEnemy(e, "suspicious", "sniff", 0.9f); break;
                case Ev.EnemyAlert: PlayEnemy(e, "alert", "shriek"); break;
                case Ev.EnemyWindup: PlayEnemy(e, "windup", "windup"); break;
                case Ev.EnemyAttackMiss: audio.PlayAt("swing", e.Pos, 0.7f, 0.7f, height: e.Height); break;
                case Ev.EnemyEat: PlayEnemy(e, "eat", "pob_eat", 0.9f); break;
                case Ev.EnemyStunned: audio.PlayAt("stun", e.Pos, 0.9f, Vary(), height: e.Height); break;
                case Ev.EnemyDeath: PlayEnemy(e, "death", "enemy_death"); break;

                case Ev.WeaponFire:
                    var silenced = e.Value > 0;
                    Mine(e, e.Text ?? "pistol_fire", 0, 0, -0.3f, silenced ? 0.35f : 1f, (silenced ? 1.5f : 1f) * Vary(0.03f));
                    break;
                case Ev.MeleeSwing: Mine(e, e.Text ?? "swing", 0, 0, -0.4f, 0.8f, Vary()); break;
                case Ev.WeaponHit: audio.PlayAt("hit", e.Pos, 1f, Vary(), height: e.Height); break;
                case Ev.WeaponCrit: audio.PlayAt("crit", e.Pos, 1f, height: e.Height); break;
                case Ev.WeaponKill: audio.PlayAt("hit", e.Pos, 1f, Vary(), height: e.Height); break;
                case Ev.Backstab: audio.PlayAt("backstab", e.Pos, 1f, height: e.Height); break;
                case Ev.WeaponMiss:
                    if (e.Value > 0) audio.PlayAt(e.Text == "crossbow" ? "bump" : "ricochet", e.Pos, 0.6f, Vary(0.1f), e.Value / 300f);
                    break;
                case Ev.DryFire: Mine(e, "dry", 0, 0, -0.3f); break;
                case Ev.Reload: Mine(e, "reload_start", 0, -0.3f, -0.3f, 0.8f, e.Text == "shotgun" ? 0.8f : 1f); break;
                case Ev.ReloadDone: Mine(e, "reload_done", 0, -0.3f, -0.3f, 0.8f, e.Text == "crossbow" ? 0.7f : 1f); break;
                case Ev.WeaponSwitch: Mine(e, "switch", gain: 0.7f); break;

                case Ev.SonarPing: Mine(e, "sonar_ping", 0, 0.3f, 0, 0.7f); break;
                case Ev.SonarEcho:
                    // Closer walls answer sooner and higher; doors sound hollow.
                    var echoPitch = 1.6f - Math.Min(e.Value, 15f) / 15f * 0.8f;
                    audio.PlayAt(e.Text == "door" ? "sonar_door" : "sonar_echo", e.Pos, 0.9f, echoPitch, e.Delay);
                    break;
                case Ev.SonarEnemyEcho: audio.PlayAt("sonar_enemy", e.Pos, 1f, 1f, e.Delay, e.Height); break;

                case Ev.ItemPickup:
                    Mine(e, e.Value >= 3 ? "item_legendary" : e.Value >= 2 ? "item_rare" : "pickup", gain: 0.8f, delay: e.Delay);
                    break;
                case Ev.ItemDropped: audio.PlayAt(e.Value >= 2 ? "item_rare" : "item_chime", e.Pos, 0.6f, 1f, e.Delay); break;
                case Ev.Heal: Mine(e, "heal", gain: 0.8f); break;
                case Ev.StimStart: Mine(e, "stim", gain: 0.8f); break;
                case Ev.BatteryUsed: Mine(e, "battery_swap", gain: 0.7f); break;
                case Ev.TooHeavy: Mine(e, "too_heavy", gain: 0.8f); break;

                case Ev.DoorOpen: audio.PlayAt("door_open", e.Pos, 0.8f, Vary()); break;
                case Ev.DoorLocked: audio.PlayAt("door_locked", e.Pos, 0.9f); break;
                case Ev.DoorUnlocked: audio.PlayAt("door_unlock", e.Pos, 0.9f); break;

                case Ev.WaveStart: Mine(e, "wave_start", gain: 0.9f); break;
                case Ev.WaveCleared: Mine(e, "wave_clear", gain: 0.8f); break;
                case Ev.Victory: Mine(e, "victory", gain: 0.9f); break;

                case Ev.ObjectiveProgress: Mine(e, "progress", gain: 0.7f, delay: 0.3f); break;
                case Ev.StageComplete: Mine(e, "stage_complete", gain: 0.8f, delay: 0.4f); break;
                case Ev.MissionComplete: Mine(e, "victory", gain: 0.9f, delay: 0.6f); break;

                case Ev.SurvivorFound: audio.PlayAt("pickup", e.Pos, 0.8f); break;
                case Ev.SurvivorStep: audio.PlayAt(StepSound(e.Material), e.Pos, 0.5f, 1.1f * Vary()); break;
                case Ev.SurvivorCall: audio.PlayAt("survivor_call", e.Pos, e.Value > 0 ? 0.6f : 0.9f, Vary(0.03f)); break;

                case Ev.GeneratorStart: audio.PlayAt("generator_start", e.Pos, 1f); break;
                case Ev.GeneratorDone: Mine(e, "generator_done", gain: 0.8f); break;

                case Ev.BossIntro: PlayEnemy(e, "intro", "shriek"); break;
                case Ev.BossWindup: PlayEnemy(e, "windup", "windup"); break;
                case Ev.BossCharge:
                    if (e.Text == "broadcast")
                    {
                        audio.PlayAt("announcer_broadcast", e.Pos, 1f, height: e.Height);
                        audio.PlayRelative("static_burst", gain: 0.6f);
                    }
                    else PlayEnemy(e, "charge", "swing");
                    break;
                case Ev.BossStunned:
                    audio.PlayAt(e.Source switch { "pusom" => "power_down", "announcer" => "static_burst", _ => "wall_crash" }, e.Pos, 1f);
                    PlayEnemy(e, "stunned", "groan", 0.9f);
                    break;
                case Ev.BossSummon: PlayEnemy(e, "summon", "shriek"); break;
                case Ev.BossWhisper: PlayEnemy(e, "whisper", "groan", 0.9f); break;

                // Chapter 2
                case Ev.Breath: PlayEnemy(e, "breath", "stalker_breath", 0.7f); break;
                case Ev.GhostWail: PlayEnemy(e, "wail", "ghost_wail", 1f); break;
                case Ev.GhostVanish: PlayEnemy(e, "vanish", "ghost_vanish", 0.8f); break;
                case Ev.Stomp: PlayEnemy(e, "stomp", "stomp", 1f); break;
                case Ev.RailRumble:
                    // The rails shake under everyone near the track.
                    if (Vec2.Distance(e.Pos, World.Player.Pos) <= 32) audio.PlayRelative("rail_rumble_near", 0, -1.2f, 0, 0.9f);
                    break;
                case Ev.DevicePlaced:
                    audio.PlayAt(e.Text switch { "saisin" => "saisin_chime", "fire" => "fire_crackle", _ => "device_place" }, e.Pos, 0.7f);
                    break;
                case Ev.DeviceBeep:
                    var (beep, beepGain, beepHeight) = e.Text switch
                    {
                        "saisin" => ("saisin_chime", 0.35f, 0f),
                        "fire" => ("fire_crackle", 0.6f, 0f),
                        "steam_warn" => ("steam_warn", 0.8f, 0f),
                        "steam_blast" => ("steam_blast", 1f, 0.3f),
                        "pylon" => ("pylon_hum", 0.45f, 3f),
                        "mine" => ("mine_beep", 0.3f, 0f),
                        "mine_armed" => ("mine_armed", 0.5f, 0f),
                        "speaker" => ("speaker_crackle", 0.35f, 3f),
                        "booth" => ("speaker_crackle", 0.2f, 2f),
                        _ => ("lure_beep", 0.6f, 0f),
                    };
                    audio.PlayAt(beep, e.Pos, beepGain, height: beepHeight);
                    break;

                // Chapter 3
                case Ev.MimicCall: audio.PlayAt(e.Text ?? "help_call", e.Pos, 0.9f); break;
                case Ev.HolySplash: audio.PlayAt("holy_splash", e.Pos, 0.9f); break;

                // Chapter 4
                case Ev.ProjectileFire: PlayEnemy(e, "fire", "rivet_fire"); break;
                case Ev.Projectile: audio.PlayAt("rivet_whiz", e.Pos, 0.8f, 1f, 0, e.Height); break;
                case Ev.ProjectileHit:
                    if (e.Text == "player") audio.PlayAt("rivet_hit", e.Pos, 1f, height: 1.2f);
                    else if (e.Text == "wall") audio.PlayAt("rivet_wall", e.Pos, 0.8f, Vary(), height: 1.2f);
                    break;
                case Ev.KahangRise: PlayEnemy(e, "rise", "kahang_rise", 0.9f); break;
                case Ev.KahangLand: PlayEnemy(e, "land", "kahang_land", 1f); break;
                case Ev.ArcChain: audio.PlayAt("arc_zap", e.Pos, 0.8f, 1f + 0.12f * e.Value, height: 1.2f); break;
                case Ev.PylonCut: audio.PlayAt("pylon_cut", e.Pos, 0.7f, 1f + 0.15f * e.Value, height: 1.5f); break;
                case Ev.PylonOff: audio.PlayAt("pylon_off", e.Pos, 1f, height: 2f); break;
                case Ev.PylonOn: audio.PlayAt("pylon_on", e.Pos, 1f, height: 2f); break;

                // Chapter 5
                case Ev.Broadcast: audio.PlayAt("broadcast_blare", e.Pos, 1f, Vary(0.03f), height: 3f); break;
                case Ev.SpeakerOff: audio.PlayAt("speaker_off", e.Pos, 1f, height: 3f); break;
                case Ev.AnnouncerVoice:
                    // The real voice is clear; the echoes come a moment later, thinner.
                    audio.PlayAt(e.Value > 0 ? "announcer_voice" : "announcer_echo", e.Pos, e.Value > 0 ? 1f : 0.75f, 1f, e.Delay, 2f);
                    break;
                case Ev.DeviceTick: audio.PlayAt("bomb_tick", e.Pos, 0.7f, e.Value <= 1 ? 1.4f : 1f); break;
                case Ev.Explosion: audio.PlayAt(e.Text == "shock" ? "mine_shock" : "explosion", e.Pos, 1f); break;

                // The open city
                case Ev.ZoneEnter:
                    audio.PlayRelative(e.Text switch { "safe" => "zone_safe", "arena" => "zone_arena", _ => "zone" }, gain: 0.5f);
                    break;
                case Ev.PlayerRespawn: Mine(e, "respawn", gain: 0.8f); break;
                case Ev.ArenaHit:
                    if (Other(e)) audio.PlayAt("hit", e.Pos, 0.9f, Vary(), height: 1.2f);
                    else audio.PlayRelative("hurt", gain: 1f, pitch: Vary());
                    break;
                case Ev.ArenaKo: audio.PlayAt("arena_ko", e.Pos, 1f); break;

                // Team play: these come from where the teammate is.
                case Ev.PlayerDowned: Mine(e, "downed", gain: 1f); break;
                case Ev.PlayerDownCall:
                    if (Other(e)) audio.PlayAt("help_call", e.Pos, 0.9f);
                    else audio.PlayRelative("heartbeat", 0, -0.2f, 0, 0.7f, 0.8f);
                    break;
                case Ev.ReviveStart: audio.PlayAt("revive_start", e.Pos, 0.8f); break;
                case Ev.ReviveStop: audio.PlayAt("revive_stop", e.Pos, 0.8f); break;
                case Ev.PlayerRevived: audio.PlayAt("revive_done", e.Pos, 0.9f); break;
                case Ev.TeamPin: audio.PlayAt("pin_drop", e.Pos, 0.9f); break;
            }
        }
        World.Events.Clear();
    }

    // ------------------------------------------------------------------ continuous sound

    private void SilenceLoops()
    {
        foreach (var l in _wallLoops) _app.Audio.SetLoopGain(l, 0);
        foreach (var l in _enemyLoops.Values) _app.Audio.SetLoopGain(l, 0);
        if (_generatorLoop is { } g) _app.Audio.SetLoopGain(g, 0);
    }

    private void UpdateSoundscape()
    {
        var audio = _app.Audio;
        var p = World.Player;
        audio.SetListener(p.Pos, p.Heading);
        var active = !_paused && !_ended && p.Alive;
        if (!active)
        {
            SilenceLoops();
            return;
        }

        // Wall proximity: a soft hum from a wall within 1.6 m (front, right, back, left).
        float[] pitches = { 1.15f, 1.0f, 0.85f, 1.0f };
        for (var i = 0; i < 4; i++)
        {
            var angle = p.Heading + i * 90f;
            var d = World.Map.Raycast(p.Pos, angle, 2f);
            if (d >= 1.6f)
            {
                audio.SetLoopGain(_wallLoops[i], 0);
                continue;
            }
            var hitPoint = p.Pos + Vec2.FromHeading(angle) * Math.Max(0.3f, d);
            audio.SetLoop(_wallLoops[i], hitPoint, 0.04f + (1.6f - d) / 1.6f * 0.22f, pitches[i]);
        }

        // Heartbeat below 40 health, faster as it drops.
        if (p.Hp < 40 && audio.Clock >= _heartbeatAt)
        {
            audio.PlayRelative("heartbeat", 0, -0.2f, 0, 0.9f);
            _heartbeatAt = audio.Clock + 0.45 + p.Hp / 40f * 0.55f;
        }

        // Items ping so they can be found by ear: objectives clearly, finds sparkle, loot softly.
        foreach (var item in World.Items)
        {
            if (!_itemChimeAt.TryGetValue(item.Id, out var at))
            {
                _itemChimeAt[item.Id] = audio.Clock + _rng.NextDouble() * 2.5;
                continue;
            }
            if (audio.Clock < at) continue;
            var category = item.Contents != null ? "bag" : World.Data.Items.TryGetValue(item.ItemId, out var def) ? def.Category : "";
            var (sound, gain, pitch, every) = category switch
            {
                "quest" => ("objective_ping", 0.55f, 1f, 2.0),
                "tape" or "blueprint" or "charm" => ("find_chime", 0.45f, 1f, 2.5),
                "bag" => ("bag_chime", 0.55f, 1f, 2.5),
                _ when item.Rarity >= 2 => ("item_rare", 0.35f, 1f, 2.5),
                _ => ("item_chime", 0.3f, item.ItemId switch { "medkit" or "bandage" => 0.8f, "battery" => 1.25f, _ => 1f }, 2.5),
            };
            audio.PlayAt(sound, item.Pos, gain, pitch);
            _itemChimeAt[item.Id] = audio.Clock + every;
        }
        if (_itemChimeAt.Count > World.Items.Count + 30)
        {
            var live = World.Items.Select(i => i.Id).ToHashSet();
            foreach (var id in _itemChimeAt.Keys.Where(k => !live.Contains(k)).ToList()) _itemChimeAt.Remove(id);
        }

        // Guide beacon from the next objective.
        if (_app.Profile.Settings.Beacon && World.BeaconTarget is { } target && audio.Clock >= _beaconAt)
        {
            var near = Vec2.Distance(target, p.Pos) < 4;
            audio.PlayAt("beacon", target, 0.5f, near ? 1.25f : 1f);
            _beaconAt = audio.Clock + (near ? 1.0 : 1.6);
        }

        // Looping sounds attached to enemies (the nurse's cart).
        foreach (var e in World.Enemies)
        {
            if (e.Def.LoopSound == null) continue;
            if (!_enemyLoops.TryGetValue(e.Id, out var loop))
            {
                loop = audio.CreateLoop(e.Def.LoopSound, relative: false);
                _enemyLoops[e.Id] = loop;
            }
            audio.SetLoop(loop, e.Pos, e.LoopGain * 0.9f, e.LoopPitch, e.Def.SoundHeight);
        }
        foreach (var id in _enemyLoops.Keys.Where(id => World.Enemies.All(e => e.Id != id)).ToList())
        {
            audio.DestroyLoop(_enemyLoops[id]);
            _enemyLoops.Remove(id);
        }

        // In the city: the shelter sounds like the shelter, and the people in it can be found by ear.
        if (City)
        {
            var home = World.InSafeZone(p.Pos);
            _app.SetAmbience(home ? "hub_ambience" : "ambience");
            if (home && audio.Clock >= _spotChimeAt)
            {
                var pitch = 0.8f;
                foreach (var (marker, _) in GameWorld.ShelterSpots)
                {
                    foreach (var spot in World.Map.Marker(marker))
                        if (Vec2.Distance(spot, p.Pos) <= 14) audio.PlayAt("spot_chime", spot, 0.35f, pitch, height: 1.2f);
                    pitch += 0.12f;
                }
                _spotChimeAt = audio.Clock + 3.0;
            }
        }

        // Pins dropped by the team chime where they are.
        if (World.Pins.Count > 0 && audio.Clock >= _pinChimeAt)
        {
            foreach (var pin in World.Pins) audio.PlayAt("pin_chime", pin.Pos, 0.5f);
            _pinChimeAt = audio.Clock + 1.5;
        }

        // The generator, once it runs.
        if (World.GeneratorRunning && World.Generator is { } gen)
        {
            _generatorLoop ??= audio.CreateLoop("generator_loop", relative: false);
            audio.SetLoop(_generatorLoop.Value, gen, 0.45f, 1f);
        }
    }
}
