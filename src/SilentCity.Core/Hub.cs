namespace SilentCity.Core;

/// <summary>A weapon as it fires after upgrades and mods.</summary>
public sealed record WeaponStats(float Damage, int MagSize, float ReloadTime, float Noise, int Level, IReadOnlyList<string> Mods)
{
    public static WeaponStats Of(GameData data, WeaponDef def, int level, IReadOnlyList<string> mods)
    {
        var u = data.Rules.Upgrades;
        var steps = Math.Max(0, level - 1);
        float damage = def.Damage * (1 + u.DamagePerLevel * steps);
        float mag = def.MagSize * (1 + u.MagPerLevel * steps);
        float reload = def.ReloadTime * MathF.Max(0.4f, 1 - u.ReloadPerLevel * steps);
        float noise = def.Noise;
        foreach (var id in mods)
        {
            if (!data.Mods.TryGetValue(id, out var m)) continue;
            damage *= m.DamageMultiplier;
            mag *= m.MagMultiplier;
            noise *= m.NoiseMultiplier;
        }
        var magSize = def.Melee ? 0 : Math.Max(1, (int)MathF.Round(mag));
        return new WeaponStats(damage, magSize, reload, noise, level, mods);
    }
}

/// <summary>What the player brings into a level. Backpack is the live profile inventory.</summary>
public sealed class Loadout
{
    public List<(WeaponDef Def, WeaponStats Stats)> Weapons { get; } = new();
    public required Inventory Backpack { get; init; }
    public string? Charm { get; init; }

    public static Loadout Survival(GameData data)
    {
        var l = new Loadout { Backpack = new Inventory() };
        foreach (var id in data.Rules.StartWeapons)
        {
            var def = data.Weapons[id];
            l.Weapons.Add((def, WeaponStats.Of(data, def, 1, Array.Empty<string>())));
        }
        foreach (var (id, n) in data.Rules.StartItems) l.Backpack.Add(id, n);
        return l;
    }
}

public sealed class MissionResult
{
    public required string MissionId { get; init; }
    public required string Map { get; init; }
    public bool Scavenge { get; init; }
    public bool Success { get; set; }
    /// <summary>Everything picked up during the run (what is lost on death).</summary>
    public Inventory Gains { get; } = new();
    public Vec2? DeathPos { get; set; }
    public int Kills { get; set; }
    /// <summary>The lost bag on this map was picked up.</summary>
    public bool BagRecovered { get; set; }
}

public readonly record struct HubResult(bool Ok, string Key, params object[] Args);

/// <summary>Shelter logic: trading, crafting, upgrades, the locker and mission results. No UI.</summary>
public sealed class Hub
{
    public GameData Data { get; }
    public Profile Profile { get; }

    public Hub(GameData data, Profile profile)
    {
        Data = data;
        Profile = profile;
    }

    // ------------------------------------------------------------------ inventory

    public int Have(string id) => Profile.Backpack.Count(id) + Profile.Stash.Count(id);

    public float BackpackWeight => Profile.Backpack.Weight(Data);

    public float Capacity => Data.Rules.Player.CarryCapacity;

    public bool CanPay(Dictionary<string, int> cost) => cost.All(kv => Have(kv.Key) >= kv.Value);

    /// <summary>Takes from the locker first, then the backpack.</summary>
    private void Pay(Dictionary<string, int> cost)
    {
        foreach (var (id, n) in cost)
        {
            var left = n - Profile.Stash.Remove(id, n);
            Profile.Backpack.Remove(id, left);
        }
    }

    /// <summary>New things go to the backpack if they fit, otherwise to the locker.</summary>
    private void Receive(string id, int amount)
    {
        var def = Data.Item(id);
        if (def.GoesToStash || BackpackWeight + def.Weight * amount > Capacity) Profile.Stash.Add(id, amount);
        else Profile.Backpack.Add(id, amount);
    }

    public HubResult Deposit(string id, int amount)
    {
        var moved = Profile.Backpack.Remove(id, amount);
        if (moved == 0) return new HubResult(false, "hub.nothing");
        Profile.Stash.Add(id, moved);
        return new HubResult(true, "hub.deposited", moved);
    }

    public HubResult Withdraw(string id, int amount)
    {
        var def = Data.Item(id);
        var room = def.Weight <= 0 ? int.MaxValue : (int)MathF.Floor((Capacity - BackpackWeight) / def.Weight + 1e-4f);
        var n = Math.Min(Math.Min(amount, Profile.Stash.Count(id)), room);
        if (n <= 0) return new HubResult(false, room <= 0 ? "hub.tooHeavy" : "hub.nothing");
        Profile.Stash.Remove(id, n);
        Profile.Backpack.Add(id, n);
        return new HubResult(true, "hub.withdrew", n);
    }

    /// <summary>Moves materials, blueprints and other loot from the backpack to the locker.</summary>
    public int DepositLoot()
    {
        var moved = 0;
        foreach (var (id, n) in Profile.Backpack.Items.ToList())
        {
            if (!Data.Items.TryGetValue(id, out var def) || !def.GoesToStash) continue;
            Profile.Stash.Add(id, Profile.Backpack.Remove(id, n));
            moved += n;
        }
        return moved;
    }

    // ------------------------------------------------------------------ recipes

    public IEnumerable<Recipe> RecipesAt(string station) =>
        Data.Recipes.Where(r => r.Station == station && !AlreadyHave(r));

    private bool AlreadyHave(Recipe r) =>
        (r.Output.Weapon != null && Profile.Owns(r.Output.Weapon)) ||
        (r.Output.Mod != null && Data.Mods.TryGetValue(r.Output.Mod, out var mod) &&
         Profile.Weapon(mod.Weapon)?.Mods.Contains(r.Output.Mod) == true);

    /// <summary>The first unmet requirement as a localisation key + argument, or null.</summary>
    public (string Key, string Arg)? Unmet(Recipe r)
    {
        foreach (var req in r.Requires)
        {
            var parts = req.Split(':', 2);
            if (parts.Length != 2) continue;
            switch (parts[0])
            {
                case "item" when Have(parts[1]) <= 0:
                    return ("hub.needItem", Data.Item(parts[1]).NameKey);
                case "weapon" when !Profile.Owns(parts[1]):
                    return ("hub.needWeapon", Data.Weapons[parts[1]].NameKey);
                case "mission" when !Profile.Completed.Contains(parts[1]):
                    return ("hub.needMission", Data.Mission(parts[1]).TitleKey);
            }
        }
        if (r.Output.Mod != null && Data.Mods.TryGetValue(r.Output.Mod, out var mod) && !Profile.Owns(mod.Weapon))
            return ("hub.needWeapon", Data.Weapons[mod.Weapon].NameKey);
        return null;
    }

    public bool CanAfford(Recipe r) => CanPay(r.Cost);

    public HubResult Execute(Recipe r)
    {
        if (AlreadyHave(r)) return new HubResult(false, "hub.owned");
        if (Unmet(r) is { } unmet) return new HubResult(false, unmet.Key, unmet.Arg);
        if (!CanPay(r.Cost)) return new HubResult(false, "hub.cantAfford");

        Pay(r.Cost);
        var o = r.Output;
        if (o.Weapon != null)
        {
            Profile.Weapons.Add(new OwnedWeapon { Id = o.Weapon });
            Profile.Weapons.Sort((a, b) => Data.Weapons[a.Id].Slot.CompareTo(Data.Weapons[b.Id].Slot));
            return new HubResult(true, "hub.gotWeapon", Data.Weapons[o.Weapon].NameKey);
        }
        if (o.Mod != null)
        {
            var mod = Data.Mods[o.Mod];
            Profile.Weapon(mod.Weapon)!.Mods.Add(mod.Id);
            return new HubResult(true, "hub.gotMod", mod.NameKey, Data.Weapons[mod.Weapon].NameKey);
        }
        if (o.Item != null)
        {
            Receive(o.Item, o.Amount);
            return new HubResult(true, "hub.gotItem", Data.Item(o.Item).NameKey, o.Amount);
        }
        return new HubResult(false, "hub.nothing");
    }

    // ------------------------------------------------------------------ selling

    public IEnumerable<string> Sellable() =>
        Profile.Backpack.Items.Keys.Concat(Profile.Stash.Items.Keys).Distinct()
            .Where(id => Data.Items.TryGetValue(id, out var d) && d.Value > 0 &&
                         d.Category is "material" or "rare" or "ammo" or "consumable")
            .OrderBy(id => Data.Item(id).Category).ThenBy(id => id);

    public HubResult Sell(string id, int amount)
    {
        var def = Data.Item(id);
        var n = Math.Min(amount, Have(id));
        if (n <= 0 || def.Value <= 0) return new HubResult(false, "hub.nothing");
        Pay(new Dictionary<string, int> { [id] = n });
        Profile.Stash.Add("scrap", def.Value * n);
        return new HubResult(true, "hub.sold", n, def.NameKey, def.Value * n);
    }

    // ------------------------------------------------------------------ upgrades

    public const int MaxLevel = 5;

    public Dictionary<string, int>? UpgradeCost(string weaponId)
    {
        var owned = Profile.Weapon(weaponId);
        if (owned == null || owned.Level >= MaxLevel) return null;
        var costs = Data.Rules.Upgrades.Costs;
        var index = owned.Level - 1;
        if (index >= costs.Count) return null;
        var scale = Data.Weapons[weaponId].UpgradeScale;
        return costs[index].ToDictionary(kv => kv.Key, kv => Math.Max(1, (int)MathF.Round(kv.Value * scale)));
    }

    public HubResult Upgrade(string weaponId)
    {
        var owned = Profile.Weapon(weaponId);
        if (owned == null) return new HubResult(false, "hub.nothing");
        var cost = UpgradeCost(weaponId);
        if (cost == null) return new HubResult(false, "hub.maxLevel");
        if (!CanPay(cost)) return new HubResult(false, "hub.cantAfford");
        Pay(cost);
        owned.Level++;
        return new HubResult(true, "hub.upgraded", Data.Weapons[weaponId].NameKey, owned.Level);
    }

    public WeaponStats Stats(OwnedWeapon w) => WeaponStats.Of(Data, Data.Weapons[w.Id], w.Level, w.Mods);

    // ------------------------------------------------------------------ missions

    public int StoryProgress => Data.Missions.Count(m => Profile.Completed.Contains(m.Id));

    /// <summary>Every story mission there is so far is done.</summary>
    public bool ChapterComplete => StoryProgress >= Data.Missions.Count;

    /// <summary>Chapters whose missions are all done.</summary>
    public int ChaptersDone => Data.Missions.GroupBy(m => m.Chapter).Count(g => g.All(m => Profile.Completed.Contains(m.Id)));

    /// <summary>The chapter the story is in now.</summary>
    public int CurrentChapter => NextStoryMission?.Chapter ?? Data.Missions.Max(m => m.Chapter);

    public MissionDef? NextStoryMission => Data.Missions.FirstOrDefault(m => !Profile.Completed.Contains(m.Id));

    public IEnumerable<MissionDef> ReplayableMissions => Data.Missions.Where(m => Profile.Completed.Contains(m.Id));

    /// <summary>Line key for an NPC that depends on how far the story has gone.</summary>
    public string TalkKey(string npc) => $"npc.{npc}.{StoryProgress}";

    public Loadout CreateLoadout()
    {
        var l = new Loadout { Backpack = Profile.Backpack, Charm = Profile.Charm };
        foreach (var w in Profile.Weapons.OrderBy(w => Data.Weapons[w.Id].Slot))
        {
            var def = Data.Weapons[w.Id];
            l.Weapons.Add((def, WeaponStats.Of(Data, def, w.Level, w.Mods)));
        }
        return l;
    }

    /// <summary>
    /// Applies the end of a run to the profile. Success: finish the mission, collect the reward,
    /// keep tapes and charms, move loot to the locker. Death: what was picked up this run is left
    /// in a bag on the map. Mission objectives (quest items) never leave the mission.
    /// </summary>
    // ------------------------------------------------------------------ the open city

    /// <summary>
    /// The server sent the bag (on walking into the shelter, or on leaving the city): it becomes the
    /// profile's backpack, and finds go into the locker as after a mission.
    /// </summary>
    public List<HubResult> CitySync(Inventory bag)
    {
        var messages = new List<HubResult>();
        foreach (var id in Profile.Backpack.Items.Keys.ToList()) Profile.Backpack.Remove(id, int.MaxValue);
        foreach (var (id, n) in bag.Items)
            if (Data.Items.TryGetValue(id, out var def) && def.Category is not ("quest" or "bag")) Profile.Backpack.Add(id, n);
        var moved = DepositLoot();
        if (moved > 0) messages.Add(new HubResult(true, "city.stored", moved));
        return messages;
    }

    /// <summary>A new day's contracts: yesterday's progress no longer counts.</summary>
    public void ContractsFor(string day)
    {
        if (Profile.Contracts.Day != day) Profile.Contracts = new ContractState { Day = day };
    }

    /// <summary>Progress from the server; a finished contract pays into the locker (once).</summary>
    public HubResult? ContractProgress(string id, int progress, bool done)
    {
        var s = Profile.Contracts;
        s.Progress[id] = progress;
        if (!done || s.Done.Contains(id)) return null;
        s.Done.Add(id);
        if (Data.Contracts.FirstOrDefault(c => c.Id == id) is not { } def) return null;
        foreach (var (item, n) in def.Reward) Profile.Stash.Add(item, n);
        return new HubResult(true, "contract.done", def.TextKey, def.Reward);
    }

    /// <summary>
    /// An online mission ended: the server's copy of the backpack becomes this profile's backpack.
    /// Online there is no lost bag; failing (or leaving) loses what was found on that run.
    /// </summary>
    public List<HubResult> ApplyOnlineResult(MissionDef mission, bool scavenge, Net.MissionEndInfo end)
    {
        foreach (var id in Profile.Backpack.Items.Keys.ToList()) Profile.Backpack.Remove(id, int.MaxValue);
        Profile.Backpack.AddAll(end.FinalBag);
        var r = new MissionResult { MissionId = mission.Id, Map = mission.Map, Scavenge = scavenge, Success = end.Success, Kills = end.Kills };
        r.Gains.AddAll(end.Gains);
        return ApplyResult(r, online: true);
    }

    public List<HubResult> ApplyResult(MissionResult r, bool online = false)
    {
        var messages = new List<HubResult>();
        var mission = Data.Mission(r.MissionId);
        Profile.Kills += r.Kills;
        if (r.BagRecovered && Profile.Bag?.Map == r.Map) Profile.Bag = null;

        if (r.Success)
        {
            if (!r.Scavenge && !Data.IsSurvival(mission.Id) && !Profile.Completed.Contains(mission.Id))
            {
                Profile.Completed.Add(mission.Id);
                foreach (var (id, n) in mission.Reward) Profile.Stash.Add(id, n);
                if (mission.Reward.Count > 0)
                    messages.Add(new HubResult(true, "hub.reward", mission.Reward));
            }
        }
        else if (online)
        {
            Profile.Deaths++;
            var lost = false;
            foreach (var (id, n) in r.Gains.Items)
            {
                if (Data.Items.TryGetValue(id, out var def) && def.Category == "quest") continue;
                lost |= Profile.Backpack.Remove(id, n) > 0;
            }
            if (lost) messages.Add(new HubResult(false, "hub.gainsLost"));
        }
        else
        {
            Profile.Deaths++;
            var bag = new LostBag { Map = r.Map, X = r.DeathPos?.X ?? 0, Y = r.DeathPos?.Y ?? 0 };
            foreach (var (id, n) in r.Gains.Items)
            {
                if (Data.Items.TryGetValue(id, out var def) && def.Category == "quest") continue;
                bag.Items.Add(id, Profile.Backpack.Remove(id, n));
            }
            if (!bag.Items.IsEmpty)
            {
                if (Profile.Bag != null) messages.Add(new HubResult(false, "hub.oldBagLost"));
                Profile.Bag = bag;
                messages.Add(new HubResult(false, "hub.bagDropped"));
            }
        }

        // Tapes and charms become part of the profile; objectives stay behind.
        foreach (var (id, n) in Profile.Backpack.Items.ToList())
        {
            if (!Data.Items.TryGetValue(id, out var def)) continue;
            switch (def.Category)
            {
                case "tape":
                    Profile.Backpack.Remove(id, n);
                    if (!Profile.Tapes.Contains(id))
                    {
                        Profile.Tapes.Add(id);
                        messages.Add(new HubResult(true, "hub.newTape", def.NameKey));
                    }
                    break;
                case "charm":
                    Profile.Backpack.Remove(id, n);
                    if (Profile.Charm != id)
                    {
                        Profile.Charm = id;
                        messages.Add(new HubResult(true, "hub.newCharm", def.NameKey));
                    }
                    break;
                case "quest":
                    Profile.Backpack.Remove(id, n);
                    break;
            }
        }

        if (r.Success && DepositLoot() > 0) messages.Add(new HubResult(true, "hub.lootStored"));
        return messages;
    }

    /// <summary>"เศษโลหะ 120, สปริง 2" — item counts read out in the current language.</summary>
    public string CostText(Localization l, Dictionary<string, int> items) =>
        string.Join(", ", items.Select(kv => l.T("hub.amount", l.T(Data.Item(kv.Key).NameKey), kv.Value)));

    /// <summary>Turns a result into speech: string arguments that are text keys are translated, costs listed.</summary>
    public string Format(Localization l, HubResult r)
    {
        var args = r.Args.Select(a => a switch
        {
            string s when l.Has(s) => l.T(s),
            Dictionary<string, int> d => CostText(l, d),
            _ => a,
        }).ToArray();
        return l.T(r.Key, args);
    }

    /// <summary>Tapes heard, blueprints owned or already used: these are not placed on maps again.</summary>
    public bool AlreadyFound(string itemId)
    {
        if (Have(itemId) > 0 || Profile.Tapes.Contains(itemId) || Profile.Charm == itemId) return true;
        // A blueprint whose weapon or mod has been built.
        return Data.Recipes.Any(r => r.Requires.Contains("item:" + itemId) && AlreadyHave(r));
    }

    /// <summary>Does this map have the player's lost bag?</summary>
    public LostBag? BagFor(string map) => Profile.Bag?.Map == map ? Profile.Bag : null;
}
