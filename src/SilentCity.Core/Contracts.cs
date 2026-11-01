namespace SilentCity.Core;

/// <summary>Progress on one day's contracts (kept in the profile).</summary>
public sealed class ContractState
{
    /// <summary>"2026-10-28" in Thai time.</summary>
    public string Day { get; set; } = "";
    public Dictionary<string, int> Progress { get; set; } = new();
    public List<string> Done { get; set; } = new();

    public int Of(string id) => Progress.TryGetValue(id, out var n) ? n : 0;
}

/// <summary>
/// Daily contracts in the open city: three a day, the same for everyone on the server, picked from
/// data\contracts.json by the date (Thai time, so they change at midnight in Thailand).
/// </summary>
public static class Contracts
{
    public static string Today(DateTime utcNow) => utcNow.AddHours(7).ToString("yyyy-MM-dd");

    public static string Today() => Today(DateTime.UtcNow);

    /// <summary>One kill contract, one collecting, and one more (anything else), all different.</summary>
    public static List<ContractDef> ForDay(GameData data, string day)
    {
        var seed = 17;
        foreach (var c in day) seed = unchecked(seed * 31 + c);
        var rng = new Random(seed);
        var pool = data.Contracts.OrderBy(c => c.Id, StringComparer.Ordinal).ToList();
        var picked = new List<ContractDef>();
        void Take(Func<ContractDef, bool> where)
        {
            var options = pool.Where(c => !picked.Contains(c) && where(c)).ToList();
            if (options.Count > 0) picked.Add(options[rng.Next(options.Count)]);
        }
        Take(c => c.Kind == "kill");
        Take(c => c.Kind == "collect");
        Take(c => c.Kind is not ("kill" or "collect"));
        while (picked.Count < Math.Min(3, pool.Count)) Take(_ => true);
        return picked;
    }

    public static bool Counts(ContractDef c, CityTally t) =>
        c.Kind == t.Kind && (c.Target.Length == 0 || c.Target == t.Target);

    /// <summary>"Kill 8 hollows: 3 of 8", or "done".</summary>
    public static string Describe(Localization l, ContractDef c, ContractState s) =>
        s.Done.Contains(c.Id)
            ? l.T("contract.lineDone", l.T(c.TextKey))
            : l.T("contract.line", l.T(c.TextKey), Math.Min(s.Of(c.Id), c.Count), c.Count);
}
