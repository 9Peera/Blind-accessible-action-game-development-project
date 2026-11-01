using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;

namespace SilentCity.Core.Net;

/// <summary>
/// The online server: a lobby of rooms, each room running one authoritative <see cref="GameWorld"/>
/// for up to 4 players. Single-threaded: call <see cref="Tick"/> about 20 times a second.
/// Players' profiles stay on their own computers; the server checks the loadout they bring.
/// </summary>
public sealed partial class GameServer : IDisposable
{
    public const float TickSeconds = 0.05f;
    private const int Substeps = 3;

    private sealed class Client
    {
        public required int Id { get; init; }
        public required Connection Conn { get; init; }
        public string? Name { get; set; }
        public string Lang { get; set; } = "th";
        public Room? Room { get; set; }
        public bool Ready { get; set; }
        public (Loadout Loadout, int Aim)? Loadout { get; set; }
        public int PlayerId { get; set; }
        public SnapshotWriter Snapshots { get; set; } = new();
        public Queue<double> ChatTimes { get; } = new();
        public double VoiceNoiseAt { get; set; }
        /// <summary>Walking around the open city (never at the same time as being in a room).</summary>
        public bool InCity { get; set; }
        public ContractState Contracts { get; set; } = new();
        /// <summary>The world this client plays in right now: its mission, or the city.</summary>
        public GameWorld? World(GameServer s) => Room?.World ?? (InCity ? s._city : null);
    }

    private sealed class Room
    {
        public required int Id { get; init; }
        public required MissionDef Mission { get; init; }
        public bool Scavenge { get; init; }
        public required Client Host { get; set; }
        public List<Client> Members { get; } = new();
        public GameWorld? World { get; set; }
        public bool Playing => World != null;
    }

    private readonly GameData _data;
    private readonly Dictionary<string, Localization> _langs;
    private readonly TcpListener _listener;
    private readonly ConcurrentQueue<TcpClient> _accepted = new();
    private readonly List<Client> _clients = new();
    private readonly List<Room> _rooms = new();
    private readonly Action<string> _log;
    private readonly Random _rng = new();
    private int _nextClient = 1;
    private int _nextRoom = 1;
    private double _clock;

    public int Port { get; }
    public int ClientCount => _clients.Count;
    public int RoomCount => _rooms.Count;
    /// <summary>The missions being played right now (for tests and monitoring).</summary>
    public IReadOnlyList<GameWorld> Worlds => _rooms.Where(r => r.World != null).Select(r => r.World!).ToList();

    private readonly Leaderboard _board;
    /// <summary>The weekly survival board (for tests and monitoring).</summary>
    public Leaderboard Board => _board;

    /// <param name="saveDir">Where the weekly leaderboards are kept (null: in memory only).</param>
    /// <param name="utcNow">The clock for the weekly boards (tests).</param>
    public GameServer(GameData data, string dataDir, int port, Action<string>? log = null, string? saveDir = null, Func<DateTime>? utcNow = null)
    {
        _data = data;
        _board = new Leaderboard(saveDir, utcNow, log);
        _langs = new Dictionary<string, Localization>
        {
            ["th"] = Localization.Load(dataDir, "th"),
            ["en"] = Localization.Load(dataDir, "en"),
        };
        _log = log ?? (_ => { });
        _listener = new TcpListener(IPAddress.Any, port);
        _listener.Start();
        Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        _ = Task.Run(AcceptLoop);
        _log($"Listening on port {Port}");
    }

    private async Task AcceptLoop()
    {
        while (true)
        {
            try { _accepted.Enqueue(await _listener.AcceptTcpClientAsync()); }
            catch (Exception ex) when (ex is SocketException or ObjectDisposedException) { return; }
        }
    }

    // ------------------------------------------------------------------ tick

    public void Tick(float dt = TickSeconds)
    {
        _clock += dt;
        while (_accepted.TryDequeue(out var tcp))
        {
            var c = new Client { Id = _nextClient++, Conn = new Connection(tcp) };
            _clients.Add(c);
            _log($"#{c.Id} connected from {c.Conn.Remote}");
        }

        foreach (var c in _clients.ToList())
        {
            for (var n = 0; n < 200 && c.Conn.TryReceive(out var data); n++)
            {
                try { Handle(c, new MsgReader(data)); }
                catch (InvalidDataException ex)
                {
                    _log($"#{c.Id} sent a bad message ({ex.Message}); disconnecting");
                    c.Conn.Close();
                    break;
                }
            }
        }

        foreach (var c in _clients.Where(c => !c.Conn.Connected).ToList()) Drop(c);

        foreach (var room in _rooms.Where(r => r.Playing).ToList()) StepRoom(room, dt);
        StepCity(dt);
    }

    private void StepRoom(Room room, float dt)
    {
        var world = room.World!;
        for (var i = 0; i < Substeps; i++) world.Update(dt / Substeps);

        // Events: each player gets the ones meant for everyone or for them.
        foreach (var c in room.Members)
        {
            var mine = world.Events.Where(e => e.To == 0 || e.To == c.PlayerId).ToList();
            if (mine.Count > 0) SendEvents(c, mine);
            c.Conn.Send(c.Snapshots.Build(world, world.PlayerById(c.PlayerId)!));
        }
        world.Events.Clear();

        if (world.Phase is WorldPhase.Victory or WorldPhase.Dead) EndMission(room);
    }

    private static void SendEvents(Client c, List<GameEvent> events)
    {
        // Several messages if there are many (each must stay under the size limit).
        for (var start = 0; start < events.Count; start += 40)
        {
            var batch = events.Skip(start).Take(40).ToList();
            var w = new MsgWriter(Msg.Events).Short((short)batch.Count);
            foreach (var e in batch) Codec.Write(w, e);
            c.Conn.Send(w);
        }
    }

    private void EndMission(Room room)
    {
        var world = room.World!;
        if (world.Score is { } score)
        {
            var names = string.Join(", ", world.Players.Select(p => p.Name));
            if (names.Length > 4 * (Protocol.MaxName + 2)) names = names[..(4 * (Protocol.MaxName + 2))];
            var placed = _board.Submit(names, world.Players.Count, score);
            var msg = Leaderboard.WriteEnd(placed);
            foreach (var c in room.Members) c.Conn.Send(msg);
            _log($"Room {room.Id}: survival over at wave {score.Waves} ({score.Kills} kills), rank {placed.Rank} in {placed.Week}");
        }
        foreach (var c in room.Members)
        {
            if (world.PlayerById(c.PlayerId) is not { } p) continue;
            c.Conn.Send(Lobby.MissionEnd(new MissionEndInfo(p.Result?.Success == true, p.Bag, p.Result?.Gains ?? new Inventory(), p.Result?.Kills ?? 0)));
            c.Ready = false;
            c.Loadout = null;
            c.PlayerId = 0;
        }
        _log($"Room {room.Id}: {room.Mission.Id} ended, {(world.Phase == WorldPhase.Victory ? "success" : "failed")}");
        room.World = null;
        BroadcastRoom(room);
    }

    // ------------------------------------------------------------------ messages

    private void Handle(Client c, MsgReader r)
    {
        if (c.Name == null && r.Type != Msg.Hello) return;
        switch (r.Type)
        {
            case Msg.Hello:
            {
                var version = r.Int();
                var name = r.Str(100);
                var lang = r.Str(5);
                if (version != Protocol.Version)
                {
                    c.Conn.Send(Lobby.Error("net.version", Protocol.Version.ToString()));
                    c.Conn.Close();
                    return;
                }
                c.Name = Lobby.CleanName(name, "#" + c.Id);
                c.Lang = _langs.ContainsKey(lang) ? lang : "th";
                c.Conn.Send(new MsgWriter(Msg.Welcome).Int(c.Id).Int(Protocol.Version));
                _log($"#{c.Id} is {c.Name}");
                break;
            }
            case Msg.ListRooms:
                c.Conn.Send(RoomListMsg());
                break;
            case Msg.EnterCity:
                EnterCity(c, r);
                break;
            case Msg.LeaveCity:
                LeaveCity(c);
                c.Conn.Send(RoomListMsg());
                break;
            case Msg.UpdateLoadout:
            {
                var (loadout, _) = Codec.ReadLoadout(r, _data);
                if (c.InCity) _city?.ReplaceLoadout(c.PlayerId, loadout);
                break;
            }
            case Msg.CreateRoom:
            {
                var missionId = r.Str(40);
                var scavenge = r.Bool();
                var mission = _data.FindMission(missionId);
                if (mission == null) { c.Conn.Send(Lobby.Error("net.noMission")); return; }
                LeaveCity(c);
                LeaveRoom(c);
                var room = new Room { Id = _nextRoom++, Mission = mission, Scavenge = scavenge, Host = c };
                _rooms.Add(room);
                JoinRoom(c, room);
                _log($"{c.Name} created room {room.Id} ({mission.Id})");
                break;
            }
            case Msg.JoinRoom:
            {
                var room = _rooms.FirstOrDefault(x => x.Id == r.Int());
                if (room == null) { c.Conn.Send(Lobby.Error("net.noRoom")); return; }
                if (room.Playing) { c.Conn.Send(Lobby.Error("net.roomPlaying")); return; }
                if (room.Members.Count >= _data.Rules.Team.MaxPlayers) { c.Conn.Send(Lobby.Error("net.roomFull")); return; }
                LeaveCity(c);
                LeaveRoom(c);
                JoinRoom(c, room);
                break;
            }
            case Msg.SetReady:
            {
                var ready = r.Bool();
                if (c.Room is not { Playing: false } room) return;
                c.Loadout = ready ? Codec.ReadLoadout(r, _data) : null;
                c.Ready = ready && c.Loadout != null;
                BroadcastRoom(room);
                break;
            }
            case Msg.StartGame:
                if (c.Room is { Playing: false } start && start.Host == c) StartMission(start);
                break;
            case Msg.LeaveRoom:
                LeaveRoom(c);
                c.Conn.Send(RoomListMsg());
                break;
            case Msg.Input:
            {
                var input = Codec.ReadInput(r);
                if (c.World(this)?.PlayerById(c.PlayerId) is { } p) p.Input.Absorb(input);
                break;
            }
            case Msg.Chat:
            {
                var text = Lobby.CleanChat(r.Str(1000));
                if (text.Length == 0 || !ChatAllowed(c)) return;
                Relay(c, Lobby.Chat(new ChatInfo(c.Name!, text, "")));
                break;
            }
            case Msg.QuickChat:
            {
                var index = r.Byte();
                if (index >= Protocol.QuickChats.Length || !ChatAllowed(c)) return;
                Relay(c, Lobby.Chat(new ChatInfo(c.Name!, "", Protocol.QuickChats[index])));
                break;
            }
            case Msg.Voice:
            {
                var radio = r.Bool();
                var data = r.Bytes();
                if (data.Length == 0 || data.Length > 4000) return;
                if (c.InCity) { CityVoice(c, data); return; }
                if (c.Room == null) return;
                var msg = Lobby.Voice(new VoiceInfo(c.PlayerId, c.Id, radio, data));
                foreach (var other in c.Room.Members.Where(o => o != c)) other.Conn.Send(msg);
                // Talking out loud in a mission can be heard by enemies nearby.
                if (!radio && c.Room.World != null && _clock >= c.VoiceNoiseAt)
                {
                    c.VoiceNoiseAt = _clock + 0.5;
                    c.Room.World.VoiceNoise(c.PlayerId);
                }
                break;
            }
            case Msg.Query:
            {
                var kind = (QueryKind)r.Byte();
                if (c.World(this) is not { } world || world.PlayerById(c.PlayerId) is not { } p) return;
                var text = kind switch
                {
                    QueryKind.Surroundings => world.DescribeSurroundings(p),
                    QueryKind.Position => world.DescribePosition(p),
                    QueryKind.Status => world.DescribeStatus(p),
                    QueryKind.Objective => world.DescribeObjective(p),
                    QueryKind.Team => world.DescribeTeam(p),
                    _ => "",
                };
                if (text.Length > 0) world.Announce(p, text, true);
                break;
            }
            case Msg.GetLeaderboard:
            {
                var last = r.Bool();
                c.Conn.Send(Leaderboard.Write(_board.Board(last), last));
                break;
            }
            case Msg.UseItem:
            {
                var id = r.Str(40);
                if (c.World(this) is { } world && world.PlayerById(c.PlayerId) is { } p) world.UseItem(p, id);
                break;
            }
        }
    }

    private bool ChatAllowed(Client c)
    {
        while (c.ChatTimes.Count > 0 && _clock - c.ChatTimes.Peek() > 10) c.ChatTimes.Dequeue();
        if (c.ChatTimes.Count >= 6) return false; // at most 6 messages in 10 seconds
        c.ChatTimes.Enqueue(_clock);
        return true;
    }

    /// <summary>Chat goes to your room, to everyone in the city, or to everyone in the lobby.</summary>
    private void Relay(Client from, byte[] msg)
    {
        var to = from.Room?.Members
                 ?? (from.InCity ? _clients.Where(x => x.InCity).ToList() : _clients.Where(x => x.Room == null && !x.InCity && x.Name != null).ToList());
        foreach (var c in to) c.Conn.Send(msg);
    }

    // ------------------------------------------------------------------ rooms

    private RoomInfo Info(Room r) =>
        new(r.Id, r.Mission.Id, r.Scavenge, r.Members.Count, _data.Rules.Team.MaxPlayers, r.Playing, r.Host.Name ?? "");

    private void JoinRoom(Client c, Room room)
    {
        c.Room = room;
        c.Ready = false;
        c.Loadout = null;
        room.Members.Add(c);
        BroadcastRoom(room);
    }

    private void LeaveRoom(Client c)
    {
        if (c.Room is not { } room) return;
        if (room.World != null)
        {
            room.World.RemovePlayer(c.PlayerId);
            // Leaving counts as not making it back: what was found on this run is lost.
            if (room.World.PlayerById(c.PlayerId) is { } p)
                c.Conn.Send(Lobby.MissionEnd(new MissionEndInfo(false, p.Bag, p.Result?.Gains ?? new Inventory(), p.Result?.Kills ?? 0)));
        }
        room.Members.Remove(c);
        c.Room = null;
        c.Ready = false;
        c.PlayerId = 0;
        if (room.Members.Count == 0)
        {
            _rooms.Remove(room);
            _log($"Room {room.Id} closed");
            return;
        }
        if (room.Host == c) room.Host = room.Members[0];
        BroadcastRoom(room);
    }

    private void BroadcastRoom(Room room)
    {
        var state = Lobby.RoomStateMsg(new RoomState(room.Id, room.Mission.Id, room.Scavenge, room.Host.Id, room.Playing,
            room.Members.Select(m => new RoomMember(m.Id, m.Name ?? "", m.Ready)).ToList()));
        foreach (var m in room.Members) m.Conn.Send(state);
    }

    private void StartMission(Room room)
    {
        if (room.Members.Count == 0 || room.Members.Any(m => !m.Ready || m.Loadout == null))
        {
            room.Host.Conn.Send(Lobby.Error("net.notReady"));
            return;
        }
        var team = room.Members.Select(m => (m.Loadout!.Value.Loadout, new PlayerInfo
        {
            Name = m.Name ?? "",
            Lang = _langs[m.Lang],
            AimAssist = m.Loadout!.Value.Aim,
            ClientMoves = true,
        })).ToList();
        // Tapes and blueprints are always placed online: each player keeps what they find.
        room.World = GameWorld.ForMission(_data, _langs["th"], room.Mission, team, room.Scavenge, null, _ => false, _rng.Next());
        var mates = new List<TeamMate>();
        for (var i = 0; i < room.Members.Count; i++)
        {
            room.Members[i].PlayerId = room.World.Players[i].Id;
            room.Members[i].Snapshots = new SnapshotWriter();
            mates.Add(new TeamMate(room.World.Players[i].Id, room.Members[i].Id, room.Members[i].Name ?? ""));
        }
        foreach (var m in room.Members)
            m.Conn.Send(Lobby.MissionStart(new MissionStartInfo(room.Mission.Id, room.Scavenge, m.PlayerId, mates)));
        BroadcastRoom(room);
        _log($"Room {room.Id}: {room.Mission.Id} started with {room.Members.Count} player(s)");
    }

    private void Drop(Client c)
    {
        _log($"#{c.Id} ({c.Name}) disconnected");
        LeaveCity(c, connected: false);
        LeaveRoom(c);
        _clients.Remove(c);
        c.Conn.Dispose();
    }

    public void Dispose()
    {
        _listener.Stop();
        foreach (var c in _clients) c.Conn.Dispose();
    }
}
