namespace SilentCity.Core;

/// <summary>
/// Team play. At 0 health a player goes down instead of dying; a teammate who stays next to them
/// for a few seconds (E) brings them back. Nobody comes: they bleed out and sit the mission out.
/// If nobody is left standing the mission fails for everyone.
/// </summary>
public sealed partial class GameWorld
{
    private void GoDown(Player p)
    {
        p.Downed = true;
        p.Hp = 0;
        p.DownTimer = Rules.Player.BleedOutSeconds;
        p.DownCallTimer = 0;
        p.ReloadTimer = 0;
        p.ReviverId = 0;
        p.ReviveProgress = 0;
        Emit(Ev.PlayerDowned, p.Pos, from: p);
        // Alone in the city with nobody near: no point waiting long.
        if (Mode == WorldMode.City && !Others(p).Any(q => q.Active)) p.DownTimer = 8;
        Say(p, Mode == WorldMode.City ? "city.youDowned" : "team.youDowned", true, (int)p.DownTimer);
        foreach (var q in Others(p))
            Say(q, "team.downed", true, p.Name, RelativeDirection(q, p.Pos), Metres(Vec2.Distance(q.Pos, p.Pos)));
        CheckTeamWiped();
    }

    /// <summary>Who hears news about this player: the team, or in the city those nearby.</summary>
    private IEnumerable<Player> Others(Player p) =>
        Players.Where(q => q != p && !q.Left && (Mode != WorldMode.City || Vec2.Distance(q.Pos, p.Pos) <= Rules.City.NewsRange));

    private void UpdateDowned(Player p, float dt)
    {
        if (p.ArenaKo)
        {
            p.DownTimer -= dt;
            if (p.DownTimer <= 0) ArenaRespawn(p);
            return;
        }
        p.DownTimer -= dt;
        p.DownCallTimer -= dt;
        if (p.DownCallTimer <= 0)
        {
            Emit(Ev.PlayerDownCall, p.Pos, from: p);
            p.DownCallTimer = 5;
        }
        if (p.DownTimer > 0) return;
        if (Mode == WorldMode.City)
        {
            foreach (var q in Others(p)) Say(q, "team.bledOut", true, p.Name);
            RespawnInShelter(p);
            return;
        }

        // Bled out.
        p.Downed = false;
        p.Out = true;
        p.ReviverId = 0;
        Emit(Ev.PlayerDied, p.Pos, from: p);
        Say(p, "team.youBledOut", true);
        foreach (var q in Players.Where(q => q != p && !q.Left)) Say(q, "team.bledOut", true, p.Name);
        CheckTeamWiped();
    }

    /// <summary>E next to a downed teammate starts bringing them back.</summary>
    private bool TryStartRevive(Player p)
    {
        if (!TeamPlay) return false;
        var target = Players
            .Where(q => q != p && q.Downed && !q.ArenaKo && q.ReviverId == 0 && Vec2.Distance(q.Pos, p.Pos) <= 1.6f)
            .OrderBy(q => Vec2.Distance(q.Pos, p.Pos))
            .FirstOrDefault();
        if (target == null) return false;
        target.ReviverId = p.Id;
        target.ReviveProgress = 0;
        Emit(Ev.ReviveStart, target.Pos, from: p);
        Say(p, "team.reviving", true, target.Name, (int)Rules.Player.ReviveSeconds);
        Say(target, "team.beingRevived", true, p.Name);
        return true;
    }

    private void UpdateRevives(float dt)
    {
        foreach (var target in Players.Where(q => q.Downed && q.ReviverId != 0))
        {
            var reviver = PlayerById(target.ReviverId);
            if (reviver == null || !reviver.Active || Vec2.Distance(reviver.Pos, target.Pos) > 2.0f)
            {
                if (reviver != null) Say(reviver, "team.reviveStopped", true, target.Name);
                Emit(Ev.ReviveStop, target.Pos, from: reviver);
                target.ReviverId = 0;
                target.ReviveProgress = 0;
                continue;
            }
            target.ReviveProgress += dt;
            if (target.ReviveProgress < Rules.Player.ReviveSeconds) continue;

            target.Downed = false;
            target.Hp = Rules.Player.ReviveHp;
            target.LowHealthWarned = target.Hp <= 30;
            target.ReviverId = 0;
            target.ReviveProgress = 0;
            Emit(Ev.PlayerRevived, target.Pos, from: target);
            Say(target, "team.youRevived", true, reviver.Name);
            foreach (var q in Others(target)) Say(q, "team.revived", true, target.Name);
            if (Mode == WorldMode.City) Tally.Add(new CityTally(reviver.Id, "revive", "", 1));
        }
    }

    /// <summary>Everyone still in the mission is down or out: the mission fails.</summary>
    private void CheckTeamWiped()
    {
        if (Mode != WorldMode.Mission || Phase != WorldPhase.Mission) return;
        if (Players.Any(p => p.Active)) return;
        Phase = WorldPhase.Dead;
        OnTeamFailed();
    }

    /// <summary>A player disconnected (online). Counts as not making it back, for them.</summary>
    public void RemovePlayer(int id)
    {
        if (PlayerById(id) is not { } p || p.Left) return;
        p.Left = true;
        p.Downed = false;
        ReturnMagazines(p);
        if (p.Result != null)
        {
            p.Result.Success = false;
            p.Result.DeathPos = p.Pos;
        }
        foreach (var q in Players.Where(q => q != p && !q.Left)) Say(q, "team.left", false, p.Name);
        foreach (var q in Players.Where(q => q.ReviverId == id)) { q.ReviverId = 0; q.ReviveProgress = 0; }
        if (Players.All(q => q.Left)) { Phase = WorldPhase.Dead; return; }
        CheckTeamWiped();
    }

    /// <summary>G: a sound marker at your feet for the team, for a while.</summary>
    private void DropPin(Player p)
    {
        Pins.RemoveAll(pin => pin.Owner == p.Id);
        var pin = new Pin { Id = _nextId++, Owner = p.Id, Pos = p.Pos, Until = Time + Rules.Team.PinSeconds };
        Pins.Add(pin);
        Emit(Ev.TeamPin, pin.Pos, from: p);
        Say(p, "team.pinDropped", true);
        foreach (var q in Others(p).Where(q => q.InPlay))
            Say(q, "team.pin", false, p.Name, RelativeDirection(q, pin.Pos), Metres(Vec2.Distance(q.Pos, pin.Pos)));
    }

    /// <summary>Talking out loud online: enemies near the speaker can hear it.</summary>
    public void VoiceNoise(int playerId)
    {
        if (PlayerById(playerId) is { Active: true } p) MakeNoise(p.Pos, Rules.Team.VoiceNoise, fromPlayer: true);
    }

    /// <summary>P: where everyone is and how they are doing.</summary>
    public string DescribeTeam(Player p)
    {
        if (Mode == WorldMode.City) return DescribeCity(p);
        var l = Loc(p);
        var others = Players.Where(q => q != p && !q.Left).ToList();
        if (others.Count == 0) return l.T("team.alone");
        return string.Join(". ", others.Select(q =>
        {
            var state = q.Out ? l.T("team.stateOut")
                : q.Downed ? l.T("team.stateDown", (int)MathF.Ceiling(q.DownTimer))
                : l.T("team.stateHp", (int)MathF.Ceiling(q.Hp));
            return l.T("team.member", q.Name, state, RelativeDirection(p, q.Pos), Metres(Vec2.Distance(p.Pos, q.Pos)));
        }));
    }
}
