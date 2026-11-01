using System.Text.Json;

namespace SilentCity.Core;

public sealed class OwnedWeapon
{
    public string Id { get; set; } = "";
    public int Level { get; set; } = 1;
    public List<string> Mods { get; set; } = new();
}

/// <summary>Items left where the player died; picked up on the next run of that map.</summary>
public sealed class LostBag
{
    public string Map { get; set; } = "";
    public float X { get; set; }
    public float Y { get; set; }
    public Inventory Items { get; set; } = new();
}

public sealed class Settings
{
    public string Language { get; set; } = "th";
    public int AimAssist { get; set; } = 1;
    public int MasterVolume { get; set; } = 80;
    public int AmbienceVolume { get; set; } = 60;
    public bool Beacon { get; set; } = true;
    /// <summary>Mouse turns and fires in missions.</summary>
    public bool Mouse { get; set; } = true;
    /// <summary>1 (slow) to 10 (fast).</summary>
    public int MouseSensitivity { get; set; } = 5;
    /// <summary>Turn in 15° steps with a click instead of smoothly.</summary>
    public bool SteppedTurning { get; set; }
    /// <summary>A tick when an enemy comes into the line of fire.</summary>
    public bool LockTone { get; set; } = true;
    /// <summary>A soft click every 45° while turning.</summary>
    public bool CompassClicks { get; set; } = true;
    /// <summary>W A S D move and strafe (status moves from A to X).</summary>
    public bool Wasd { get; set; }
    public bool InvertWheel { get; set; }
    /// <summary>Online: "host" or "host:port".</summary>
    public string ServerAddress { get; set; } = "127.0.0.1";
    /// <summary>Online: the name teammates hear.</summary>
    public string PlayerName { get; set; } = "";
    /// <summary>Teammates' voices, 0–100.</summary>
    public int VoiceVolume { get; set; } = 80;
}

/// <summary>Everything that is saved between sessions.</summary>
public sealed class Profile
{
    public int Version { get; set; } = 1;
    public Settings Settings { get; set; } = new();
    /// <summary>Taken on missions; limited by weight.</summary>
    public Inventory Backpack { get; set; } = new();
    /// <summary>The locker at the shelter; unlimited.</summary>
    public Inventory Stash { get; set; } = new();
    public List<OwnedWeapon> Weapons { get; set; } = new();
    public string? Charm { get; set; }
    public List<string> Completed { get; set; } = new();
    public List<string> Tapes { get; set; } = new();
    public LostBag? Bag { get; set; }
    public int Kills { get; set; }
    public int Deaths { get; set; }
    public bool IntroHeard { get; set; }
    /// <summary>Today's city contracts and how far along they are.</summary>
    public ContractState Contracts { get; set; } = new();

    public bool Owns(string weaponId) => Weapons.Any(w => w.Id == weaponId);

    public OwnedWeapon? Weapon(string id) => Weapons.FirstOrDefault(w => w.Id == id);

    public static Profile NewGame(GameData data)
    {
        var p = new Profile();
        foreach (var id in data.Rules.NewGameWeapons) p.Weapons.Add(new OwnedWeapon { Id = id });
        foreach (var (id, n) in data.Rules.NewGameItems) p.Backpack.Add(id, n);
        return p;
    }
}

public static class ProfileStore
{
    private static readonly JsonSerializerOptions Options = new(GameData.Json) { WriteIndented = true };

    public static string DefaultDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SilentCity");

    public static string DefaultPath => Path.Combine(DefaultDirectory, "profile.json");

    public static Profile? Load(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            return JsonSerializer.Deserialize<Profile>(File.ReadAllText(path), Options);
        }
        catch (JsonException)
        {
            // Keep the broken file for inspection; start fresh.
            File.Copy(path, path + ".broken", overwrite: true);
            return null;
        }
    }

    /// <summary>Writes to a temp file then swaps it in, so a crash never leaves half a save.</summary>
    public static void Save(Profile profile, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(profile, Options));
        File.Move(temp, path, overwrite: true);
    }
}
