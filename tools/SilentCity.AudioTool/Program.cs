using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using SilentCity.Core;
using SilentCity.Game;

// Silent City audio production helper. Run from the game folder:
//   dotnet run --project tools\SilentCity.AudioTool -- <command>
// Commands:
//   export                         write production\sound_cues.csv and production\voice_script_th.csv / _en.csv
//   check                          check every file in sounds\ and sounds\voice\ (names, format, level, loops, credits)
//   import <file or folder> [options]
//        --voice th|en             the files are voice lines (named by text key, e.g. m1.briefing.wav)
//        --style auto|tape|pa|clean  voice: make it sound like a cassette tape or a PA speaker. auto (the default):
//                                  tapes get the tape sound (tape 5 the PA sound), everything else stays clean.
//                                  A narrator's ending for a tape (tape_4.tail.wav next to tape_4.text.wav) is
//                                  joined onto the end of the tape, clean.
//        --source "..." --author "..." --license "..." --url "..."   recorded in sounds\CREDITS.csv
//        --dry                     only show what would happen
// Recordings can be 8, 16, 24 or 32-bit PCM or float WAV, any sample rate, mono or stereo.

Console.OutputEncoding = Encoding.UTF8;
var dataDir = GameData.FindDataDir();
var root = Directory.GetParent(dataDir)!.FullName;
var soundsDir = Path.Combine(root, "sounds");
var prodDir = Path.Combine(root, "production");
var data = GameData.Load(dataDir);
var langs = new Dictionary<string, Localization> { ["th"] = Localization.Load(dataDir, "th"), ["en"] = Localization.Load(dataDir, "en") };
var cast = File.Exists(Path.Combine(prodDir, "voice_cast.json"))
    ? JsonDocument.Parse(File.ReadAllText(Path.Combine(prodDir, "voice_cast.json"))).RootElement
    : default;
var cues = File.Exists(Path.Combine(prodDir, "sound_cues.json"))
    ? JsonSerializer.Deserialize<Dictionary<string, Cue>>(File.ReadAllText(Path.Combine(prodDir, "sound_cues.json")), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!
    : new Dictionary<string, Cue>();

var command = args.Length > 0 ? args[0].ToLowerInvariant() : "help";
return command switch
{
    "export" => Export(),
    "check" => Check(),
    "import" => Import(args.Skip(1).ToArray()),
    _ => Help(),
};

int Help()
{
    Console.WriteLine("Silent City audio tool");
    Console.WriteLine("  export   write the sound cue sheet and the voice scripts (production\\*.csv)");
    Console.WriteLine("  check    check the files in sounds\\ and sounds\\voice\\");
    Console.WriteLine("  import <file or folder> [--voice th|en] [--style auto|tape|pa|clean] [--source ..] [--author ..] [--license ..] [--url ..] [--dry]");
    return 0;
}

// ============================================================================ export

int Export()
{
    Directory.CreateDirectory(prodDir);
    var usedBy = UsedBy();

    var rows = new List<string[]>
    {
        new[] { "ชื่อเสียง (ชื่อไฟล์)", "หมวด", "คำอธิบาย", "แนวเสียงและบรรยากาศ", "วิธีได้เสียง", "ใครอัด", "วน (loop)", "จำนวนแบบ", "ความยาวเสียงเดิม (วินาที)", "ใช้ที่", "คำค้นภาษาอังกฤษ", "ไฟล์ที่ต้องส่ง", "สถานะ" },
    };
    var vocals = new List<string[]>
    {
        new[] { "ชื่อไฟล์", "เสียงอะไร", "แนวเสียง", "ใครอัด", "จำนวนแบบ", "ความยาวเดิม (วินาที)" },
    };
    foreach (var (name, gens) in SoundSynth.All)
    {
        var cue = cues.GetValueOrDefault(name);
        var loop = SoundSynth.Loops.Contains(name);
        var files = gens.Length == 1 ? $"{name}.wav" : string.Join(" ", Enumerable.Range(1, gens.Length).Select(i => $"{name}_{i}.wav"));
        var have = SoundFiles(name).Count;
        var seconds = PlaceholderSeconds(gens);
        rows.Add(new[]
        {
            name, cue?.Category ?? "", cue?.Th ?? "", cue?.Style ?? "", cue?.How ?? "", cue?.Performer ?? "",
            loop ? "วน" : "", gens.Length.ToString(), seconds,
            string.Join(", ", usedBy.GetValueOrDefault(name) ?? new List<string>()), cue?.Search ?? "", files,
            have > 0 ? $"มีแล้ว {have} ไฟล์" : "ยังเป็นเสียงสังเคราะห์",
        });
        if (!string.IsNullOrEmpty(cue?.Performer))
            vocals.Add(new[] { files, cue.Th, cue.Style ?? "", cue.Performer, gens.Length.ToString(), seconds });
    }
    WriteCsv(Path.Combine(prodDir, "sound_cues.csv"), rows);
    Console.WriteLine($"sound_cues.csv: {rows.Count - 1} sounds");
    // Grouped by actor, so each actor's creature noises can be done at the end of their own session.
    WriteCsv(Path.Combine(prodDir, "sessions", "creature_vocals.csv"), vocals.Take(1).Concat(vocals.Skip(1).OrderBy(r => r[3], StringComparer.Ordinal)).ToList());
    Console.WriteLine($"sessions/creature_vocals.csv: {vocals.Count - 1} sounds performed by the voice actors");

    foreach (var (code, l) in langs)
    {
        var script = VoiceLines(code).ToList();
        var vr = new List<string[]>
        {
            code == "th"
                ? new[] { "ลำดับ", "รหัส (ชื่อไฟล์)", "ตัวละคร", "บทที่ต้องอ่าน", "คำกำกับ", "ฉาก", "ความยาวประมาณ (วินาที)", "ไฟล์", "สถานะ" }
                : new[] { "No", "Key (file name)", "Character", "Line to read", "Direction", "Where it plays", "About (seconds)", "File", "Status" },
        };
        var n = 0;
        foreach (var v in script)
        {
            // A tape's narrator ending is not a file of its own in the game: import joins it onto the tape.
            var file = Path.Combine("sounds", "voice", code, (v.Key.EndsWith(".tail") ? v.Key[..^5] + ".text" : v.Key) + ".wav");
            vr.Add(new[]
            {
                (++n).ToString(), v.Key, v.Character, v.Text, v.Direction, v.Context,
                EstimateSeconds(v.Text, code).ToString("0"), file.Replace('\\', '/'),
                File.Exists(Path.Combine(root, file)) ? (code == "th" ? "อัดแล้ว" : "recorded") : "",
            });
        }
        WriteCsv(Path.Combine(prodDir, $"voice_script_{code}.csv"), vr);
        WriteActorSheets(code, script);
        var minutes = script.Sum(v => EstimateSeconds(v.Text, code)) / 60;
        Console.WriteLine($"voice_script_{code}.csv: {script.Count} lines, about {minutes:0} minutes of speech");
        foreach (var g in script.GroupBy(v => v.Character.Split(':')[0]))
            Console.WriteLine($"    {g.Key}: {g.Count()} lines, about {g.Sum(v => EstimateSeconds(v.Text, code)) / 60:0.0} min");
    }
    return 0;
}

/// <summary>
/// One script per voice actor (production\sessions\th\actor1_....csv): every line that actor reads, in story
/// order, so each actor's session needs only their own sheet. Who reads what comes from "actors" in voice_cast.json.
/// </summary>
void WriteActorSheets(string code, List<VoiceLine> script)
{
    if (cast.ValueKind != JsonValueKind.Object || !cast.TryGetProperty("actors", out var actors)) return;
    var dir = Path.Combine(prodDir, "sessions", code);
    if (Directory.Exists(dir)) foreach (var old in Directory.GetFiles(dir, "actor*.csv")) File.Delete(old);
    var rules = cast.GetProperty("rules").EnumerateArray().ToList();
    string CharacterOf(string key) => key.EndsWith(".tail") ? "narrator"
        : rules.First(r => Regex.IsMatch(key, r.GetProperty("pattern").GetString()!)).GetProperty("character").GetString()!;
    foreach (var a in actors.EnumerateArray())
    {
        var id = a.GetProperty("id").GetString()!;
        var roles = a.GetProperty("characters").EnumerateArray().Select(x => x.GetString()!).ToHashSet();
        var tapes = a.TryGetProperty("tapes", out var t) ? t.EnumerateArray().Select(x => x.GetString()!).ToHashSet() : new HashSet<string>();
        var lines = script.Where(v => tapes.Contains(v.Key.EndsWith(".text") ? v.Key[..^5] : "") ||
                                      (CharacterOf(v.Key) is var c && c != "tape" && roles.Contains(c))).ToList();
        var rows = new List<string[]>
        {
            code == "th"
                ? new[] { "ลำดับ", "รหัส (ชื่อไฟล์)", "ตัวละคร", "บทที่ต้องอ่าน", "คำกำกับ", "ฉาก", "ความยาวประมาณ (วินาที)", "ไฟล์", "สถานะ" }
                : new[] { "No", "Key (file name)", "Character", "Line to read", "Direction", "Where it plays", "About (seconds)", "File", "Status" },
        };
        var n = 0;
        foreach (var v in lines)
        {
            // A tape's narrator ending is not a file of its own in the game: import joins it onto the tape.
            var file = Path.Combine("sounds", "voice", code, (v.Key.EndsWith(".tail") ? v.Key[..^5] + ".text" : v.Key) + ".wav");
            rows.Add(new[]
            {
                (++n).ToString(), v.Key, v.Character, v.Text, v.Direction, v.Context,
                EstimateSeconds(v.Text, code).ToString("0"), file.Replace('\\', '/'),
                File.Exists(Path.Combine(root, file)) ? (code == "th" ? "อัดแล้ว" : "recorded") : "",
            });
        }
        var safe = Regex.Replace(a.GetProperty("file").GetString()!, @"[^A-Za-z0-9_-]", "_");
        WriteCsv(Path.Combine(dir, $"{id}_{safe}.csv"), rows);
        Console.WriteLine($"    sessions/{code}/{id}_{safe}.csv: {lines.Count} lines, about {lines.Sum(v => EstimateSeconds(v.Text, code)) / 60:0.0} min");
    }
}

/// <summary>How long the synthesised placeholder is (the first variant): a guide to how long the real sound should be.</summary>
static string PlaceholderSeconds(Func<float[]>[] gens)
{
    try { return (gens[0]().Length / (double)SoundSynth.Rate).ToString("0.00"); }
    catch { return ""; }
}

/// <summary>Thai is read at roughly 13 characters a second, English at about 15.</summary>
static double EstimateSeconds(string text, string code) => Math.Max(1, text.Length / (code == "th" ? 13.0 : 15.0));

Dictionary<string, List<string>> UsedBy()
{
    var map = new Dictionary<string, List<string>>();
    void Add(string? sound, string what)
    {
        if (string.IsNullOrEmpty(sound)) return;
        if (!map.TryGetValue(sound, out var list)) map[sound] = list = new List<string>();
        if (!list.Contains(what)) list.Add(what);
    }
    var th = langs["th"];
    foreach (var e in data.Enemies.Values)
    {
        foreach (var (role, sound) in e.Sounds) Add(sound, $"{th.T(e.NameKey)} ({role})");
        Add(e.LoopSound, $"{th.T(e.NameKey)} (loop)");
    }
    foreach (var w in data.Weapons.Values) Add(w.FireSound, th.T(w.NameKey));
    foreach (var m in data.Missions) Add(m.Ambience, $"ภารกิจ {m.Id}");
    return map;
}

// ============================================================================ the voice script

IEnumerable<VoiceLine> VoiceLines(string code)
{
    var l = langs[code];
    if (cast.ValueKind != JsonValueKind.Object) yield break;
    var chars = cast.GetProperty("characters").EnumerateArray()
        .ToDictionary(c => c.GetProperty("id").GetString()!, c => c);
    var rules = cast.GetProperty("rules").EnumerateArray().ToList();
    var tapes = cast.TryGetProperty("tapes", out var t) ? t : default;

    // Story order: briefings and talk follow the missions; everything else by key.
    foreach (var key in l.Keys.OrderBy(StoryOrder).ThenBy(k => k, StringComparer.Ordinal))
    {
        if (!l.IsFixed(key)) continue;
        foreach (var rule in rules)
        {
            if (!Regex.IsMatch(key, rule.GetProperty("pattern").GetString()!)) continue;
            var text = l.Raw(key)!;
            if (rule.TryGetProperty("strip", out var strip)) text = Regex.Replace(text, strip.GetString()!, "");
            var c = chars[rule.GetProperty("character").GetString()!];
            var name = c.GetProperty(code == "th" ? "th" : "en").GetString()!;
            var direction = c.GetProperty("direction").GetString()!;
            var tapeId = key.EndsWith(".text") ? key[..^5] : "";
            if (tapeId.Length > 0 && tapes.ValueKind == JsonValueKind.Object && tapes.TryGetProperty(tapeId, out var who))
            {
                var desc = who.GetString()!;
                var pa = desc.Contains("--style pa");
                name = $"{name}: {desc.Split(" (")[0]}";
                direction = (pa ? "อัดเสียงสะอาด ไม่ใส่เอฟเฟกต์ เครื่องมือนำเข้าทำเป็นเสียงลำโพงประกาศให้เอง. " : "อัดเสียงสะอาด ไม่ใส่เอฟเฟกต์ เครื่องมือนำเข้าทำเป็นเสียงเทปให้เอง. ") + direction;
            }
            // A narrator's closing words for a tape are read by the narrator, not the voice on the tape.
            VoiceLine? tailLine = null;
            if (tapeId.Length > 0 && cast.TryGetProperty("tails", out var tails) && tails.TryGetProperty(tapeId, out var tail) &&
                tail.TryGetProperty(code, out var tailText) && text.TrimEnd().EndsWith(tailText.GetString()!))
            {
                var t2 = tailText.GetString()!;
                text = text.TrimEnd()[..^t2.Length].TrimEnd();
                var narrator = chars["narrator"];
                tailLine = new VoiceLine(tapeId + ".tail", narrator.GetProperty(code == "th" ? "th" : "en").GetString()!, t2,
                    narrator.GetProperty("direction").GetString()! + (code == "th" ? ". เครื่องมือนำเข้าต่อท้ายเทปให้เอง" : ". The import tool joins it onto the end of the tape"),
                    code == "th" ? $"ท้าย{tapeId.Replace("tape_", "เทป ")}" : $"End of {tapeId.Replace('_', ' ')}");
            }
            yield return new VoiceLine(key, name, text.Trim(), direction, rule.GetProperty("context").GetString()!);
            if (tailLine != null) yield return tailLine;
            break;
        }
    }
}

static string StoryOrder(string key)
{
    // m3.briefing → 003, npc.wit.3 → 003, tape_3.text → 003: a session can record one chapter at a time.
    var m = Regex.Match(key, @"^m(\d+)\.") is { Success: true } a ? a.Groups[1].Value
        : Regex.Match(key, @"^npc\.\w+\.(\d+)$") is { Success: true } b ? b.Groups[1].Value
        : Regex.Match(key, @"^tape_(\d+)\.") is { Success: true } c ? c.Groups[1].Value
        : Regex.Match(key, @"^chapter\.(\d+)\.") is { Success: true } d ? (int.Parse(d.Groups[1].Value) * 4).ToString()
        : "999";
    return int.Parse(m).ToString("000");
}

// ============================================================================ check

List<string> SoundFiles(string name)
{
    if (!Directory.Exists(soundsDir)) return new List<string>();
    var list = new List<string>();
    var single = Path.Combine(soundsDir, name + ".wav");
    if (File.Exists(single)) list.Add(single);
    list.AddRange(Directory.GetFiles(soundsDir, name + "_*.wav").Where(f => Regex.IsMatch(Path.GetFileNameWithoutExtension(f), "^" + Regex.Escape(name) + @"_\d+$")));
    return list;
}

int Check()
{
    var errors = 0;
    var warnings = 0;
    void Error(string file, string what) { errors++; Console.WriteLine($"  ERROR  {file}: {what}"); }
    void Warn(string file, string what) { warnings++; Console.WriteLine($"  warn   {file}: {what}"); }
    var credits = ReadCredits();

    Console.WriteLine("Sounds (sounds\\*.wav)");
    var replaced = 0;
    var files = Directory.Exists(soundsDir) ? Directory.GetFiles(soundsDir, "*.wav").OrderBy(f => f).ToList() : new List<string>();
    foreach (var file in files)
    {
        var stem = Path.GetFileNameWithoutExtension(file);
        var name = SoundSynth.All.ContainsKey(stem) ? stem
            : Regex.Match(stem, @"^(.+)_(\d+)$") is { Success: true } m && SoundSynth.All.ContainsKey(m.Groups[1].Value) ? m.Groups[1].Value : null;
        var shown = Path.GetFileName(file);
        if (name == null) { Error(shown, "no sound has this name (see production\\sound_cues.csv); the game will ignore it"); continue; }
        if (Wav.Read(file, out var why) is not { } w) { Error(shown, "can't be read: " + why); continue; }
        CheckLevels(shown, w.Samples, w.Info, SoundSynth.Loops.Contains(name), voice: false, Warn);
        if (!credits.ContainsKey(shown.ToLowerInvariant())) Warn(shown, "not in sounds\\CREDITS.csv (where did it come from, and under what licence?)");
    }
    foreach (var name in SoundSynth.All.Keys) if (SoundFiles(name).Count > 0) replaced++;
    Console.WriteLine($"  {replaced} of {SoundSynth.All.Count} sounds have recordings; the rest use the synthesised placeholders");

    foreach (var (code, l) in langs)
    {
        var dir = Path.Combine(soundsDir, "voice", code);
        Console.WriteLine($"Voice ({code}): sounds\\voice\\{code}\\*.wav");
        var script = VoiceLines(code).Select(v => v.Key).Where(k => !k.EndsWith(".tail")).ToHashSet();
        var done = 0;
        foreach (var file in Directory.Exists(dir) ? Directory.GetFiles(dir, "*.wav").OrderBy(f => f) : Enumerable.Empty<string>())
        {
            var key = Path.GetFileNameWithoutExtension(file);
            var shown = $"voice/{code}/{Path.GetFileName(file)}";
            if (!l.Has(key)) { Error(shown, "no text has this key; the game will never play it"); continue; }
            if (!l.IsFixed(key)) { Error(shown, "this line has numbers or names filled in, so the screen reader always says it; the recording won't be used"); continue; }
            if (!script.Contains(key)) Warn(shown, "not in the voice script (it will still play)");
            if (Wav.Read(file, out var why) is not { } w) { Error(shown, "can't be read: " + why); continue; }
            done++;
            CheckLevels(shown, w.Samples, w.Info, loop: false, voice: true, Warn);
            var expected = EstimateSeconds(l.Raw(key)!, code);
            if (w.Info.Seconds < expected * 0.4) Warn(shown, $"only {w.Info.Seconds:0.0} s for about {expected:0} s of text: is it cut short?");
        }
        Console.WriteLine($"  {done} of {script.Count} lines in the script are recorded");
    }

    Console.WriteLine();
    Console.WriteLine($"{errors} error(s), {warnings} warning(s)");
    return errors == 0 ? 0 : 1;
}

static void CheckLevels(string shown, float[] s, WavInfo info, bool loop, bool voice, Action<string, string> warn)
{
    var peak = AudioPrep.Peak(s);
    if (info.Channels > 1) warn(shown, $"{info.Channels} channels: the game mixes it to mono (3D sound needs mono). Import it to do it once, cleanly");
    if (peak >= 0.999f) warn(shown, "clipped (touches full scale): record or import with a lower level");
    else if (peak < 0.05f) warn(shown, $"very quiet (peak {AudioPrep.Db(peak):0} dBFS)");
    var (head, tail) = AudioPrep.SilentEdges(s, info.Rate);
    if (!loop && head > (voice ? 0.4f : 0.08f)) warn(shown, $"{head:0.00} s of silence before the sound starts: {(voice ? "a long pause" : "it will feel late")}. Import trims it");
    if (!loop && tail > 1.0f) warn(shown, $"{tail:0.0} s of silence at the end");
    if (loop && AudioPrep.SeamClicks(s)) warn(shown, "the loop will click where it wraps around. Import blends the seam");
    if (!loop && !voice && info.Seconds > 9) warn(shown, $"{info.Seconds:0.0} s long for a one-shot sound");
}

// ============================================================================ import

int Import(string[] a)
{
    if (a.Length == 0) { Console.WriteLine("import <file or folder> [--voice th|en] [--style auto|tape|pa|clean] [--dry]"); return 1; }
    string? Opt(string name) { var i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    var dry = a.Contains("--dry");
    var voice = Opt("--voice");
    var style = Opt("--style") ?? "auto";
    if (voice != null && !langs.ContainsKey(voice)) { Console.WriteLine("--voice must be th or en"); return 1; }
    if (style is not ("auto" or "clean" or "tape" or "pa")) { Console.WriteLine("--style must be auto, clean, tape or pa"); return 1; }

    var input = a[0];
    var sources = Directory.Exists(input) ? Directory.GetFiles(input, "*.wav").OrderBy(f => f).ToList()
        : File.Exists(input) ? new List<string> { input } : new List<string>();
    if (sources.Count == 0) { Console.WriteLine($"No WAV files at {input}"); return 1; }

    var done = 0;
    var credits = ReadCredits();
    foreach (var src in sources)
    {
        var stem = Path.GetFileNameWithoutExtension(src);
        string target;
        bool loop;
        var fileStyle = style;
        if (voice != null)
        {
            var l = langs[voice];
            if (stem.EndsWith(".tail"))
            {
                Console.WriteLine($"  join   {Path.GetFileName(src)}: goes on the end of {stem[..^5]}.text (keep it in the same folder)");
                continue;
            }
            if (!l.Has(stem)) { Console.WriteLine($"  skip   {Path.GetFileName(src)}: no text key '{stem}' (name the file after its key, e.g. m1.briefing.wav)"); continue; }
            if (!l.IsFixed(stem)) { Console.WriteLine($"  skip   {Path.GetFileName(src)}: this line has numbers or names filled in; it stays with the screen reader"); continue; }
            target = Path.Combine(soundsDir, "voice", voice, stem + ".wav");
            loop = false;
            if (style == "auto") fileStyle = AutoStyle(stem);
        }
        else
        {
            var name = SoundSynth.All.ContainsKey(stem) ? stem
                : Regex.Match(stem, @"^(.+)_(\d+)$") is { Success: true } m && SoundSynth.All.ContainsKey(m.Groups[1].Value) ? m.Groups[1].Value : null;
            if (name == null) { Console.WriteLine($"  skip   {Path.GetFileName(src)}: not a sound name (see production\\sound_cues.csv)"); continue; }
            target = Path.Combine(soundsDir, stem + ".wav");
            loop = SoundSynth.Loops.Contains(name);
        }

        if (Wav.Read(src, out var why) is not { } w) { Console.WriteLine($"  skip   {Path.GetFileName(src)}: {why}"); continue; }
        var s = Prepare(w.Samples, w.Info.Rate, voice != null, loop, fileStyle, Path.GetFileNameWithoutExtension(target));
        var joined = false;
        if (voice != null && stem.EndsWith(".text"))
        {
            // The narrator's closing words for a tape ("…and then the sound cut out"): clean, after a short pause.
            var tail = Path.Combine(Path.GetDirectoryName(src)!, stem[..^5] + ".tail.wav");
            if (File.Exists(tail))
            {
                if (Wav.Read(tail, out var tailWhy) is not { } t) { Console.WriteLine($"  skip   {Path.GetFileName(tail)}: {tailWhy}"); }
                else
                {
                    var ts = Prepare(t.Samples, t.Info.Rate, true, false, "clean", stem);
                    s = s.Concat(new float[(int)(0.6f * AudioPrep.GameRate)]).Concat(ts).ToArray();
                    joined = true;
                }
            }
        }
        var info = $"{w.Info.Channels} ch {w.Info.Rate} Hz {w.Info.Bits}-bit {w.Info.Seconds:0.00} s → mono 44100 Hz 16-bit {s.Length / (double)AudioPrep.GameRate:0.00} s" +
                   (loop ? ", loop seam blended" : "") + (voice != null && fileStyle != "clean" ? $", {fileStyle}" : "") +
                   (joined ? ", narrator's ending joined" : "");
        Console.WriteLine($"  {(dry ? "would " : "")}write {Path.GetRelativePath(root, target)}  ({info})");
        if (dry) continue;
        Wav.Write16(target, s, AudioPrep.GameRate);
        done++;
        if (voice == null && Opt("--source") is { } source)
        {
            credits[Path.GetFileName(target).ToLowerInvariant()] = new[]
            {
                Path.GetFileName(target), source, Opt("--author") ?? "", Opt("--license") ?? "", Opt("--url") ?? "", Path.GetFileName(src),
            };
        }
    }
    if (!dry && credits.Count > 0) WriteCredits(credits);
    Console.WriteLine($"{done} file(s) imported. Run 'check' to review them.");
    return 0;
}

/// <summary>Tapes sound like a cassette (tape 5, the station announcement, like a PA speaker); other lines stay clean.</summary>
string AutoStyle(string key)
{
    if (!Regex.IsMatch(key, @"^tape_\d+\.text$")) return "clean";
    var id = key[..^5];
    return cast.ValueKind == JsonValueKind.Object && cast.TryGetProperty("tapes", out var tapes) &&
           tapes.TryGetProperty(id, out var desc) && desc.GetString()!.Contains("--style pa") ? "pa" : "tape";
}

static float[] Prepare(float[] samples, int rate, bool voice, bool loop, string style, string name)
{
    var s = AudioPrep.Resample(samples, rate, AudioPrep.GameRate);
    const int r = AudioPrep.GameRate;
    s = HighPass(s, r, voice ? 80 : 25);           // rumble and DC out
    if (loop)
    {
        s = AudioPrep.MakeLoop(s, r);
        AudioPrep.NormalizePeak(s, name.EndsWith("ambience") ? -6f : -3f);
        return s;
    }
    s = AudioPrep.Trim(s, r, voice ? -45f : -55f, voice ? 0.05f : 0.003f, voice ? 0.25f : 0.05f);
    if (voice)
    {
        AudioPrep.NormalizeSpeech(s, r);
        if (style == "tape") s = Tape(s, r);
        else if (style == "pa") s = Pa(s, r);
    }
    else AudioPrep.NormalizePeak(s, -1f);
    AudioPrep.Fade(s, r, voice ? 0.01f : 0.002f, 0.02f);
    return s;
}

// A few simple filters for the voice styles.
static float[] HighPass(float[] s, int rate, float hz)
{
    var o = new float[s.Length];
    var rc = 1f / (2 * MathF.PI * hz);
    var a = rc / (rc + 1f / rate);
    float prevIn = 0, prevOut = 0;
    for (var i = 0; i < s.Length; i++) { prevOut = a * (prevOut + s[i] - prevIn); prevIn = s[i]; o[i] = prevOut; }
    return o;
}

static float[] LowPass(float[] s, int rate, float hz)
{
    var o = new float[s.Length];
    var dt = 1f / rate;
    var a = dt / (1f / (2 * MathF.PI * hz) + dt);
    float y = 0;
    for (var i = 0; i < s.Length; i++) { y += a * (s[i] - y); o[i] = y; }
    return o;
}

/// <summary>A cassette recorder: narrow band, a little saturation, a quiet hiss.</summary>
static float[] Tape(float[] s, int rate)
{
    var o = LowPass(LowPass(HighPass(HighPass(s, rate, 250), rate, 250), rate, 3800), rate, 3800);
    var rng = new Random(7);
    for (var i = 0; i < o.Length; i++) o[i] = MathF.Tanh(o[i] * 2.2f) * 0.55f + (float)(rng.NextDouble() * 2 - 1) * 0.006f;
    AudioPrep.NormalizeSpeech(o, rate);
    return o;
}

/// <summary>A horn loudspeaker: narrower still, driven harder.</summary>
static float[] Pa(float[] s, int rate)
{
    var o = LowPass(LowPass(HighPass(HighPass(s, rate, 500), rate, 500), rate, 4200), rate, 4200);
    for (var i = 0; i < o.Length; i++) o[i] = MathF.Tanh(o[i] * 4f) * 0.5f;
    AudioPrep.NormalizeSpeech(o, rate);
    return o;
}

// ============================================================================ credits and CSV

Dictionary<string, string[]> ReadCredits()
{
    var path = Path.Combine(soundsDir, "CREDITS.csv");
    var map = new Dictionary<string, string[]>();
    if (!File.Exists(path)) return map;
    foreach (var line in File.ReadAllLines(path).Skip(1))
    {
        var cells = ParseCsvLine(line);
        if (cells.Length > 0 && cells[0].Length > 0) map[cells[0].ToLowerInvariant()] = cells;
    }
    return map;
}

void WriteCredits(Dictionary<string, string[]> credits)
{
    var rows = new List<string[]> { new[] { "file", "source", "author", "license", "url", "original file" } };
    rows.AddRange(credits.Values.OrderBy(c => c[0]));
    WriteCsv(Path.Combine(soundsDir, "CREDITS.csv"), rows);
}

static void WriteCsv(string path, List<string[]> rows)
{
    var dir = Path.GetDirectoryName(path);
    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
    var sb = new StringBuilder();
    foreach (var row in rows)
        sb.Append(string.Join(",", row.Select(c => c.Contains(',') || c.Contains('"') || c.Contains('\n') ? "\"" + c.Replace("\"", "\"\"") + "\"" : c))).Append("\r\n");
    // UTF-8 with a BOM so Excel shows Thai correctly.
    File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
}

static string[] ParseCsvLine(string line)
{
    var cells = new List<string>();
    var cur = new StringBuilder();
    var quoted = false;
    for (var i = 0; i < line.Length; i++)
    {
        var c = line[i];
        if (quoted)
        {
            if (c == '"' && i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; }
            else if (c == '"') quoted = false;
            else cur.Append(c);
        }
        else if (c == '"') quoted = true;
        else if (c == ',') { cells.Add(cur.ToString()); cur.Clear(); }
        else cur.Append(c);
    }
    cells.Add(cur.ToString());
    return cells.ToArray();
}

sealed record Cue(string Category, string Th, string Search, string? Style = null, string? How = null, string? Performer = null);

sealed record VoiceLine(string Key, string Character, string Text, string Direction, string Context);
