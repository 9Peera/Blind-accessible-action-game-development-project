using System.Globalization;
using System.Text.Json;

namespace SilentCity.Core;

// ====================================================================== definitions (data/*.json)

public sealed class WeaponDef
{
    public string Id { get; set; } = "";
    public string NameKey { get; set; } = "";
    public bool Melee { get; set; }
    public float Damage { get; set; }
    public float Range { get; set; }
    public float Cooldown { get; set; }
    public int MagSize { get; set; }
    public float ReloadTime { get; set; }
    /// <summary>Radius in metres in which enemies hear this weapon.</summary>
    public float Noise { get; set; }
    public float CritChance { get; set; }
    /// <summary>Melee arc in degrees (guns use the aim-assist cone, or this if larger).</summary>
    public float Cone { get; set; }
    public string FireSound { get; set; } = "";
    /// <summary>Item id of the ammunition (null for melee).</summary>
    public string? Ammo { get; set; }
    /// <summary>Knife: instant kill on an enemy that has not locked on to you.</summary>
    public bool SilentKill { get; set; }
    /// <summary>Seconds a hit stuns the target (bat).</summary>
    public float StunSeconds { get; set; }
    /// <summary>Shotgun: how many enemies one shot can hit.</summary>
    public int MaxTargets { get; set; } = 1;
    /// <summary>Damage is full up to FalloffStart and drops to FalloffMin×damage at Range.</summary>
    public float FalloffStart { get; set; } = 1000;
    public float FalloffMin { get; set; } = 1;
    /// <summary>Crossbow: chance the bolt can be picked up again.</summary>
    public float RecoverChance { get; set; }
    /// <summary>Multiplier on the shared upgrade costs in rules.json.</summary>
    public float UpgradeScale { get; set; } = 1;
    /// <summary>Order in the weapon slots (keys 1-5).</summary>
    public int Slot { get; set; }
    /// <summary>Keeps firing while the trigger is held (the submachine gun).</summary>
    public bool Auto { get; set; }
    /// <summary>Leaves patches of fire where it hits (the flamethrower).</summary>
    public bool LeavesFire { get; set; }
    /// <summary>The arc gun: how many more enemies the arc leaps to, and how far each leap reaches.</summary>
    public int ChainCount { get; set; }
    public float ChainRange { get; set; } = 3.5f;
}

public sealed class ModDef
{
    public string Id { get; set; } = "";
    public string NameKey { get; set; } = "";
    public string Weapon { get; set; } = "";
    public float NoiseMultiplier { get; set; } = 1;
    public float DamageMultiplier { get; set; } = 1;
    public float MagMultiplier { get; set; } = 1;
}

public sealed class EnemyDef
{
    public string Id { get; set; } = "";
    public string NameKey { get; set; } = "";
    /// <summary>hollow, screamer, crawler, pob or nurse.</summary>
    public string Behavior { get; set; } = "hollow";
    public float MaxHp { get; set; }
    public float Radius { get; set; } = 0.3f;
    public float WanderSpeed { get; set; }
    public float InvestigateSpeed { get; set; }
    public float ChaseSpeed { get; set; }
    public float AttackRange { get; set; }
    public float AttackWindup { get; set; }
    public float AttackCooldown { get; set; }
    public float DamageMin { get; set; }
    public float DamageMax { get; set; }
    /// <summary>Multiplier on every noise radius this enemy hears.</summary>
    public float Hearing { get; set; } = 1f;
    /// <summary>Metres at which it senses a player even without noise.</summary>
    public float ProximitySense { get; set; }
    /// <summary>How far its alert cry carries (calls other enemies).</summary>
    public float CallRadius { get; set; } = 9;
    /// <summary>A spirit: the old amulet reduces its damage.</summary>
    public bool Ghost { get; set; }
    public bool BackstabImmune { get; set; }
    public bool RadarHidden { get; set; }
    /// <summary>HP per second regained after 3 s without being hurt.</summary>
    public float Regen { get; set; }
    /// <summary>Height of its sounds in metres (crawlers are near the floor).</summary>
    public float SoundHeight { get; set; }
    public string? LoopSound { get; set; }
    public string? Loot { get; set; }
    public float LootChance { get; set; }
    /// <summary>role → sound name: idle, suspicious, alert, chase, step, windup, death, special.</summary>
    public Dictionary<string, string> Sounds { get; set; } = new();

    /// <summary>Makes no footsteps and no cries (the stalker, a ghost between rushes).</summary>
    public bool Silent { get; set; }
    /// <summary>Metres walked between footstep sounds.</summary>
    public float StepEvery { get; set; } = 0.8f;

    // Bosses
    public bool Boss { get; set; }
    /// <summary>Damage taken while not stunned (stunned: double).</summary>
    public float BossArmor { get; set; } = 0.6f;
    /// <summary>Text keys: &lt;prefix&gt;.intro, .stunned, .dead, .spoils.</summary>
    public string TextPrefix { get; set; } = "boss";
    /// <summary>Given to everyone still in the mission when it falls (null = nothing special).</summary>
    public string? Spoils { get; set; }
    /// <summary>Calls for help as its health drops.</summary>
    public List<BossSummon> Summons { get; set; } = new();
    /// <summary>Speed of a charge (nurse, tunnel king, giant), metres per second.</summary>
    public float ChargeSpeed { get; set; } = 9f;
    public float ChargeDamage { get; set; } = 25f;
    public float ChargeRange { get; set; } = 16f;
    public float StunSeconds { get; set; } = 3f;
}

public sealed class BossSummon
{
    /// <summary>Health fraction at which it happens (0.5 = half).</summary>
    public float At { get; set; }
    public string Type { get; set; } = "hollow";
    public int Count { get; set; } = 1;
    public string Key { get; set; } = "";
}

public sealed class ItemDef
{
    public string Id { get; set; } = "";
    public string NameKey { get; set; } = "";
    /// <summary>currency, material, rare, consumable, ammo, quest, blueprint, tape, charm, bag.</summary>
    public string Category { get; set; } = "material";
    /// <summary>0 common, 1 good, 2 rare, 3 legendary.</summary>
    public int Rarity { get; set; }
    public float Weight { get; set; }
    /// <summary>Scrap paid by the trader per unit.</summary>
    public int Value { get; set; }
    /// <summary>Amount in one pickup (ammo boxes hold several rounds).</summary>
    public int PickupAmount { get; set; } = 1;
    public string? DescKey { get; set; }

    public bool GoesToStash => Category is "material" or "rare" or "blueprint" or "tape" or "quest" or "charm";
}

public sealed class LootEntry
{
    public string Item { get; set; } = "";
    public int Weight { get; set; } = 1;
    public int Min { get; set; } = 1;
    public int Max { get; set; } = 1;
}

public sealed class RecipeOutput
{
    public string? Item { get; set; }
    public string? Weapon { get; set; }
    public string? Mod { get; set; }
    public int Amount { get; set; } = 1;
}

public sealed class Recipe
{
    public string Id { get; set; } = "";
    /// <summary>trader, mechanic or doctor.</summary>
    public string Station { get; set; } = "";
    public RecipeOutput Output { get; set; } = new();
    public Dictionary<string, int> Cost { get; set; } = new();
    /// <summary>"item:x" must own (not consumed), "weapon:x" must own, "mission:x" must have finished.</summary>
    public List<string> Requires { get; set; } = new();
}

public sealed class WaveDef
{
    public string Type { get; set; } = "hollow";
    public int Count { get; set; } = 1;
}

public sealed class StageDef
{
    /// <summary>collect, rescue, defend, boss, extract.</summary>
    public string Type { get; set; } = "extract";
    public string? Item { get; set; }
    public int Count { get; set; } = 1;
    public float Seconds { get; set; }
    public float WaveEvery { get; set; } = 15;
    public List<WaveDef> Waves { get; set; } = new();
    public string TextKey { get; set; } = "";
}

public sealed class ReinforceDef
{
    public float Every { get; set; } = 60;
    public int MaxAlive { get; set; } = 6;
    public List<string> Types { get; set; } = new() { "hollow" };
}

public sealed class MissionDef
{
    public string Id { get; set; } = "";
    public string Map { get; set; } = "";
    public string TitleKey { get; set; } = "";
    public string BriefingKey { get; set; } = "";
    public string CompleteKey { get; set; } = "";
    public List<WaveDef> Enemies { get; set; } = new();
    public List<WaveDef> ScavengeEnemies { get; set; } = new();
    public ReinforceDef? Reinforce { get; set; }
    public List<StageDef> Stages { get; set; } = new();
    public string Loot { get; set; } = "hospital";
    public float LootChance { get; set; } = 0.7f;
    /// <summary>Item placed on 'U' (a blueprint) while the player does not own it.</summary>
    public string? Blueprint { get; set; }
    /// <summary>Item placed on 'T'.</summary>
    public string? Tape { get; set; }
    public Dictionary<string, int> Reward { get; set; } = new();
    /// <summary>Story chapter (1 = the hospital, 2 = the subway…).</summary>
    public int Chapter { get; set; } = 1;
    /// <summary>The boss placed on 'B' for a boss stage.</summary>
    public string Boss { get; set; } = "nurse";
    /// <summary>Echo of the place: none, room, hall, tunnel, sewer.</summary>
    public string Reverb { get; set; } = "room";
    /// <summary>Background loop while playing it.</summary>
    public string Ambience { get; set; } = "ambience";
    /// <summary>What opens the locked doors here (placed on 'K').</summary>
    public string KeyItem { get; set; } = "keycard";
}

/// <summary>Online survival (data/survival.json): endless waves until the whole team is down.</summary>
public sealed class SurvivalDef
{
    public MissionDef Mission { get; set; } = new();
    public float FirstDelay { get; set; } = 10;
    public float BreakSeconds { get; set; } = 15;
    public float BaseCount { get; set; } = 4;
    public float PerWave { get; set; } = 1.5f;
    /// <summary>At most this many alive at once (times the team scale); the rest come in as others fall.</summary>
    public int MaxAlive { get; set; } = 9;
    public float SpawnEvery { get; set; } = 1.6f;
    public List<SurvivalSpawn> Pool { get; set; } = new();
    /// <summary>Every this many waves one elite joins the wave.</summary>
    public int EliteEvery { get; set; } = 5;
    public List<string> Elites { get; set; } = new();
    public Dictionary<string, int> RewardPerWave { get; set; } = new();
    public int BonusEvery { get; set; } = 5;
    public Dictionary<string, int> Bonus { get; set; } = new();
}

public sealed class SurvivalSpawn
{
    public string Type { get; set; } = "hollow";
    /// <summary>First wave it can appear in.</summary>
    public int From { get; set; } = 1;
    public int Weight { get; set; } = 1;
}

public sealed class PlayerRules
{
    public float MaxHp { get; set; } = 100;
    public float Radius { get; set; } = 0.25f;
    public float WalkSpeed { get; set; } = 2.2f;
    public float RunSpeed { get; set; } = 4f;
    public float SneakSpeed { get; set; } = 1f;
    public float TurnSpeed { get; set; } = 110f;
    public float StepDistance { get; set; } = 0.75f;
    public float StartBattery { get; set; } = 100;
    public float SonarCost { get; set; } = 10;
    public float MedkitHeal { get; set; } = 40;
    public float BandageHeal { get; set; } = 15;
    public float BatteryCharge { get; set; } = 40;
    public float StimSeconds { get; set; } = 12;
    public float StimSpeed { get; set; } = 1.3f;
    public float CarryCapacity { get; set; } = 25;
    /// <summary>Damage taken from ghosts while carrying the old amulet.</summary>
    public float AmuletGhostDamage { get; set; } = 0.7f;
    /// <summary>Team play: seconds a downed player can wait for a revive.</summary>
    public float BleedOutSeconds { get; set; } = 30;
    public float ReviveSeconds { get; set; } = 3;
    public float ReviveHp { get; set; } = 30;
}

public sealed class TeamRules
{
    /// <summary>Extra enemies per extra player (0.5 = +50% each).</summary>
    public float EnemyScale { get; set; } = 0.5f;
    /// <summary>Extra boss health per extra player.</summary>
    public float BossHpScale { get; set; } = 0.6f;
    public float PinSeconds { get; set; } = 20;
    /// <summary>Talking out loud (not on the radio) is heard this far by enemies.</summary>
    public float VoiceNoise { get; set; } = 5;
    public int MaxPlayers { get; set; } = 4;
}

/// <summary>The open city (Phase 3a).</summary>
public sealed class CityRules
{
    public int MaxPlayers { get; set; } = 32;
    /// <summary>Enemies on the streets: this many, plus some per player, up to the cap.</summary>
    public int EnemyBase { get; set; } = 8;
    public float EnemyPerPlayer { get; set; } = 1f;
    public int EnemyMax { get; set; } = 30;
    /// <summary>Which kinds roam the city, by weight.</summary>
    public Dictionary<string, int> EnemyKinds { get; set; } = new() { ["hollow"] = 6, ["crawler"] = 2, ["screamer"] = 1, ["pob"] = 1 };
    public float SpawnCheckSeconds { get; set; } = 5;
    /// <summary>New enemies appear at least this far from every player.</summary>
    public float SpawnDistance { get; set; } = 15;
    public string LootTable { get; set; } = "city";
    /// <summary>An emptied loot spot fills again after this long (if nobody is near).</summary>
    public float LootRespawnSeconds { get; set; } = 120;
    /// <summary>Weapons do this fraction of their damage to other players (arena only).</summary>
    public float PvpDamageScale { get; set; } = 0.5f;
    public float ArenaRespawnSeconds { get; set; } = 3;
    /// <summary>Players, enemies and sounds further than this are not sent to a client.</summary>
    public float InterestRange { get; set; } = 45;
    /// <summary>"X is down" is told to players within this distance.</summary>
    public float NewsRange { get; set; } = 40;
}

public sealed class CityZone
{
    public string Id { get; set; } = "";
    /// <summary>safe (no enemies, shops), arena (players can fight), area (just a name).</summary>
    public string Kind { get; set; } = "area";
    /// <summary>Tile rectangle, inclusive: x1, y1, x2, y2.</summary>
    public int[] Rect { get; set; } = new int[4];
    public string NameKey { get; set; } = "";

    public bool Contains(Vec2 p) =>
        p.X >= Rect[0] && p.X < Rect[2] + 1 && p.Y >= Rect[1] && p.Y < Rect[3] + 1;
}

public sealed class CityDef
{
    public string Map { get; set; } = "city";
    /// <summary>The shelter's gate: the guide beacon points here when you are out in the streets.</summary>
    public int[] Home { get; set; } = { 12, 17 };
    /// <summary>First match wins, so the shelter and the arena come before the wider areas.</summary>
    public List<CityZone> Zones { get; set; } = new();
}

/// <summary>A daily contract: do something in the open city for a reward.</summary>
public sealed class ContractDef
{
    public string Id { get; set; } = "";
    /// <summary>kill (target = enemy id, empty = any), collect (target = item id), revive, arena.</summary>
    public string Kind { get; set; } = "";
    public string Target { get; set; } = "";
    public int Count { get; set; } = 1;
    public Dictionary<string, int> Reward { get; set; } = new();
    public string TextKey => "contract." + Id;
}

public sealed class NoiseRules
{
    public float Sneak { get; set; } = 1.5f;
    public float Walk { get; set; } = 5f;
    public float Run { get; set; } = 11f;
    public float GlassMultiplier { get; set; } = 2f;
    public float WaterMultiplier { get; set; } = 1.5f;
    public float Sonar { get; set; } = 7f;
    public float Bump { get; set; } = 3f;
    public float Reload { get; set; } = 3f;
    public float Door { get; set; } = 6f;
    /// <summary>Noise heard through walls is reduced to this fraction of its radius.</summary>
    public float WallDamping { get; set; } = 0.6f;
}

public sealed class UpgradeRules
{
    public float DamagePerLevel { get; set; } = 0.12f;
    public float ReloadPerLevel { get; set; } = 0.08f;
    public float MagPerLevel { get; set; } = 0.15f;
    /// <summary>Cost to reach level 2, 3, 4, 5 (scaled per weapon).</summary>
    public List<Dictionary<string, int>> Costs { get; set; } = new();
}

public sealed class Rules
{
    public PlayerRules Player { get; set; } = new();
    public NoiseRules Noise { get; set; } = new();
    public UpgradeRules Upgrades { get; set; } = new();
    public TeamRules Team { get; set; } = new();
    public CityRules City { get; set; } = new();
    public int[] Waves { get; set; } = { 3, 4, 5, 6, 8 };
    public float WaveBreakSeconds { get; set; } = 8;
    public float FirstWaveDelay { get; set; } = 4;
    public float MinSpawnDistance { get; set; } = 8;
    public float DriftAfterSeconds { get; set; } = 40;
    public float DriftChance { get; set; } = 0.5f;
    /// <summary>Total aim-assist cone in degrees for aim assist levels: narrow, normal, wide.</summary>
    public float[] AimAssistCones { get; set; } = { 10, 18, 28 };
    public float SonarRange { get; set; } = 15;
    public float RadarRange { get; set; } = 15;
    public float PickupRange { get; set; } = 1.5f;
    public float CorpseSeconds { get; set; } = 90;
    /// <summary>Survival mode loadout.</summary>
    public string[] StartWeapons { get; set; } = { "knife", "pistol" };
    public Dictionary<string, int> StartItems { get; set; } = new();
    public int StartWeaponIndex { get; set; } = 1;
    /// <summary>A new campaign profile starts with these.</summary>
    public string[] NewGameWeapons { get; set; } = { "knife", "pistol" };
    public Dictionary<string, int> NewGameItems { get; set; } = new();
}

// ====================================================================== loader

public sealed class GameData
{
    public required string Dir { get; init; }
    public required Rules Rules { get; init; }
    public required Dictionary<string, WeaponDef> Weapons { get; init; }
    public required Dictionary<string, ModDef> Mods { get; init; }
    public required Dictionary<string, EnemyDef> Enemies { get; init; }
    public required Dictionary<string, ItemDef> Items { get; init; }
    public required Dictionary<string, List<LootEntry>> Loot { get; init; }
    public required List<Recipe> Recipes { get; init; }
    public required List<MissionDef> Missions { get; init; }
    /// <summary>The open city (null when data\city.json is missing).</summary>
    public CityDef? City { get; init; }
    public List<ContractDef> Contracts { get; init; } = new();
    /// <summary>Online survival (null when data\survival.json is missing).</summary>
    public SurvivalDef? Survival { get; init; }
    private readonly Dictionary<string, GameMap> _maps = new();

    /// <summary>The map used by the survival mode and by tests that swap it.</summary>
    public required GameMap Map { get; set; }

    internal static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static GameData Load(string dataDir, string survivalMap = "test_ward")
    {
        T Read<T>(string file) =>
            JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(dataDir, file)), Json)
            ?? throw new InvalidDataException($"Could not read {file}");

        var data = new GameData
        {
            Dir = dataDir,
            Rules = Read<Rules>("rules.json"),
            Weapons = Read<List<WeaponDef>>("weapons.json").ToDictionary(w => w.Id),
            Mods = Read<List<ModDef>>("mods.json").ToDictionary(m => m.Id),
            Enemies = Read<List<EnemyDef>>("enemies.json").ToDictionary(e => e.Id),
            Items = Read<List<ItemDef>>("items.json").ToDictionary(i => i.Id),
            Loot = Read<Dictionary<string, List<LootEntry>>>("loot.json"),
            Recipes = Read<List<Recipe>>("recipes.json"),
            Missions = Read<List<MissionDef>>("missions.json"),
            City = File.Exists(Path.Combine(dataDir, "city.json")) ? Read<CityDef>("city.json") : null,
            Contracts = File.Exists(Path.Combine(dataDir, "contracts.json")) ? Read<List<ContractDef>>("contracts.json") : new(),
            Survival = File.Exists(Path.Combine(dataDir, "survival.json")) ? Read<SurvivalDef>("survival.json") : null,
            Map = GameMap.Load(Path.Combine(dataDir, "maps", survivalMap + ".txt")),
        };
        return data;
    }

    public GameMap GetMap(string name)
    {
        if (!_maps.TryGetValue(name, out var map))
        {
            map = GameMap.Load(Path.Combine(Dir, "maps", name + ".txt"));
            _maps[name] = map;
        }
        return map;
    }

    public MissionDef Mission(string id) => FindMission(id) ?? throw new KeyNotFoundException($"Unknown mission '{id}'");

    /// <summary>A story mission, or the online survival.</summary>
    public MissionDef? FindMission(string id) =>
        Missions.FirstOrDefault(m => m.Id == id) ?? (Survival?.Mission.Id == id ? Survival.Mission : null);

    public bool IsSurvival(string? missionId) => missionId != null && Survival?.Mission.Id == missionId;

    public ItemDef Item(string id) =>
        Items.TryGetValue(id, out var def) ? def : throw new KeyNotFoundException($"Unknown item '{id}'");

    /// <summary>Finds the data folder next to the executable, or walking up from it (dev runs).</summary>
    public static string FindDataDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "data");
            if (File.Exists(Path.Combine(candidate, "rules.json"))) return candidate;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not find the 'data' folder (rules.json).");
    }
}

/// <summary>Thai/English strings loaded from data/lang/&lt;code&gt;.json.</summary>
public sealed class Localization
{
    private readonly Dictionary<string, string> _strings;
    public string Code { get; }
    public IReadOnlyCollection<string> Keys => _strings.Keys;

    private Localization(string code, Dictionary<string, string> strings)
    {
        Code = code;
        _strings = strings;
    }

    public static Localization Load(string dataDir, string code)
    {
        var path = Path.Combine(dataDir, "lang", code + ".json");
        var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path),
                       new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip })
                   ?? new Dictionary<string, string>();
        return new Localization(code, dict);
    }

    public bool Has(string key) => _strings.ContainsKey(key);

    /// <summary>The line as written, before any {0} is filled in (null if missing).</summary>
    public string? Raw(string key) => _strings.TryGetValue(key, out var v) ? v : null;

    /// <summary>A line that is always the same (no {0} to fill in), so a recording can stand in for it.</summary>
    public bool IsFixed(string key) => Raw(key) is { } v && !System.Text.RegularExpressions.Regex.IsMatch(v, @"\{\d+\}");

    public string T(string key, params object[] args)
    {
        if (!_strings.TryGetValue(key, out var format)) return key;
        return args.Length == 0 ? format : string.Format(CultureInfo.InvariantCulture, format, args);
    }
}
