using System.Text.RegularExpressions;

namespace SilentCity.Core;

/// <summary>
/// The recorded voice lines, grouped the way the voice script groups them (production\voice_script_th.csv):
/// what the listening room lists, and what the voice actors record.
/// </summary>
public static class VoiceGroups
{
    public static readonly (string Key, string Pattern)[] All =
    {
        ("listen.g.briefing", @"^m\d+\.briefing$"),
        ("listen.g.wit", @"^npc\.wit\.\d+$"),
        ("listen.g.red", @"^npc\.red\.\d+$"),
        ("listen.g.ton", @"^npc\.ton\.\d+$"),
        ("listen.g.nid", @"^npc\.nid\.\d+$"),
        ("listen.g.tape", @"^tape_\d+\.text$"),
        ("listen.g.mission", @"^(m\d+\.(title|complete)|chapter\.\d+\.done)$"),
        ("listen.g.boss", @"^(boss|king|khlong|pusom|announcer)\."),
        ("listen.g.survivor", @"^survivor\."),
        ("listen.g.ending", @"^(ending\.(\d+|title)|credits\.\d+)$"),
    };

    /// <summary>The text keys of one group that can be recorded, numbers in natural order (m2 before m10).</summary>
    public static List<string> Keys(Localization l, string pattern) =>
        l.Keys.Where(k => Regex.IsMatch(k, pattern) && l.IsFixed(k))
            .OrderBy(k => Regex.Replace(k, @"\d+", m => m.Value.PadLeft(4, '0')), StringComparer.Ordinal)
            .ToList();

    /// <summary>Every recordable line in every group.</summary>
    public static List<string> AllKeys(Localization l) => All.SelectMany(g => Keys(l, g.Pattern)).ToList();
}
