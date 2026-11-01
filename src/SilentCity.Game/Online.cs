using SilentCity.Core;
using SilentCity.Core.Net;

namespace SilentCity.Game;

/// <summary>Online screens: connecting, the lobby (list of rooms) and a room (team getting ready).</summary>
internal static class Online
{
    private const int VK_F6 = 0x75, VK_F9 = 0x78;

    private static MenuItem Back(MenuScene scene, GameApp app) => new() { Label = () => app.L.T("menu.back"), Activate = () => scene.Back() };

    private static string Title(GameApp app, string missionId, bool scavenge)
    {
        var m = app.Data.FindMission(missionId);
        var title = m != null ? app.L.T(m.TitleKey) : missionId;
        return scavenge ? app.L.T("hub.missionReplay", title) : title;
    }

    private static void AskChat(GameApp app)
    {
        app.Push(new TextInputScene(app, app.L.T("chat.prompt"), "", Protocol.MaxChat, text =>
        {
            if (text.Length > 0) app.Net?.Chat(text);
        }));
    }

    /// <summary>F6–F9: the quick messages ("help!", "follow me"…), in rooms and in missions.</summary>
    public static bool QuickChatKey(GameApp app, int vk)
    {
        if (vk is < VK_F6 or > VK_F9 || app.Net == null) return false;
        app.Net.QuickChat(vk - VK_F6);
        return true;
    }

    // ================================================================== connect

    public static Menu Connect(GameApp app, MenuScene scene)
    {
        var s = app.Profile.Settings;
        return new Menu
        {
            Title = app.L.T("net.title"),
            Intro = app.L.T("net.intro"),
            Build = () => new List<MenuItem>
            {
                new() { Label = () => app.L.T("net.connect", s.ServerAddress), Activate = app.Connect },
                new()
                {
                    Label = () => app.L.T("net.address", s.ServerAddress),
                    Activate = () => app.Push(new TextInputScene(app, app.L.T("net.addressPrompt"), s.ServerAddress, 100, text =>
                    {
                        if (text.Length == 0) return;
                        s.ServerAddress = text;
                        app.Save();
                    })),
                },
                new()
                {
                    Label = () => app.L.T("net.name", s.PlayerName.Length > 0 ? s.PlayerName : Environment.UserName),
                    Activate = () => app.Push(new TextInputScene(app, app.L.T("net.namePrompt"), s.PlayerName, Protocol.MaxName, text =>
                    {
                        s.PlayerName = SilentCity.Core.Net.Lobby.CleanName(text, "");
                        app.Save();
                    })),
                },
                MenuItem.Of(app.L.T("net.help"), () => app.Say(app.L.T("help.online"))),
                Back(scene, app),
            },
        };
    }

    // ================================================================== lobby

    public static MenuScene Lobby(GameApp app, string? greeting)
    {
        MenuScene scene = null!;
        var announceCount = false;
        var wantBoard = false;
        var root = new Menu
        {
            Title = app.L.T("net.lobby"),
            OnEscape = () => scene.Open(new Menu
            {
                Title = app.L.T("net.disconnectConfirm"),
                Build = () => new List<MenuItem>
                {
                    MenuItem.Of(app.L.T("menu.yes"), () => Disconnect(app)),
                    MenuItem.Of(app.L.T("menu.no"), () => scene.Back()),
                },
            }),
            Build = () =>
            {
                var l = app.L;
                var net = app.Net;
                var items = new List<MenuItem>();
                if (app.Data.City != null && net != null)
                    items.Add(MenuItem.Of(l.T("net.enterCity", net.CityPlayers), () =>
                    {
                        if (app.Hub.BackpackWeight > app.Hub.Capacity) { app.Say(l.T("net.tooHeavy")); return; }
                        app.Say(l.T("net.enteringCity"));
                        net.EnterCity(app.Profile);
                    }));
                items.Add(MenuItem.Of(l.T("net.create"), () => scene.Open(CreateRoom(app, scene))));
                if (app.Data.Survival != null)
                {
                    items.Add(MenuItem.Of(l.T("net.survival"), () => app.Net?.CreateRoom(app.Data.Survival.Mission.Id, false)));
                    items.Add(MenuItem.Of(l.T("net.leaderboard"), () =>
                    {
                        if (app.Net == null) return;
                        wantBoard = true;
                        app.Say(l.T("board.loading"));
                        app.Net.GetLeaderboard(false);
                    }));
                    items.Add(MenuItem.Of(l.T("net.survivalHelp"), () => app.Say(l.T("help.survival"))));
                }
                if (net == null) return items;
                if (net.Rooms.Count == 0) items.Add(MenuItem.Of(l.T("net.noRooms")));
                foreach (var r in net.Rooms)
                {
                    var room = r;
                    var label = l.T("net.room", Title(app, room.MissionId, room.Scavenge), room.Players, room.MaxPlayers, room.Host);
                    if (room.Playing) label += ", " + l.T("net.playing");
                    else if (room.Players >= room.MaxPlayers) label += ", " + l.T("net.full");
                    items.Add(MenuItem.Of(label, () => net.JoinRoom(room.Id)));
                }
                items.Add(MenuItem.Of(l.T("net.refresh"), () => { announceCount = true; net.ListRooms(); }));
                items.Add(MenuItem.Of(l.T("chat.send"), () => AskChat(app)));
                items.Add(MenuItem.Of(l.T("net.disconnect"), () => Disconnect(app)));
                return items;
            },
        };
        scene = new MenuScene(app, root)
        {
            Tag = "lobby",
            Ambience = "hub_ambience",
            Greeting = greeting,
            OnKey = (vk, _) => QuickChatKey(app, vk),
            OnNet = note =>
            {
                if (note is LeaderboardNote board && wantBoard)
                {
                    wantBoard = false;
                    // Switching weeks replaces the open board instead of stacking another.
                    if (scene.Current.Tag == "board") scene.Back(false);
                    scene.Open(BoardMenu(app, scene, board.Board, board.LastWeek, () =>
                    {
                        wantBoard = true;
                        app.Net?.GetLeaderboard(!board.LastWeek);
                    }));
                    return;
                }
                if (note is not RoomListNote list) return;
                scene.RefreshRoot();
                if (!announceCount) return;
                announceCount = false;
                app.Say(app.L.T("net.roomCount", list.Rooms.Count), interrupt: false);
            },
        };
        return scene;
    }

    /// <summary>The weekly board, read top to bottom: solo runs, then team runs.</summary>
    private static Menu BoardMenu(GameApp app, MenuScene scene, BoardInfo board, bool lastWeek, Action switchWeek)
    {
        var l = app.L;
        string Time(int seconds) => l.T("time.minSec", seconds / 60, seconds % 60);
        return new Menu
        {
            Tag = "board",
            Title = l.T(lastWeek ? "board.lastTitle" : "board.title", board.Week),
            Intro = l.T("board.resets"),
            Build = () =>
            {
                var items = new List<MenuItem>();
                foreach (var (key, list) in new[] { ("board.solo", board.Solo), ("board.team", board.Team) })
                {
                    items.Add(MenuItem.Of(l.T(key) + (list.Count == 0 ? ". " + l.T("board.empty") : "")));
                    for (var i = 0; i < list.Count; i++)
                    {
                        var e = list[i];
                        items.Add(MenuItem.Of(l.T("board.entry", i + 1, e.Names, e.Waves, e.Kills, Time(e.Seconds))));
                    }
                }
                items.Add(MenuItem.Of(l.T(lastWeek ? "board.thisWeek" : "board.lastWeek"), switchWeek));
                items.Add(Back(scene, app));
                return items;
            },
        };
    }

    private static void Disconnect(GameApp app)
    {
        app.Disconnect();
        app.Say(app.L.T("net.disconnected"));
        app.Reset(Menus.Shelter(app));
    }

    /// <summary>Missions you can host: your next story mission, anything finished again, or a scavenge run.</summary>
    private static Menu CreateRoom(GameApp app, MenuScene scene) => new()
    {
        Title = app.L.T("net.create"),
        Build = () =>
        {
            var l = app.L;
            var hub = app.Hub;
            var items = new List<MenuItem>();
            foreach (var m in app.Data.Missions)
            {
                var mission = m;
                var done = app.Profile.Completed.Contains(m.Id);
                if (done || hub.NextStoryMission == m)
                    items.Add(MenuItem.Of(l.T(m.TitleKey), () => { app.Net?.CreateRoom(mission.Id, false); scene.Back(false); }));
                if (done)
                    items.Add(MenuItem.Of(l.T("hub.missionReplay", l.T(m.TitleKey)), () => { app.Net?.CreateRoom(mission.Id, true); scene.Back(false); }));
            }
            items.Add(Back(scene, app));
            return items;
        },
    };

    // ================================================================== room

    public static MenuScene Room(GameApp app)
    {
        MenuScene scene = null!;
        var net = app.Net!;
        RoomMember? Me() => net.Room?.Members.FirstOrDefault(m => m.ConnId == net.MyId);
        MissionDef? Mission() => app.Data.FindMission(net.Room?.MissionId ?? "");

        var root = new Menu
        {
            Title = app.L.T("net.roomTitle", Title(app, net.Room?.MissionId ?? "", net.Room?.Scavenge ?? false)),
            OnEscape = () => net.LeaveRoom(),
            Build = () =>
            {
                var l = app.L;
                var room = net.Room;
                var items = new List<MenuItem>();
                if (room == null) return items;
                items.Add(new MenuItem
                {
                    Label = () => l.T("net.readyItem", l.T(Me()?.Ready == true ? "menu.yes" : "menu.no")),
                    Activate = () =>
                    {
                        var weight = app.Hub.BackpackWeight;
                        if (Me()?.Ready != true && weight > app.Hub.Capacity)
                        {
                            app.Say(l.T("net.tooHeavy"));
                            return;
                        }
                        net.SetReady(Me()?.Ready != true, app.Profile);
                    },
                });
                if (net.IsHost)
                    items.Add(MenuItem.Of(l.T("net.start"), () =>
                    {
                        if (room.Members.Any(m => !m.Ready)) app.Say(l.T("net.notReady"));
                        else net.StartGame();
                    }));
                foreach (var m in room.Members)
                {
                    var label = m.Name;
                    if (m.ConnId == room.HostId) label += ", " + l.T("net.host");
                    if (m.ConnId == net.MyId) label += ", " + l.T("net.you");
                    label += ", " + l.T(m.Ready ? "net.isReady" : "net.isNotReady");
                    items.Add(MenuItem.Of(label));
                }
                if (Mission() is { } mission && !room.Scavenge)
                    items.Add(MenuItem.Of(l.T("hub.briefAgain"), () => app.SayKey(mission.BriefingKey)));
                items.Add(MenuItem.Of(l.T("chat.send"), () => AskChat(app)));
                items.Add(MenuItem.Of(l.T("net.leave"), () => net.LeaveRoom()));
                return items;
            },
        };
        var greeting = app.L.T(net.IsHost ? "net.roomCreated" : "net.roomJoined") + ". " + app.L.T("help.room");
        scene = new MenuScene(app, root)
        {
            Tag = "room",
            Ambience = "hub_ambience",
            Greeting = greeting,
            OnKey = (vk, _) => QuickChatKey(app, vk),
            OnNet = note =>
            {
                if (note is not RoomStateNote { Previous: { } before } change) return;
                AnnounceChanges(app, net, before, change.Room);
                scene.RefreshRoot();
            },
        };
        return scene;
    }

    private static void AnnounceChanges(GameApp app, GameClient net, RoomState before, RoomState now)
    {
        var l = app.L;
        foreach (var m in now.Members.Where(m => before.Members.All(b => b.ConnId != m.ConnId)))
        {
            app.Audio.PlayRelative("player_join", gain: 0.6f);
            app.Say(l.T("net.joined", m.Name), interrupt: false);
        }
        foreach (var b in before.Members.Where(b => now.Members.All(m => m.ConnId != b.ConnId)))
        {
            app.Audio.PlayRelative("player_leave", gain: 0.6f);
            app.Say(l.T("net.leftPlayer", b.Name), interrupt: false);
        }
        foreach (var m in now.Members)
        {
            if (before.Members.FirstOrDefault(b => b.ConnId == m.ConnId) is not { } old || old.Ready == m.Ready) continue;
            app.Audio.PlayRelative("ready", gain: 0.5f, pitch: m.Ready ? 1.2f : 0.8f);
            var name = m.ConnId == net.MyId ? l.T("net.you") : m.Name;
            app.Say(l.T(m.Ready ? "net.becameReady" : "net.becameNotReady", name), interrupt: false);
        }
        if (now.HostId != before.HostId && now.HostId == net.MyId) app.Say(l.T("net.youHost"), interrupt: false);
        if (now.Members.Count > 1 && now.Members.All(m => m.Ready) && before.Members.Any(m => !m.Ready))
            app.Say(l.T(now.HostId == net.MyId ? "net.allReadyHost" : "net.allReady"), interrupt: false);
    }
}
