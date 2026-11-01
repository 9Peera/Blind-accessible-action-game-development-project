using System.Globalization;
using System.Text.Json;

namespace SilentCity.Core.Net;

/// <summary>One survival run on the board.</summary>
/// <param name="Names">The team, comma separated.</param>
public sealed record BoardEntry(string Names, int Players, int Waves, int Kills, int Seconds, DateTime At);

/// <summary>This week's (or last week's) board: solo runs and team runs are ranked apart.</summary>
public sealed record BoardInfo(string Week, List<BoardEntry> Solo, List<BoardEntry> Team);

/// <summary>Where a finished run landed.</summary>
public sealed record SurvivalEndInfo(string Week, int Waves, int Kills, int Seconds, bool Team, int Rank);

/// <summary>
/// The weekly survival leaderboard, kept by the server. Weeks are ISO weeks in Thai time (UTC+7),
/// so a new board starts at midnight between Sunday and Monday in Thailand. Each week is one JSON
/// file in the save folder (none: kept in memory only). Ranked by waves, then kills, then the
/// shorter time; the best <see cref="Keep"/> of each board are kept.
/// </summary>
public sealed class Leaderboard
{
    public const int Keep = 50;
    public const int Shown = 10;

    private sealed class WeekFile
    {
        public List<BoardEntry> Solo { get; set; } = new();
        public List<BoardEntry> Team { get; set; } = new();
    }

    private string? _dir;
    private readonly Func<DateTime> _utcNow;
    private readonly Action<string> _log;
    private readonly Dictionary<string, WeekFile> _weeks = new();

    public Leaderboard(string? dir, Func<DateTime>? utcNow = null, Action<string>? log = null)
    {
        _dir = dir;
        _utcNow = utcNow ?? (() => DateTime.UtcNow);
        _log = log ?? (_ => { });
        if (_dir == null) return;
        try { Directory.CreateDirectory(_dir); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log($"Cannot use {_dir} for the leaderboards ({ex.Message}); keeping them in memory only");
            _dir = null;
        }
    }

    public static string WeekOf(DateTime utc)
    {
        var thai = utc.AddHours(7);
        return $"{ISOWeek.GetYear(thai)}-W{ISOWeek.GetWeekOfYear(thai):00}";
    }

    public string ThisWeek => WeekOf(_utcNow());
    public string LastWeek => WeekOf(_utcNow().AddDays(-7));

    private string? PathOf(string week) => _dir == null ? null : Path.Combine(_dir, $"leaderboard-{week}.json");

    private WeekFile Load(string week)
    {
        if (_weeks.TryGetValue(week, out var f)) return f;
        f = new WeekFile();
        if (PathOf(week) is { } path && File.Exists(path))
        {
            try { f = JsonSerializer.Deserialize<WeekFile>(File.ReadAllText(path), GameData.Json) ?? new WeekFile(); }
            catch (Exception ex) when (ex is JsonException or IOException)
            {
                _log($"Leaderboard {week} could not be read ({ex.Message}); starting it empty");
            }
        }
        _weeks[week] = f;
        return f;
    }

    private void Save(string week)
    {
        if (PathOf(week) is not { } path) return;
        try
        {
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(_weeks[week], new JsonSerializerOptions { WriteIndented = true }));
            File.Move(tmp, path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { _log($"Leaderboard {week} could not be saved: {ex.Message}"); }
    }

    private static List<BoardEntry> Sorted(IEnumerable<BoardEntry> list) =>
        list.OrderByDescending(e => e.Waves).ThenByDescending(e => e.Kills).ThenBy(e => e.Seconds).ThenBy(e => e.At).ToList();

    /// <summary>Adds a run to this week's board. Returns its rank (1 = best), or 0 if it didn't make the board.</summary>
    public SurvivalEndInfo Submit(string names, int players, SurvivalScore score)
    {
        var week = ThisWeek;
        var f = Load(week);
        var entry = new BoardEntry(names, players, score.Waves, score.Kills, score.Seconds, _utcNow());
        var team = players > 1;
        var list = Sorted((team ? f.Team : f.Solo).Append(entry)).Take(Keep).ToList();
        if (team) f.Team = list; else f.Solo = list;
        Save(week);
        // Nothing cleared is not a place on the board.
        var rank = score.Waves > 0 ? list.IndexOf(entry) + 1 : 0;
        return new SurvivalEndInfo(week, score.Waves, score.Kills, score.Seconds, team, rank);
    }

    public BoardInfo Board(bool lastWeek = false)
    {
        var week = lastWeek ? LastWeek : ThisWeek;
        var f = Load(week);
        return new BoardInfo(week, f.Solo.Where(e => e.Waves > 0).Take(Shown).ToList(), f.Team.Where(e => e.Waves > 0).Take(Shown).ToList());
    }

    // ------------------------------------------------------------------ wire

    public static byte[] Write(BoardInfo b, bool lastWeek)
    {
        var w = new MsgWriter(Msg.Leaderboard).Str(b.Week).Bool(lastWeek);
        foreach (var list in new[] { b.Solo, b.Team })
        {
            w.Byte((byte)Math.Min(list.Count, Shown));
            foreach (var e in list.Take(Shown))
                w.Str(e.Names).Byte((byte)e.Players).Int(e.Waves).Int(e.Kills).Int(e.Seconds);
        }
        return w.ToArray();
    }

    public static (BoardInfo Board, bool LastWeek) Read(MsgReader r)
    {
        var week = r.Str(12);
        var last = r.Bool();
        var lists = new List<BoardEntry>[2];
        for (var k = 0; k < 2; k++)
        {
            lists[k] = new List<BoardEntry>();
            int n = Math.Min((int)r.Byte(), Shown);
            for (var i = 0; i < n; i++)
                lists[k].Add(new BoardEntry(r.Str(4 * (Protocol.MaxName + 2)), r.Byte(), r.Int(), r.Int(), r.Int(), default));
        }
        return (new BoardInfo(week, lists[0], lists[1]), last);
    }

    public static byte[] WriteEnd(SurvivalEndInfo s) =>
        new MsgWriter(Msg.SurvivalEnd).Str(s.Week).Int(s.Waves).Int(s.Kills).Int(s.Seconds).Bool(s.Team).Int(s.Rank).ToArray();

    public static SurvivalEndInfo ReadEnd(MsgReader r) => new(r.Str(12), r.Int(), r.Int(), r.Int(), r.Bool(), r.Int());
}
