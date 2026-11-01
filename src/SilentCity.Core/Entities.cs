namespace SilentCity.Core;

public enum EnemyState { Wander, Suspicious, Chase }

public enum WorldPhase { Countdown, Wave, Break, Mission, Victory, Dead, Sandbox, City }

public enum BossState { Dormant, Stalk, Windup, Charge, Stunned }

/// <summary>Everything the presentation layer turns into sound or speech.</summary>
public enum Ev
{
    Announce,
    PlayerStep, PlayerBump, PlayerHurt, PlayerDied, LowHealth, TurnSnap,
    EnemyStep, EnemyVoice, EnemySuspicious, EnemyAlert, EnemyWindup, EnemyAttackMiss,
    EnemyEat, EnemyStunned, EnemyDeath,
    WeaponFire, MeleeSwing, WeaponHit, WeaponCrit, WeaponKill, Backstab, WeaponMiss,
    DryFire, Reload, ReloadDone, WeaponSwitch,
    SonarPing, SonarEcho, SonarEnemyEcho,
    ItemPickup, ItemDropped, Heal, StimStart, StimEnd, BatteryUsed, TooHeavy,
    DoorOpen, DoorLocked, DoorUnlocked,
    WaveStart, WaveCleared, Victory,
    ObjectiveProgress, StageComplete, MissionComplete,
    SurvivorFound, SurvivorStep, SurvivorCall,
    GeneratorStart, GeneratorDone,
    BossIntro, BossWindup, BossCharge, BossStunned, BossSummon, BossWhisper,
    // Team play
    PlayerDowned, PlayerDownCall, ReviveStart, ReviveStop, PlayerRevived, TeamPin,
    // The open city
    ZoneEnter, PlayerRespawn, ArenaHit, ArenaKo,
    // Chapter 2
    DevicePlaced, DeviceBeep, DeviceTick, Explosion, GhostWail, GhostVanish, Breath, RailRumble, Stomp,
    // Chapter 3
    MimicCall, HolySplash,
    // Chapter 4
    Projectile, ProjectileFire, ProjectileHit, KahangRise, KahangLand, ArcChain, PylonCut, PylonOff, PylonOn,
    // Chapter 5
    Broadcast, SpeakerOff, AnnouncerVoice,
}

/// <summary>Something a player put down: a lure speaker, a sound bomb.</summary>
public sealed class Device
{
    public int Id { get; init; }
    /// <summary>lure or bomb.</summary>
    public required string Kind { get; init; }
    public Vec2 Pos { get; init; }
    public int Owner { get; init; }
    public float Timer { get; set; }
    public float NextBeep { get; set; }
    /// <summary>Kind-specific state: where a steam vent is in its cycle, whether a pylon hums (1) or a mine is armed (1).</summary>
    public float Phase { get; set; }
    /// <summary>A pylon: the player cutting it (0 = nobody) and how far they got.</summary>
    public int User { get; set; }
    public float Progress { get; set; }
    /// <summary>A PA speaker: where it is in its broadcast cycle.</summary>
    public float Clock { get; set; }
}

/// <param name="Value">Event-specific number: distance, state, footstep mode, rarity…</param>
/// <param name="Delay">Seconds the sound should wait (sonar echoes).</param>
/// <param name="Text">Localised speech for Announce, otherwise a sound name or role.</param>
/// <param name="Interrupt">For Announce: cut off current speech.</param>
/// <param name="Source">Enemy definition id, so each kind can sound different.</param>
/// <param name="Height">Height of the sound in metres.</param>
/// <param name="Key">For Announce: the text key, so a recorded voice line can replace speech.</param>
/// <param name="From">The player who caused it (0 = nobody): their client plays it as their own sound.</param>
/// <param name="To">Only this player gets it (0 = everyone). Used for spoken messages.</param>
public readonly record struct GameEvent(
    Ev Type,
    Vec2 Pos,
    float Value = 0,
    float Delay = 0,
    Tile Material = Tile.Floor,
    string? Text = null,
    bool Interrupt = false,
    string? Source = null,
    float Height = 0,
    string? Key = null,
    int From = 0,
    int To = 0);

public sealed class WeaponState
{
    public required WeaponDef Def { get; init; }
    public required WeaponStats Stats { get; init; }
    public int Mag { get; set; }
}

public sealed class Player
{
    /// <summary>1, 2, 3… within one level.</summary>
    public int Id { get; init; } = 1;
    public string Name { get; set; } = "";
    /// <summary>This player's language (online players can differ); null = the world's.</summary>
    public Localization? Lang { get; set; }
    /// <summary>0 narrow, 1 normal, 2 wide.</summary>
    public int AimAssist { get; set; } = 1;
    public MissionResult? Result { get; set; }

    /// <summary>Team play: at 0 health you go down and a teammate can revive you before you bleed out.</summary>
    public bool Downed { get; set; }
    public float DownTimer { get; set; }
    public float DownCallTimer { get; set; }
    public int ReviverId { get; set; }
    public float ReviveProgress { get; set; }
    /// <summary>Bled out: out of this mission (still rewarded if the team makes it).</summary>
    public bool Out { get; set; }
    /// <summary>Disconnected.</summary>
    public bool Left { get; set; }

    /// <summary>Online: the client moves itself and reports its position (checked by the server).</summary>
    public bool ClientMoves { get; set; }

    /// <summary>Input collected since the last update.</summary>
    public PlayerInput Input;

    // The open city
    /// <summary>The city zone the player is in (null = none).</summary>
    public string? Zone { get; set; }
    /// <summary>What was picked up since the last visit to the shelter (lost on bleeding out or leaving outside it).</summary>
    public Inventory CityGains { get; } = new();
    /// <summary>Knocked out in the arena: back in a few seconds, nothing lost.</summary>
    public bool ArenaKo { get; set; }
    public int ArenaKos { get; set; }
    public int ArenaFalls { get; set; }

    public Vec2 Pos { get; set; }
    public float Heading { get; set; }
    public float Hp { get; set; }
    public float MaxHp { get; set; } = 100;
    public float Battery { get; set; }
    public required Inventory Bag { get; init; }
    public string? Charm { get; init; }
    public List<WeaponState> Weapons { get; } = new();
    public int WeaponIndex { get; set; }
    public WeaponState Current => Weapons[WeaponIndex];
    public float FireCooldown { get; set; }
    public float ReloadTimer { get; set; }
    public float BumpCooldown { get; set; }
    public float StepAccum { get; set; }
    public float StimTimer { get; set; }
    public bool Sneaking { get; set; }
    public bool LowHealthWarned { get; set; }
    /// <summary>Has health (not downed, not out).</summary>
    public bool Alive => Hp > 0;
    /// <summary>Still part of the mission (alive or downed).</summary>
    public bool InPlay => !Out && !Left;
    /// <summary>Can act and be attacked.</summary>
    public bool Active => Alive && !Downed && InPlay;

    public int Reserve(WeaponState w) => w.Def.Ammo == null ? 0 : Bag.Count(w.Def.Ammo);
}

public sealed class Enemy
{
    public int Id { get; init; }
    public required EnemyDef Def { get; init; }
    public Vec2 Pos { get; set; }
    public float Hp { get; set; }
    /// <summary>Scaled with the team size.</summary>
    public float MaxHp { get; set; }
    public EnemyState State { get; set; } = EnemyState.Wander;
    public Vec2 Target { get; set; }
    public bool HasTarget { get; set; }
    /// <summary>Builds up as it hears the player: ≥1 suspicious, ≥3 chase.</summary>
    public float Alertness { get; set; }
    public float StateTimer { get; set; }
    public float LostTimer { get; set; }
    public float PauseTimer { get; set; }
    public float VocalTimer { get; set; }
    public float Windup { get; set; }
    public float AttackCooldown { get; set; }
    public float StepAccum { get; set; }
    public float StunTimer { get; set; }
    public float SinceHurt { get; set; } = 99;
    /// <summary>Pob: seconds left eating a corpse.</summary>
    public float EatTimer { get; set; }
    public Corpse? Meal { get; set; }
    /// <summary>Screamer: seconds until it can call again.</summary>
    public float CallTimer { get; set; }
    /// <summary>Net-progress check against doorway jams: set when it moved under 0.3 m in 1.5 s of trying.</summary>
    public bool Stuck { get; set; }
    public Vec2 ProgressAnchor { get; set; }
    public float ProgressTimer { get; set; }
    public int[]? Field { get; set; }
    public int FieldTile { get; set; } = -1;

    // Boss
    public BossState Boss { get; set; } = BossState.Dormant;
    public float BossTimer { get; set; }
    public Vec2 ChargeDir { get; set; }
    public float ChargeLeft { get; set; }
    public HashSet<int> ChargeHits { get; } = new();
    public bool CartAbandoned { get; set; }
    public bool Summoned50 { get; set; }
    public bool Summoned25 { get; set; }
    public float OrbitSign { get; set; } = 1;

    /// <summary>Volume and pitch of its looping sound (the nurse's cart), set by the AI.</summary>
    public float LoopGain { get; set; } = 1;
    public float LoopPitch { get; set; } = 1;

    public bool IsBoss => Def.Boss || Def.Behavior == "nurse";
    /// <summary>Boss summons already called (by index into its Summons list).</summary>
    public HashSet<int> SummonsDone { get; } = new();
    /// <summary>Not there to be shot or heard by the radar (a tai hong ghost between its rushes).</summary>
    public bool Hidden { get; set; }
}

public sealed class WorldItem
{
    public int Id { get; init; }
    public required string ItemId { get; init; }
    public int Amount { get; init; }
    public Vec2 Pos { get; init; }
    public int Rarity { get; init; }
    /// <summary>The player's lost bag carries an inventory.</summary>
    public Inventory? Contents { get; init; }
}

/// <summary>A sound marker a player dropped for the team (G).</summary>
public sealed class Pin
{
    public int Id { get; init; }
    public int Owner { get; init; }
    public Vec2 Pos { get; init; }
    public float Until { get; init; }
}

public sealed class Corpse
{
    public Vec2 Pos { get; init; }
    public float Time { get; init; }
}

public sealed class Survivor
{
    public Vec2 Pos { get; set; }
    public bool Following { get; set; }
    /// <summary>The player who found them; they follow this player (or the nearest one).</summary>
    public int Leader { get; set; }
    public float StepAccum { get; set; }
    public float CallTimer { get; set; }
    public int[]? Field { get; set; }
    public int FieldTile { get; set; } = -1;
}

/// <summary>One frame of player intent. Movement axes are held keys; the rest are one-shot presses.</summary>
public struct PlayerInput
{
    public int Move;        // +1 forward, -1 back
    public int Strafe;      // +1 right, -1 left
    public int Turn;        // +1 clockwise
    public float TurnDegrees; // mouse: degrees to turn this frame (+ = clockwise)
    public bool Run;
    public bool Sneak;
    public int Snap;        // ±1 = snap 45°
    public bool Fire;
    public bool Reload;
    public bool Sonar;
    public bool Heal;
    public bool Interact;
    public bool FaceNearest;
    public int SwitchTo;    // 1-based weapon slot, 0 = none
    public bool Pin;        // G: drop a sound marker for the team
    public bool FireHeld;   // trigger held down (automatic weapons keep firing)

    // Online, client-moved players: where the client says it is.
    public bool HasPose;
    public Vec2 Pose;
    public float PoseHeading;
    public int MoveMode;    // 0 sneak, 1 walk, 2 run
    public bool Bumped;     // walked into a wall
    public int DoorX, DoorY; // walked into this closed door (0, 0 = none; doors are never on the map edge)

    public void MergeOneShots(PlayerInput o)
    {
        Snap = o.Snap != 0 ? o.Snap : Snap;
        TurnDegrees += o.TurnDegrees;
        Fire |= o.Fire;
        Reload |= o.Reload;
        Sonar |= o.Sonar;
        Heal |= o.Heal;
        Interact |= o.Interact;
        FaceNearest |= o.FaceNearest;
        SwitchTo = o.SwitchTo != 0 ? o.SwitchTo : SwitchTo;
        Pin |= o.Pin;
        Bumped |= o.Bumped;
        if (o.HasDoor) { DoorX = o.DoorX; DoorY = o.DoorY; }
    }

    public bool HasDoor => DoorX > 0 && DoorY > 0;

    /// <summary>Latest held keys and pose from a newer input, keeping one-shot presses from both.</summary>
    public void Absorb(PlayerInput newer)
    {
        Move = newer.Move;
        Strafe = newer.Strafe;
        FireHeld = newer.FireHeld;
        Turn = newer.Turn;
        Run = newer.Run;
        Sneak = newer.Sneak;
        if (newer.HasPose) { HasPose = true; Pose = newer.Pose; PoseHeading = newer.PoseHeading; MoveMode = newer.MoveMode; }
        MergeOneShots(newer);
    }
}
