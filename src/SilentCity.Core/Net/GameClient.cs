namespace SilentCity.Core.Net;

/// <summary>Something that happened on the connection, for the menus to react to.</summary>
public abstract record ClientNote;
public sealed record WelcomeNote(int MyId) : ClientNote;
public sealed record RoomListNote(List<RoomInfo> Rooms) : ClientNote;
/// <param name="Previous">The room as it was before (null when just joined).</param>
public sealed record RoomStateNote(RoomState Room, RoomState? Previous) : ClientNote;
public sealed record ErrorNote(string Key, string Arg) : ClientNote;
public sealed record ChatNote(ChatInfo Chat) : ClientNote;
public sealed record VoiceNote(VoiceInfo Voice) : ClientNote;
public sealed record MissionStartNote(RemoteMission Mission) : ClientNote;
public sealed record MissionEndNote(RemoteMission Mission, MissionEndInfo End) : ClientNote;
public sealed record DisconnectedNote : ClientNote;
public sealed record CityStartNote(RemoteMission City) : ClientNote;
/// <param name="Leaving">The last sync on the way out of the city.</param>
public sealed record BagSyncNote(Inventory Bag, bool Leaving) : ClientNote;
public sealed record ContractsNote(string Day, List<string> Ids) : ClientNote;
public sealed record ContractUpdateNote(string Id, int Progress, int Count, bool Done) : ClientNote;
public sealed record LeaderboardNote(BoardInfo Board, bool LastWeek) : ClientNote;

/// <summary>An online mission (or the open city) seen from this computer.</summary>
public sealed class RemoteMission
{
    public required MissionStartInfo Start { get; init; }
    /// <summary>Null for the city.</summary>
    public MissionDef? Def { get; init; }
    public bool IsCity => World.Mode == WorldMode.City;
    public required GameWorld World { get; init; }
    public MissionEndInfo? End { get; set; }
    /// <summary>Survival: where the run landed on the weekly board (arrives just before the end).</summary>
    public SurvivalEndInfo? Survival { get; set; }
    /// <summary>Seconds since the last snapshot (a long silence means a bad connection).</summary>
    public float SinceSnapshot { get; set; }
    public string NameOf(int playerId) => Start.Team.FirstOrDefault(t => t.PlayerId == playerId)?.Name ?? "";
}

/// <summary>
/// The online client: connection, lobby state and the mirror of the mission being played.
/// Call <see cref="Poll"/> every frame; read <see cref="Notes"/> afterwards.
/// </summary>
public sealed class GameClient : IDisposable
{
    /// <summary>Input is sent this often (one-shot presses in between are kept and sent together).</summary>
    public const float InputInterval = 1f / 30f;

    private readonly GameData _data;
    private readonly Connection _conn;
    private Loadout? _loadout;
    private int _aim = 1;
    private PlayerInput _pending;
    private bool _hasPending;
    private float _sinceInput;
    private bool _disconnectReported;

    public Localization L { get; set; }
    public string Name { get; }
    public int MyId { get; private set; }
    public bool Welcomed => MyId != 0;
    public List<RoomInfo> Rooms { get; private set; } = new();
    public RoomState? Room { get; private set; }
    public RemoteMission? Mission { get; private set; }
    /// <summary>The open city, while walking in it.</summary>
    public RemoteMission? City { get; private set; }
    /// <summary>Players in the city (from the last room list).</summary>
    public int CityPlayers { get; private set; }
    /// <summary>Today's contracts in the city.</summary>
    public string ContractDay { get; private set; } = "";
    public List<string> ContractIds { get; private set; } = new();
    /// <summary>What is being played: the mission, else the city.</summary>
    public RemoteMission? Active => Mission is { End: null } ? Mission : City;
    public Queue<ClientNote> Notes { get; } = new();
    public bool Connected => _conn.Connected;
    public bool IsHost => Room != null && Room.HostId == MyId;

    private GameClient(GameData data, Localization l, Connection conn, string name)
    {
        _data = data;
        L = l;
        _conn = conn;
        Name = name;
    }

    /// <summary>Connects and says hello. Throws <see cref="System.Net.Sockets.SocketException"/> when the server cannot be reached.</summary>
    public static async Task<GameClient> ConnectAsync(GameData data, Localization l, string address, string name)
    {
        var (host, port) = Connection.ParseAddress(address);
        var conn = await Connection.ConnectAsync(host, port);
        var client = new GameClient(data, l, conn, Lobby.CleanName(name, "player"));
        conn.Send(new MsgWriter(Msg.Hello).Int(Protocol.Version).Str(client.Name).Str(l.Code));
        return client;
    }

    // ------------------------------------------------------------------ sending

    public void ListRooms() => _conn.Send(new MsgWriter(Msg.ListRooms));
    public void CreateRoom(string missionId, bool scavenge) => _conn.Send(new MsgWriter(Msg.CreateRoom).Str(missionId).Bool(scavenge));
    public void JoinRoom(int roomId) => _conn.Send(new MsgWriter(Msg.JoinRoom).Int(roomId));
    public void StartGame() => _conn.Send(new MsgWriter(Msg.StartGame));
    public void LeaveRoom()
    {
        _conn.Send(new MsgWriter(Msg.LeaveRoom));
        Room = null; // the server only answers with the room list
    }
    public void Chat(string text) => _conn.Send(new MsgWriter(Msg.Chat).Str(Lobby.CleanChat(text)));
    public void QuickChat(int index) => _conn.Send(new MsgWriter(Msg.QuickChat).Byte((byte)index));
    public void Voice(bool radio, byte[] mulaw) => _conn.Send(new MsgWriter(Msg.Voice).Bool(radio).Bytes(mulaw));
    public void Query(QueryKind kind) => _conn.Send(new MsgWriter(Msg.Query).Byte((byte)kind));
    public void UseItem(string itemId) => _conn.Send(new MsgWriter(Msg.UseItem).Str(itemId));
    public void GetLeaderboard(bool lastWeek) => _conn.Send(new MsgWriter(Msg.GetLeaderboard).Bool(lastWeek));

    /// <summary>Ready with this profile's weapons and backpack (the server checks them), or not ready.</summary>
    public void SetReady(bool ready, Profile profile)
    {
        var w = new MsgWriter(Msg.SetReady).Bool(ready);
        if (ready)
        {
            var loadout = new MsgWriter(Msg.SetReady);
            Codec.Write(loadout, profile);
            // The mirror uses exactly what the server will make of it.
            (_loadout, _aim) = Codec.ReadLoadout(new MsgReader(loadout.ToArray()), _data);
            Codec.Write(w, profile);
        }
        _conn.Send(w);
    }

    /// <summary>Into the city with this profile's weapons and backpack, and today's contract progress.</summary>
    public void EnterCity(Profile profile)
    {
        var w = new MsgWriter(Msg.EnterCity);
        Codec.Write(w, profile);
        Lobby.WriteContractState(w, profile.Contracts);
        var copy = new MsgWriter(Msg.EnterCity);
        Codec.Write(copy, profile);
        (_loadout, _aim) = Codec.ReadLoadout(new MsgReader(copy.ToArray()), _data);
        _conn.Send(w);
    }

    public void LeaveCity() => _conn.Send(new MsgWriter(Msg.LeaveCity));

    /// <summary>After shopping in the shelter: the server takes the profile's weapons and backpack again.</summary>
    public void UpdateLoadout(Profile profile)
    {
        var w = new MsgWriter(Msg.UpdateLoadout);
        Codec.Write(w, profile);
        _conn.Send(w);
        // The mirror's own weapons follow (the snapshot only updates magazines).
        if (City?.World.Player is { } me)
        {
            var copy = new MsgWriter(Msg.UpdateLoadout);
            Codec.Write(copy, profile);
            var (loadout, _) = Codec.ReadLoadout(new MsgReader(copy.ToArray()), _data);
            me.Weapons.Clear();
            foreach (var (def, stats) in loadout.Weapons) me.Weapons.Add(new WeaponState { Def = def, Stats = stats });
            me.WeaponIndex = Math.Clamp(me.WeaponIndex, 0, me.Weapons.Count - 1);
        }
    }

    /// <summary>One frame in a mission or the city: move the local player now, send the input to the server now and then.</summary>
    public void UpdateMission(float dt, PlayerInput input)
    {
        if (Active is not { End: null } m) return;
        m.SinceSnapshot += dt;
        var report = m.World.PredictLocal(dt, input);
        if (_hasPending) { _pending.Absorb(report); }
        else { _pending = report; _hasPending = true; }
        _sinceInput += dt;
        var oneShot = report.Fire || report.Reload || report.Sonar || report.Heal || report.Interact ||
                      report.SwitchTo != 0 || report.Pin || report.Bumped || report.HasDoor;
        if (_sinceInput < InputInterval && !oneShot) return;
        var w = new MsgWriter(Msg.Input);
        Codec.Write(w, _pending);
        _conn.Send(w);
        _pending = default;
        _hasPending = false;
        _sinceInput = 0;
    }

    // ------------------------------------------------------------------ receiving

    public void Poll()
    {
        for (var n = 0; n < 2000 && _conn.TryReceive(out var data); n++)
        {
            try { Handle(new MsgReader(data)); }
            catch (InvalidDataException)
            {
                _conn.Close();
                break;
            }
        }
        if (!_conn.Connected && !_disconnectReported)
        {
            _disconnectReported = true;
            Notes.Enqueue(new DisconnectedNote());
        }
    }

    private void Handle(MsgReader r)
    {
        switch (r.Type)
        {
            case Msg.Welcome:
                MyId = r.Int();
                Notes.Enqueue(new WelcomeNote(MyId));
                break;
            case Msg.RoomList:
                Rooms = Lobby.ReadRoomList(r, out var cityPlayers);
                CityPlayers = cityPlayers;
                Notes.Enqueue(new RoomListNote(Rooms));
                break;
            case Msg.RoomState:
            {
                var state = Lobby.ReadRoomState(r);
                var previous = Room?.Id == state.Id ? Room : null;
                Room = state.Members.Any(m => m.ConnId == MyId) ? state : null;
                Notes.Enqueue(new RoomStateNote(state, previous));
                break;
            }
            case Msg.Error:
            {
                var (key, arg) = Lobby.ReadError(r);
                Notes.Enqueue(new ErrorNote(key, arg));
                break;
            }
            case Msg.ChatMessage:
                Notes.Enqueue(new ChatNote(Lobby.ReadChat(r)));
                break;
            case Msg.VoiceData:
                Notes.Enqueue(new VoiceNote(Lobby.ReadVoice(r)));
                break;
            case Msg.MissionStart:
            {
                var start = Lobby.ReadMissionStart(r);
                var def = _data.FindMission(start.MissionId);
                if (def == null || _loadout == null || start.Team.All(t => t.PlayerId != start.MyPlayerId)) break;
                Mission = new RemoteMission
                {
                    Start = start,
                    Def = def,
                    World = GameWorld.ForClient(_data, L, def, start.Scavenge, _loadout, start),
                };
                Mission.World.Player.AimAssist = _aim; // the lock-on tone uses the same cone as the server
                _loadout = null;
                _pending = default;
                _hasPending = false;
                Notes.Enqueue(new MissionStartNote(Mission));
                break;
            }
            case Msg.CityWelcome:
            {
                var myId = r.Byte();
                var name = r.Str(Protocol.MaxName);
                r.Short();
                if (_loadout == null || _data.City == null) break;
                var world = GameWorld.ForCityClient(_data, L, myId, name, _loadout);
                world.Player.AimAssist = _aim;
                City = new RemoteMission
                {
                    Start = new MissionStartInfo("city", false, myId, new List<TeamMate>()),
                    World = world,
                };
                _loadout = null;
                _pending = default;
                _hasPending = false;
                Notes.Enqueue(new CityStartNote(City));
                break;
            }
            case Msg.Roster:
            {
                var roster = Lobby.ReadRoster(r);
                if (City == null) break;
                City.World.Roster.Clear();
                foreach (var (id, name) in roster)
                {
                    City.World.Roster[id] = name;
                    if (City.World.PlayerById(id) is { } p) p.Name = name;
                }
                break;
            }
            case Msg.BagSync:
            {
                var bag = r.Inv();
                var leaving = r.Bool();
                Notes.Enqueue(new BagSyncNote(bag, leaving));
                if (leaving) City = null;
                break;
            }
            case Msg.CityContracts:
            {
                var (day, ids) = Lobby.ReadCityContracts(r);
                ContractDay = day;
                ContractIds = ids;
                Notes.Enqueue(new ContractsNote(day, ids));
                break;
            }
            case Msg.ContractUpdate:
            {
                var (id, progress, count, done) = Lobby.ReadContractUpdate(r);
                Notes.Enqueue(new ContractUpdateNote(id, progress, count, done));
                break;
            }
            case Msg.Snapshot:
                if (Active is { End: null } snap)
                {
                    snap.World.ReadSnapshot(r);
                    snap.SinceSnapshot = 0;
                }
                break;
            case Msg.Events:
                if (Active is { End: null } ev) ev.World.ReadEvents(r);
                break;
            case Msg.Leaderboard:
            {
                var (board, last) = Leaderboard.Read(r);
                Notes.Enqueue(new LeaderboardNote(board, last));
                break;
            }
            case Msg.SurvivalEnd:
            {
                var end = Leaderboard.ReadEnd(r);
                if (Mission is { End: null } sm) sm.Survival = end;
                break;
            }
            case Msg.MissionEnd:
            {
                var end = Lobby.ReadMissionEnd(r);
                if (Mission is { End: null } m)
                {
                    m.End = end;
                    Notes.Enqueue(new MissionEndNote(m, end));
                }
                break;
            }
        }
    }

    /// <summary>Done with the finished mission (back in the room).</summary>
    public void ClearMission() => Mission = null;

    public void Dispose() => _conn.Dispose();
}
