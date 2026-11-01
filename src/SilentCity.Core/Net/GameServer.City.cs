namespace SilentCity.Core.Net;

/// <summary>The open city on the server: one shared world for up to 32 players, always running while anyone is in it.</summary>
public sealed partial class GameServer
{
    private GameWorld? _city;
    private string _cityDay = "";
    private List<ContractDef> _contracts = new();

    /// <summary>The city world (null until someone walks in).</summary>
    public GameWorld? City => _city;
    public int CityCount => _clients.Count(c => c.InCity);

    private byte[] RoomListMsg() => Lobby.RoomList(_rooms.Select(Info), CityCount);

    private void EnterCity(Client c, MsgReader r)
    {
        var (loadout, aim) = Codec.ReadLoadout(r, _data);
        var saved = Lobby.ReadContractState(r);
        if (_data.City == null) { c.Conn.Send(Lobby.Error("city.none")); return; }
        if (c.InCity) return;
        if (CityCount >= _data.Rules.City.MaxPlayers) { c.Conn.Send(Lobby.Error("city.full", _data.Rules.City.MaxPlayers.ToString())); return; }
        LeaveRoom(c);

        _city ??= GameWorld.ForCity(_data, _langs["th"], _rng.Next());
        CheckDay();
        var p = _city.JoinCity(loadout, new PlayerInfo { Name = c.Name ?? "", Lang = _langs[c.Lang], AimAssist = aim, ClientMoves = true });
        c.InCity = true;
        c.PlayerId = p.Id;
        c.Snapshots = new SnapshotWriter();
        // Progress from earlier today carries over (the profile keeps it).
        c.Contracts = saved.Day == _cityDay ? saved : new ContractState { Day = _cityDay };
        c.Conn.Send(new MsgWriter(Msg.CityWelcome).Byte((byte)p.Id).Str(p.Name).Short((short)CityCount));
        c.Conn.Send(Lobby.CityContracts(_cityDay, _contracts.Select(x => x.Id)));
        BroadcastRoster();
        _log($"{c.Name} entered the city ({CityCount} there)");
    }

    /// <param name="connected">False when the connection dropped (nothing can be sent).</param>
    private void LeaveCity(Client c, bool connected = true)
    {
        if (!c.InCity || _city == null) return;
        var bag = _city.LeaveCity(c.PlayerId);
        c.InCity = false;
        c.PlayerId = 0;
        if (connected) c.Conn.Send(new MsgWriter(Msg.BagSync).Inv(bag).Bool(true));
        BroadcastRoster();
        _log($"{c.Name} left the city ({CityCount} there)");
    }

    private void BroadcastRoster()
    {
        if (_city == null) return;
        var roster = Lobby.Roster(_city.Players.Select(p => (p.Id, p.Name)));
        foreach (var c in _clients.Where(c => c.InCity)) c.Conn.Send(roster);
    }

    /// <summary>The contracts change at midnight, Thai time.</summary>
    private void CheckDay()
    {
        var today = Contracts.Today();
        if (today == _cityDay) return;
        _cityDay = today;
        _contracts = Contracts.ForDay(_data, today);
        var msg = Lobby.CityContracts(today, _contracts.Select(x => x.Id));
        foreach (var c in _clients.Where(c => c.InCity))
        {
            c.Contracts = new ContractState { Day = today };
            c.Conn.Send(msg);
        }
    }

    private void StepCity(float dt)
    {
        if (_city == null) return;
        var members = _clients.Where(c => c.InCity).ToList();
        if (members.Count == 0) return; // nobody there: the city waits
        CheckDay();
        for (var i = 0; i < Substeps; i++) _city.Update(dt / Substeps);

        foreach (var tally in _city.Tally) CountContract(tally);
        _city.Tally.Clear();

        foreach (var id in _city.SafeSyncs.Distinct())
        {
            if (members.FirstOrDefault(c => c.PlayerId == id) is not { } c || _city.PlayerById(id) is not { } p) continue;
            c.Conn.Send(new MsgWriter(Msg.BagSync).Inv(GameWorld.BagWithMagazines(p)).Bool(false));
        }
        _city.SafeSyncs.Clear();

        var range = _data.Rules.City.InterestRange + 5;
        foreach (var c in members)
        {
            if (_city.PlayerById(c.PlayerId) is not { } me) continue;
            var mine = _city.Events.Where(e =>
                e.To == c.PlayerId || (e.To == 0 && (e.From == c.PlayerId || Vec2.Distance(e.Pos, me.Pos) <= range))).ToList();
            if (mine.Count > 0) SendEvents(c, mine);
            c.Conn.Send(c.Snapshots.Build(_city, me));
        }
        _city.Events.Clear();
    }

    private void CountContract(CityTally t)
    {
        if (_clients.FirstOrDefault(c => c.InCity && c.PlayerId == t.Player) is not { } c) return;
        foreach (var def in _contracts)
        {
            if (c.Contracts.Done.Contains(def.Id) || !Contracts.Counts(def, t)) continue;
            var now = Math.Min(def.Count, c.Contracts.Of(def.Id) + t.Amount);
            c.Contracts.Progress[def.Id] = now;
            var done = now >= def.Count;
            if (done) c.Contracts.Done.Add(def.Id);
            c.Conn.Send(Lobby.ContractUpdate(def.Id, now, def.Count, done));
        }
    }

    /// <summary>In the city, talking is heard by the people near you (the radio too: there is no team).</summary>
    private void CityVoice(Client from, byte[] data)
    {
        if (_city?.PlayerById(from.PlayerId) is not { } speaker) return;
        var msg = Lobby.Voice(new VoiceInfo(from.PlayerId, from.Id, false, data));
        foreach (var c in _clients.Where(c => c.InCity && c != from))
            if (_city.PlayerById(c.PlayerId) is { } q && Vec2.Distance(q.Pos, speaker.Pos) <= 25) c.Conn.Send(msg);
        if (_clock >= from.VoiceNoiseAt)
        {
            from.VoiceNoiseAt = _clock + 0.5;
            _city.VoiceNoise(from.PlayerId);
        }
    }
}
