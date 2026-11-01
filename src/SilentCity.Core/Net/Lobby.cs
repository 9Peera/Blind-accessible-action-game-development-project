namespace SilentCity.Core.Net;

public sealed record RoomInfo(int Id, string MissionId, bool Scavenge, int Players, int MaxPlayers, bool Playing, string Host);

public sealed record RoomMember(int ConnId, string Name, bool Ready);

public sealed record RoomState(int Id, string MissionId, bool Scavenge, int HostId, bool Playing, List<RoomMember> Members);

public sealed record TeamMate(int PlayerId, int ConnId, string Name);

public sealed record MissionStartInfo(string MissionId, bool Scavenge, int MyPlayerId, List<TeamMate> Team);

public sealed record MissionEndInfo(bool Success, Inventory FinalBag, Inventory Gains, int Kills);

public sealed record ChatInfo(string From, string Text, string QuickKey);

public sealed record VoiceInfo(int PlayerId, int ConnId, bool Radio, byte[] Data);

/// <summary>Reading and writing lobby messages (shared by server and client).</summary>
public static class Lobby
{
    /// <param name="cityPlayers">How many are in the open city right now.</param>
    public static byte[] RoomList(IEnumerable<RoomInfo> rooms, int cityPlayers = 0)
    {
        var list = rooms.ToList();
        var w = new MsgWriter(Msg.RoomList).Short((short)list.Count);
        foreach (var r in list)
            w.Int(r.Id).Str(r.MissionId).Bool(r.Scavenge).Byte((byte)r.Players).Byte((byte)r.MaxPlayers).Bool(r.Playing).Str(r.Host);
        w.Short((short)cityPlayers);
        return w.ToArray();
    }

    public static List<RoomInfo> ReadRoomList(MsgReader r) => ReadRoomList(r, out _);

    public static List<RoomInfo> ReadRoomList(MsgReader r, out int cityPlayers)
    {
        var n = Math.Min((int)r.Short(), 500);
        var list = new List<RoomInfo>();
        for (var i = 0; i < n; i++)
            list.Add(new RoomInfo(r.Int(), r.Str(40), r.Bool(), r.Byte(), r.Byte(), r.Bool(), r.Str(Protocol.MaxName)));
        cityPlayers = r.Short();
        return list;
    }

    // ------------------------------------------------------------------ the city

    public static void WriteContractState(MsgWriter w, ContractState s)
    {
        w.Str(s.Day).Byte((byte)Math.Min(s.Progress.Count, 20));
        foreach (var (id, n) in s.Progress.Take(20)) w.Str(id).Int(n);
        w.Byte((byte)Math.Min(s.Done.Count, 20));
        foreach (var id in s.Done.Take(20)) w.Str(id);
    }

    public static ContractState ReadContractState(MsgReader r)
    {
        var s = new ContractState { Day = r.Str(12) };
        int n = r.Byte();
        for (var i = 0; i < n; i++) { var id = r.Str(40); s.Progress[id] = Math.Max(0, r.Int()); }
        n = r.Byte();
        for (var i = 0; i < n; i++) s.Done.Add(r.Str(40));
        return s;
    }

    public static byte[] CityContracts(string day, IEnumerable<string> ids)
    {
        var list = ids.ToList();
        var w = new MsgWriter(Msg.CityContracts).Str(day).Byte((byte)list.Count);
        foreach (var id in list) w.Str(id);
        return w.ToArray();
    }

    public static (string Day, List<string> Ids) ReadCityContracts(MsgReader r)
    {
        var day = r.Str(12);
        int n = r.Byte();
        var ids = new List<string>();
        for (var i = 0; i < Math.Min(n, 20); i++) ids.Add(r.Str(40));
        return (day, ids);
    }

    public static byte[] Roster(IEnumerable<(int Id, string Name)> players)
    {
        var list = players.ToList();
        var w = new MsgWriter(Msg.Roster).Byte((byte)list.Count);
        foreach (var (id, name) in list) w.Byte((byte)id).Str(name);
        return w.ToArray();
    }

    public static List<(int Id, string Name)> ReadRoster(MsgReader r)
    {
        int n = r.Byte();
        var list = new List<(int, string)>();
        for (var i = 0; i < n; i++) list.Add((r.Byte(), r.Str(Protocol.MaxName)));
        return list;
    }

    public static byte[] ContractUpdate(string id, int progress, int count, bool done) =>
        new MsgWriter(Msg.ContractUpdate).Str(id).Int(progress).Int(count).Bool(done).ToArray();

    public static (string Id, int Progress, int Count, bool Done) ReadContractUpdate(MsgReader r) =>
        (r.Str(40), r.Int(), r.Int(), r.Bool());

    public static byte[] RoomStateMsg(RoomState s)
    {
        var w = new MsgWriter(Msg.RoomState).Int(s.Id).Str(s.MissionId).Bool(s.Scavenge).Int(s.HostId).Bool(s.Playing)
            .Byte((byte)s.Members.Count);
        foreach (var m in s.Members) w.Int(m.ConnId).Str(m.Name).Bool(m.Ready);
        return w.ToArray();
    }

    public static RoomState ReadRoomState(MsgReader r)
    {
        var id = r.Int();
        var mission = r.Str(40);
        var scavenge = r.Bool();
        var host = r.Int();
        var playing = r.Bool();
        var n = Math.Min((int)r.Byte(), 16);
        var members = new List<RoomMember>();
        for (var i = 0; i < n; i++) members.Add(new RoomMember(r.Int(), r.Str(Protocol.MaxName), r.Bool()));
        return new RoomState(id, mission, scavenge, host, playing, members);
    }

    public static byte[] MissionStart(MissionStartInfo m)
    {
        var w = new MsgWriter(Msg.MissionStart).Str(m.MissionId).Bool(m.Scavenge).Byte((byte)m.MyPlayerId).Byte((byte)m.Team.Count);
        foreach (var t in m.Team) w.Byte((byte)t.PlayerId).Int(t.ConnId).Str(t.Name);
        return w.ToArray();
    }

    public static MissionStartInfo ReadMissionStart(MsgReader r)
    {
        var mission = r.Str(40);
        var scavenge = r.Bool();
        var me = r.Byte();
        var n = Math.Min((int)r.Byte(), 16);
        var team = new List<TeamMate>();
        for (var i = 0; i < n; i++) team.Add(new TeamMate(r.Byte(), r.Int(), r.Str(Protocol.MaxName)));
        return new MissionStartInfo(mission, scavenge, me, team);
    }

    public static byte[] MissionEnd(MissionEndInfo e) =>
        new MsgWriter(Msg.MissionEnd).Bool(e.Success).Inv(e.FinalBag).Inv(e.Gains).Int(e.Kills).ToArray();

    public static MissionEndInfo ReadMissionEnd(MsgReader r) => new(r.Bool(), r.Inv(), r.Inv(), r.Int());

    public static byte[] Chat(ChatInfo c) => new MsgWriter(Msg.ChatMessage).Str(c.From).Str(c.Text).Str(c.QuickKey).ToArray();

    public static ChatInfo ReadChat(MsgReader r) => new(r.Str(Protocol.MaxName), r.Str(Protocol.MaxChat), r.Str(40));

    public static byte[] Voice(VoiceInfo v) => new MsgWriter(Msg.VoiceData).Byte((byte)v.PlayerId).Int(v.ConnId).Bool(v.Radio).Bytes(v.Data).ToArray();

    public static VoiceInfo ReadVoice(MsgReader r) => new(r.Byte(), r.Int(), r.Bool(), r.Bytes());

    public static byte[] Error(string key, string arg = "") => new MsgWriter(Msg.Error).Str(key).Str(arg).ToArray();

    public static (string Key, string Arg) ReadError(MsgReader r) => (r.Str(80), r.Str(200));

    /// <summary>Names: trimmed, no control characters, at most 24 characters.</summary>
    public static string CleanName(string name, string fallback)
    {
        var clean = new string(name.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (clean.Length > Protocol.MaxName) clean = clean[..Protocol.MaxName];
        return clean.Length == 0 ? fallback : clean;
    }

    public static string CleanChat(string text)
    {
        var clean = new string(text.Where(c => !char.IsControl(c)).ToArray()).Trim();
        return clean.Length > Protocol.MaxChat ? clean[..Protocol.MaxChat] : clean;
    }
}
