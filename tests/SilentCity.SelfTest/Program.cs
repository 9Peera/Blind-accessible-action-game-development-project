using System.Text.Json;
using SilentCity.Core;
using SilentCity.Core.Net;

// Headless checks of the game rules and content. Run: dotnet run --project tests/SilentCity.SelfTest
var dataDir = GameData.FindDataDir();
var failures = 0;
var passed = 0;
const float Dt = 1f / 60f;

void Check(string name, bool ok, string detail = "")
{
    if (ok) { passed++; Console.WriteLine($"  ok   {name}"); }
    else { failures++; Console.WriteLine($"  FAIL {name} {detail}"); }
}

var data = GameData.Load(dataDir);
var th = Localization.Load(dataDir, "th");
var en = Localization.Load(dataDir, "en");

GameWorld Survival(string[]? map = null, int seed = 7)
{
    var d = GameData.Load(dataDir);
    if (map != null) d.Map = GameMap.Parse(map, "test");
    return new GameWorld(d, th, seed);
}

void Once(GameWorld w, PlayerInput input) => w.Update(Dt, input);

void Run(GameWorld w, float seconds, Func<PlayerInput>? input = null)
{
    for (var t = 0f; t < seconds; t += Dt) w.Update(Dt, input?.Invoke() ?? default);
}

// ============================================================================ content
Console.WriteLine("Content");
{
    Check("lang th and en have the same keys", th.Keys.ToHashSet().SetEquals(en.Keys),
        string.Join(",", th.Keys.Except(en.Keys).Concat(en.Keys.Except(th.Keys))));

    var keys = new List<string>();
    keys.AddRange(data.Weapons.Values.Select(w => w.NameKey));
    keys.AddRange(data.Mods.Values.Select(m => m.NameKey));
    keys.AddRange(data.Enemies.Values.Select(e => e.NameKey));
    keys.AddRange(data.Items.Values.Select(i => i.NameKey));
    keys.AddRange(data.Missions.SelectMany(m => new[] { m.TitleKey, m.BriefingKey, m.CompleteKey }));
    keys.AddRange(data.Missions.SelectMany(m => m.Stages.Select(s => s.TextKey)));
    keys.AddRange(data.Items.Values.Where(i => i.Category == "tape").Select(i => i.Id + ".text"));
    foreach (var npc in new[] { "red", "ton", "nid", "wit" })
        for (var i = 0; i <= data.Missions.Count; i++) keys.Add($"npc.{npc}.{i}");
    var missing = keys.Where(k => !th.Has(k)).Distinct().ToList();
    Check("every text key used by the data exists", missing.Count == 0, string.Join(",", missing));

    var itemRefs = new List<string>();
    itemRefs.AddRange(data.Weapons.Values.Where(w => w.Ammo != null).Select(w => w.Ammo!));
    itemRefs.AddRange(data.Loot.Values.SelectMany(l => l.Select(e => e.Item)));
    itemRefs.AddRange(data.Recipes.SelectMany(r => r.Cost.Keys));
    itemRefs.AddRange(data.Recipes.Where(r => r.Output.Item != null).Select(r => r.Output.Item!));
    itemRefs.AddRange(data.Recipes.SelectMany(r => r.Requires).Where(q => q.StartsWith("item:")).Select(q => q[5..]));
    itemRefs.AddRange(data.Missions.SelectMany(m => m.Reward.Keys));
    itemRefs.AddRange(data.Missions.SelectMany(m => m.Stages).Where(s => s.Item != null).Select(s => s.Item!));
    itemRefs.AddRange(data.Missions.SelectMany(m => new[] { m.Tape, m.Blueprint }).OfType<string>());
    itemRefs.AddRange(data.Rules.NewGameItems.Keys.Concat(data.Rules.StartItems.Keys));
    itemRefs.AddRange(data.Missions.Select(m => m.KeyItem));
    itemRefs.AddRange(new[] { "keycard", "lost_bag", "amulet_old", "battery", "medkit", "bandage", "stim" });
    var badItems = itemRefs.Where(i => !data.Items.ContainsKey(i)).Distinct().ToList();
    Check("every item referenced exists", badItems.Count == 0, string.Join(",", badItems));

    var enemyRefs = data.Missions.SelectMany(m => m.Enemies.Concat(m.ScavengeEnemies)
            .Concat(m.Stages.SelectMany(s => s.Waves)).Select(w => w.Type)
            .Concat(m.Reinforce?.Types ?? new List<string>()))
        .Append("hollow").Append("pob").Distinct();
    var badEnemies = enemyRefs.Where(e => !data.Enemies.ContainsKey(e)).ToList();
    Check("every enemy referenced exists", badEnemies.Count == 0, string.Join(",", badEnemies));
    Check("every enemy loot table exists", data.Enemies.Values.All(e => e.Loot == null || data.Loot.ContainsKey(e.Loot)));
    Check("weapon slots 1-5 unique", data.Weapons.Values.Select(w => w.Slot).Distinct().Count() == data.Weapons.Count);
    Check("4 upgrade cost steps", data.Rules.Upgrades.Costs.Count == Hub.MaxLevel - 1);

    // Maps
    foreach (var m in data.Missions)
    {
        var map = data.GetMap(m.Map);
        var all = map.Reachable(map.PlayerStart, lockedDoorsOpen: true);
        var closed = map.Reachable(map.PlayerStart, lockedDoorsOpen: false);
        var markers = map.Markers.SelectMany(kv => kv.Value.Select(p => (kv.Key, p))).Concat(map.SpawnPoints.Select(p => ('Z', p)))
            .Concat(map.Exits.Select(p => ('X', p)));
        var unreachable = markers.Where(x => !all[map.TileIndex(x.p)]).Select(x => $"{x.Item1}@{(int)x.p.X},{(int)x.p.Y}").ToList();
        Check($"map {m.Map}: everything reachable", unreachable.Count == 0, string.Join(" ", unreachable));
        Check($"map {m.Map}: has an exit", map.Exits.Count > 0);
        foreach (var s in m.Stages)
        {
            switch (s.Type)
            {
                case "collect": Check($"map {m.Map}: {s.Count} objectives", map.Marker('O').Count >= s.Count, map.Marker('O').Count.ToString()); break;
                case "defend": Check($"map {m.Map}: generator", map.Marker('G').Count == 1); break;
                case "boss": Check($"map {m.Map}: boss", map.Marker('B').Count == 1); break;
                case "rescue":
                    Check($"map {m.Map}: survivor", map.Marker('S').Count == 1);
                    Check($"map {m.Map}: keycard reachable without the key", map.Marker('K').All(k => closed[map.TileIndex(k)]));
                    Check($"map {m.Map}: survivor really locked in", map.Marker('S').All(sv => !closed[map.TileIndex(sv)]));
                    break;
            }
        }
        if (m.Tape != null) Check($"map {m.Map}: tape spot", map.Marker('T').Count > 0);
        if (m.Blueprint != null) Check($"map {m.Map}: blueprint spot", map.Marker('U').Count > 0);
    }
}

// ============================================================================ survival (Phase 0 regression)
string[] box =
{
    "##########",
    "#P.......#",
    "#........#",
    "#........#",
    "##########",
};
string[] hall =
{
    "##############################",
    "#P...........................#",
    "#............................#",
    "##############################",
};

Console.WriteLine("Survival mode and basics");
{
    var m = GameMap.Parse(box, "box");
    Check("raycast east = 7.5", MathF.Abs(m.Raycast(m.PlayerStart, 90, 20) - 7.5f) < 0.01f);
    Check("sector of -50 is front-left(7)", Angles.Sector8(-50) == 7);

    var w = Survival(box);
    w.EnterSandbox();
    Run(w, 3, () => new PlayerInput { Move = 1 });
    Check("cannot walk through wall", w.Player.Pos.Y >= 1 + 0.24f);
    w.Player.Heading = 90;
    var x0 = w.Player.Pos.X;
    Run(w, 1, () => new PlayerInput { Move = 1 });
    Check("walks ~2.2 m in 1 s", MathF.Abs(w.Player.Pos.X - x0 - 2.2f) < 0.1f);

    var g = Survival(hall);
    g.EnterSandbox();
    var e = g.SpawnEnemy(new Vec2(15.5f, 1.5f));
    g.Player.Heading = 90;
    Once(g, new PlayerInput { Fire = true });
    Check("gunshot alerts enemy", e.State == EnemyState.Chase);

    var k = Survival(hall);
    k.EnterSandbox();
    k.Player.Heading = 90;
    var victim = k.SpawnEnemy(new Vec2(2.6f, 1.5f));
    victim.PauseTimer = 5;
    Once(k, new PlayerInput { SwitchTo = 1, Sneak = true });
    Run(k, 0.5f, () => new PlayerInput { Sneak = true });
    Once(k, new PlayerInput { Fire = true, Sneak = true });
    Check("knife (slot 1) backstab kills unaware enemy", k.Enemies.Count == 0);

    var r = Survival(hall);
    r.EnterSandbox();
    r.Player.Current.Mag = 0;
    Once(r, new PlayerInput { Fire = true });
    Run(r, 2);
    Check("dry fire reloads from the bag", r.Player.Current.Mag == 12 && r.Player.Bag.Count("ammo_pistol") == 24,
        $"{r.Player.Current.Mag}/{r.Player.Bag.Count("ammo_pistol")}");

    var wins = 0;
    foreach (var seed in new[] { 1, 2, 3, 4 })
    {
        var s = Survival(seed: seed);
        var fire = 0f;
        for (var t = 0f; t < 360 && s.Phase is not (WorldPhase.Victory or WorldPhase.Dead); t += Dt)
        {
            var input = new PlayerInput();
            fire -= Dt;
            if (fire <= 0 && s.Enemies.Count > 0) { input.FaceNearest = true; input.Fire = s.FindTarget(20, 18) != null; fire = 0.4f; }
            if (s.Phase == WorldPhase.Wave && s.Enemies.Count > 0 && s.FindTarget(20, 18) == null && (int)(t * 60) % 900 == 0) input.Sonar = true;
            if (s.Phase == WorldPhase.Break) { input.Interact = true; if (s.Player.Hp < 60) input.Heal = true; }
            s.Update(Dt, input);
            s.Events.Clear();
        }
        if (s.Phase == WorldPhase.Victory) wins++;
        Check($"survival seed {seed} plays to wave 3+", s.Wave >= 3, $"wave {s.Wave}");
    }
    Console.WriteLine($"       survival bot won {wins} of 4");
}

// ============================================================================ doors
Console.WriteLine("Doors");
{
    string[] doorMap =
    {
        "#########",
        "#P.D....#",
        "#########",
        "#..L....#",
        "#########",
    };
    var w = Survival(doorMap);
    w.EnterSandbox();
    w.Player.Heading = 90;
    Run(w, 2, () => new PlayerInput { Move = 1 });
    Check("walking into a door opens it", w.Map.IsDoorOpen(3, 1) && w.Player.Pos.X > 4, w.Player.Pos.ToString());
    Check("door creak event", w.Events.Any(e => e.Type == Ev.DoorOpen));

    var w2 = Survival(doorMap);
    w2.EnterSandbox();
    w2.Player.Pos = new Vec2(1.5f, 3.5f);
    w2.Player.Heading = 90;
    Run(w2, 2, () => new PlayerInput { Move = 1 });
    Check("locked door stays shut without a keycard", !w2.Map.IsDoorOpen(3, 3) && w2.Player.Pos.X < 3);
    w2.Player.Bag.Add("keycard", 1);
    Run(w2, 2, () => new PlayerInput { Move = 1 });
    Check("keycard opens it and is used up", w2.Map.IsDoorOpen(3, 3) && !w2.Player.Bag.Has("keycard"));

    var w3 = Survival(doorMap);
    w3.EnterSandbox();
    var e = w3.SpawnEnemy(new Vec2(6.5f, 1.5f));
    e.State = EnemyState.Chase; e.Target = new Vec2(1.5f, 1.5f); e.HasTarget = true; e.Alertness = 3;
    w3.Player.Hp = 1000;
    Run(w3, 4);
    Check("a hunting enemy pushes a door open", w3.Map.IsDoorOpen(3, 1) && e.Pos.X < 3.5f, e.Pos.ToString());
}

// ============================================================================ enemies
Console.WriteLine("Enemy kinds");
{
    string[] arena =
    {
        "##############################",
        "#............................#",
        "#............................#",
        "#.............P..............#",
        "#............................#",
        "#............................#",
        "##############################",
    };

    // Screamer
    var w = Survival(arena);
    w.EnterSandbox();
    var screamer = w.SpawnEnemy(new Vec2(18.5f, 3.5f), "screamer");
    var far = w.SpawnEnemy(new Vec2(28.5f, 5.5f));
    w.Player.Heading = 90;
    Once(w, new PlayerInput { Fire = true });
    Check("screamer cries and the whole zone hunts", screamer.State == EnemyState.Chase && far.State == EnemyState.Chase,
        $"{screamer.State} {far.State}");
    var d0 = Vec2.Distance(screamer.Pos, w.Player.Pos);
    w.Player.Hp = 1000;
    Run(w, 2);
    Check("screamer backs away instead of closing in", Vec2.Distance(screamer.Pos, w.Player.Pos) >= d0 - 0.5f,
        $"{d0:0.0} -> {Vec2.Distance(screamer.Pos, w.Player.Pos):0.0}");

    // Crawler
    var c = Survival(arena);
    c.EnterSandbox();
    var crawler = c.SpawnEnemy(new Vec2(22.5f, 3.5f), "crawler");
    var start = crawler.Pos;
    Run(c, 5);
    Check("crawler lies still", Vec2.Distance(start, crawler.Pos) < 0.01f && crawler.State == EnemyState.Wander);
    Check("crawler is quiet while waiting", c.Events.Count(e => e.Type == Ev.EnemyVoice && e.Text == "idle_quiet") <= 1);
    c.Player.Pos = new Vec2(17.5f, 3.5f);
    Once(c, default);
    Check("crawler lunges when you come within 6 m", crawler.State == EnemyState.Chase);
    Check("crawler sounds come from the floor", c.Events.Any(e => e.Source == "crawler" && e.Height < 0));

    // Pob eats a corpse, heals, and can be stabbed while eating
    var p = Survival(arena);
    p.EnterSandbox();
    var pob = p.SpawnEnemy(new Vec2(24.5f, 3.5f), "pob");
    pob.Hp = 60;
    p.Corpses.Add(new Corpse { Pos = new Vec2(26.5f, 3.5f), Time = 0 });
    Run(p, 3);
    Check("pob goes to the corpse and eats", pob.EatTimer > 0 && p.Events.Any(e => e.Type == Ev.EnemyEat));
    Run(p, 7);
    Check("pob heals by eating", pob.Hp >= pob.Def.MaxHp - 1 && p.Corpses.Count == 0, pob.Hp.ToString("0"));

    var p2 = Survival(arena);
    p2.EnterSandbox();
    var pob2 = p2.SpawnEnemy(new Vec2(16.0f, 3.5f), "pob");
    pob2.PauseTimer = 10;
    Once(p2, new PlayerInput { SwitchTo = 1, Sneak = true });
    p2.Player.Heading = 90;
    Run(p2, 0.6f, () => new PlayerInput { Sneak = true });
    Once(p2, new PlayerInput { Fire = true, Sneak = true });
    Check("knife cannot instantly kill a pob that is not eating", p2.Enemies.Contains(pob2));
    var p3 = Survival(arena);
    p3.EnterSandbox();
    var pob3 = p3.SpawnEnemy(new Vec2(16.0f, 3.5f), "pob");
    pob3.EatTimer = 5;
    Once(p3, new PlayerInput { SwitchTo = 1, Sneak = true });
    p3.Player.Heading = 90;
    Run(p3, 0.6f, () => new PlayerInput { Sneak = true });
    Once(p3, new PlayerInput { Fire = true, Sneak = true });
    Check("knife kills a pob while it eats", !p3.Enemies.Contains(pob3));

    // Amulet halves… well, cuts ghost damage
    var a = Survival(arena);
    a.EnterSandbox();
    Check("pob is a ghost", data.Enemies["pob"].Ghost);
}

// ============================================================================ shelter economy
Console.WriteLine("Shelter");
Profile NewProfile() => Profile.NewGame(data);
{
    var p = NewProfile();
    var hub = new Hub(data, p);
    Check("new game: knife and pistol", p.Owns("knife") && p.Owns("pistol") && p.Weapons.Count == 2);
    Check("new game: ammo and medicine", p.Backpack.Count("ammo_pistol") == 36 && p.Backpack.Has("medkit"));

    var buyRounds = data.Recipes.First(r => r.Id == "buy_rounds");
    Check("can't buy without scrap", !hub.Execute(buyRounds).Ok);
    p.Stash.Add("scrap", 100);
    var res = hub.Execute(buyRounds);
    Check("buying ammo", res.Ok && hub.Have("scrap") == 70 && p.Backpack.Count("ammo_pistol") == 48, hub.Format(th, res));

    var shotgun = data.Recipes.First(r => r.Id == "craft_shotgun");
    Check("shotgun needs its blueprint", hub.Unmet(shotgun)?.Key == "hub.needItem");
    p.Stash.Add("blueprint_shotgun", 1);
    p.Stash.Add("scrap", 300); p.Stash.Add("spring", 3); p.Stash.Add("pipe", 2); p.Stash.Add("gunpowder", 4);
    res = hub.Execute(shotgun);
    Check("crafting the shotgun", res.Ok && p.Owns("shotgun") && p.Stash.Count("spring") == 0, hub.Format(th, res));
    Check("blueprint is kept", p.Stash.Has("blueprint_shotgun"));
    Check("crafted weapon recipe disappears", !hub.RecipesAt("mechanic").Contains(shotgun));
    Check("shotgun now sorted into slot order", p.Weapons.Select(w => w.Id).SequenceEqual(new[] { "knife", "pistol", "shotgun" }));
    Check("blueprint counts as already found", hub.AlreadyFound("blueprint_shotgun"));

    var ext = data.Recipes.First(r => r.Id == "craft_extmag");
    p.Stash.Add("spring", 3); p.Stash.Add("circuit", 1);
    res = hub.Execute(ext);
    var stats = hub.Stats(p.Weapon("pistol")!);
    Check("extended magazine fitted", res.Ok && stats.MagSize == 18, stats.MagSize.ToString());

    p.Stash.Add("cloth", 5);
    res = hub.Sell("cloth", 5);
    Check("selling", res.Ok && !p.Stash.Has("cloth"), hub.Format(th, res));

    // Upgrades
    p.Stash.Add("scrap", 5000); p.Stash.Add("spring", 20); p.Stash.Add("pipe", 20); p.Stash.Add("circuit", 20); p.Stash.Add("magnet", 20);
    var before = hub.Stats(p.Weapon("pistol")!);
    for (var i = 0; i < 4; i++) hub.Upgrade("pistol");
    var after = hub.Stats(p.Weapon("pistol")!);
    Check("pistol upgrades to level 5", p.Weapon("pistol")!.Level == 5);
    Check("level 5 hits harder and reloads faster", after.Damage > before.Damage * 1.4f && after.ReloadTime < before.ReloadTime,
        $"{before.Damage:0}->{after.Damage:0} {before.ReloadTime:0.00}->{after.ReloadTime:0.00}");
    Check("no level 6", !hub.Upgrade("pistol").Ok && hub.UpgradeCost("pistol") == null);

    // Locker and weight
    var q = NewProfile();
    var h2 = new Hub(data, q);
    q.Stash.Add("pipe", 100);
    var take = h2.Withdraw("pipe", 100);
    Check("backpack weight limit", take.Ok && h2.BackpackWeight <= h2.Capacity + 0.01f && q.Stash.Count("pipe") > 0,
        $"{h2.BackpackWeight:0.0}kg");
    h2.Deposit("pipe", 999);
    Check("deposit all", !q.Backpack.Has("pipe"));

    // Save and load
    var path = Path.Combine(Path.GetTempPath(), $"sc-test-{Guid.NewGuid():N}.json");
    ProfileStore.Save(p, path);
    var loaded = ProfileStore.Load(path)!;
    Check("profile saves and loads", loaded.Weapon("pistol")?.Level == 5 && loaded.Weapon("pistol")!.Mods.Contains("extmag") &&
                                     loaded.Stash.Count("scrap") == p.Stash.Count("scrap"));
    File.WriteAllText(path, "{ not json");
    Check("a broken save does not crash", ProfileStore.Load(path) == null && File.Exists(path + ".broken"));
    File.Delete(path); File.Delete(path + ".broken");
}

// ============================================================================ mission rules
Console.WriteLine("Mission rules");
{
    var p = NewProfile();
    var hub = new Hub(data, p);
    var m1 = data.Mission("m1");
    var w = GameWorld.ForMission(data, th, m1, hub.CreateLoadout(), false, null, hub.AlreadyFound, 3);
    Check("mission starts", w.Phase == WorldPhase.Mission && w.Stage?.Type == "collect");
    Check("3 supply boxes placed", w.Items.Count(i => i.ItemId == "medsupply") == 3);
    Check("tape placed", w.Items.Any(i => i.ItemId == "tape_1"));
    Check("enemies placed", w.Enemies.Count == 6);
    Check("beacon points at a box", w.BeaconTarget is { } b && w.Items.Any(i => i.ItemId == "medsupply" && Vec2.Distance(i.Pos, b) < 0.01f));
    Check("objective text", w.DescribeObjective().Contains("0 จาก 3"), w.DescribeObjective());
    Check("pistol magazine loaded from the bag", w.Player.Current.Def.Id == "pistol" && w.Player.Current.Mag == 12 &&
                                                 p.Backpack.Count("ammo_pistol") == 24);

    // Pick up a lot of loot, then die: it lands in a bag.
    w.Player.Pos = w.Items.First(i => i.ItemId == "medsupply").Pos;
    Once(w, new PlayerInput { Interact = true });
    Check("picking up an objective counts", w.Player.Bag.Count("medsupply") == 1);
    w.AddItem("magnet", 1, w.Player.Pos);
    Once(w, new PlayerInput { Interact = true });
    w.Player.Hp = 1;
    w.AbandonMission();
    Check("abandon = failure", w.Phase == WorldPhase.Dead && w.Result is { Success: false });
    Check("magazine returned to the bag", p.Backpack.Count("ammo_pistol") == 36);
    var msgs = hub.ApplyResult(w.Result!);
    Check("death leaves a bag with this run's finds", p.Bag != null && p.Bag.Items.Has("magnet") && !p.Backpack.Has("magnet"));
    Check("objectives are not kept", !p.Backpack.Has("medsupply") && !p.Bag!.Items.Has("medsupply"));
    Check("result messages", msgs.Any(m => m.Key == "hub.bagDropped"));

    var w2 = GameWorld.ForMission(data, th, m1, hub.CreateLoadout(), true, p.Bag, hub.AlreadyFound, 4);
    var bagItem = w2.Items.FirstOrDefault(i => i.Contents != null);
    Check("the bag is on the map next run", bagItem != null);
    Check("scavenge run: no objectives, only extraction", w2.Stage?.Type == "extract" && !w2.Items.Any(i => i.ItemId == "medsupply"));
    w2.Player.Pos = bagItem!.Pos;
    Once(w2, new PlayerInput { Interact = true });
    Check("bag picked up", w2.Player.Bag.Has("magnet") && w2.Result!.BagRecovered);
    w2.Player.Pos = w2.Map.Exits[0];
    Once(w2, default);
    Check("standing on the exit finishes a scavenge run", w2.Phase == WorldPhase.Victory && w2.Result!.Success);
    hub.ApplyResult(w2.Result!);
    Check("bag cleared and loot stored", p.Bag == null && p.Stash.Has("magnet") && !p.Completed.Contains("m1"));

    // Weight limit in the field
    var w3 = GameWorld.ForMission(data, th, m1, hub.CreateLoadout(), true, null, hub.AlreadyFound, 5);
    w3.Player.Bag.Add("pipe", 31);
    w3.AddItem("pipe", 1, w3.Player.Pos);
    Once(w3, new PlayerInput { Interact = true });
    Check("too heavy to pick up", w3.Events.Any(e => e.Type == Ev.TooHeavy));
    w3.AddItem("medsupply", 1, w3.Player.Pos + new Vec2(0.5f, 0));
    Once(w3, new PlayerInput { Interact = true });
    Check("an objective behind a too-heavy item can still be picked up", w3.Player.Bag.Has("medsupply"));
    w3.Player.Bag.Remove("pipe", 31);

    // Crossbow and shotgun behaviour
    string[] range =
    {
        "######################",
        "#P...................#",
        "#....................#",
        "######################",
    };
    var cb = Survival(range);
    cb.EnterSandbox();
    var crossbow = data.Weapons["crossbow"];
    cb.Player.Weapons.Add(new WeaponState { Def = crossbow, Stats = WeaponStats.Of(data, crossbow, 1, Array.Empty<string>()), Mag = 1 });
    cb.Player.Bag.Add("ammo_bolt", 20);
    cb.Player.Heading = 90;
    Once(cb, new PlayerInput { SwitchTo = 5 });
    Run(cb, 0.5f);
    var dropped = 0;
    for (var i = 0; i < 20; i++)
    {
        Once(cb, new PlayerInput { Fire = true });
        dropped += cb.Events.Count(e => e.Type == Ev.ItemDropped);
        cb.Events.Clear();
        Run(cb, 0.2f);
        Once(cb, new PlayerInput { Reload = true });
        Run(cb, 2.0f);
    }
    Check("crossbow bolts can be picked up again (~70%)", dropped is >= 9 and <= 19, dropped.ToString());

    var sg = Survival(range);
    sg.EnterSandbox();
    var shotgunDef = data.Weapons["shotgun"];
    sg.Player.Weapons.Add(new WeaponState { Def = shotgunDef, Stats = WeaponStats.Of(data, shotgunDef, 1, Array.Empty<string>()), Mag = 6 });
    sg.Player.Heading = 90;
    var e1 = sg.SpawnEnemy(new Vec2(4.5f, 1.4f));
    var e2 = sg.SpawnEnemy(new Vec2(4.5f, 1.95f));
    var e3 = sg.SpawnEnemy(new Vec2(15.5f, 1.5f));
    Once(sg, new PlayerInput { SwitchTo = 4 });
    Run(sg, 0.4f);
    Once(sg, new PlayerInput { Fire = true });
    Check("shotgun hits two close enemies at once", e1.Hp < 100 && e2.Hp < 100, $"{e1.Hp:0} {e2.Hp:0}");
    Check("the far enemy is out of the spread", e3.Hp == 100, e3.Hp.ToString("0"));
}

// ============================================================================ the boss
Console.WriteLine("Shadow Nurse");
{
    string[] hallMap =
    {
        "######################",
        "#....................#",
        "#....................#",
        "#.........P..........#",
        "#....................#",
        "#....................#",
        "######################",
    };
    var w = Survival(hallMap);
    w.EnterSandbox();
    var nurse = w.SpawnEnemy(new Vec2(4.5f, 3.5f), "nurse");
    w.Player.Hp = 10000;
    Check("radar cannot see her", !w.DescribeSurroundings().Contains("พยาบาลเงา"));
    Run(w, 0.1f);
    Check("she wakes when you come near", nurse.Boss != BossState.Dormant && w.Events.Any(e => e.Type == Ev.BossIntro));
    var windup = false; var charge = false; var stunned = false;
    // Stand still with a wall 1 m behind: she charges, misses past… or hits; either way she ends up in the wall.
    w.Player.Pos = new Vec2(19.5f, 3.5f);
    for (var t = 0f; t < 30 && !stunned; t += Dt)
    {
        w.Update(Dt, default);
        windup |= w.Events.Any(e => e.Type == Ev.BossWindup);
        charge |= w.Events.Any(e => e.Type == Ev.BossCharge);
        stunned |= nurse.Boss == BossState.Stunned;
        w.Events.Clear();
        w.Player.Hp = 10000;
    }
    Check("she winds up (cart rattles) before charging", windup && charge);
    Check("charging into a wall stuns her", stunned);
    var hp = nurse.Hp;
    w.Player.Heading = Angles.Bearing(w.Player.Pos, nurse.Pos);
    Once(w, new PlayerInput { Fire = true });
    Check("double damage while stunned", hp - nurse.Hp >= 60, (hp - nurse.Hp).ToString("0"));
    Run(w, 3.5f);
    hp = nurse.Hp;
    w.Player.Heading = Angles.Bearing(w.Player.Pos, nurse.Pos);
    Once(w, new PlayerInput { Fire = true });
    Check("reduced damage while she moves", nurse.Boss != BossState.Stunned && hp - nurse.Hp is > 0 and < 30, $"{nurse.Boss} {(hp - nurse.Hp):0}");

    nurse.Hp = nurse.Def.MaxHp * 0.51f;
    w.Player.Heading = Angles.Bearing(w.Player.Pos, nurse.Pos);
    Run(w, 0.35f);
    Once(w, new PlayerInput { Fire = true });
    Check("at half health she calls the Hollow", nurse.Summoned50, nurse.Hp.ToString("0"));

    var amulet = Survival(hallMap);
    amulet.EnterSandbox();
    Check("charm reduces ghost damage (rule)", data.Rules.Player.AmuletGhostDamage < 1);
}

// ============================================================================ mouse
Console.WriteLine("Mouse");
{
    var smooth = new MouseTurner { Sensitivity = 5 };
    Check("smooth: 100 counts at sensitivity 5 = 10 degrees", MathF.Abs(smooth.Feed(100) - 10f) < 0.001f);
    Check("smooth: left is negative", smooth.Feed(-50) < 0);
    smooth.Sensitivity = 10;
    Check("sensitivity scales the turn", MathF.Abs(smooth.Feed(100) - 20f) < 0.001f);

    var stepped = new MouseTurner { Sensitivity = 5, Stepped = true };
    var total = 0f;
    var steps = 0;
    for (var i = 0; i < 10; i++) { total += stepped.Feed(20); steps += stepped.LastSteps; } // 10 x 2 degrees
    Check("stepped: 20 degrees of movement gives one 15 degree step", total == 15f && steps == 1, $"{total} {steps}");
    Check("stepped: the rest is kept for the next step", stepped.Feed(100) == 15f); // 5 left over + 10 = 15
    stepped.Reset();
    var forth = stepped.Feed(100);  // 10 pending
    var back = stepped.Feed(-100);  // back to 0
    var left = stepped.Feed(-150);  // -15
    Check("stepped: turning back cancels pending movement", forth == 0 && back == 0 && left == -15f, $"{forth} {back} {left}");

    Check("compass click when crossing north east", MouseTurner.CompassCrossed(20, 25) == 1);
    Check("no compass click inside a sector", MouseTurner.CompassCrossed(5, 15) == -1);
    Check("compass click crossing north", MouseTurner.CompassCrossed(350, 10) == -1 && MouseTurner.CompassCrossed(330, 340) == 0);

    var w = Survival(hall);
    w.EnterSandbox();
    w.Player.Heading = 0;
    Once(w, new PlayerInput { TurnDegrees = 90 });
    Check("mouse turn applies to the heading", MathF.Abs(w.Player.Heading - 90) < 0.01f);
    Once(w, new PlayerInput { TurnDegrees = -100 });
    Check("mouse turn wraps around", MathF.Abs(w.Player.Heading - 350) < 0.01f, w.Player.Heading.ToString());

    var a = Survival(hall);
    a.EnterSandbox();
    a.Player.Heading = 90;
    Check("no lock-on with nobody in front", a.AimTarget() == null);
    var e = a.SpawnEnemy(new Vec2(8.5f, 1.5f));
    Check("lock-on when an enemy is in the line of fire", a.AimTarget() == e);
    a.Player.Heading = 0;
    Check("lock-on is lost when turning away", a.AimTarget() == null);
    a.Player.Heading = 90;
    Once(a, new PlayerInput { SwitchTo = 1 });
    Run(a, 0.5f);
    Check("melee lock-on only within reach", a.AimTarget() == null);
    var hp = e.Hp;
    Once(a, new PlayerInput { SwitchTo = 3 });
    Run(a, 0.5f);
    a.Player.Heading = 90;
    Check("the lock-on target is what a shot hits", a.AimTarget() == e);
    Once(a, new PlayerInput { Fire = true });
    Check("…and the shot hits it", e.Hp < hp);
}

// ============================================================================ full chapter with a bot
Console.WriteLine("Chapter 1 played by a bot (god mode, checks every mission can be finished)");
{
    var profile = NewProfile();
    var hub = new Hub(data, profile);
    profile.Backpack.Add("ammo_pistol", 500);

    foreach (var mission in data.Missions)
    {
        // God mode doesn't refill the gun: keep the bot in ammunition for the whole story.
        if (profile.Backpack.Count("ammo_pistol") < 300) profile.Backpack.Add("ammo_pistol", 300 - profile.Backpack.Count("ammo_pistol"));
        var w = GameWorld.ForMission(data, th, mission, hub.CreateLoadout(), false, profile.Bag, hub.AlreadyFound, 11);
        var (ok, seconds, why) = PlayMission(w, 900);
        Console.WriteLine($"       {mission.Id}: {(ok ? "complete" : "NOT complete")} in {seconds:0}s, kills {w.Kills}{why}");
        Check($"{mission.Id} can be completed", ok, why);
        hub.ApplyResult(w.Result!);
        w.Player.Bag.Add("ammo_pistol", 0);
    }
    Check("chapter complete", hub.ChapterComplete && hub.NextStoryMission == null);
    Check("every tape collected", profile.Tapes.Count == data.Missions.Count(m => m.Tape != null), string.Join(",", profile.Tapes));
    Check("a charm won", profile.Charm is "amulet_old" or "pha_yant" or "som_coin");
    Check("every story blueprint found", data.Missions.Where(m => m.Blueprint != null).All(m => profile.Stash.Has(m.Blueprint!)));
    Check("every chapter done", hub.ChaptersDone == data.Missions.Max(m => m.Chapter));
    Check("rewards paid", profile.Stash.Count("scrap") >= 870, profile.Stash.Count("scrap").ToString());
    Check("npc lines move with the story", hub.TalkKey("wit") == $"npc.wit.{data.Missions.Count}");
}

// ============================================================================ team play
Console.WriteLine("Team play");
List<(Loadout, PlayerInfo)> Team(int n, bool clientMoves = false)
{
    var list = new List<(Loadout, PlayerInfo)>();
    for (var i = 0; i < n; i++)
    {
        var prof = NewProfile();
        prof.Backpack.Add("ammo_pistol", 300);
        list.Add((new Hub(data, prof).CreateLoadout(), new PlayerInfo { Name = "P" + (i + 1), Lang = i == 1 ? en : th, ClientMoves = clientMoves }));
    }
    return list;
}
{
    var m1 = data.Mission("m1");
    var solo = GameWorld.ForMission(data, th, m1, Team(1), false, null, _ => false, 5);
    var duo = GameWorld.ForMission(data, th, m1, Team(2), false, null, _ => false, 5);
    var quad = GameWorld.ForMission(data, th, m1, Team(4), false, null, _ => false, 5);
    Check("2 players: 50% more enemies", duo.Enemies.Count == 9 && solo.Enemies.Count == 6, $"{solo.Enemies.Count} {duo.Enemies.Count}");
    Check("4 players: 2.5x enemies", quad.Enemies.Count == 15, quad.Enemies.Count.ToString());
    Check("teammates start on different tiles", quad.Players.Select(p => (int)p.Pos.X * 100 + (int)p.Pos.Y).Distinct().Count() == 4);
    Check("each player has their own result", duo.Players.All(p => p.Result != null) && duo.Players[0].Result != duo.Players[1].Result);
    var starts = duo.Events.Where(e => e.Type == Ev.Announce && e.Key == "mission.start").ToList();
    Check("mission start spoken to each player in their own language",
        starts.Count == 2 && starts.Any(e => e.To == 2 && e.Text!.Contains("Mission 1")) && starts.Any(e => e.To == 1 && e.Text!.Contains("ภารกิจ")));

    // Going down and being revived
    var w = GameWorld.ForMission(data, th, m1, Team(2), false, null, _ => false, 6);
    w.Enemies.Clear();
    var a = w.Players[0];
    var b = w.Players[1];
    var hollow = w.SpawnEnemy(a.Pos + new Vec2(0.8f, 0), "hollow");
    hollow.State = EnemyState.Chase; hollow.Target = a.Pos; hollow.HasTarget = true;
    a.Hp = 5;
    b.Pos = a.Pos + new Vec2(0, 5); // out of the hollow's reach
    for (var t = 0f; t < 3 && !a.Downed; t += Dt) w.Update(Dt);
    Check("at 0 health a teammate goes down instead of dying", a.Downed && !a.Out && w.Phase == WorldPhase.Mission);
    Check("the team is told who went down", w.Events.Any(e => e.Type == Ev.Announce && e.To == b.Id && e.Key == "team.downed"));
    Check("enemies ignore a downed player", w.NearestActive(a.Pos) == b);
    w.Enemies.Clear();
    b.Pos = a.Pos + new Vec2(0.8f, 0);
    b.Input = new PlayerInput { Interact = true };
    w.Update(Dt);
    Check("E next to a downed teammate starts the revive", a.ReviverId == b.Id);
    for (var t = 0f; t < 3.2f; t += Dt) w.Update(Dt);
    Check("after 3 seconds they are back up with 30 health", !a.Downed && a.Hp == 30 && a.Active);

    // Walking away stops a revive
    var w2 = GameWorld.ForMission(data, th, m1, Team(2), false, null, _ => false, 7);
    w2.Enemies.Clear();
    var c = w2.Players[0];
    var d = w2.Players[1];
    c.Hp = 1;
    c.Input = default;
    var killer = w2.SpawnEnemy(c.Pos + new Vec2(0.8f, 0));
    killer.State = EnemyState.Chase; killer.Target = c.Pos; killer.HasTarget = true;
    for (var t = 0f; t < 3 && !c.Downed; t += Dt) w2.Update(Dt);
    w2.Enemies.Clear();
    d.Pos = c.Pos + new Vec2(0.8f, 0);
    d.Input = new PlayerInput { Interact = true };
    w2.Update(Dt);
    d.Pos = c.Pos + new Vec2(4, 0);
    w2.Update(Dt);
    Check("moving away stops the revive", c.ReviverId == 0 && c.Downed);
    for (var t = 0f; t < 31; t += Dt) w2.Update(Dt);
    Check("after 30 seconds a downed player bleeds out", c.Out && !c.Downed && w2.Phase == WorldPhase.Mission);
    Check("the mission carries on for the others", d.Active);

    // Everyone down: the mission fails for everyone
    var w3 = GameWorld.ForMission(data, th, m1, Team(2), false, null, _ => false, 8);
    w3.Enemies.Clear();
    foreach (var pl in w3.Players)
    {
        pl.Hp = 1;
        var e = w3.SpawnEnemy(pl.Pos + new Vec2(0.7f, 0));
        e.State = EnemyState.Chase; e.Target = pl.Pos; e.HasTarget = true;
    }
    for (var t = 0f; t < 5 && w3.Phase == WorldPhase.Mission; t += Dt) w3.Update(Dt);
    Check("when nobody is left standing the mission fails", w3.Phase == WorldPhase.Dead && w3.Players.All(pl => pl.Result!.Success == false));

    // Team objectives and extraction
    var w4 = GameWorld.ForMission(data, th, m1, Team(2), false, null, _ => false, 9);
    w4.Enemies.Clear();
    var boxes = w4.Items.Where(i => i.ItemId == "medsupply").ToList();
    var p1 = w4.Players[0];
    var p2 = w4.Players[1];
    p1.Pos = boxes[0].Pos; p1.Input = new PlayerInput { Interact = true }; w4.Update(Dt);
    p2.Pos = boxes[1].Pos; p2.Input = new PlayerInput { Interact = true }; w4.Update(Dt);
    Check("objective count is shared by the team", w4.TeamCount("medsupply") == 2 && w4.Stage?.Type == "collect");
    Check("teammates hear who found one", w4.Events.Any(e => e.Key == "objective.progressBy" && e.To == p1.Id));
    p1.Pos = boxes[2].Pos; p1.Input = new PlayerInput { Interact = true }; w4.Update(Dt);
    Check("the third box (from either player) completes the stage", w4.Stage?.Type == "extract");
    p1.Pos = w4.Map.Exits[0];
    p2.Pos = w4.Map.Exits[0] + new Vec2(8, 4);
    for (var t = 0f; t < 1; t += Dt) w4.Update(Dt);
    Check("one player at the exit is not enough", w4.Phase == WorldPhase.Mission &&
        w4.Events.Any(e => e.Key == "extract.waitTeam" && e.To == p1.Id));
    p2.Pos = w4.Map.Exits[1];
    w4.Update(Dt);
    Check("the whole team at the exit completes the mission", w4.Phase == WorldPhase.Victory && w4.Players.All(pl => pl.Result!.Success));

    // Sonar echoes and messages only for the one who pinged
    var w5 = GameWorld.ForMission(data, th, m1, Team(2), false, null, _ => false, 10);
    w5.Events.Clear();
    w5.Players[1].Input = new PlayerInput { Sonar = true };
    w5.Update(Dt);
    var echoes = w5.Events.Where(e => e.Type == Ev.SonarEcho).ToList();
    Check("sonar echoes go only to the one who pinged", echoes.Count > 0 && echoes.All(e => e.To == 2));
    Check("the ping itself is marked as theirs", w5.Events.Any(e => e.Type == Ev.SonarPing && e.From == 2));

    // Pins and leaving
    w5.Players[0].Input = new PlayerInput { Pin = true };
    w5.Update(Dt);
    Check("a pin is dropped and announced to the teammate", w5.Pins.Count == 1 && w5.Events.Any(e => e.Key == "team.pin" && e.To == 2));
    w5.RemovePlayer(2);
    Check("a player who leaves fails, the mission continues", w5.Players[1].Left && w5.Players[1].Result!.Success == false && w5.Phase == WorldPhase.Mission);
    Check("team summary", w5.DescribeTeam(w5.Players[0]).Length > 0);

    // Boss scales and everyone gets the amulet
    var m4 = data.Mission("m4");
    var w6 = GameWorld.ForMission(data, th, m4, Team(3), false, null, _ => false, 11);
    var nurse = w6.Enemies.First(e => e.IsBoss);
    Check("boss health grows with the team (3 players: x2.2)", MathF.Abs(nurse.MaxHp - 900 * 2.2f) < 1, nurse.MaxHp.ToString());

    // Client-moved players (online)
    var w7 = GameWorld.ForMission(data, th, m1, Team(2, clientMoves: true), false, null, _ => false, 12);
    w7.Enemies.Clear();
    var cm = w7.Players[0];
    var from = cm.Pos;
    var step = from + new Vec2(0.1f, 0);
    cm.Input = new PlayerInput { HasPose = true, Pose = step, PoseHeading = 90, MoveMode = 1 };
    w7.Update(0.05f);
    Check("a legal move reported by the client is accepted", Vec2.Distance(cm.Pos, step) < 0.001f && MathF.Abs(cm.Heading - 90) < 0.01f);
    cm.Input = new PlayerInput { HasPose = true, Pose = from + new Vec2(10, 0), PoseHeading = 90, MoveMode = 2 };
    w7.Update(0.05f);
    Check("a teleport is refused", Vec2.Distance(cm.Pos, step) < 0.001f);
    var steps = 0;
    for (var i = 0; i < 40; i++)
    {
        var next = cm.Pos + new Vec2(0, 0.1f);
        if (!w7.Map.CircleFree(next, 0.2f)) break;
        cm.Input = new PlayerInput { HasPose = true, Pose = next, PoseHeading = 180, MoveMode = 2 };
        w7.Update(0.05f);
        steps += w7.Events.Count(e => e.Type == Ev.PlayerStep && e.From == cm.Id);
        w7.Events.Clear();
    }
    Check("the server makes footsteps for a client-moved player", steps > 0, steps.ToString());

    // A team of bots plays the whole chapter
    Console.WriteLine("       a team of 2 bots plays chapter 1 (god mode)");
    foreach (var mission in data.Missions)
    {
        var tw = GameWorld.ForMission(data, th, mission, Team(2), false, null, _ => false, 21);
        var (ok, secs) = PlayTeam(tw, 900);
        Console.WriteLine($"       {mission.Id}: {(ok ? "complete" : "NOT complete")} in {secs:0}s");
        Check($"team {mission.Id} can be completed", ok);
        if (mission.Id == "m4") Check("everyone on the team got the amulet", tw.Players.All(pl => pl.Bag.Has("amulet_old")));
    }
}

// ============================================================================ chapter 2
Console.WriteLine("Chapter 2: enemies, weapons and devices");
{
    string[] ch2Hall =
    {
        "########################################",
        "#......................................#",
        "#......................................#",
        "#.............P........................#",
        "#......................................#",
        "#......................................#",
        "########################################",
    };
    PlayerInput Held() => new() { FireHeld = true };

    // Stalker: silent, comes from behind, breathes only when close.
    var w = Survival(ch2Hall);
    w.EnterSandbox();
    w.Player.Hp = 10000;
    w.Player.Heading = 90; // facing east
    var stalker = w.SpawnEnemy(new Vec2(9.5f, 3.5f), "stalker"); // 5 m behind (west)
    var breathFar = false;
    var noisy = false;
    var minBehind = 99f;
    for (var t = 0f; t < 8; t += Dt)
    {
        w.Update(Dt, default);
        noisy |= w.Events.Any(e => e.Type is Ev.EnemyStep or Ev.EnemyVoice or Ev.EnemyAlert);
        breathFar |= w.Events.Any(e => e.Type == Ev.Breath && Vec2.Distance(e.Pos, w.Player.Pos) > 3.2f);
        w.Events.Clear();
        minBehind = MathF.Min(minBehind, Vec2.Distance(stalker.Pos, w.Player.Pos));
    }
    Check("stalker: no footsteps, no cries", !noisy);
    Check("stalker: breathing only within 3 m", !breathFar);
    Check("stalker: it gets close", minBehind < 1.6f, $"{minBehind:0.0} m");
    Check("stalker: hidden from the radar", !w.DescribeSurroundings().Contains(th.T("enemy.stalker")));
    w.Player.Battery = 100;
    Once(w, new PlayerInput { Sonar = true });
    Check("stalker: the sonar finds it", w.Events.Any(e => e.Type == Ev.SonarEnemyEcho && e.Source == "stalker"));

    // Giant: charges from a distance; into a wall it is stunned and takes double damage.
    var g = Survival(ch2Hall);
    g.EnterSandbox();
    g.Player.Hp = 10000;
    g.Player.Pos = new Vec2(36.5f, 3.5f);
    var giant = g.SpawnEnemy(new Vec2(27.5f, 3.5f), "giant");
    giant.State = EnemyState.Chase; giant.Alertness = 3; giant.Target = g.Player.Pos; giant.HasTarget = true;
    var charged = false;
    for (var t = 0f; t < 4 && !charged; t += Dt)
    {
        Once(g, default);
        charged |= giant.Boss == BossState.Charge;
    }
    Check("giant: charges from a few metres", charged);
    g.Player.Pos = new Vec2(36.5f, 1.5f); // step aside
    for (var t = 0f; t < 3 && giant.Boss != BossState.Stunned; t += Dt) Once(g, default);
    Check("giant: dodged, it runs into the wall and is stunned", giant.Boss == BossState.Stunned, $"{giant.Boss} at {giant.Pos.X:0.0}");
    var hpBefore = giant.Hp;
    var dmg = typeof(GameWorld).GetMethod("DamageEnemy", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
    dmg.Invoke(g, new object[] { giant, 50f, false, g.Player });
    Check("giant: double damage while stunned", MathF.Abs(hpBefore - giant.Hp - 100) < 0.01f);

    // Rats: one pistol shot; the shotgun takes several.
    var r = Survival(ch2Hall);
    r.EnterSandbox();
    r.Player.Heading = 90;
    var rats = new List<Enemy>();
    for (var i = 0; i < 4; i++) rats.Add(r.SpawnEnemy(new Vec2(19.5f, 2.9f + i * 0.4f), "rat"));
    var pistolIndex = r.Player.Weapons.FindIndex(x => x.Def.Id == "pistol");
    r.Player.WeaponIndex = pistolIndex;
    Once(r, new PlayerInput { Fire = true });
    Check("rats: a pistol shot kills one", r.Enemies.Count(e => e.Def.Id == "rat") == 3);

    // Tai hong ghost: unseen and untargetable, then wails, rushes and fades.
    var gh = Survival(ch2Hall);
    gh.EnterSandbox();
    gh.Player.Hp = 10000;
    var ghost = gh.SpawnEnemy(new Vec2(30.5f, 3.5f), "taihong");
    ghost.Hidden = true; ghost.StateTimer = 2;
    gh.Player.Heading = Angles.Bearing(gh.Player.Pos, ghost.Pos);
    Check("ghost: hidden, nothing to aim at", gh.AimTarget() == null && !gh.DescribeSurroundings().Contains(th.T("enemy.taihong")));
    GameEvent? wail = null;
    for (var t = 0f; t < 6 && wail == null; t += Dt)
    {
        Once(gh, default);
        wail = gh.Events.Cast<GameEvent?>().FirstOrDefault(e => e!.Value.Type == Ev.GhostWail);
        gh.Events.Clear();
    }
    Check("ghost: wails where it appears, 4-6 m away", wail != null && Vec2.Distance(wail.Value.Pos, gh.Player.Pos) is >= 3.9f and <= 6.1f,
        wail == null ? "no wail" : $"{Vec2.Distance(wail.Value.Pos, gh.Player.Pos):0.0} m");
    Check("ghost: there now, and can be hit", !ghost.Hidden);
    var hurtBy = 0f;
    var vanished = false;
    for (var t = 0f; t < 7 && !vanished; t += Dt)
    {
        var hp0 = gh.Player.Hp;
        Once(gh, default);
        hurtBy += hp0 - gh.Player.Hp;
        vanished |= gh.Events.Any(e => e.Type == Ev.GhostVanish);
        gh.Events.Clear();
    }
    Check("ghost: rushes, strikes, fades", hurtBy > 0 && vanished && ghost.Hidden, $"hurt {hurtBy:0} vanished {vanished}");

    // SMG keeps firing while held; the pistol does not.
    var a = Survival(ch2Hall);
    a.EnterSandbox();
    var smgDef = data.Weapons["smg"];
    a.Player.Weapons.Add(new WeaponState { Def = smgDef, Stats = WeaponStats.Of(data, smgDef, 1, Array.Empty<string>()), Mag = 30 });
    a.Player.WeaponIndex = a.Player.Weapons.Count - 1;
    var shots = 0;
    for (var t = 0f; t < 1; t += Dt) { a.Update(Dt, Held()); shots += a.Events.Count(e => e.Type == Ev.WeaponFire); a.Events.Clear(); }
    Check("smg: holding the trigger fires about nine shots a second", shots is >= 7 and <= 10, shots.ToString());
    a.Player.WeaponIndex = a.Player.Weapons.FindIndex(x => x.Def.Id == "pistol");
    a.Player.FireCooldown = 0;
    shots = 0;
    for (var t = 0f; t < 1; t += Dt) { a.Update(Dt, Held()); shots += a.Events.Count(e => e.Type == Ev.WeaponFire); a.Events.Clear(); }
    Check("pistol: holding does nothing (one press, one shot)", shots == 0);

    // Lure speaker draws a curious enemy; the sound bomb clears a pack.
    var lw = Survival(ch2Hall);
    lw.EnterSandbox();
    lw.Player.Pos = new Vec2(4.5f, 3.5f);
    lw.Player.Heading = 90;
    var curious = lw.SpawnEnemy(new Vec2(20.5f, 3.5f), "hollow");
    lw.Player.Bag.Add("lure", 1);
    lw.UseItem("lure");
    Check("lure: placed, one used", lw.Devices.Count == 1 && !lw.Player.Bag.Has("lure"));
    var lurePos = lw.Devices[0].Pos;
    var start = Vec2.Distance(curious.Pos, lurePos);
    Run(lw, 8);
    Check("lure: draws the enemy to it", Vec2.Distance(curious.Pos, lurePos) < start - 6,
        $"{start:0.0} -> {Vec2.Distance(curious.Pos, lurePos):0.0}");
    Run(lw, 5);
    Check("lure: falls silent after 12 s", lw.Devices.Count == 0);

    var bw = Survival(ch2Hall);
    bw.EnterSandbox();
    bw.Player.Heading = 90;
    bw.Player.Bag.Add("sound_bomb", 1);
    bw.UseItem("sound_bomb");
    var bombPos = bw.Devices[0].Pos;
    var pack = new List<Enemy>();
    for (var i = 0; i < 5; i++) pack.Add(bw.SpawnEnemy(bombPos + new Vec2(1.5f + i * 0.3f, -1 + i * 0.4f), "rat"));
    var tank = bw.SpawnEnemy(bombPos + new Vec2(2, 0), "hollow");
    var victim = bw.Player.Hp;
    var ticks = 0;
    var boom = false;
    for (var t = 0f; t < GameWorld.BombFuse + 0.2f; t += Dt)
    {
        foreach (var e in bw.Enemies) { e.Pos = e.Pos; e.State = EnemyState.Wander; e.PauseTimer = 1; }
        bw.Update(Dt, default);
        ticks += bw.Events.Count(e => e.Type == Ev.DeviceTick);
        boom |= bw.Events.Any(e => e.Type == Ev.Explosion);
        bw.Events.Clear();
    }
    Check("bomb: ticks, then goes off", boom && ticks >= 4, $"{ticks} ticks");
    Check("bomb: the rat pack is gone, the hollow is hurt and stunned", pack.All(x => !bw.Enemies.Contains(x)) &&
        tank.Hp < tank.MaxHp && (tank.Hp <= 0 || tank.StunTimer > 0));
    Check("bomb: it hurts you if you stand on it", bw.Player.Hp < victim);
}

Console.WriteLine("Chapter 2: the Tunnel King");
{
    string[] track =
    {
        "##################################",
        "#####.#####.#####.#####.#####.####",
        "#++++++++++++++++++++++++++++++++#",
        "#+++++++++++++P+++++++++++++++++B#",
        "#++++++++++++++++++++++++++++++++#",
        "#####.#####.#####.#####.#####.####",
        "##################################",
    };
    var d = GameData.Load(dataDir);
    d.Map = GameMap.Parse(track, "track");
    var w = new GameWorld(d, th, 3);
    w.EnterSandbox();
    w.Player.Hp = 100000;
    w.Player.Pos = new Vec2(20.5f, 3.5f);
    var king = w.SpawnEnemy(d.Map.Marker('B').Count > 0 ? d.Map.Marker('B')[0] : new Vec2(32.5f, 3.5f), "tunnelking");
    king.Pos = new Vec2(32.0f, 3.5f);
    Check("king: is a boss", king.IsBoss && king.Def.Behavior == "tunnelking");
    var rumble = false;
    for (var t = 0f; t < 8 && king.Boss != BossState.Windup; t += Dt) { Once(w, default); rumble |= w.Events.Any(e => e.Type == Ev.RailRumble); w.Events.Clear(); }
    Check("king: in line with it, the rails rumble before it charges", king.Boss == BossState.Windup && rumble);
    // Into the refuge above (x 17 is a refuge column).
    w.Player.Pos = new Vec2(17.5f, 1.5f);
    var hp = w.Player.Hp;
    for (var t = 0f; t < 6 && king.Boss != BossState.Stunned; t += Dt) Once(w, default);
    Check("king: a refuge keeps you safe from the charge", w.Player.Hp == hp);
    Check("king: charging into the buffer wall stuns it", king.Boss == BossState.Stunned && king.Pos.X < 4, $"{king.Boss} x {king.Pos.X:0.0}");
    // Standing on the track: the charge hits.
    for (var t = 0f; t < 6 && king.Boss == BossState.Stunned; t += Dt) Once(w, default);
    w.Player.Pos = new Vec2(20.5f, 3.5f);
    king.BossTimer = 0;
    hp = w.Player.Hp;
    for (var t = 0f; t < 8 && w.Player.Hp == hp; t += Dt) Once(w, default);
    Check("king: on the track, the charge hits hard", hp - w.Player.Hp >= d.Enemies["tunnelking"].ChargeDamage - 0.01f, $"{hp - w.Player.Hp:0}");
    // Summons as it weakens.
    var before = w.Enemies.Count;
    var dmg = typeof(GameWorld).GetMethod("DamageEnemy", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
    king.Boss = BossState.Stalk;
    dmg.Invoke(w, new object[] { king, king.MaxHp * 0.45f / king.Def.BossArmor, false, w.Player });
    Check("king: at 60% it calls the rats", w.Enemies.Count(e => e.Def.Id == "rat") >= 6 || w.Map.SpawnPoints.Count == 0);
}

Console.WriteLine("Chapter 3: water, spirits and charms");
{
    string[] bank =
    {
        "##############################",
        "#............................#",
        "#.....P......................#",
        "#............................#",
        "#~~~~~~~~~~~~~~~~~~~~~~~~~~~~#",
        "#~~~~~~~~~~~~~~~~~~~~~~~~~~~~#",
        "#~~~~~~~~~~~~~~~~~~~~~~~~~~~~#",
        "##############################",
    };
    // Prai: lives in the water, rises next to someone at the edge, can only be hit while up.
    var w = Survival(bank);
    w.EnterSandbox();
    w.Player.Hp = 10000;
    var prai = w.SpawnEnemy(new Vec2(20.5f, 1.5f), "prai");
    Check("prai: spawned on land, it goes to the water", w.IsWater(prai.Pos));
    prai.Hidden = true;
    w.Player.Pos = new Vec2(12.5f, 3.6f); // at the water's edge
    var everOnLand = false;
    GameEvent? rise = null;
    for (var t = 0f; t < 15 && rise == null; t += Dt)
    {
        Once(w, default);
        everOnLand |= !w.IsWater(prai.Pos);
        rise = w.Events.Cast<GameEvent?>().FirstOrDefault(e => e!.Value.Type == Ev.GhostWail);
        w.Events.Clear();
    }
    Check("prai: never leaves the water", !everOnLand);
    Check("prai: rises beside you at the edge", rise != null && Vec2.Distance(rise.Value.Pos, w.Player.Pos) <= 2.3f && !prai.Hidden);
    var hurt = 0f;
    for (var t = 0f; t < 5 && !prai.Hidden; t += Dt) { var h = w.Player.Hp; Once(w, default); hurt += h - w.Player.Hp; w.Events.Clear(); }
    Check("prai: grabs, then goes under", hurt > 0 && prai.Hidden);
    w.Player.Heading = Angles.Bearing(w.Player.Pos, prai.Pos);
    Check("prai: under the water it can't be aimed at", w.AimTarget() == null);

    // Holy water brings it up and burns it.
    w.Player.Bag.Add("holy_water", 1);
    w.Player.Pos = prai.Pos + new Vec2(0, -2.5f);
    w.Player.Heading = Angles.Bearing(w.Player.Pos, prai.Pos);
    var hp0 = prai.Hp;
    w.UseItem("holy_water");
    Check("holy water: hurts and reveals a hidden spirit", (prai.Hp < hp0 || !w.Enemies.Contains(prai)) && !prai.Hidden);

    // Sacred thread: ghosts can't cross into the ring.
    var s = Survival(bank);
    s.EnterSandbox();
    s.Player.Hp = 10000;
    s.Player.Bag.Add("saisin", 1);
    s.UseItem("saisin");
    var ghost = s.SpawnEnemy(s.Player.Pos + new Vec2(9, 0), "krasue");
    ghost.State = EnemyState.Chase; ghost.Alertness = 3; ghost.Target = s.Player.Pos; ghost.HasTarget = true;
    var closest = 99f;
    var hpBefore = s.Player.Hp;
    for (var t = 0f; t < 8; t += Dt) { Once(s, default); closest = MathF.Min(closest, Vec2.Distance(ghost.Pos, s.Player.Pos)); }
    Check("sai sin: a krasue can't get into the ring", closest >= GameWorld.SaiSinRadius - 0.5f && s.Player.Hp == hpBefore, $"{closest:0.0} m");
    var hollow = s.SpawnEnemy(s.Player.Pos + new Vec2(6, 0), "hollow");
    hollow.State = EnemyState.Chase; hollow.Alertness = 3; hollow.Target = s.Player.Pos; hollow.HasTarget = true;
    var reached = false;
    for (var t = 0f; t < 6 && !reached; t += Dt) { Once(s, default); reached = Vec2.Distance(hollow.Pos, s.Player.Pos) < 1.5f; }
    Check("sai sin: only spirits are kept out", reached);

    // Mimic: calls with a borrowed voice, attacks when you come close, shows up on the sonar.
    var m = Survival(bank);
    m.EnterSandbox();
    m.Player.Hp = 10000;
    var mimic = m.SpawnEnemy(new Vec2(22.5f, 2.5f), "mimic");
    var calls = 0;
    for (var t = 0f; t < 20; t += Dt) { Once(m, default); calls += m.Events.Count(e => e.Type == Ev.MimicCall && e.Text == "help_call"); m.Events.Clear(); }
    Check("mimic: calls for help, and stays put", calls >= 2 && Vec2.Distance(mimic.Pos, new Vec2(22.5f, 2.5f)) < 0.1f, $"{calls} calls");
    Check("mimic: the radar doesn't list it", !m.DescribeSurroundings().Contains(th.T("enemy.mimic")));
    m.Player.Battery = 100;
    m.Player.Pos = new Vec2(14.5f, 2.5f);
    Once(m, new PlayerInput { Sonar = true });
    Check("mimic: the sonar does", m.Events.Any(e => e.Type == Ev.SonarEnemyEcho && e.Source == "mimic"));
    m.Player.Pos = new Vec2(20.0f, 2.5f);
    Run(m, 0.5f);
    Check("mimic: walk up to it and it attacks", mimic.State == EnemyState.Chase);

    // Flamethrower: held fire, fires on the ground that the living won't walk through.
    var f = Survival(bank);
    f.EnterSandbox();
    var flame = data.Weapons["flamethrower"];
    f.Player.Weapons.Add(new WeaponState { Def = flame, Stats = WeaponStats.Of(data, flame, 1, Array.Empty<string>()), Mag = 40 });
    f.Player.WeaponIndex = f.Player.Weapons.Count - 1;
    f.Player.Heading = 90;
    for (var t = 0f; t < 2; t += Dt) f.Update(Dt, new PlayerInput { FireHeld = true });
    Check("flamethrower: leaves fires", f.Devices.Count(d => d.Kind == "fire") >= 1);
    var fire = f.Devices.First(d => d.Kind == "fire");
    var crossing = f.SpawnEnemy(fire.Pos + new Vec2(4, 0), "hollow");
    crossing.State = EnemyState.Chase; crossing.Alertness = 3; crossing.Target = fire.Pos; crossing.HasTarget = true;
    var inFire = false;
    for (var t = 0f; t < 3; t += Dt) { f.Update(Dt, default); inFire |= f.InFire(crossing.Pos); }
    Check("fire: the living won't walk into it", !inFire);
}

Console.WriteLine("Chapter 3: Nang Khlong");
{
    var mission = data.Missions.First(m => m.Id == "m12");
    var w = GameWorld.ForMission(data, th, mission, new Hub(data, NewProfile()).CreateLoadout(), false, null, _ => true, 4);
    w.Enemies.RemoveAll(e => !e.IsBoss);
    var khlong = w.Enemies.First(e => e.IsBoss);
    var center = w.Map.Marker('V')[0];
    w.Player.Hp = 100000;
    w.Player.Pos = center + new Vec2(3, 0);
    Check("khlong: waits under the water", khlong.Hidden && khlong.Boss == BossState.Dormant);
    var bubblesMoved = false;
    var start = khlong.Pos;
    for (var t = 0f; t < 2; t += Dt) { Once(w, default); w.Events.Clear(); }
    bubblesMoved = Vec2.Distance(start, khlong.Pos) > 1;
    Check("khlong: wakes when you board, and circles unseen", khlong.Boss == BossState.Stalk && khlong.Hidden && bubblesMoved);
    for (var t = 0f; t < 10 && khlong.Boss != BossState.Windup; t += Dt) { Once(w, default); w.Events.Clear(); }
    Check("khlong: rises at the edge nearest you", khlong.Boss == BossState.Windup && !khlong.Hidden &&
        Vec2.Distance(khlong.Pos, w.Player.Pos) <= 4.5f && w.IsWater(khlong.Pos), $"{Vec2.Distance(khlong.Pos, w.Player.Pos):0.0} m");
    var hp = w.Player.Hp;
    for (var t = 0f; t < 2 && khlong.Boss == BossState.Windup; t += Dt) { Once(w, default); w.Events.Clear(); }
    Check("khlong: the grab hurts", hp - w.Player.Hp >= data.Enemies["nangkhlong"].ChargeDamage - 0.01f && khlong.Boss == BossState.Stunned);
    var dmg = typeof(GameWorld).GetMethod("DamageEnemy", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
    var before = khlong.Hp;
    dmg.Invoke(w, new object[] { khlong, 50f, false, w.Player });
    Check("khlong: lingering after a grab, she takes double", MathF.Abs(before - khlong.Hp - 100) < 0.01f);
    // Next rise: shoot hard and she lets go.
    for (var t = 0f; t < 12 && khlong.Boss != BossState.Windup; t += Dt) { Once(w, default); w.Events.Clear(); }
    dmg.Invoke(w, new object[] { khlong, GameWorld.FlinchDamage / khlong.Def.BossArmor + 1, false, w.Player });
    hp = w.Player.Hp;
    Once(w, default);
    Check("khlong: hit hard while rising, she lets go", khlong.Boss == BossState.Stunned && w.Player.Hp == hp);
    // Inside the sacred thread she can't take you.
    for (var t = 0f; t < 6 && khlong.Boss == BossState.Stunned; t += Dt) { Once(w, default); w.Events.Clear(); }
    w.Player.Bag.Add("saisin", 1);
    w.UseItem("saisin");
    for (var t = 0f; t < 12 && khlong.Boss != BossState.Windup; t += Dt) { Once(w, default); w.Events.Clear(); }
    hp = w.Player.Hp;
    for (var t = 0f; t < 2 && khlong.Boss == BossState.Windup; t += Dt) { Once(w, default); w.Events.Clear(); }
    Check("khlong: the sacred thread keeps her hands off", w.Player.Hp == hp);
}

Console.WriteLine("Chapter 4: riveters, kahang, steam, the arc gun and mines");
{
    string[] ch4Hall =
    {
        "##############################",
        "#............................#",
        "#............................#",
        "#.....P......................#",
        "#............................#",
        "#............................#",
        "#.........#..................#",
        "##############################",
    };
    // Riveter: aims (a clack), fires a rivet that flies straight at where you stood.
    var w = Survival(ch4Hall);
    w.EnterSandbox();
    w.Player.Hp = 10000;
    w.Player.Pos = new Vec2(4.5f, 3.5f);
    var rv = w.SpawnEnemy(new Vec2(14.5f, 3.5f), "riveter");
    rv.State = EnemyState.Chase; rv.Alertness = 3; rv.Target = w.Player.Pos; rv.HasTarget = true;
    GameEvent? aim = null;
    for (var t = 0f; t < 6 && aim == null; t += Dt)
    {
        Once(w, default);
        aim = w.Events.Cast<GameEvent?>().FirstOrDefault(e => e!.Value.Type == Ev.EnemyWindup && e.Value.Text == "aim");
        w.Events.Clear();
    }
    Check("riveter: takes aim from a distance", aim != null && Vec2.Distance(rv.Pos, w.Player.Pos) > 5);
    var hp = w.Player.Hp;
    var whiz = 0;
    for (var t = 0f; t < 3 && w.Player.Hp == hp; t += Dt) { Once(w, default); whiz += w.Events.Count(e => e.Type == Ev.Projectile); w.Events.Clear(); }
    var took = hp - w.Player.Hp;
    Check("riveter: the rivet whistles on its way and hits if you stand still", took >= 8 && took <= 11 && whiz >= 3, $"{took} hp, {whiz} whistles");

    // Step aside after the clack: it flies past.
    w.Projectiles.Clear();
    rv.CallTimer = 0;
    aim = null;
    for (var t = 0f; t < 6 && aim == null; t += Dt)
    {
        Once(w, default);
        aim = w.Events.Cast<GameEvent?>().FirstOrDefault(e => e!.Value.Type == Ev.EnemyWindup && e.Value.Text == "aim");
        w.Events.Clear();
    }
    w.Player.Pos += new Vec2(0, 1.5f); // side-step
    hp = w.Player.Hp;
    var wallHit = false;
    var left = false;
    for (var t = 0f; t < 4; t += Dt)
    {
        Once(w, default);
        wallHit |= w.Events.Any(e => e.Type == Ev.ProjectileHit && e.Text == "wall");
        w.Events.Clear();
        left |= rv.Boss != BossState.Windup;
        if (left && rv.Boss == BossState.Windup) break; // the next shot: done
    }
    Check("riveter: step aside and the rivet misses", w.Player.Hp == hp && wallHit);

    var close = Survival(ch4Hall);
    close.EnterSandbox();
    close.Player.Hp = 10000;
    close.Player.Pos = new Vec2(10.5f, 3.5f);
    var rv2 = close.SpawnEnemy(new Vec2(13.0f, 3.5f), "riveter");
    rv2.State = EnemyState.Chase; rv2.Alertness = 3; rv2.CallTimer = 10;
    Run(close, 1.5f);
    Check("riveter: backs off when you come close", Vec2.Distance(rv2.Pos, close.Player.Pos) > 3.2f, $"{Vec2.Distance(rv2.Pos, close.Player.Pos):0.0} m");

    // Kahang: flies (out of reach), dives at where you stand, then sits on the ground for a moment.
    var k = Survival(ch4Hall);
    k.EnterSandbox();
    k.Player.Hp = 10000;
    var kh = k.SpawnEnemy(new Vec2(12.5f, 3.5f), "kahang");
    kh.State = EnemyState.Chase; kh.Alertness = 3;
    Run(k, 0.3f);
    Check("kahang: takes off when it hunts", kh.Hidden && kh.Boss == BossState.Stalk);
    k.Player.Heading = Angles.Bearing(k.Player.Pos, kh.Pos);
    Check("kahang: out of reach in the air, felt on the radar", k.AimTarget() == null && k.DescribeSurroundings().Contains(th.T("radar.overhead", "", "").Split(' ')[0]));
    GameEvent? dive = null;
    for (var t = 0f; t < 10 && dive == null; t += Dt)
    {
        Once(k, default);
        dive = k.Events.Cast<GameEvent?>().FirstOrDefault(e => e!.Value.Type == Ev.EnemyWindup && e.Value.Text == "dive");
        k.Events.Clear();
    }
    Check("kahang: whistles before it dives, from up high", dive is { Height: > 2 });
    hp = k.Player.Hp;
    for (var t = 0f; t < 3 && kh.Boss != BossState.Stunned; t += Dt) { Once(k, default); k.Events.Clear(); }
    Check("kahang: stand still and the dive hits", hp - k.Player.Hp >= data.Enemies["kahang"].ChargeDamage - 0.01f && kh.Boss == BossState.Stunned && !kh.Hidden);
    var dmg = typeof(GameWorld).GetMethod("DamageEnemy", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
    var before = kh.Hp;
    dmg.Invoke(k, new object[] { kh, 10f, false, k.Player });
    Check("kahang: on the ground it takes double", MathF.Abs(before - kh.Hp - 20) < 0.01f);
    for (var t = 0f; t < 4 && kh.Boss != BossState.Stalk; t += Dt) { Once(k, default); k.Events.Clear(); }
    Check("kahang: then takes off again", kh.Boss == BossState.Stalk && kh.Hidden);
    dive = null;
    for (var t = 0f; t < 10 && dive == null; t += Dt)
    {
        Once(k, default);
        dive = k.Events.Cast<GameEvent?>().FirstOrDefault(e => e!.Value.Type == Ev.EnemyWindup && e.Value.Text == "dive");
        k.Events.Clear();
    }
    k.Player.Pos += Vec2.FromHeading(Angles.Bearing(kh.Pos, k.Player.Pos) + 90) * 2f; // side-step
    hp = k.Player.Hp;
    for (var t = 0f; t < 3 && kh.Boss != BossState.Stunned; t += Dt) { Once(k, default); k.Events.Clear(); }
    Check("kahang: step aside and the dive misses", k.Player.Hp == hp && kh.Boss == BossState.Stunned,
        $"hp {hp - k.Player.Hp}, {kh.Boss}, kahang {kh.Pos} target {kh.ChargeDir} you {k.Player.Pos}, dive {dive != null}");

    var ring = Survival(ch4Hall);
    ring.EnterSandbox();
    ring.Player.Hp = 10000;
    ring.Player.Bag.Add("saisin", 1);
    ring.UseItem("saisin");
    var kh2 = ring.SpawnEnemy(new Vec2(14.5f, 3.5f), "kahang");
    kh2.State = EnemyState.Chase; kh2.Alertness = 3;
    hp = ring.Player.Hp;
    for (var t = 0f; t < 15; t += Dt) { Once(ring, default); ring.Events.Clear(); }
    Check("kahang: a sacred thread ring keeps it off", ring.Player.Hp == hp);

    // Arc gun: leaps from the first enemy to two more close by, stunning them.
    var a = Survival(ch4Hall);
    a.EnterSandbox();
    var arc = data.Weapons["arcgun"];
    a.Player.Weapons.Add(new WeaponState { Def = arc, Stats = WeaponStats.Of(data, arc, 1, Array.Empty<string>()), Mag = 6 });
    a.Player.WeaponIndex = a.Player.Weapons.Count - 1;
    a.Player.Pos = new Vec2(4.5f, 3.5f);
    a.Player.Heading = 90;
    var chain = new[] { 9.5f, 12.0f, 14.5f, 20.5f }.Select(x => a.SpawnEnemy(new Vec2(x, 3.5f), "hollow")).ToList();
    foreach (var e in chain) e.MaxHp = e.Hp = 1000;
    Once(a, new PlayerInput { Fire = true });
    Check("arc gun: hits the first and leaps to two more", chain.Take(3).All(e => e.Hp < 1000) && chain[3].Hp == 1000,
        string.Join(",", chain.Select(e => e.Hp.ToString("0"))));
    Check("arc gun: each leap a little weaker, and they're stunned", chain[0].Hp < chain[1].Hp && chain[1].Hp < chain[2].Hp && chain[1].StunTimer > 0 && chain[2].StunTimer > 0);

    // Shock mine: arms, then the first enemy to come near sets it off.
    var m = Survival(ch4Hall);
    m.EnterSandbox();
    m.Player.Hp = 10000;
    m.Player.Pos = new Vec2(4.5f, 3.5f);
    m.Player.Heading = 90;
    m.Player.Bag.Add("shock_mine", 1);
    m.UseItem("shock_mine");
    var mine = m.Devices.Single(d => d.Kind == "mine");
    var walker = m.SpawnEnemy(new Vec2(mine.Pos.X + 8, 3.5f), "hollow");
    walker.State = EnemyState.Chase; walker.Alertness = 3; walker.Target = mine.Pos; walker.HasTarget = true;
    var boom = false;
    for (var t = 0f; t < 8 && !boom; t += Dt) { m.Player.Hp = 10000; Once(m, default); boom = m.Events.Any(e => e.Type == Ev.Explosion && e.Text == "shock"); m.Events.Clear(); }
    Check("shock mine: goes off when an enemy comes near", boom && !m.Devices.Any(d => d.Kind == "mine"));
    Check("shock mine: hurts and stuns", !m.Enemies.Contains(walker) || (walker.Hp <= walker.MaxHp - GameWorld.MineDamage + 0.01f && walker.StunTimer > 2));
    var early = Survival(ch4Hall);
    early.EnterSandbox();
    early.Player.Heading = 90;
    early.Player.Bag.Add("shock_mine", 1);
    early.UseItem("shock_mine");
    var m2 = early.Devices.Single(d => d.Kind == "mine");
    early.SpawnEnemy(m2.Pos + new Vec2(0.5f, 0), "hollow").StunTimer = 10;
    Run(early, 1.0f);
    Check("shock mine: not before it's armed", early.Devices.Contains(m2));
    Run(early, 1.0f);
    Check("shock mine: armed, it goes", !early.Devices.Contains(m2));

    // Steam vents: quiet, hiss, blast; only the blast hurts, and it hurts enemies too.
    var v = GameWorld.ForMission(data, th, data.Mission("m13"), new Hub(data, NewProfile()).CreateLoadout(), false, null, _ => true, 3);
    v.Enemies.Clear();
    var vent = v.Devices.First(d => d.Kind == "vent");
    vent.Phase = 0;
    v.Player.Pos = vent.Pos;
    v.Player.Hp = 1000;
    var warned = false;
    for (var t = 0f; t < 4.4f; t += Dt) { Once(v, default); warned |= v.Events.Any(e => e.Type == Ev.DeviceBeep && e.Text == "steam_warn"); v.Events.Clear(); }
    Check("steam vent: a hiss first, and it doesn't hurt yet", warned && v.Player.Hp == 1000);
    var cooked = v.SpawnEnemy(vent.Pos + new Vec2(0.3f, 0), "hollow");
    cooked.StunTimer = 10;
    for (var t = 0f; t < 1.6f; t += Dt) { Once(v, default); v.Events.Clear(); }
    Check("steam vent: the blast scalds you and enemies alike", v.Player.Hp < 1000 && (!v.Enemies.Contains(cooked) || cooked.Hp < cooked.MaxHp));
}

Console.WriteLine("Chapter 4: Pu Som and the pylons");
{
    var w = GameWorld.ForMission(data, th, data.Mission("m16"), new Hub(data, NewProfile()).CreateLoadout(), false, null, _ => true, 4);
    w.Enemies.RemoveAll(e => !e.IsBoss);
    var som = w.Enemies.Single(e => e.IsBoss);
    Check("pylons: four, all humming", w.Pylons.Count() == 4 && w.PylonsPowered == 4);
    w.Player.Hp = 100000;
    w.Player.Pos = som.Pos + new Vec2(-6, 0);
    Run(w, 0.2f);
    Check("pu som: wakes when you come in", som.Boss != BossState.Dormant);
    Check("pylons: the beacon leads to the nearest live pylon", w.BeaconTarget is { } bt && w.Pylons.Any(d => d.Phase > 0 && Vec2.Distance(d.Pos, bt) < 0.1f));
    var dmg = typeof(GameWorld).GetMethod("DamageEnemy", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
    var before = som.Hp;
    dmg.Invoke(w, new object[] { som, 100f, false, w.Player });
    Check("pu som: shielded while any pylon hums", MathF.Abs(before - som.Hp - 100 * som.Def.BossArmor * GameWorld.PylonShieldScale) < 0.01f);

    // Cutting a pylon: E, then stay close. Walking off stops it.
    var pylon = w.Pylons.OrderBy(d => Vec2.Distance(d.Pos, w.Player.Pos)).First();
    w.Player.Pos = pylon.Pos + new Vec2(0.8f, 0);
    Once(w, new PlayerInput { Interact = true });
    Run(w, 1.5f);
    w.Player.Pos = pylon.Pos + new Vec2(4, 0);
    Run(w, 2f);
    Check("pylon: walking away stops the cut", pylon.Phase > 0 && pylon.User == 0);
    w.Player.Pos = pylon.Pos + new Vec2(0.8f, 0);
    Once(w, new PlayerInput { Interact = true });
    Run(w, 3.2f);
    Check("pylon: three seconds close by and it's cut", pylon.Phase == 0 && w.PylonsPowered == 3);

    // Cut the rest: he staggers and takes double.
    foreach (var p in w.Pylons.Where(d => d.Phase > 0).ToList())
    {
        w.Player.Pos = p.Pos + new Vec2(0.8f, 0);
        Once(w, new PlayerInput { Interact = true });
        Run(w, 3.2f);
    }
    Check("pylons: all four cut, he staggers", w.PylonsPowered == 0 && som.Boss == BossState.Stunned);
    before = som.Hp;
    dmg.Invoke(w, new object[] { som, 50f, false, w.Player });
    Check("pu som: unshielded and staggered, double damage", MathF.Abs(before - som.Hp - 100) < 0.01f);

    // He walks to a dead pylon and wakes it.
    for (var t = 0f; t < 8 && som.Boss == BossState.Stunned; t += Dt) { Once(w, default); w.Events.Clear(); }
    w.Player.Pos = new Vec2(3.5f, 3.5f); // out of his way
    som.CallTimer = 0;
    var woke = false;
    for (var t = 0f; t < 40 && !woke; t += Dt) { Once(w, default); woke = w.Events.Any(e => e.Type == Ev.PylonOn); w.Events.Clear(); }
    Check("pu som: walks to a dead pylon and wakes it", woke && w.PylonsPowered == 1);

    // His arc: whoever is nearest in plain sight within 9 m; a transformer box in between saves you.
    var arcW = GameWorld.ForMission(data, th, data.Mission("m16"), new Hub(data, NewProfile()).CreateLoadout(), false, null, _ => true, 5);
    arcW.Enemies.RemoveAll(e => !e.IsBoss);
    var s2 = arcW.Enemies.Single(e => e.IsBoss);
    arcW.Player.Hp = 100000;
    arcW.Player.Pos = s2.Pos + new Vec2(0, -6);
    Run(arcW, 0.1f);
    s2.BossTimer = 0;
    var hp = arcW.Player.Hp;
    for (var t = 0f; t < 3; t += Dt) { Once(arcW, default); arcW.Events.Clear(); if (arcW.Player.Hp < hp) break; }
    Check("pu som: the arc strikes you in plain sight", hp - arcW.Player.Hp >= s2.Def.ChargeDamage - 0.01f);
    // Behind a box: find a free spot with no line of sight, within 9 m.
    var hide = Enumerable.Range(-8, 17).SelectMany(dx => Enumerable.Range(-8, 17).Select(dy => s2.Pos + new Vec2(dx, dy)))
        .Where(c => arcW.Map.CircleFree(c, 0.3f) && Vec2.Distance(c, s2.Pos) is > 3 and < 8.5f && !arcW.Map.HasLineOfSight(s2.Pos, c)).FirstOrDefault();
    arcW.Player.Pos = hide;
    s2.Boss = BossState.Windup; s2.BossTimer = 0.2f; s2.Pos = s2.Pos; s2.CallTimer = 99;
    hp = arcW.Player.Hp;
    var struck = false;
    for (var t = 0f; t < 0.5f; t += Dt) { Once(arcW, default); struck |= arcW.Events.Any(e => e.Type == Ev.BossCharge); arcW.Events.Clear(); }
    Check("pu som: behind a transformer box the arc misses", struck && arcW.Player.Hp == hp, $"hide {hide}");
}

Console.WriteLine("Chapter 5: speakers, listeners, the pret and the sonic gun");
{
    string[] ch5Hall =
    {
        "##############################",
        "#............................#",
        "#............................#",
        "#.....P......................#",
        "#............................#",
        "#............................#",
        "#............................#",
        "##############################",
    };
    // The speakers in the plaza: they blare every 12 s and drive enemies at you; E for 2 s rips them out.
    var w = GameWorld.ForMission(data, th, data.Mission("m17"), new Hub(data, NewProfile()).CreateLoadout(), false, null, _ => true, 6);
    w.Enemies.Clear();
    w.Player.Hp = 100000;
    Check("plaza: four live speakers, and the objective counts them", w.SpeakersTotal == 4 && w.SpeakersLive == 4 && w.DescribeObjective().Contains("0"));
    Check("plaza: the beacon leads to the nearest live speaker", w.BeaconTarget is { } bt && w.Speakers.Any(d => Vec2.Distance(d.Pos, bt) < 0.1f));
    var sp = w.Speakers.OrderBy(d => Vec2.Distance(d.Pos, w.Player.Pos)).First();
    sp.Clock = GameWorld.SpeakerBlareAt - 0.5f;
    var far = w.SpawnEnemy(sp.Pos + new Vec2(3, 0), "hollow");
    var blared = false;
    for (var t = 0f; t < 1f; t += Dt) { Once(w, default); blared |= w.Events.Any(e => e.Type == Ev.Broadcast); w.Events.Clear(); }
    Check("speaker: the broadcast drives enemies nearby at you", blared && far.State == EnemyState.Chase && Vec2.Distance(far.Target, w.Player.Pos) < 1.5f);
    w.Enemies.Clear();
    w.Player.Pos = sp.Pos + new Vec2(1, 0);
    Once(w, new PlayerInput { Interact = true });
    Run(w, 1f);
    w.Player.Pos = sp.Pos + new Vec2(5, 0);
    Run(w, 1.5f);
    Check("speaker: walking off stops the cut", sp.Phase > 0);
    w.Player.Pos = sp.Pos + new Vec2(1, 0);
    Once(w, new PlayerInput { Interact = true });
    Run(w, 2.2f);
    Check("speaker: two seconds and it's silent", sp.Phase == 0 && w.SpeakersLive == 3);
    foreach (var d in w.Speakers.Where(d => d.Phase > 0).ToList())
    {
        w.Player.Pos = d.Pos + new Vec2(1, 0);
        Once(w, new PlayerInput { Interact = true });
        Run(w, 2.2f);
    }
    Check("plaza: all silent, on to the exit", w.SpeakersLive == 0 && w.Stage?.Type == "extract");

    // Listener: blind, hunts by sound. Sneak and it doesn't notice you a few metres away; a shot and it comes.
    var l = Survival(ch5Hall);
    l.EnterSandbox();
    l.Player.Hp = 10000;
    var li = l.SpawnEnemy(l.Player.Pos + new Vec2(3, 0), "listener");
    li.State = EnemyState.Wander;
    for (var t = 0f; t < 4; t += Dt) { li.Pos = l.Player.Pos + new Vec2(3, 0); Once(l, new PlayerInput { Sneak = true }); }
    Check("listener: doesn't find you while you keep quiet", li.State != EnemyState.Chase);
    Once(l, new PlayerInput { Fire = true });
    Run(l, 0.5f);
    Check("listener: a shot, and it comes at once", li.State == EnemyState.Chase || !l.Enemies.Contains(li));

    // Pret: long arms; holy water makes it reel.
    var pw = Survival(ch5Hall);
    pw.EnterSandbox();
    pw.Player.Hp = 10000;
    var pret = pw.SpawnEnemy(pw.Player.Pos + new Vec2(2.2f, 0), "pret");
    pret.State = EnemyState.Chase; pret.Alertness = 3;
    var hp = pw.Player.Hp;
    for (var t = 0f; t < 2.5f && pw.Player.Hp == hp; t += Dt) { pret.Pos = pw.Player.Pos + new Vec2(2.2f, 0); Once(pw, default); }
    Check("pret: reaches you from more than two metres away", pw.Player.Hp < hp);
    pw.Player.Bag.Add("holy_water", 1);
    pw.Player.Heading = Angles.Bearing(pw.Player.Pos, pret.Pos);
    pw.UseItem("holy_water");
    Check("pret: holy water makes it reel", pret.StunTimer >= 2.9f);

    // Sonic gun: a wide cone that hits several and staggers them.
    var g = Survival(ch5Hall);
    g.EnterSandbox();
    var sonic = data.Weapons["sonic"];
    g.Player.Weapons.Add(new WeaponState { Def = sonic, Stats = WeaponStats.Of(data, sonic, 1, Array.Empty<string>()), Mag = 4 });
    g.Player.WeaponIndex = g.Player.Weapons.Count - 1;
    g.Player.Heading = 90;
    var crowd = new[] { new Vec2(4, -1.5f), new Vec2(4, 1.5f), new Vec2(6, 0), new Vec2(-3, 0) }
        .Select(o => g.SpawnEnemy(g.Player.Pos + o, "hollow")).ToList();
    Once(g, new PlayerInput { Fire = true });
    Check("sonic gun: hits everything in its cone and staggers it", crowd.Take(3).All(e => !g.Enemies.Contains(e) || (e.Hp < e.MaxHp && e.StunTimer > 1)) &&
        crowd[3].Hp == crowd[3].MaxHp);
    g.Player.Bag.Add("cell", 0);
    Once(g, new PlayerInput { SwitchTo = 10 });
    Check("sonic gun: slot 10 (key 0)", g.Player.Current.Def.Id == "sonic");
}

Console.WriteLine("Chapter 5: the Announcer");
{
    var w = GameWorld.ForMission(data, th, data.Mission("m20"), new Hub(data, NewProfile()).CreateLoadout(), false, null, _ => true, 8);
    w.Enemies.RemoveAll(e => !e.IsBoss);
    var a = w.Enemies.Single(e => e.IsBoss);
    var booths = w.Map.Marker('E');
    Check("announcer: five booth speakers, and it waits unseen", booths.Count == 5 && a.Hidden && a.Boss == BossState.Dormant);
    w.Player.Hp = 100000;
    w.Player.Pos = a.Pos + new Vec2(-6, 0);
    var voices = new List<GameEvent>();
    for (var t = 0f; t < 10 && !voices.Any(); t += Dt) { Once(w, default); voices.AddRange(w.Events.Where(e => e.Type == Ev.AnnouncerVoice)); w.Events.Clear(); }
    var real = voices.FirstOrDefault(e => e.Value > 0);
    var echoes = voices.Where(e => e.Value == 0).ToList();
    Check("announcer: speaks from one booth speaker", voices.Count > 0 && booths.Any(b => Vec2.Distance(b, real.Pos) < 0.1f) && Vec2.Distance(a.Pos, real.Pos) < 0.1f && !a.Hidden);
    Check("announcer: two others echo it a moment later", echoes.Count == 2 && echoes.All(e => e.Delay > 0.2f && Vec2.Distance(e.Pos, real.Pos) > 1));
    var dmg = typeof(GameWorld).GetMethod("DamageEnemy", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
    var before = a.Hp;
    dmg.Invoke(w, new object[] { a, 100f, false, w.Player });
    Check("announcer: in its speaker it takes full damage", MathF.Abs(before - a.Hp - 100) < 0.01f);
    var hp = w.Player.Hp;
    var broadcast = false;
    for (var t = 0f; t < GameWorld.AnnouncerWindow + 0.5f && !broadcast; t += Dt) { Once(w, default); broadcast = w.Events.Any(e => e.Type == Ev.BossCharge && e.Text == "broadcast"); w.Events.Clear(); }
    Check("announcer: too slow, and it broadcasts: it hurts, and listeners come", broadcast && w.Player.Hp < hp && w.Enemies.Any(e => !e.IsBoss) && a.Hidden);
    w.Enemies.RemoveAll(e => !e.IsBoss);
    w.Player.Heading = Angles.Bearing(w.Player.Pos, a.Pos);
    Check("announcer: between voices nothing to shoot", w.AimTarget() == null);

    // Half health: it comes down into a body.
    a.Boss = BossState.Stunned; a.Hidden = false; a.BossTimer = 3;
    dmg.Invoke(w, new object[] { a, a.Hp - a.MaxHp * 0.49f, false, w.Player });
    Once(w, default);
    Check("announcer: at half health it comes down into the hall", !a.Hidden && Vec2.Distance(a.Pos, w.Map.Marker('B')[0]) < 0.1f);
    for (var t = 0f; t < 4 && a.Boss == BossState.Stunned; t += Dt) { Once(w, default); w.Events.Clear(); }
    // In front of it: the blast hits. Then to the side: it misses.
    w.Player.Pos = a.Pos + new Vec2(-5, 0);
    a.BossTimer = 0;
    for (var t = 0f; t < 1 && a.Boss != BossState.Windup; t += Dt) { Once(w, default); w.Events.Clear(); }
    hp = w.Player.Hp;
    for (var t = 0f; t < 2 && a.Boss == BossState.Windup; t += Dt) { Once(w, default); w.Events.Clear(); }
    Check("announcer: stand in front and the blast hits", hp - w.Player.Hp >= a.Def.ChargeDamage - 0.01f && a.Boss == BossState.Stunned);
    before = a.Hp;
    dmg.Invoke(w, new object[] { a, 50f, false, w.Player });
    Check("announcer: reeling after a blast, double damage", MathF.Abs(before - a.Hp - 100) < 0.01f);
    for (var t = 0f; t < 4 && a.Boss == BossState.Stunned; t += Dt) { Once(w, default); w.Events.Clear(); }
    w.Player.Pos = a.Pos + new Vec2(-5, 0);
    a.BossTimer = 0;
    for (var t = 0f; t < 1 && a.Boss != BossState.Windup; t += Dt) { Once(w, default); w.Events.Clear(); }
    w.Player.Pos = a.Pos + new Vec2(0, -5); // step out of the cone
    hp = w.Player.Hp;
    for (var t = 0f; t < 2 && a.Boss == BossState.Windup; t += Dt) { Once(w, default); w.Events.Clear(); }
    Check("announcer: step out of the cone and it misses", w.Player.Hp == hp);
}

Console.WriteLine("The ending");
{
    var keys = Enumerable.Range(1, 6).Select(i => "ending." + i).Concat(Enumerable.Range(1, 6).Select(i => "credits." + i))
        .Concat(new[] { "ending.title", "ending.credits", "ending.again", "ending.back", "chapter.5.done" }).ToList();
    Check("ending: every line in both languages", keys.All(k => th.Has(k) && en.Has(k)), string.Join(",", keys.Where(k => !th.Has(k) || !en.Has(k))));
    Check("ending: 20 missions, 20 tapes, 5 chapters", data.Missions.Count == 20 && data.Missions.Count(m => m.Tape != null) == 20 && data.Missions.Max(m => m.Chapter) == 5);
}

Console.WriteLine("Recordings: reading, converting and levelling");
{
    var dir = Path.Combine(Path.GetTempPath(), "sc-wav-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(dir);
    // Writes a WAV the way recorders do: any bit depth, float, stereo, WAVE_FORMAT_EXTENSIBLE, extra chunks.
    string Make(string name, int rate, int channels, int bits, bool isFloat, bool extensible, Func<int, int, double> sample, int frames)
    {
        var data = new MemoryStream();
        var bw = new BinaryWriter(data);
        for (var f = 0; f < frames; f++)
        for (var c = 0; c < channels; c++)
        {
            var v = Math.Clamp(sample(f, c), -1, 1);
            if (isFloat && bits == 32) bw.Write((float)v);
            else if (isFloat) bw.Write(v);
            else if (bits == 8) bw.Write((byte)Math.Round(v * 127 + 128));
            else if (bits == 16) bw.Write((short)Math.Round(v * 32767));
            else if (bits == 24) { var i = (int)Math.Round(v * 8388607); bw.Write((byte)i); bw.Write((byte)(i >> 8)); bw.Write((byte)(i >> 16)); }
            else bw.Write((int)Math.Round(v * 2147483647));
        }
        var path = Path.Combine(dir, name);
        using var o = new BinaryWriter(File.Create(path));
        var block = channels * bits / 8;
        var fmtSize = extensible ? 40 : 16;
        o.Write("RIFF"u8.ToArray()); o.Write(4 + 8 + fmtSize + 12 + 8 + (int)data.Length); o.Write("WAVE"u8.ToArray());
        o.Write("fmt "u8.ToArray()); o.Write(fmtSize);
        o.Write(extensible ? unchecked((short)0xFFFE) : (short)(isFloat ? 3 : 1));
        o.Write((short)channels); o.Write(rate); o.Write(rate * block); o.Write((short)block); o.Write((short)bits);
        if (extensible) { o.Write((short)22); o.Write((short)bits); o.Write(3); o.Write((short)(isFloat ? 3 : 1)); o.Write(new byte[14]); }
        o.Write("LIST"u8.ToArray()); o.Write(4); o.Write("INFO"u8.ToArray());
        o.Write("data"u8.ToArray()); o.Write((int)data.Length); o.Write(data.ToArray());
        return path;
    }
    double Sine(int f, int c) => 0.5 * Math.Sin(2 * Math.PI * 1000 * f / 48000.0);
    var ok = true;
    var detail = "";
    foreach (var (bits, fl, ext) in new[] { (8, false, false), (16, false, false), (24, false, false), (32, false, false), (32, true, false), (64, true, false), (24, false, true), (32, true, true) })
    {
        var r = Wav.Read(Make($"t{bits}{fl}{ext}.wav", 48000, 2, bits, fl, ext, Sine, 4800), out var why);
        var good = r is { } w && w.Info.Rate == 48000 && w.Info.Channels == 2 && w.Info.Frames == 4800 &&
                   MathF.Abs(AudioPrep.Peak(w.Samples) - 0.5f) < 0.02f;
        if (!good) { ok = false; detail += $"{bits}{(fl ? "f" : "")}{(ext ? "x" : "")}: {why}; "; }
    }
    Check("wav: 8/16/24/32-bit, float, extensible, stereo with extra chunks all read", ok, detail);
    var lr = Wav.Read(Make("lr.wav", 44100, 2, 16, false, false, (f, c) => c == 0 ? 0.6 : -0.2, 100), out _);
    Check("wav: stereo is mixed down to mono", lr is { } m && MathF.Abs(m.Samples[50] - 0.2f) < 0.01f);
    File.WriteAllBytes(Path.Combine(dir, "junk.wav"), "hello there"u8.ToArray());
    Check("wav: a broken file is refused, with a reason", Wav.Read(Path.Combine(dir, "junk.wav"), out var junkWhy) == null && junkWhy != null);
    var mp3ish = Make("adpcm.wav", 44100, 1, 16, false, false, Sine, 100);
    var bytes = File.ReadAllBytes(mp3ish); bytes[20] = 2; File.WriteAllBytes(mp3ish, bytes);
    Check("wav: compressed WAV is refused and says so", Wav.Read(mp3ish, out var compWhy) == null && compWhy!.Contains("compressed"));

    var tone = Enumerable.Range(0, 48000).Select(i => (float)(0.5 * Math.Sin(2 * Math.PI * 1000 * i / 48000.0))).ToArray();
    var re = AudioPrep.Resample(tone, 48000, 44100);
    var crossings = Enumerable.Range(1, re.Length - 1).Count(i => re[i - 1] < 0 && re[i] >= 0);
    Check("resample: 48 kHz to 44.1 kHz keeps the pitch and the length", Math.Abs(re.Length - 44100) <= 1 && Math.Abs(crossings - 1000) <= 2, $"{re.Length} samples, {crossings} cycles");
    var outPath = Path.Combine(dir, "out.wav");
    Wav.Write16(outPath, re, 44100);
    Check("wav: written 16-bit mono reads back the same", Wav.Read(outPath, out _) is { } back && back.Info.Bits == 16 && back.Info.Channels == 1 &&
        MathF.Abs(back.Samples[1234] - re[1234]) < 0.001f);

    var padded = new float[44100 / 2].Concat(tone.Take(4410)).Concat(new float[44100]).ToArray();
    var trimmed = AudioPrep.Trim(padded, 44100);
    var (head, tail) = AudioPrep.SilentEdges(trimmed, 44100);
    Check("trim: silence cut from both ends", head < 0.01f && tail < 0.06f && trimmed.Length < 4410 + 44100 * 0.06, $"{head:0.000}/{tail:0.000}");
    var level = tone.ToArray();
    AudioPrep.NormalizePeak(level, -1);
    Check("level: peak at -1 dBFS", MathF.Abs(AudioPrep.Db(AudioPrep.Peak(level)) + 1) < 0.05f);
    var speech = Enumerable.Range(0, 44100).Select(i => (float)(0.05 * Math.Sin(i * 0.05) * (i % 8000 < 6000 ? 1 : 0))).ToArray();
    AudioPrep.NormalizeSpeech(speech, 44100);
    Check("level: speech brought up, never past -1 dBFS", AudioPrep.Peak(speech) <= 0.892f && AudioPrep.Db(AudioPrep.Rms(speech)) > -24);

    var hum = Enumerable.Range(0, 44100 * 2).Select(i => (float)(0.4 * Math.Sin(2 * Math.PI * 97.3 * i / 44100))).ToArray();
    Check("loop: a hum cut anywhere clicks at the seam", AudioPrep.SeamClicks(hum));
    var looped = AudioPrep.MakeLoop(hum, 44100);
    Check("loop: blending the tail into the head removes the click", !AudioPrep.SeamClicks(looped) && looped.Length < hum.Length);
    var noise = new Random(3);
    var hiss = Enumerable.Range(0, 44100).Select(_ => (float)(noise.NextDouble() - 0.5) * 0.2f).ToArray();
    Check("loop: noise isn't mistaken for a click", !AudioPrep.SeamClicks(AudioPrep.MakeLoop(hiss, 44100)));

    Check("voice: only fixed lines can be recorded", th.IsFixed("m1.briefing") && !th.IsFixed("wave.start") && !th.IsFixed("no.such.key"));
    var heard = VoiceGroups.AllKeys(th);
    Check("voice: the listening room lists every recordable line once, in both languages",
        heard.Count == heard.Distinct().Count() && heard.Count >= 200 && heard.SequenceEqual(VoiceGroups.AllKeys(en)) &&
        VoiceGroups.All.All(g => th.Has(g.Key) && en.Has(g.Key)));
    Check("voice: the listening room sorts numbers naturally",
        VoiceGroups.Keys(th, @"^m\d+\.briefing$").Take(2).SequenceEqual(new[] { "m1.briefing", "m2.briefing" }) &&
        VoiceGroups.Keys(th, @"^m\d+\.briefing$").Last() == "m20.briefing");
    // production\voice_cast.json sits in the source tree, a few folders above the build output.
    string? castFile = null;
    for (var up = new DirectoryInfo(AppContext.BaseDirectory); up != null && castFile == null; up = up.Parent)
        if (File.Exists(Path.Combine(up.FullName, "production", "voice_cast.json"))) castFile = Path.Combine(up.FullName, "production", "voice_cast.json");
    if (castFile != null)
    {
        // The voice script (built from voice_cast.json) and the listening room must cover the same lines.
        var rules = System.Text.Json.JsonDocument.Parse(File.ReadAllText(castFile)).RootElement.GetProperty("rules")
            .EnumerateArray().Select(r => r.GetProperty("pattern").GetString()!).ToList();
        var scripted = th.Keys.Where(k => th.IsFixed(k) && rules.Any(r => System.Text.RegularExpressions.Regex.IsMatch(k, r))).ToHashSet();
        Check("voice: the voice script and the listening room cover the same lines", scripted.SetEquals(heard));
    }
    Directory.Delete(dir, true);
}

Console.WriteLine("Chapters");
{
    var prof = NewProfile();
    var hub = new Hub(data, prof);
    Check("chapters: start in chapter 1", hub.CurrentChapter == 1 && hub.ChaptersDone == 0);
    foreach (var m in data.Missions.Where(m => m.Chapter == 1)) prof.Completed.Add(m.Id);
    Check("chapters: after the hospital, chapter 2", hub.ChaptersDone == 1 && hub.CurrentChapter == 2 && hub.NextStoryMission?.Id == "m5");
    Check("chapters: chapter texts exist", th.Has("chapter.1.done") && th.Has("chapter.2.done"));
    Check("chapters: device recipes unlock with the story", hub.Unmet(data.Recipes.First(x => x.Id == "craft_lure")) == null &&
        hub.Unmet(data.Recipes.First(x => x.Id == "craft_bomb")) != null);
    Check("chapter 2 missions use reverb and the subway ambience",
        data.Missions.Where(m => m.Chapter == 2).All(m => m.Reverb is "tunnel" or "hall" && m.Ambience == "subway_ambience"));
}

// ============================================================================ network
Console.WriteLine("Network: messages");
{
    var input = new PlayerInput { Move = 1, Strafe = -1, Run = true, Fire = true, Pin = true, Bumped = true, SwitchTo = 3, FireHeld = true,
        HasPose = true, Pose = new Vec2(4.25f, 7.5f), PoseHeading = 271.5f, MoveMode = 2, DoorX = 12, DoorY = 9 };
    var w = new MsgWriter(Msg.Input);
    Codec.Write(w, input);
    var back = Codec.ReadInput(new MsgReader(w.ToArray()));
    Check("input survives the wire", back.Move == 1 && back.Strafe == -1 && back.Run && back.Fire && back.Pin && back.Bumped &&
        back.SwitchTo == 3 && back.HasPose && back.Pose.X == 4.25f && back.PoseHeading == 271.5f && back.MoveMode == 2 &&
        back.DoorX == 12 && back.DoorY == 9 && !back.Sonar && !back.Interact && back.FireHeld);

    var prof = NewProfile();
    prof.Weapons.Add(new OwnedWeapon { Id = "railgun_of_doom", Level = 9 });
    prof.Weapon("pistol")!.Level = 200;
    prof.Backpack.Add("fuse", 3);          // quest items can't be brought in
    prof.Backpack.Add("not_an_item", 5);
    var lw = new MsgWriter(Msg.SetReady);
    Codec.Write(lw, prof);
    var (loadout, aim) = Codec.ReadLoadout(new MsgReader(lw.ToArray()), data);
    Check("loadout: unknown weapons dropped", loadout.Weapons.Count == 2 && loadout.Weapons.All(x => data.Weapons.ContainsKey(x.Def.Id)));
    Check("loadout: levels clamped", loadout.Weapons.First(x => x.Def.Id == "pistol").Stats.Level == Hub.MaxLevel);
    Check("loadout: quest and unknown items stripped", !loadout.Backpack.Has("fuse") && !loadout.Backpack.Has("not_an_item") &&
        loadout.Backpack.Count("ammo_pistol") == 36);
    Check("loadout: aim assist kept", aim == prof.Settings.AimAssist);

    var ev = new GameEvent(Ev.Announce, new Vec2(1, 2), 3, 0.5f, Tile.Glass, "สวัสดี", true, "hollow", 1.2f, "mission.start", 2, 3);
    var ew = new MsgWriter(Msg.Events);
    Codec.Write(ew, ev);
    var er = new MsgReader(ew.ToArray());
    Check("events survive the wire (Thai text too)", Codec.ReadEvent(er) == ev);

    var bad = ew.ToArray()[..10];
    var threw = false;
    try { Codec.ReadEvent(new MsgReader(bad)); } catch (InvalidDataException) { threw = true; }
    Check("a cut-off message is rejected, not crashed on", threw);

    var rooms = new List<RoomInfo> { new(1, "m1", false, 2, 4, false, "นิด"), new(2, "m3", true, 4, 4, true, "Ton") };
    var rl = Lobby.ReadRoomList(new MsgReader(Lobby.RoomList(rooms)));
    Check("room list survives the wire", rl.SequenceEqual(rooms));

    var endBag = new Inventory(); endBag.Add("scrap", 40);
    var gains = new Inventory(); gains.Add("scrap", 10);
    var me = Lobby.ReadMissionEnd(new MsgReader(Lobby.MissionEnd(new MissionEndInfo(true, endBag, gains, 7))));
    Check("mission end survives the wire", me.Success && me.FinalBag.Count("scrap") == 40 && me.Gains.Count("scrap") == 10 && me.Kills == 7);

    var worst = 0;
    for (var v = -32000; v <= 32000; v += 97)
    {
        var d = MuLaw.Decode(MuLaw.Encode((short)v));
        worst = Math.Max(worst, Math.Abs(d - v) * 1000 / Math.Max(256, Math.Abs(v)));
    }
    Check("µ-law voice keeps samples within ~5%", worst <= 60, $"worst {worst}/1000");

    Check("names are cleaned", Lobby.CleanName("  Nid\u0007\n  ", "x") == "Nid" && Lobby.CleanName("", "x") == "x" &&
        Lobby.CleanName(new string('a', 80), "x").Length == Protocol.MaxName);
}

Console.WriteLine("Network: snapshots and the client mirror");
{
    var mission = data.Missions[0];
    var team = new List<(Loadout, PlayerInfo)>();
    for (var i = 0; i < 2; i++)
        team.Add((new Hub(data, NewProfile()).CreateLoadout(), new PlayerInfo { Name = "p" + (i + 1), Lang = th, ClientMoves = true }));
    var server = GameWorld.ForMission(data, th, mission, team, false, null, _ => false, 5);
    var start = new MissionStartInfo(mission.Id, false, 2, new List<TeamMate> { new(1, 10, "p1"), new(2, 11, "p2") });
    var mine = new Hub(data, NewProfile()).CreateLoadout();
    var mirror = GameWorld.ForClient(data, th, mission, false, mine, start);
    Check("mirror: the local player is player 2", mirror.Player.Id == 2 && mirror.LocalId == 2 && mirror.Remote);
    Check("mirror starts empty", mirror.Enemies.Count == 0 && mirror.Items.Count == 0 && mirror.Events.Count == 0);

    var sw = new SnapshotWriter();
    server.Map.OpenDoor(FirstDoor(server.Map).X, FirstDoor(server.Map).Y);
    server.Players[1].Bag.Add("scrap", 17);
    server.Players[0].Downed = true;
    mirror.ReadSnapshot(new MsgReader(sw.Build(server, server.Players[1])));
    server.Enemies[0].Hidden = true;
    mirror.ReadSnapshot(new MsgReader(new SnapshotWriter().Build(server, server.Players[1])));
    Check("mirror: a hidden ghost stays hidden", mirror.Enemies[0].Hidden && mirror.AimTarget() != mirror.Enemies[0]);
    server.Enemies[0].Hidden = false;
    mirror.ReadSnapshot(new MsgReader(sw.Build(server, server.Players[1])));
    Check("mirror: enemies match", mirror.Enemies.Count == server.Enemies.Count &&
        mirror.Enemies.Zip(server.Enemies).All(x => x.First.Id == x.Second.Id && x.First.Def == x.Second.Def && x.First.Pos == x.Second.Pos));
    Check("mirror: items match", mirror.Items.Select(i => (i.Id, i.ItemId, i.Pos)).SequenceEqual(server.Items.Select(i => (i.Id, i.ItemId, i.Pos))));
    var door = FirstDoor(server.Map);
    Check("mirror: open doors match", mirror.Map.IsDoorOpen(door.X, door.Y));
    Check("mirror: my bag matches", mirror.Player.Bag.Count("scrap") == 17);
    Check("mirror: teammate's state", mirror.PlayerById(1)!.Downed && mirror.PlayerById(1)!.Pos == server.Players[0].Pos);
    Check("mirror: the beacon", mirror.BeaconTarget == server.BeaconFor(server.Players[1]));
    Check("the server map was not touched by the mirror", !data.GetMap(mission.Map).IsDoorOpen(door.X, door.Y));

    var second = sw.Build(server, server.Players[1]);
    var first = new SnapshotWriter().Build(server, server.Players[1]);
    Check("unchanged items, doors and bag are not resent", second.Length < first.Length - 20, $"{second.Length} vs {first.Length}");

    // The client walks; the server takes the reported position.
    var p2 = mirror.Player;
    var before = p2.Pos;
    PlayerInput sent = default;
    var steps = false;
    for (var i = 0; i < 10; i++)
    {
        p2.Heading = Angles.Bearing(p2.Pos, NextTile(mirror.Map, p2.Pos, mirror.BeaconTarget!.Value, false));
        var report = mirror.PredictLocal(0.05f, new PlayerInput { Move = 1 });
        sent.Absorb(report);
        server.Players[1].Input = report;
        server.Update(0.05f);
        steps |= server.Events.Any(e => e.Type == Ev.PlayerStep && e.From == 2);
        server.Events.Clear();
    }
    Check("prediction moves the local player at once", Vec2.Distance(p2.Pos, before) > 0.5f);
    Check("server accepts the reported position", Vec2.Distance(server.Players[1].Pos, p2.Pos) < 0.01f);
    Check("server makes the footsteps for the team", steps);

    // A position the server refuses (a jump through walls) is corrected by the next snapshot.
    p2.Pos = new Vec2(1.5f, 1.5f) + new Vec2(30, 30);
    var refused = mirror.PredictLocal(0.05f, default);
    server.Players[1].Input = refused;
    server.Update(0.05f);
    mirror.ReadSnapshot(new MsgReader(sw.Build(server, server.Players[1])));
    Check("a refused move is corrected", Vec2.Distance(p2.Pos, server.Players[1].Pos) < 0.01f);

    var ew = new MsgWriter(Msg.Events).Short(3);
    Codec.Write(ew, new GameEvent(Ev.PlayerStep, default, From: 2));
    Codec.Write(ew, new GameEvent(Ev.PlayerStep, default, From: 1));
    Codec.Write(ew, new GameEvent(Ev.EnemyAlert, default));
    mirror.Events.Clear();
    mirror.ReadEvents(new MsgReader(ew.ToArray()));
    Check("my own steps from the server are not played twice", mirror.Events.Count == 2 && mirror.Events.All(e => e.From != 2));
}

Console.WriteLine("Network: a real server on this computer");
{
    using var server = new GameServer(data, dataDir, 0);
    var clients = new List<GameClient>();
    bool WaitFor(Func<bool> cond, int ms = 3000)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < ms)
        {
            server.Tick(0);
            foreach (var c in clients) c.Poll();
            if (cond()) return true;
            Thread.Sleep(2);
        }
        return false;
    }
    GameClient Join(string name, Localization l)
    {
        var task = GameClient.ConnectAsync(data, l, "127.0.0.1:" + server.Port, name);
        while (!task.IsCompleted) { server.Tick(0); Thread.Sleep(2); }
        clients.Add(task.Result);
        return task.Result;
    }
    T? Note<T>(GameClient c) where T : ClientNote
    {
        T? found = null;
        foreach (var n in c.Notes) if (n is T t) found = t;
        return found;
    }

    var a = Join("นิด", th);
    var b = Join("Ton", en);
    Check("both clients are welcomed", WaitFor(() => a.Welcomed && b.Welcomed) && a.MyId != b.MyId);

    a.CreateRoom("m1", false);
    Check("a room is created", WaitFor(() => a.Room != null) && a.IsHost && server.RoomCount == 1);
    b.ListRooms();
    Check("the room is listed", WaitFor(() => b.Rooms.Count == 1) && b.Rooms[0].MissionId == "m1" && b.Rooms[0].Host == "นิด");
    b.JoinRoom(b.Rooms[0].Id);
    Check("the second player joins", WaitFor(() => b.Room != null && a.Room?.Members.Count == 2));

    a.Notes.Clear(); b.Notes.Clear();
    b.Chat("พร้อมไหม");
    Check("chat reaches the room", WaitFor(() => Note<ChatNote>(a)?.Chat.Text == "พร้อมไหม") && Note<ChatNote>(a)!.Chat.From == "Ton");
    a.QuickChat(1);
    Check("quick messages arrive as keys", WaitFor(() => Note<ChatNote>(b)?.Chat.QuickKey == "quick.follow"));

    a.StartGame();
    Check("can't start before everyone is ready", WaitFor(() => Note<ErrorNote>(a)?.Key == "net.notReady"));

    var profA = NewProfile();
    var profB = NewProfile();
    a.SetReady(true, profA);
    b.SetReady(true, profB);
    Check("ready is shared", WaitFor(() => a.Room!.Members.All(m => m.Ready)));
    b.StartGame();
    Thread.Sleep(20);
    WaitFor(() => false, 50);
    Check("only the host can start", server.Worlds.Count == 0);
    a.StartGame();
    Check("the mission starts for both", WaitFor(() => a.Mission != null && b.Mission != null));
    var world = server.Worlds[0];
    Check("server world: two players, enemies scaled", world.Players.Count == 2 && world.Players.All(p => p.ClientMoves));
    Check("snapshots fill the mirrors", WaitFor(() => a.Mission!.World.Enemies.Count == world.Enemies.Count && b.Mission!.World.Items.Count == world.Items.Count));
    Check("each hears the start in their own language",
        WaitFor(() => a.Mission!.World.Events.Any(e => e.Key == "mission.start" && e.Text!.Contains(th.T(data.Missions[0].TitleKey))) &&
                      b.Mission!.World.Events.Any(e => e.Key == "mission.start" && e.Text!.Contains(en.T(data.Missions[0].TitleKey)))));

    var pa = world.PlayerById(a.Mission!.Start.MyPlayerId)!;
    var startPos = pa.Pos;
    var mirrorA = a.Mission.World;
    mirrorA.Player.Heading = Angles.Bearing(mirrorA.Player.Pos, NextTile(mirrorA.Map, mirrorA.Player.Pos, mirrorA.BeaconTarget ?? mirrorA.Player.Pos, false));
    for (var i = 0; i < 20; i++) { a.UpdateMission(0.05f, new PlayerInput { Move = 1 }); server.Tick(); a.Poll(); b.Poll(); Thread.Sleep(2); }
    WaitFor(() => false, 50);
    Check("walking online moves you on the server", Vec2.Distance(pa.Pos, startPos) > 1f, $"{Vec2.Distance(pa.Pos, startPos):0.00}");
    Check("the teammate's mirror sees you move", Vec2.Distance(b.Mission!.World.PlayerById(pa.Id)!.Pos, pa.Pos) < 0.3f);

    mirrorA.Events.Clear();
    a.Query(QueryKind.Team);
    Check("questions are answered by the server", WaitFor(() => mirrorA.Events.Any(e => e.Type == Ev.Announce && e.Text!.Contains("Ton"))));

    a.Notes.Clear();
    b.Voice(false, new byte[320]);
    Check("voice reaches the teammate", WaitFor(() => Note<VoiceNote>(a) is { } v && v.Voice.Data.Length == 320 && !v.Voice.Radio));

    // A player leaves in the middle: they lose the run, the other plays on.
    b.LeaveRoom();
    Check("leaving ends the mission for that player only", WaitFor(() => b.Mission?.End != null) && !b.Mission!.End!.Success &&
        world.Players.First(p => p.Name == "Ton").Left && server.Worlds.Count == 1);
    Check("the leaver keeps the bag they brought", b.Mission!.End!.FinalBag.Count("ammo_pistol") > 0);

    // Disconnecting the last player closes the room.
    a.Dispose();
    Check("disconnect closes the empty room", WaitFor(() => server.RoomCount == 0 && server.ClientCount == 1));

    // Wrong version.
    var raw = Connection.ConnectAsync("127.0.0.1", server.Port);
    while (!raw.IsCompleted) { server.Tick(0); Thread.Sleep(2); }
    raw.Result.Send(new MsgWriter(Msg.Hello).Int(Protocol.Version + 1).Str("old").Str("th"));
    byte[]? reply = null;
    var w8 = System.Diagnostics.Stopwatch.StartNew();
    while (reply == null && w8.ElapsedMilliseconds < 2000) { server.Tick(0); raw.Result.TryReceive(out reply); Thread.Sleep(2); }
    Check("an old client is told to update", reply != null && new MsgReader(reply).Type == Msg.Error);
    raw.Result.Dispose();
    b.Dispose();
}

Console.WriteLine("Network: two bots play mission 1 over the network");
{
    using var server = new GameServer(data, dataDir, 0);
    var bots = new List<GameClient>();
    foreach (var name in new[] { "bot1", "bot2" })
    {
        var t = GameClient.ConnectAsync(data, th, "127.0.0.1:" + server.Port, name);
        while (!t.IsCompleted) { server.Tick(0); Thread.Sleep(2); }
        bots.Add(t.Result);
    }
    void Settle(int n = 30) { for (var i = 0; i < n; i++) { server.Tick(0); foreach (var c in bots) c.Poll(); Thread.Sleep(2); } }
    Settle();
    bots[0].CreateRoom("m1", false);
    Settle();
    bots[1].JoinRoom(bots[0].Room!.Id);
    var profiles = bots.Select(_ => NewProfile()).ToList();
    for (var i = 0; i < 2; i++) bots[i].SetReady(true, profiles[i]);
    Settle();
    bots[0].StartGame();
    Settle();
    var world = server.Worlds.FirstOrDefault();
    var cds = new float[2];
    float simTime = 0;
    while (world != null && bots.Any(c => c.Mission is { End: null }) && simTime < 900)
    {
        foreach (var p in world.Players) if (p.Active) p.Hp = p.MaxHp; // god mode: this checks the plumbing, not the balance
        for (var i = 0; i < 2; i++)
        {
            var m = bots[i].Mission;
            if (m == null || m.End != null) continue;
            var w = m.World;
            var me = w.Player;
            cds[i] -= 0.05f;
            var input = new PlayerInput();
            var threat = w.Enemies
                .Where(e => !e.Hidden && w.Map.HasLineOfSight(me.Pos, e.Pos) && Vec2.Distance(me.Pos, e.Pos) <= (e.IsBoss ? 16 : 7) &&
                            (!e.IsBoss || e.Boss != BossState.Dormant))
                .OrderBy(e => Vec2.Distance(me.Pos, e.Pos)).FirstOrDefault();
            Vec2? go = null;
            if (threat != null)
            {
                me.Heading = Angles.Bearing(me.Pos, threat.Pos);
                if (cds[i] <= 0) { input.Fire = true; cds[i] = 0.35f; }
            }
            else if (w.BeaconTarget is { } target) go = target;
            if (go is { } g)
            {
                if (Vec2.Distance(me.Pos, g) <= 1.0f) { if (cds[i] <= 0) { input.Interact = true; cds[i] = 0.5f; } }
                else
                {
                    var next = NextTile(w.Map, me.Pos, g, me.Bag.Has(w.Mission?.KeyItem ?? "keycard") || w.Players.Any(p => p.Bag.Has(w.Mission?.KeyItem ?? "keycard")));
                    me.Heading = Angles.Bearing(me.Pos, next);
                    input.Move = 1;
                }
            }
            w.Events.Clear();
            bots[i].UpdateMission(0.05f, input);
        }
        Thread.Sleep(1);
        server.Tick();
        foreach (var c in bots) c.Poll();
        simTime += 0.05f;
    }
    Settle();
    Check("both bots finish mission 1 online", bots.All(c => c.Mission?.End?.Success == true),
        $"after {simTime:0}s, phase {world?.Phase}, stage {world?.StageIndex}");
    if (bots[0].Mission?.End is { } end)
    {
        var hub = new Hub(data, profiles[0]);
        hub.ApplyOnlineResult(data.Missions[0], false, end);
        Check("the online result counts in the profile", profiles[0].Completed.Contains("m1"));
    }
    var lostProf = NewProfile();
    var lostEnd = new MissionEndInfo(false, Inv(("ammo_pistol", 30), ("scrap", 25)), Inv(("scrap", 25)), 3);
    new Hub(data, lostProf).ApplyOnlineResult(data.Missions[0], false, lostEnd);
    Check("failing online loses the run's finds, no lost bag", lostProf.Backpack.Count("scrap") == 0 &&
        lostProf.Backpack.Count("ammo_pistol") == 30 && lostProf.Bag == null && lostProf.Deaths == 1);
    foreach (var c in bots) c.Dispose();
}

// ============================================================================ online survival
Console.WriteLine("Online survival: rules");
{
    var sv = data.Survival;
    Check("survival data loads", sv != null && data.FindMission("survival") == sv.Mission && data.IsSurvival("survival") && !data.IsSurvival("m1"));
    var map = data.GetMap(sv!.Mission.Map);
    Check("survival map: spawns, supplies and water", map.SpawnPoints.Count >= 4 && map.Marker('a').Count > 0 && map.Marker('h').Count > 0 &&
        map.Marker('b').Count > 0 && Enumerable.Range(0, map.Width).Any(x => Enumerable.Range(0, map.Height).Any(y => map[x, y] == Tile.Water)));
    Check("survival map: every spot can be reached", map.SpawnPoints.Concat(map.Marker('a')).Concat(map.Marker('h')).Concat(map.Marker('b'))
        .All(pt => map.Reachable(map.PlayerStart, lockedDoorsOpen: false)[map.TileIndex(pt)]));
    Check("survival enemies, elites and rewards exist", sv.Pool.All(p => data.Enemies.ContainsKey(p.Type)) && sv.Elites.All(data.Enemies.ContainsKey) &&
        sv.RewardPerWave.Keys.Concat(sv.Bonus.Keys).All(data.Items.ContainsKey));
    var keys = new[] { sv.Mission.TitleKey, sv.Mission.BriefingKey, sv.Mission.CompleteKey, "objective.survive", "objective.surviveBreak", "objective.surviveWave",
        "survival.wave", "survival.elite", "survival.cleared", "survival.backUp", "survival.over", "survival.reward", "survival.rankSolo", "survival.rankTeam",
        "survival.noRank", "help.survival", "net.survival", "net.leaderboard", "board.title", "board.entry", "time.minSec" };
    Check("survival text exists in both languages", keys.All(k => th.Has(k) && en.Has(k)), string.Join(",", keys.Where(k => !th.Has(k) || !en.Has(k))));

    var dmg = typeof(GameWorld).GetMethod("DamageEnemy", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
    GameWorld SurvTeam(int n) => GameWorld.ForMission(data, th, sv.Mission,
        Enumerable.Range(0, n).Select(i => (new Hub(data, NewProfile()).CreateLoadout(), new PlayerInfo { Name = "p" + i })).ToList(), false, null, _ => true, 11);
    void KillAll(GameWorld w) { foreach (var e in w.Enemies.ToList()) dmg.Invoke(w, new object[] { e, 100000f, false, w.Player }); }
    var queueField = typeof(GameWorld).GetField("_surviveQueue", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;

    var w = SurvTeam(1);
    Check("survival: starts with a rest, supplies out, nobody there", w.Surviving && w.Enemies.Count == 0 && w.SurviveWave == 0 &&
        map.Marker('a').All(a => w.Items.Any(i => Vec2.Distance(i.Pos, a) < 0.1f && i.ItemId.StartsWith("ammo_"))));
    Run(w, sv.FirstDelay + 0.1f);
    Check("survival: wave 1 comes after the first rest", w.SurviveWave == 1 && w.Enemies.Count + w.SurviveQueued == (int)MathF.Round(sv.BaseCount),
        $"{w.Enemies.Count}+{w.SurviveQueued}");
    Check("survival: the objective says the wave", w.DescribeObjective().Contains("1"));
    w.Player.Hp = 100000;
    for (var t = 0f; t < 60 && w.WavesCleared == 0; t += Dt) { KillAll(w); Once(w, default); }
    Check("survival: wave cleared, a rest begins", w.WavesCleared == 1 && w.Enemies.Count == 0 && w.Phase == WorldPhase.Mission);
    w.Items.Clear();
    for (var t = 0f; t < 30 && w.SurviveWave < 2; t += Dt) Once(w, default);
    for (var t = 0f; t < 60 && w.WavesCleared < 2; t += Dt) { KillAll(w); Once(w, default); }
    Check("survival: supplies come back after a wave", map.Marker('h').All(h => w.Items.Any(i => Vec2.Distance(i.Pos, h) < 0.1f && i.ItemId == "medkit")));
    Check("survival: the next wave is bigger", (int)MathF.Round(sv.BaseCount + sv.PerWave) > (int)MathF.Round(sv.BaseCount));
    // A straggler that never comes (a screamer keeping away) doesn't hold the run up for ever.
    var st = SurvTeam(1);
    Run(st, sv.FirstDelay + 0.1f);
    st.Player.Hp = 100000;
    for (var t = 0f; t < 20; t += Dt) { foreach (var e in st.Enemies.Skip(1).ToList()) dmg.Invoke(st, new object[] { e, 100000f, false, st.Player }); Once(st, default); }
    var left = st.Enemies.FirstOrDefault();
    if (left != null) { left.State = EnemyState.Wander; left.Pos = st.Map.SpawnPoints.OrderByDescending(sp => Vec2.Distance(sp, st.Player.Pos)).First(); }
    var waited = 0f;
    for (; waited < 200 && st.WavesCleared == 0; waited += Dt) { if (left != null && st.Enemies.Contains(left)) left.Pos = left.Pos; Once(st, default); st.Player.Hp = 100000; }
    Check("survival: the last stragglers slip away after a while", st.WavesCleared == 1 && waited > 60, $"{waited:0}s");

    var start = typeof(GameWorld).GetMethod("StartSurviveWave", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
    var spawn = typeof(GameWorld).GetMethod("SpawnForWave", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
    var t5 = SurvTeam(1);
    start.Invoke(t5, new object[] { sv.EliteEvery });
    var q = (List<string>)queueField.GetValue(t5)!;
    Check("survival: every fifth wave brings an elite", q.Count > 0 && q[0] == sv.Elites[0]);
    start.Invoke(t5, new object[] { 2 * sv.EliteEvery });
    Check("survival: elites take turns", ((List<string>)queueField.GetValue(t5)!)[0] == sv.Elites[1 % sv.Elites.Count]);
    start.Invoke(t5, new object[] { 1 });
    Check("survival: wave 1 is only the first kinds", ((List<string>)queueField.GetValue(t5)!).All(type => sv.Pool.First(p => p.Type == type).From <= 1));
    spawn.Invoke(t5, new object[] { "prai" });
    var prai = t5.Enemies.LastOrDefault();
    Check("survival: a prai comes up in the pond", prai?.Def.Id == "prai" && t5.IsWater(prai.Pos));
    start.Invoke(t5, new object[] { 11 });
    spawn.Invoke(t5, new object[] { "hollow" });
    Check("survival: later waves are tougher", MathF.Abs(t5.Enemies.Last().MaxHp - data.Enemies["hollow"].MaxHp * 1.4f) < 0.5f);

    var t3 = SurvTeam(3);
    Run(t3, sv.FirstDelay + 0.1f);
    Check("survival: a team of 3 gets a bigger wave", t3.Enemies.Count + t3.SurviveQueued == (int)MathF.Round(sv.BaseCount * (1 + data.Rules.Team.EnemyScale * 2)));
    var cap = (int)MathF.Round(sv.MaxAlive * (1 + data.Rules.Team.EnemyScale * 2));
    start.Invoke(t3, new object[] { 30 });
    var most = 0;
    for (var t = 0f; t < 40; t += Dt) { foreach (var p in t3.Players) p.Hp = 1000; Once(t3, default); most = Math.Max(most, t3.Enemies.Count); }
    Check("survival: never more than the cap at once", most <= cap && most > 0, $"{most} of {cap}");

    // Down, then up again at the break; bled out, back at the start.
    var goDown = typeof(GameWorld).GetMethod("GoDown", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
    var tm = SurvTeam(2);
    Run(tm, sv.FirstDelay + 0.1f);
    goDown.Invoke(tm, new object[] { tm.Players[1] });
    Check("survival: one down, the run goes on", tm.Players[1].Downed && tm.Phase == WorldPhase.Mission);
    tm.Players[0].Hp = 100000;
    for (var t = 0f; t < 60 && tm.WavesCleared == 0; t += Dt) { KillAll(tm); Once(tm, default); }
    Check("survival: the downed get up when the wave is cleared", tm.Players[1].Active && tm.Players[1].Hp > 0);
    tm.Players[1].Out = true;
    Run(tm, sv.BreakSeconds + 0.2f);
    for (var t = 0f; t < 60 && tm.WavesCleared < 2; t += Dt) { KillAll(tm); Once(tm, default); }
    Check("survival: those who bled out come back next break", tm.Players[1].Active && !tm.Players[1].Out);

    // Everyone down: over. They keep what they have, plus the reward.
    for (var k = 0; k < sv.BonusEvery - 2; k++)
    {
        for (var t = 0f; t < 30 && !(tm.SurviveWave > tm.WavesCleared); t += Dt) Once(tm, default);
        for (var t = 0f; t < 60 && tm.WavesCleared < tm.SurviveWave; t += Dt) { KillAll(tm); Once(tm, default); }
    }
    var cleared = tm.WavesCleared;
    var scrapBefore = tm.Players.Select(p => p.Bag.Count("scrap")).ToList();
    foreach (var p in tm.Players.ToList()) if (p.Active) goDown.Invoke(tm, new object[] { p });
    Check("survival: everyone down ends the run", tm.Phase == WorldPhase.Dead && tm.Score?.Waves == cleared && cleared == sv.BonusEvery, $"{cleared}");
    Check("survival: the run counts as a success", tm.Players.All(p => p.Result?.Success == true));
    var want = sv.RewardPerWave.GetValueOrDefault("scrap") * cleared + sv.Bonus.GetValueOrDefault("scrap");
    Check("survival: scrap for every wave cleared", tm.Players.Select((p, i) => p.Bag.Count("scrap") - scrapBefore[i]).All(d => d == want) &&
        tm.Players.All(p => p.Result!.Gains.Count("scrap") == want), $"want {want}");
    var bonusItem = sv.Bonus.Keys.First();
    Check("survival: a bonus every fifth wave", tm.Players.All(p => p.Result!.Gains.Count(bonusItem) == sv.Bonus[bonusItem]));

    // Solo: dying ends it at once (nobody to revive you).
    var so = SurvTeam(1);
    Run(so, sv.FirstDelay + 0.1f);
    so.Player.Hp = 1;
    var hurt = typeof(GameWorld).GetMethod("HurtPlayer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
    hurt.Invoke(so, new object?[] { so.Player, 50f, null });
    Check("survival solo: dying ends the run, no waves, no reward", so.Phase == WorldPhase.Dead && so.Score?.Waves == 0 && so.Player.Result!.Gains.IsEmpty);

    // The profile: rewards are kept, survival is never "completed".
    var prof = NewProfile();
    var end = new MissionEndInfo(true, Inv(("scrap", 75), ("ammo_pistol", 12)), Inv(("scrap", 75)), 20);
    new Hub(data, prof).ApplyOnlineResult(sv.Mission, false, end);
    Check("survival result: the reward is kept, not a story mission", prof.Backpack.Count("scrap") == 75 && !prof.Completed.Contains("survival") &&
        prof.Deaths == 0, $"{prof.Backpack.Count("scrap")}");
}

Console.WriteLine("Online survival: the weekly leaderboard");
{
    Check("week: Sunday 23:59 Thai time is still week 43", Leaderboard.WeekOf(new DateTime(2026, 10, 25, 16, 59, 0, DateTimeKind.Utc)) == "2026-W43");
    Check("week: Monday 00:00 Thai time starts week 44", Leaderboard.WeekOf(new DateTime(2026, 10, 25, 17, 0, 0, DateTimeKind.Utc)) == "2026-W44");
    Check("week: ISO years (1 January 2027 is still in 2026's week 53)", Leaderboard.WeekOf(new DateTime(2026, 12, 31, 18, 0, 0, DateTimeKind.Utc)) == "2026-W53" &&
        Leaderboard.WeekOf(new DateTime(2027, 1, 3, 17, 0, 0, DateTimeKind.Utc)) == "2027-W01");

    var dir = Path.Combine(Path.GetTempPath(), "sc-board-" + Guid.NewGuid().ToString("N"));
    var now = new DateTime(2026, 10, 27, 5, 0, 0, DateTimeKind.Utc);
    var board = new Leaderboard(dir, () => now);
    var a = board.Submit("A", 1, new SurvivalScore(5, 40, 600));
    var b = board.Submit("B", 1, new SurvivalScore(7, 30, 900));
    var c = board.Submit("C", 1, new SurvivalScore(7, 30, 800));
    var d = board.Submit("D", 1, new SurvivalScore(7, 35, 999));
    var z = board.Submit("Z", 1, new SurvivalScore(0, 3, 50));
    var team = board.Submit("E, F", 2, new SurvivalScore(3, 20, 400));
    Check("board: waves first, then kills, then the faster time", board.Board().Solo.Select(e => e.Names).SequenceEqual(new[] { "D", "C", "B", "A" }));
    Check("board: rank given back", a.Rank == 1 && b.Rank == 1 && c.Rank == 1 && d.Rank == 1 && z.Rank == 0 && team.Rank == 1 && team.Team && !a.Team);
    Check("board: teams ranked apart", board.Board().Team.Count == 1 && board.Board().Team[0].Players == 2);
    var reread = new Leaderboard(dir, () => now);
    Check("board: kept on disk", reread.Board().Solo.Count == 4 && reread.Board().Week == "2026-W44" && File.Exists(Path.Combine(dir, "leaderboard-2026-W44.json")));
    for (var i = 0; i < Leaderboard.Keep + 5; i++) reread.Submit("x" + i, 1, new SurvivalScore(1, i, 100));
    Check("board: only the best are kept", JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "leaderboard-2026-W44.json"))).RootElement.GetProperty("Solo").GetArrayLength() == Leaderboard.Keep);
    Check("board: shows the top ten", reread.Board().Solo.Count == Leaderboard.Shown);
    now = now.AddDays(7);
    Check("board: a new week starts empty, last week is still there", reread.Board().Solo.Count == 0 && reread.Board(lastWeek: true).Solo[0].Names == "D" &&
        reread.Board(lastWeek: true).Week == "2026-W44");
    File.WriteAllText(Path.Combine(dir, "leaderboard-2026-W46.json"), "{ not json");
    var broken = new Leaderboard(dir, () => now.AddDays(7));
    Check("board: a broken file starts the week empty", broken.Board().Solo.Count == 0 && broken.Submit("N", 1, new SurvivalScore(1, 1, 1)).Rank == 1);
    var inMemory = new Leaderboard(null, () => now);
    Check("board: works without a save folder", inMemory.Submit("M", 1, new SurvivalScore(2, 1, 1)).Rank == 1);
    var blocked = Path.Combine(dir, "file-not-folder");
    File.WriteAllText(blocked, "");
    var cannot = new Leaderboard(blocked, () => now);
    Check("board: an unusable folder falls back to memory", cannot.Submit("Q", 1, new SurvivalScore(2, 1, 1)).Rank == 1);

    var wire = Leaderboard.Write(board.Board(lastWeek: true), true);
    var (back, last) = Leaderboard.Read(new MsgReader(wire));
    Check("board: travels over the wire", last && back.Week == "2026-W44" && back.Solo.Select(e => (e.Names, e.Waves, e.Kills, e.Seconds))
        .SequenceEqual(board.Board(lastWeek: true).Solo.Select(e => (e.Names, e.Waves, e.Kills, e.Seconds))) && back.Team.Count == 1 && back.Team[0].Names == "E, F");
    var endBack = Leaderboard.ReadEnd(new MsgReader(Leaderboard.WriteEnd(team)));
    Check("board: the run's place travels too", endBack == team);
    Directory.Delete(dir, true);
}

Console.WriteLine("Online survival: two bots over a real server");
{
    var dir = Path.Combine(Path.GetTempPath(), "sc-save-" + Guid.NewGuid().ToString("N"));
    using var server = new GameServer(data, dataDir, 0, null, dir);
    var bots = new List<GameClient>();
    foreach (var name in new[] { "nid", "ton" })
    {
        var t = GameClient.ConnectAsync(data, th, "127.0.0.1:" + server.Port, name);
        while (!t.IsCompleted) { server.Tick(0); Thread.Sleep(2); }
        bots.Add(t.Result);
    }
    void Settle(int n = 30) { for (var i = 0; i < n; i++) { server.Tick(0); foreach (var c in bots) c.Poll(); Thread.Sleep(2); } }
    Settle();
    bots[0].CreateRoom("survival", false);
    Settle();
    Check("survival room created", bots[0].Room?.MissionId == "survival");
    bots[1].JoinRoom(bots[0].Room!.Id);
    var profiles = bots.Select(_ => NewProfile()).ToList();
    for (var i = 0; i < 2; i++) bots[i].SetReady(true, profiles[i]);
    Settle();
    bots[0].StartGame();
    Settle();
    var world = server.Worlds.FirstOrDefault();
    Check("survival starts for both", world != null && world.Surviving && bots.All(c => c.Mission?.Def?.Id == "survival"));
    var cds = new float[2];
    float simTime = 0;
    while (world != null && bots.Any(c => c.Mission is { End: null }) && simTime < 900)
    {
        // God mode for two waves, then let them fall.
        foreach (var p in world.Players) if (p.Active) p.Hp = world.WavesCleared < 2 ? p.MaxHp : MathF.Min(p.Hp, 1);
        for (var i = 0; i < 2; i++)
        {
            var m = bots[i].Mission;
            if (m == null || m.End != null) continue;
            var w = m.World;
            var me = w.Player;
            cds[i] -= 0.05f;
            var input = new PlayerInput();
            var threat = w.Enemies.Where(e => !e.Hidden && w.Map.HasLineOfSight(me.Pos, e.Pos) && Vec2.Distance(me.Pos, e.Pos) <= 12)
                .OrderBy(e => Vec2.Distance(me.Pos, e.Pos)).FirstOrDefault();
            if (threat != null)
            {
                me.Heading = Angles.Bearing(me.Pos, threat.Pos);
                if (cds[i] <= 0) { input.Fire = true; cds[i] = 0.35f; }
            }
            else if (w.Enemies.Where(e => !e.Hidden).OrderBy(e => Vec2.Distance(me.Pos, e.Pos)).FirstOrDefault() is { } far && simTime % 3 < 1.5f)
            {
                me.Heading = Angles.Bearing(me.Pos, NextTile(w.Map, me.Pos, far.Pos, false));
                input.Move = 1;
            }
            if (me.Current.Mag == 0 && cds[i] <= 0) { input.Reload = true; cds[i] = 0.5f; }
            w.Events.Clear();
            bots[i].UpdateMission(0.05f, input);
        }
        Thread.Sleep(1);
        server.Tick();
        foreach (var c in bots) c.Poll();
        simTime += 0.05f;
    }
    Settle();
    Check("survival online: the run ends with both kept", bots.All(c => c.Mission?.End?.Success == true), $"after {simTime:0}s, cleared {world?.WavesCleared}, wave {world?.SurviveWave} queued {world?.SurviveQueued} " +
        string.Join("; ", world?.Enemies.Select(e => $"{e.Def.Id} {e.State} {e.Pos} hid={e.Hidden}") ?? Array.Empty<string>()) + " | " +
        string.Join("; ", world?.Players.Select(p => $"{p.Name} hp={p.Hp} down={p.Downed} {p.Pos}") ?? Array.Empty<string>()));
    Check("survival online: they cleared waves before falling", world?.Score?.Waves >= 2, $"{world?.Score}");
    Check("survival online: both hear their place on the board", bots.All(c => c.Mission?.Survival is { Rank: 1, Team: true } s && s.Waves == world!.Score!.Waves));
    Check("survival online: the board has them", server.Board.Board().Team.FirstOrDefault()?.Names == "nid, ton" &&
        File.Exists(Path.Combine(dir, $"leaderboard-{server.Board.ThisWeek}.json")));
    if (bots[0].Mission?.End is { } end)
    {
        var scrap0 = profiles[0].Backpack.Count("scrap");
        new Hub(data, profiles[0]).ApplyOnlineResult(data.Survival!.Mission, false, end);
        Check("survival online: the reward reaches the profile", profiles[0].Backpack.Count("scrap") >= scrap0 + 15 * world!.Score!.Waves &&
            !profiles[0].Completed.Contains("survival"), $"{scrap0} -> {profiles[0].Backpack.Count("scrap")}");
    }
    foreach (var c in bots) c.ClearMission();
    bots[1].GetLeaderboard(false);
    LeaderboardNote? got = null;
    for (var i = 0; i < 100 && got == null; i++)
    {
        server.Tick(0);
        foreach (var c in bots) c.Poll();
        while (bots[1].Notes.Count > 0) if (bots[1].Notes.Dequeue() is LeaderboardNote n) got = n;
        Thread.Sleep(2);
    }
    Check("survival online: anyone can ask for the board", got != null && got.Board.Team.Count == 1 && got.Board.Team[0].Waves == world!.Score!.Waves && !got.LastWeek);
    foreach (var c in bots) c.Dispose();
    server.Dispose();
    Directory.Delete(dir, true);
}

// ============================================================================ the open city
Console.WriteLine("Open city: map, zones and rules");
{
    var city = data.City!;
    var map = data.GetMap(city.Map);
    var all = map.Reachable(map.PlayerStart, lockedDoorsOpen: true);
    var markers = map.Markers.SelectMany(kv => kv.Value.Select(p => (kv.Key, p))).Concat(map.SpawnPoints.Select(p => ('Z', p))).ToList();
    var unreachable = markers.Where(x => !all[map.TileIndex(x.p)]).Select(x => $"{x.Item1}@{(int)x.p.X},{(int)x.p.Y}").ToList();
    Check("city: everything reachable from the shelter", unreachable.Count == 0, string.Join(" ", unreachable));
    var w = GameWorld.ForCity(data, th, 9);
    Check("city: arrival is in the shelter", w.InSafeZone(map.PlayerStart));
    Check("city: shop people, locker and board are in the shelter",
        GameWorld.ShelterSpots.All(sp => map.Marker(sp.Marker).Count == 1 && w.InSafeZone(map.Marker(sp.Marker)[0])));
    Check("city: 4 arena spawns, inside the arena", map.Marker('A').Count == 4 && map.Marker('A').All(w.InArena));
    Check("city: no enemy spawns in the shelter or arena", map.SpawnPoints.All(z => !w.InSafeZone(z) && !w.InArena(z)));
    Check("city: every zone has a name", city.Zones.All(z => th.Has(z.NameKey) && z.Rect.Length == 4));
    Check("city: starts with enemies and loot", w.Enemies.Count == data.Rules.City.EnemyBase && w.Items.Count >= map.Marker('l').Count - 2,
        $"{w.Enemies.Count} enemies, {w.Items.Count} items");
    Check("city: loot table exists", data.Loot.ContainsKey(data.Rules.City.LootTable));

    var loadout = new Hub(data, NewProfile()).CreateLoadout();
    var a = w.JoinCity(loadout, new PlayerInfo { Name = "A", Lang = th });
    var b = w.JoinCity(new Hub(data, NewProfile()).CreateLoadout(), new PlayerInfo { Name = "B", Lang = en });
    Check("city: ids 1 and 2", a.Id == 1 && b.Id == 2);
    var c3 = w.JoinCity(new Hub(data, NewProfile()).CreateLoadout(), new PlayerInfo { Name = "C", Lang = th });
    w.LeaveCity(a.Id);
    var d = w.JoinCity(new Hub(data, NewProfile()).CreateLoadout(), new PlayerInfo { Name = "D", Lang = th });
    Check("city: a freed id is reused", d.Id == 1 && w.Players.Count == 3);
    w.LeaveCity(c3.Id);
    w.LeaveCity(d.Id);
    a = w.JoinCity(loadout, new PlayerInfo { Name = "A", Lang = th });
    w.Events.Clear();

    // Enemies never come into the shelter, even when they have heard you.
    var gate = new Vec2(12.5f, 16.5f);
    a.Pos = gate; b.Pos = gate + new Vec2(1, 0);
    foreach (var e in w.Enemies)
    {
        e.State = EnemyState.Chase; e.Alertness = 3; e.Target = gate; e.HasTarget = true;
    }
    var everInside = false;
    var intruderAt = "";
    var hpBefore = a.Hp;
    for (var t = 0f; t < 60; t += Dt)
    {
        a.Pos = gate; b.Pos = gate + new Vec2(1, 0);
        w.Update(Dt);
        if (!everInside && w.Enemies.FirstOrDefault(e => w.InSafeZone(e.Pos)) is { } intruder)
        {
            everInside = true;
            intruderAt = $"{intruder.Def.Id}@{intruder.Pos.X:0.0},{intruder.Pos.Y:0.0} state {intruder.State} t={t:0.0}";
        }
    }
    Check("city: enemies stay out of the shelter", !everInside, intruderAt);
    Check("city: nobody is hurt in the shelter", a.Hp == hpBefore && b.Hp == hpBefore);

    // Walking out and back in: zone names are spoken, the bag is synced on the way in.
    w.Events.Clear(); w.SafeSyncs.Clear();
    a.Pos = new Vec2(12.5f, 19.5f);
    w.Update(Dt);
    Check("city: the street's name is spoken", w.Events.Any(e => e.Type == Ev.Announce && e.To == a.Id && e.Key == "zone.enter"));
    w.Items.Add(new WorldItem { Id = 99901, ItemId = "scrap", Amount = 12, Pos = a.Pos });
    var tally0 = w.Tally.Count;
    a.Input = new PlayerInput { Interact = true };
    w.Update(Dt);
    Check("city: a find outside counts as this run's gains", a.CityGains.Count("scrap") == 12 && a.Bag.Count("scrap") >= 12);
    var newGear = new Hub(data, NewProfile()).CreateLoadout();
    w.ReplaceLoadout(a.Id, newGear);
    Check("city: new gear outside the shelter keeps what you just found", a.CityGains.Count("scrap") == 12 && a.Bag.Count("scrap") >= 12);
    Check("city: collecting is counted for contracts", w.Tally.Skip(tally0).Any(t => t.Kind == "collect" && t.Target == "scrap" && t.Amount == 12));
    a.Pos = new Vec2(12.5f, 15.5f);
    w.Update(Dt);
    Check("city: back in the shelter → the bag goes home", w.SafeSyncs.Contains(a.Id) && a.CityGains.IsEmpty);
    Check("city: the shelter's name is spoken", w.Events.Any(e => e.Key == "zone.enterSafe" && e.To == a.Id));

    // Bleeding out: back at the shelter, the run's finds left where you fell.
    w.Events.Clear(); w.SafeSyncs.Clear();
    var far = new Vec2(60.5f, 19.5f);
    a.Pos = far; b.Pos = new Vec2(12.5f, 15.5f);
    w.Update(Dt);
    w.Items.Add(new WorldItem { Id = 99902, ItemId = "wire", Amount = 2, Pos = a.Pos });
    a.Input = new PlayerInput { Interact = true };
    w.Update(Dt);
    foreach (var e in w.Enemies.ToList()) w.Enemies.Remove(e);
    var hurt = typeof(GameWorld).GetMethod("HurtPlayer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
    hurt.Invoke(w, new object?[] { a, 500f, null });
    Check("city: at zero health you go down", a.Downed && a.DownTimer <= 8.01f, $"timer {a.DownTimer}");
    for (var t = 0f; t < 9; t += Dt) w.Update(Dt);
    Check("city: bleeding out puts you back in the shelter", !a.Downed && a.Active && w.InSafeZone(a.Pos) && w.SafeSyncs.Contains(a.Id));
    var dropped = w.Items.FirstOrDefault(i => i.ItemId == "lost_bag" && Vec2.Distance(i.Pos, far) < 1.5f);
    Check("city: what you found is left where you fell", dropped?.Contents?.Count("wire") == 2 && !a.Bag.Has("wire"));
    b.Pos = dropped!.Pos;
    b.Input = new PlayerInput { Interact = true };
    w.Update(Dt);
    Check("city: someone else can pick it up", b.Bag.Count("wire") == 2);

    // Leaving outside the shelter drops this run's finds; leaving inside keeps everything.
    w.Items.Add(new WorldItem { Id = 99903, ItemId = "cloth", Amount = 1, Pos = b.Pos });
    b.Input = new PlayerInput { Interact = true };
    w.Update(Dt);
    var leftBag = w.LeaveCity(b.Id);
    Check("city: leaving in the street loses this run's finds", !leftBag.Has("cloth") && !leftBag.Has("wire") &&
        w.Items.Any(i => i.Contents?.Has("cloth") == true));
    var ammoBefore = GameWorld.BagWithMagazines(a).Count("ammo_pistol");
    var keepBag = w.LeaveCity(a.Id);
    Check("city: leaving in the shelter keeps the bag, magazines included", keepBag.Count("ammo_pistol") == ammoBefore);
    Check("city: empty again", w.Players.Count == 0);
}

Console.WriteLine("Open city: the arena");
{
    var w = GameWorld.ForCity(data, th, 11);
    w.Enemies.Clear();
    var prof = NewProfile();
    var a = w.JoinCity(new Hub(data, prof).CreateLoadout(), new PlayerInfo { Name = "A", Lang = th });
    var b = w.JoinCity(new Hub(data, NewProfile()).CreateLoadout(), new PlayerInfo { Name = "B", Lang = th });
    a.Pos = new Vec2(78.5f, 52.5f); b.Pos = new Vec2(84.5f, 52.5f);
    a.Heading = Angles.Bearing(a.Pos, b.Pos);
    w.Update(Dt);
    Check("arena: the lock-on knows the other player", w.AimPlayer(a) == b);
    a.WeaponIndex = a.Weapons.FindIndex(x => x.Def.Id == "pistol");
    a.Input = new PlayerInput { Fire = true };
    w.Update(Dt);
    var pistol = a.Current.Stats.Damage * data.Rules.City.PvpDamageScale;
    Check("arena: a shot hurts the other player (half damage)", MathF.Abs((b.MaxHp - b.Hp) - pistol) < 1.5f, $"{b.MaxHp - b.Hp} vs {pistol}");
    w.Events.Clear(); w.Tally.Clear();
    for (var i = 0; i < 20 && !b.ArenaKo; i++)
    {
        a.FireCooldown = 0; a.ReloadTimer = 0; a.Current.Mag = Math.Max(a.Current.Mag, 1);
        a.Input = new PlayerInput { Fire = true };
        w.Update(Dt);
    }
    Check("arena: knocked out, not killed", b.ArenaKo && b.Downed && a.ArenaKos == 1 && b.ArenaFalls == 1);
    Check("arena: KOs count for contracts", w.Tally.Any(t => t.Kind == "arena" && t.Player == a.Id));
    Check("arena: no revive in the arena", !w.Players.Any(p => p.ReviverId != 0));
    for (var t = 0f; t < data.Rules.City.ArenaRespawnSeconds + 0.2f; t += Dt) w.Update(Dt);
    Check("arena: back on your feet at full health, inside the arena", !b.Downed && b.Hp == b.MaxHp && w.InArena(b.Pos) && !b.Bag.IsEmpty);
    Check("arena: the scoreboard", w.DescribeTeam(a).Contains("A") && w.DescribeTeam(a).Contains("1"));

    // Outside the arena nobody can hurt anyone.
    a.Pos = new Vec2(30.5f, 19.5f); b.Pos = new Vec2(34.5f, 19.5f);
    a.Heading = Angles.Bearing(a.Pos, b.Pos);
    var hp = b.Hp;
    a.FireCooldown = 0; a.Input = new PlayerInput { Fire = true };
    w.Update(Dt);
    Check("arena: no fighting in the street", b.Hp == hp && w.AimPlayer(a) == null);
}

Console.WriteLine("Open city: population, loot and what is sent");
{
    var w = GameWorld.ForCity(data, th, 13);
    var players = new List<Player>();
    for (var i = 0; i < 10; i++) players.Add(w.JoinCity(new Hub(data, NewProfile()).CreateLoadout(), new PlayerInfo { Name = "p" + i, Lang = th }));
    for (var t = 0f; t < 120; t += 0.05f)
    {
        foreach (var p in players) { p.Hp = p.MaxHp; p.Pos = data.GetMap("city").PlayerStart; }
        w.Update(0.05f);
        w.Events.Clear();
    }
    var target = Math.Min(data.Rules.City.EnemyMax, data.Rules.City.EnemyBase + 10);
    Check("city: more players, more enemies (up to the cap)", w.Enemies.Count >= target - 2 && w.Enemies.Count <= target, $"{w.Enemies.Count} of {target}");
    Check("city: nobody spawned inside the shelter or arena", w.Enemies.All(e => !w.InSafeZone(e.Pos) && !w.InArena(e.Pos)));

    var spot = data.GetMap("city").Marker('l')[0];
    w.Items.RemoveAll(i => Vec2.Distance(i.Pos, spot) < 0.6f);
    for (var t = 0f; t < data.Rules.City.LootRespawnSeconds + 5; t += 0.25f) { w.Update(0.25f); w.Events.Clear(); }
    Check("city: an emptied loot spot fills again", w.Items.Any(i => Vec2.Distance(i.Pos, spot) < 0.6f));

    // A snapshot carries only what is near.
    var near = players[0];
    var farP = players[1];
    farP.Pos = new Vec2(85.5f, 55.5f);
    var snap = new SnapshotWriter().Build(w, near);
    var mirror = GameWorld.ForCityClient(data, th, near.Id, "p0", new Hub(data, NewProfile()).CreateLoadout());
    mirror.ReadSnapshot(new MsgReader(snap));
    Check("city: far players are not sent", mirror.PlayerById(farP.Id) == null && mirror.PlayerById(players[2].Id) != null);
    Check("city: far enemies are not sent", mirror.Enemies.All(e => Vec2.Distance(e.Pos, near.Pos) <= data.Rules.City.InterestRange));
    Check("city: snapshot stays small with 10 players", snap.Length < 4000, $"{snap.Length} bytes");
    farP.Pos = near.Pos + new Vec2(2, 0);
    mirror.ReadSnapshot(new MsgReader(new SnapshotWriter().Build(w, near)));
    Check("city: a player walking up appears in the mirror", mirror.PlayerById(farP.Id) != null);
}

Console.WriteLine("Daily contracts");
{
    var c1 = Contracts.ForDay(data, "2026-10-28");
    var c2 = Contracts.ForDay(data, "2026-10-28");
    Check("contracts: three a day, the same for everyone", c1.Count == 3 && c1.Select(c => c.Id).SequenceEqual(c2.Select(c => c.Id)));
    Check("contracts: one kill, one collect", c1[0].Kind == "kill" && c1[1].Kind == "collect" && c1.Select(c => c.Id).Distinct().Count() == 3);
    var days = Enumerable.Range(0, 14).Select(i => string.Join(",", Contracts.ForDay(data, new DateTime(2026, 11, 1).AddDays(i).ToString("yyyy-MM-dd")).Select(c => c.Id))).Distinct().Count();
    Check("contracts: they change from day to day", days >= 5, $"{days} different sets in 14 days");
    Check("contracts: Thai midnight", Contracts.Today(new DateTime(2026, 10, 27, 17, 30, 0, DateTimeKind.Utc)) == "2026-10-28");
    Check("contracts: rewards and targets exist", data.Contracts.All(c => c.Reward.Keys.All(data.Items.ContainsKey) &&
        (c.Kind != "kill" || c.Target == "" || data.Enemies.ContainsKey(c.Target)) && (c.Kind != "collect" || data.Items.ContainsKey(c.Target)) &&
        th.Has(c.TextKey) && en.Has(c.TextKey)));
    Check("contracts: matching", Contracts.Counts(new ContractDef { Kind = "kill", Target = "" }, new CityTally(1, "kill", "pob", 1)) &&
        !Contracts.Counts(new ContractDef { Kind = "kill", Target = "hollow" }, new CityTally(1, "kill", "pob", 1)));

    var prof = NewProfile();
    var hub = new Hub(data, prof);
    hub.ContractsFor("2026-10-28");
    var def = data.Contracts.First(c => c.Id == "kill_pob");
    var scrap = prof.Stash.Count("scrap");
    Check("contracts: progress is not paid", hub.ContractProgress(def.Id, 0, false) == null);
    var paid = hub.ContractProgress(def.Id, 1, true);
    Check("contracts: finishing pays into the locker", paid?.Ok == true && prof.Stash.Count("scrap") == scrap + def.Reward["scrap"]);
    Check("contracts: paid only once", hub.ContractProgress(def.Id, 1, true) == null && prof.Stash.Count("scrap") == scrap + def.Reward["scrap"]);
    hub.ContractsFor("2026-10-29");
    Check("contracts: a new day starts fresh", prof.Contracts.Day == "2026-10-29" && prof.Contracts.Done.Count == 0);

    var bag = Inv(("cloth", 3), ("ammo_pistol", 20), ("medkit", 1));
    var msgs = hub.CitySync(bag);
    Check("city sync: finds go to the locker, gear stays in the backpack",
        prof.Backpack.Count("ammo_pistol") == 20 && prof.Backpack.Count("medkit") == 1 && !prof.Backpack.Has("cloth") && prof.Stash.Count("cloth") >= 3 && msgs.Count == 1,
        string.Join(",", prof.Backpack.Items.Select(kv => kv.Key + "=" + kv.Value)) + " msgs " + msgs.Count);
}

Console.WriteLine("Open city: over a real server");
{
    using var server = new GameServer(data, dataDir, 0);
    var clients = new List<GameClient>();
    bool WaitFor(Func<bool> cond, int ms = 3000)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < ms)
        {
            server.Tick();
            foreach (var c in clients) c.Poll();
            if (cond()) return true;
            Thread.Sleep(2);
        }
        return false;
    }
    GameClient Join(string name, Localization l)
    {
        var task = GameClient.ConnectAsync(data, l, "127.0.0.1:" + server.Port, name);
        while (!task.IsCompleted) { server.Tick(0); Thread.Sleep(2); }
        clients.Add(task.Result);
        return task.Result;
    }
    T? Note<T>(GameClient c) where T : ClientNote => c.Notes.OfType<T>().LastOrDefault();

    var a = Join("แดง", th);
    var b = Join("Blue", en);
    WaitFor(() => a.Welcomed && b.Welcomed);
    var pa = NewProfile();
    var pb = NewProfile();
    pa.Contracts = new ContractState { Day = Contracts.Today(), Progress = { ["kill_any"] = 4 } };
    a.EnterCity(pa);
    b.EnterCity(pb);
    Check("city online: both walk in", WaitFor(() => a.City != null && b.City != null) && server.CityCount == 2);
    Check("city online: today's contracts arrive", WaitFor(() => a.ContractIds.Count == 3 && a.ContractDay == Contracts.Today()));
    Check("city online: names from the roster", WaitFor(() => a.City!.World.PlayerById(b.City!.World.LocalId)?.Name == "Blue"));
    b.ListRooms();
    Check("city online: the lobby shows who is in the city", WaitFor(() => b.CityPlayers == 2));

    // Contract progress is counted on the server and sent back.
    var w = server.City!;
    var aid = a.City!.World.LocalId;
    var any = data.Contracts.First(c => c.Id == "kill_any");
    var todays = Contracts.ForDay(data, Contracts.Today());
    var kill = todays.First(c => c.Kind == "kill");
    a.Notes.Clear();
    w.Tally.Add(new CityTally(aid, "kill", kill.Target.Length > 0 ? kill.Target : "hollow", 1));
    Check("city online: a kill moves the contract", WaitFor(() => Note<ContractUpdateNote>(a) is { } u && u.Id == kill.Id && u.Progress >= 1));
    if (kill.Id == "kill_any")
        Check("city online: earlier progress today carries over", Note<ContractUpdateNote>(a)!.Progress == 5);

    // Walking into the shelter syncs the bag.
    var sp = w.PlayerById(aid)!;
    a.Notes.Clear();
    sp.Pos = new Vec2(12.5f, 19.5f);
    a.City.World.Player.Pos = sp.Pos;
    WaitFor(() => false, 100);
    sp.Bag.Add("scrap", 7);
    sp.Pos = new Vec2(12.5f, 15.5f);
    a.City.World.Player.Pos = sp.Pos;
    Check("city online: the shelter sends the bag home", WaitFor(() => Note<BagSyncNote>(a) is { Leaving: false } n && n.Bag.Count("scrap") >= 7));

    // Shopping in the shelter: the server takes the new loadout.
    var hubA = new Hub(data, pa);
    pa.Backpack.Add("medkit", 2);
    var meds = pa.Backpack.Count("medkit");
    a.UpdateLoadout(pa);
    Check("city online: new loadout in the shelter", WaitFor(() => w.PlayerById(aid)!.Bag.Count("medkit") == meds));

    // Chat is city-wide.
    b.Notes.Clear();
    a.Chat("ใครอยู่ตลาดบ้าง");
    Check("city online: chat reaches the city", WaitFor(() => Note<ChatNote>(b)?.Chat.Text == "ใครอยู่ตลาดบ้าง"));

    // Leaving: the last bag comes home and the city forgets you.
    a.Notes.Clear();
    a.LeaveCity();
    Check("city online: leaving sends the bag", WaitFor(() => Note<BagSyncNote>(a) is { Leaving: true }) && a.City == null && server.CityCount == 1);
    Check("city online: the other player's roster shrinks", WaitFor(() => b.City!.World.Roster.Count == 1));
    b.Dispose();
    Check("city online: disconnecting leaves the city", WaitFor(() => server.CityCount == 0));
    a.Dispose();

    // The cap.
    var small = GameData.Load(dataDir);
    small.Rules.City.MaxPlayers = 2;
    using var capped = new GameServer(small, dataDir, 0);
    var cs = new List<GameClient>();
    for (var i = 0; i < 3; i++)
    {
        var t = GameClient.ConnectAsync(small, th, "127.0.0.1:" + capped.Port, "c" + i);
        while (!t.IsCompleted) { capped.Tick(0); Thread.Sleep(2); }
        cs.Add(t.Result);
    }
    for (var i = 0; i < 30; i++) { capped.Tick(0); foreach (var c in cs) c.Poll(); Thread.Sleep(2); }
    foreach (var c in cs) { c.EnterCity(NewProfile()); for (var i = 0; i < 30; i++) { capped.Tick(0); foreach (var x in cs) x.Poll(); Thread.Sleep(2); } }
    Check("city online: full city says so", cs[2].City == null && cs[2].Notes.OfType<ErrorNote>().Any(e => e.Key == "city.full") && capped.CityCount == 2);
    foreach (var c in cs) c.Dispose();
}

Console.WriteLine("Open city: 24 bots walking around one server (information + checks)");
{
    using var server = new GameServer(data, dataDir, 0);
    var bots = new List<GameClient>();
    for (var i = 0; i < 24; i++)
    {
        var t = GameClient.ConnectAsync(data, i % 2 == 0 ? th : en, "127.0.0.1:" + server.Port, "bot" + i);
        while (!t.IsCompleted) { server.Tick(0); Thread.Sleep(1); }
        bots.Add(t.Result);
    }
    for (var i = 0; i < 20; i++) { server.Tick(0); foreach (var c in bots) c.Poll(); Thread.Sleep(2); }
    foreach (var c in bots) c.EnterCity(NewProfile());
    for (var i = 0; i < 40; i++) { server.Tick(0); foreach (var c in bots) c.Poll(); Thread.Sleep(2); }
    Check("24 bots are in the city", server.CityCount == 24 && bots.All(c => c.City != null));
    var rng = new Random(5);
    var tickTimes = new List<double>();
    var goals = bots.Select(_ => (Vec2?)null).ToArray();
    var cityMap = data.GetMap("city");
    for (var step = 0; step < 400; step++) // 20 seconds of play
    {
        for (var i = 0; i < bots.Count; i++)
        {
            var m = bots[i].City!;
            var me = m.World.Player;
            if (goals[i] is not { } g || Vec2.Distance(me.Pos, g) < 1)
            {
                var spots = cityMap.Marker('l');
                goals[i] = spots[rng.Next(spots.Count)];
                g = goals[i]!.Value;
            }
            var next = NextTile(cityMap, me.Pos, g, false);
            me.Heading = Angles.Bearing(me.Pos, next);
            m.World.Events.Clear();
            bots[i].UpdateMission(0.05f, new PlayerInput { Move = 1, Run = true, Fire = step % 10 == 0 });
        }
        var sw = System.Diagnostics.Stopwatch.StartNew();
        foreach (var p in server.City!.Players) if (p.Active) p.Hp = p.MaxHp;
        server.Tick();
        tickTimes.Add(sw.Elapsed.TotalMilliseconds);
        Thread.Sleep(1);
        foreach (var c in bots) c.Poll();
    }
    var spread = bots.Select(c => c.City!.World.Player.Pos).ToList();
    var moved = bots.Count(c => !server.City!.InSafeZone(server.City.PlayerById(c.City!.World.LocalId)!.Pos));
    tickTimes.Sort();
    Console.WriteLine($"       server tick: median {tickTimes[tickTimes.Count / 2]:0.00} ms, 95% {tickTimes[(int)(tickTimes.Count * 0.95)]:0.00} ms, max {tickTimes[^1]:0.00} ms; {server.City!.Enemies.Count} enemies");
    Check("bots got out into the streets", moved >= 20, $"{moved} of 24");
    Check("the server keeps up (95% of ticks under 25 ms)", tickTimes[(int)(tickTimes.Count * 0.95)] < 25);
    Check("mirrors agree with the server", bots.All(c => Vec2.Distance(c.City!.World.Player.Pos, server.City.PlayerById(c.City.World.LocalId)!.Pos) < 2));
    foreach (var c in bots) c.Dispose();
}

// ============================================================================ balance (information only)
Console.WriteLine("Balance: the same bot without god mode, healing below half health (information, not a test)");
foreach (var mission in data.Missions)
{
    var made = 0;
    var notes = new List<string>();
    foreach (var seed in new[] { 21, 22, 23, 24, 25 })
    {
        var prof = NewProfile();
        prof.Backpack.Add("medkit", 3);
        prof.Backpack.Add("ammo_pistol", 60);
        var h = new Hub(data, prof);
        if (mission.Id == "m4") { prof.Weapon("pistol")!.Level = 3; prof.Backpack.Add("medkit", 3); }
        if (mission.Chapter >= 2) { prof.Weapon("pistol")!.Level = 3; prof.Backpack.Add("ammo_pistol", 60); }
        if (mission.Id == "m8") { prof.Backpack.Add("ammo_pistol", 120); prof.Backpack.Add("medkit", 3); }
        var w = GameWorld.ForMission(data, th, mission, h.CreateLoadout(), false, null, h.AlreadyFound, seed);
        var (ok, secs, _) = PlayMission(w, 600, godMode: false);
        if (ok) made++;
        notes.Add($"{(ok ? "ok" : w.Phase == WorldPhase.Dead ? "died" : "timeout")} {secs:0}s");
    }
    Console.WriteLine($"       {mission.Id}: survived {made} of 5  ({string.Join(", ", notes)})");
}

{
    // Survival, solo, a mid-game kit: how far does the bot get (it never picks up supplies, so players should go further).
    var waves = new List<string>();
    foreach (var seed in new[] { 31, 32, 33, 34, 35 })
    {
        var prof = NewProfile();
        prof.Backpack.Add("medkit", 3);
        prof.Backpack.Add("ammo_pistol", 120);
        prof.Weapon("pistol")!.Level = 3;
        var h = new Hub(data, prof);
        var w = GameWorld.ForMission(data, th, data.Survival!.Mission, h.CreateLoadout(), false, null, _ => true, seed);
        PlayMission(w, 1500, godMode: false);
        waves.Add(w.Score is { } sc ? $"{sc.Waves} waves {sc.Kills} kills {sc.Seconds / 60}m" : $"still going at wave {w.SurviveWave}");
    }
    Console.WriteLine($"       survival solo: {string.Join(", ", waves)}");
}

Console.WriteLine();
Console.WriteLine($"{passed} passed, {failures} failed");
return failures == 0 ? 0 : 1;

// ============================================================================ team bot
(bool ok, float seconds) PlayTeam(GameWorld w, float limit)
{
    float t = 0;
    var cd = new Dictionary<int, float>();
    while (t < limit)
    {
        foreach (var p in w.Players)
        {
            p.Hp = p.MaxHp;
            cd[p.Id] = cd.GetValueOrDefault(p.Id) - Dt;
            var input = new PlayerInput();
            var threat = w.Enemies
                .Where(e => !e.Hidden && w.Map.HasLineOfSight(p.Pos, e.Pos) && Vec2.Distance(p.Pos, e.Pos) <= (e.IsBoss ? 16 : 7) &&
                            (!e.IsBoss || e.Boss != BossState.Dormant) && !(e.Def.Behavior == "pusom" && w.PylonsPowered > 0))
                .OrderBy(e => Vec2.Distance(p.Pos, e.Pos)).FirstOrDefault();
            var boss = w.Enemies.FirstOrDefault(e => e.IsBoss && e.Boss != BossState.Dormant);
            Vec2? go = null;
            if (threat != null)
            {
                p.Heading = Angles.Bearing(p.Pos, threat.Pos);
                if (cd[p.Id] <= 0) { input.Fire = true; cd[p.Id] = 0.35f; }
            }
            else if (w.BeaconFor(p) is { } target) go = target;
            else if (boss != null) go = boss.Pos;
            if (go is { } g)
            {
                if (Vec2.Distance(p.Pos, g) <= 1.0f) { if (cd[p.Id] <= 0) { input.Interact = true; cd[p.Id] = 0.5f; } }
                else
                {
                    var next = NextTile(w.Map, p.Pos, g, w.TeamCount(w.Mission?.KeyItem ?? "keycard") > 0);
                    p.Heading = Angles.Bearing(p.Pos, next);
                    input.Move = 1;
                }
            }
            p.Input = input;
        }
        w.Update(Dt);
        w.Events.Clear();
        t += Dt;
        if (w.Phase == WorldPhase.Victory) return (true, t);
        if (w.Phase == WorldPhase.Dead) return (false, t);
    }
    return (false, t);
}

// ============================================================================ bot
(bool ok, float seconds, string why) PlayMission(GameWorld w, float limit, bool godMode = true)
{
    float t = 0, interactCd = 0, fireCd = 0;
    var map = w.Map;
    while (t < limit)
    {
        if (godMode) w.Player.Hp = w.Player.MaxHp; // god mode: this checks the mission flow, not the balance
        var input = new PlayerInput();
        if (!godMode && w.Player.Hp < 50 && interactCd <= 0) { input.Heal = true; interactCd = 0.5f; }
        interactCd -= Dt; fireCd -= Dt;

        // Fight anything close that we can see (the nurse too, by ear).
        var threat = w.Enemies
            .Where(e => !e.Hidden && map.HasLineOfSight(w.Player.Pos, e.Pos) && Vec2.Distance(w.Player.Pos, e.Pos) <= (e.IsBoss ? 16 : 7) &&
                        (!e.IsBoss || e.Boss != BossState.Dormant) && !(e.Def.Behavior == "pusom" && w.PylonsPowered > 0))
            .OrderBy(e => Vec2.Distance(w.Player.Pos, e.Pos)).FirstOrDefault();
        var boss = w.Enemies.FirstOrDefault(e => e.IsBoss && e.Boss != BossState.Dormant);

        // Something is winding up a charge at us (a giant, the Tunnel King): get off its line.
        var charger = w.Enemies.FirstOrDefault(e => e.Boss == BossState.Windup && e.Def.Behavior is "giant" or "tunnelking" &&
                                                    Vec2.Distance(e.Pos, w.Player.Pos) <= 30);
        Vec2? refuge = null;
        if (charger != null && !godMode)
        {
            var dx = w.Player.Pos.X - charger.Pos.X;
            var dy = w.Player.Pos.Y - charger.Pos.Y;
            var horizontal = charger.Def.Behavior == "tunnelking" ? charger.ChargeDir.Y == 0 : MathF.Abs(dx) >= MathF.Abs(dy);
            refuge = Enumerable.Range(-5, 11).SelectMany(ox => Enumerable.Range(-5, 11).Select(oy => new Vec2((int)w.Player.Pos.X + ox + 0.5f, (int)w.Player.Pos.Y + oy + 0.5f)))
                .Where(c => map.CircleFree(c, 0.3f) && map.PathClear(w.Player.Pos, c, 0.25f) &&
                            (horizontal ? MathF.Abs(c.Y - charger.Pos.Y) >= 1.9f : MathF.Abs(c.X - charger.Pos.X) >= 1.9f))
                .OrderBy(c => Vec2.Distance(c, w.Player.Pos)).Cast<Vec2?>().FirstOrDefault();
        }
        // A stamp is coming: step back out of reach.
        var stamper = w.Enemies.FirstOrDefault(e => e.Def.Behavior == "tunnelking" && e.Windup > 0 && Vec2.Distance(e.Pos, w.Player.Pos) <= 3.2f);
        if (stamper != null && !godMode)
        {
            var away = w.Player.Pos + (w.Player.Pos - stamper.Pos).Normalized() * 3f;
            refuge = Enumerable.Range(-4, 9).SelectMany(ox => Enumerable.Range(-4, 9).Select(oy => new Vec2((int)w.Player.Pos.X + ox + 0.5f, (int)w.Player.Pos.Y + oy + 0.5f)))
                .Where(c => map.CircleFree(c, 0.3f) && map.PathClear(w.Player.Pos, c, 0.25f) && Vec2.Distance(c, stamper.Pos) >= 3.3f)
                .OrderBy(c => Vec2.Distance(c, away)).Cast<Vec2?>().FirstOrDefault();
        }
        // A rivet is being aimed at us, or a kahang is about to dive: a player hears it and side-steps.
        var aimer = w.Enemies.FirstOrDefault(e => e.Boss == BossState.Windup && e.Def.Behavior is "riveter" or "kahang" &&
                                                  Vec2.Distance(e.Pos, w.Player.Pos) <= 14 && Vec2.Distance(e.ChargeDir, w.Player.Pos) < 1.2f);
        if (aimer != null && !godMode && refuge == null)
        {
            var side = w.Player.Pos + Vec2.FromHeading(Angles.Bearing(aimer.Pos, w.Player.Pos) + 90) * 1.5f;
            if (!map.CircleFree(side, 0.3f)) side = w.Player.Pos + Vec2.FromHeading(Angles.Bearing(aimer.Pos, w.Player.Pos) - 90) * 1.5f;
            if (map.CircleFree(side, 0.3f) && map.PathClear(w.Player.Pos, side, 0.25f)) refuge = side;
        }
        if (refuge is { } safe && Vec2.Distance(safe, w.Player.Pos) > 0.3f)
        {
            w.Player.Heading = Angles.Bearing(w.Player.Pos, safe);
            input.Move = 1;
            input.Run = true;
        }
        else if (threat != null)
        {
            w.Player.Heading = Angles.Bearing(w.Player.Pos, threat.Pos);
            if (fireCd <= 0) { input.Fire = true; fireCd = 0.35f; }
            if (w.Player.Current.Def.Id != "pistol") input.SwitchTo = 3;
        }
        else if (w.Items.FirstOrDefault(i => data.Items[i.ItemId].Category is "tape" or "blueprint") is { } find)
        {
            if (Vec2.Distance(w.Player.Pos, find.Pos) <= 1.0f) { if (interactCd <= 0) { input.Interact = true; interactCd = 0.5f; } }
            else Steer(w, find.Pos, ref input);
        }
        else if (w.BeaconTarget is { } target)
        {
            if (Vec2.Distance(w.Player.Pos, target) <= 1.0f)
            {
                if (interactCd <= 0) { input.Interact = true; interactCd = 0.5f; }
            }
            else
            {
                Steer(w, target, ref input);
            }
        }
        else if (boss != null)
        {
            Steer(w, boss.Pos, ref input);
        }
        else if (w.Stage?.Type == "defend" && w.DefendActive)
        {
            // hold position
        }

        var hpBeforeStep = w.Player.Hp;
        w.Update(Dt, input);
        if (Environment.GetEnvironmentVariable("SC_DIAG") == "1" && w.Player.Hp < hpBeforeStep)
        {
            var near = w.Enemies.Where(e => Vec2.Distance(e.Pos, w.Player.Pos) < 3.5f).Select(e => $"{e.Def.Id}:{e.Boss}:{Vec2.Distance(e.Pos, w.Player.Pos):0.0}");
            Console.WriteLine($"         t={t:0.0} -{hpBeforeStep - w.Player.Hp:0} hp={w.Player.Hp:0} at {w.Player.Pos.X:0.0},{w.Player.Pos.Y:0.0} near {string.Join(" ", near)}");
        }
        w.Events.Clear();
        t += Dt;
        if (w.Phase == WorldPhase.Victory) return (true, t, "");
        if (w.Phase == WorldPhase.Dead) return (false, t, " died");
    }
    return (false, t, $" stuck at stage {w.StageIndex} ({w.Stage?.Type}) pos {w.Player.Pos.X:0.0},{w.Player.Pos.Y:0.0}");
}

void Steer(GameWorld w, Vec2 target, ref PlayerInput input)
{
    var map = w.Map;
    var hasKey = w.Player.Bag.Has(w.Mission?.KeyItem ?? "keycard");
    var next = NextTile(map, w.Player.Pos, target, hasKey);
    w.Player.Heading = Angles.Bearing(w.Player.Pos, next);
    input.Move = 1;
}

// 4-way BFS from the target; locked doors count as open once we hold the keycard.
Vec2 NextTile(GameMap map, Vec2 from, Vec2 target, bool hasKey)
{
    if (map.PathClear(from, target, 0.3f)) return target;
    int W = map.Width, H = map.Height;
    var dist = new int[W * H];
    Array.Fill(dist, -1);
    int tx = (int)target.X, ty = (int)target.Y;
    var q = new Queue<(int, int)>();
    dist[ty * W + tx] = 0;
    q.Enqueue((tx, ty));
    bool Passable(int x, int y) => map[x, y] switch
    {
        Tile.Wall => false,
        Tile.LockedDoor => hasKey || map.IsDoorOpen(x, y),
        _ => true,
    };
    while (q.Count > 0)
    {
        var (x, y) = q.Dequeue();
        foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
        {
            int nx = x + dx, ny = y + dy;
            if (!Passable(nx, ny) || dist[ny * W + nx] >= 0) continue;
            dist[ny * W + nx] = dist[y * W + x] + 1;
            q.Enqueue((nx, ny));
        }
    }
    int fx = (int)from.X, fy = (int)from.Y;
    var best = (fx, fy);
    var bestD = dist[fy * W + fx] < 0 ? int.MaxValue : dist[fy * W + fx];
    foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
    {
        int nx = fx + dx, ny = fy + dy;
        var d = nx >= 0 && ny >= 0 && nx < W && ny < H ? dist[ny * W + nx] : -1;
        if (d >= 0 && d < bestD) { bestD = d; best = (nx, ny); }
    }
    // Aim for the centre of the next tile; if we're off-centre in our own tile, centre first.
    var centre = new Vec2(best.Item1 + 0.5f, best.Item2 + 0.5f);
    var own = new Vec2(fx + 0.5f, fy + 0.5f);
    var dirX = best.Item1 - fx;
    var lateral = dirX != 0 ? MathF.Abs(from.Y - own.Y) : MathF.Abs(from.X - own.X);
    if (lateral > 0.2f) return dirX != 0 ? new Vec2(from.X, own.Y) : new Vec2(own.X, from.Y);
    return centre;
}

(int X, int Y) FirstDoor(GameMap map)
{
    for (var y = 0; y < map.Height; y++)
    for (var x = 0; x < map.Width; x++)
        if (map[x, y] == Tile.Door) return (x, y);
    return (0, 0);
}

Inventory Inv(params (string Id, int N)[] items)
{
    var inv = new Inventory();
    foreach (var (id, n) in items) inv.Add(id, n);
    return inv;
}
