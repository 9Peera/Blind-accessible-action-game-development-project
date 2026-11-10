using SilentCity.Core;

namespace SilentCity.Game;

/// <summary>Builds every menu screen. Labels are functions, so they always read current values.</summary>
internal static partial class Menus
{
    private static MenuItem Back(MenuScene scene, GameApp app) => new() { Label = () => app.L.T("menu.back"), Activate = () => scene.Back() };

    private static Menu Confirm(GameApp app, MenuScene scene, string question, Action yes) => new()
    {
        Title = question,
        Build = () => new List<MenuItem>
        {
            MenuItem.Of(app.L.T("menu.yes"), yes),
            MenuItem.Of(app.L.T("menu.no"), () => scene.Back()),
        },
    };

    // ================================================================== main menu

    public static MenuScene MainMenu(GameApp app)
    {
        MenuScene scene = null!;
        var root = new Menu
        {
            Title = app.L.T("menu.main"),
            Build = () =>
            {
                var l = app.L;
                var items = new List<MenuItem>();
                if (app.HasSave) items.Add(MenuItem.Of(l.T("menu.continue"), () => app.Reset(Shelter(app))));
                items.Add(MenuItem.Of(l.T("menu.newGame"), () =>
                {
                    if (app.HasSave) scene.Open(Confirm(app, scene, l.T("menu.newGameConfirm"), app.NewGame));
                    else app.NewGame();
                }));
                items.Add(MenuItem.Of(l.T("menu.survival"), app.StartSurvival));
                if (app.HasSave) items.Add(MenuItem.Of(l.T("hub.menu.online"), () => scene.Open(Online.Connect(app, scene))));
                items.Add(MenuItem.Of(l.T("menu.settings"), () => scene.Open(Settings(app, scene))));
                items.Add(MenuItem.Of(l.T("menu.help"), () => app.Say(l.T("help.menu") + ". " + l.T("help"))));
                items.Add(MenuItem.Of(l.T("menu.quit"), app.Quit));
                return items;
            },
        };
        scene = new MenuScene(app, root) { Ambience = "hub_ambience" };
        return scene;
    }

    // ================================================================== settings

    private static string OnOff(GameApp app, bool on) => app.L.T(on ? "settings.on" : "settings.off");

    public static Menu Settings(GameApp app, MenuScene scene)
    {
        var s = app.Profile.Settings;
        void Changed()
        {
            app.ApplyVolume();
            if (app.HasSave) app.Save();
        }
        return new Menu
        {
            Title = app.L.T("menu.settings"),
            Build = () => new List<MenuItem>
            {
                new()
                {
                    Label = () => app.L.T("settings.language", app.L.T("lang.name")),
                    Adjust = _ => { app.SetLanguage(app.L.Code == "th" ? "en" : "th"); Changed(); },
                },
                new()
                {
                    Label = () => app.L.T("settings.aim", app.L.T("aim." + s.AimAssist)),
                    Adjust = d => { s.AimAssist = Math.Clamp(s.AimAssist + d, 0, 2); Changed(); },
                },
                new()
                {
                    Label = () => app.L.T("settings.volume", s.MasterVolume),
                    Adjust = d => { s.MasterVolume = Math.Clamp(s.MasterVolume + d * 10, 0, 100); Changed(); },
                },
                new()
                {
                    Label = () => app.L.T("settings.ambience", s.AmbienceVolume),
                    Adjust = d => { s.AmbienceVolume = Math.Clamp(s.AmbienceVolume + d * 10, 0, 100); Changed(); },
                },
                new()
                {
                    Label = () => app.L.T("settings.voice", s.VoiceVolume),
                    Adjust = d => { s.VoiceVolume = Math.Clamp(s.VoiceVolume + d * 10, 0, 100); Changed(); },
                },
                new()
                {
                    Label = () => app.L.T("settings.beacon", OnOff(app, s.Beacon)),
                    Adjust = _ => { s.Beacon = !s.Beacon; Changed(); },
                },
                new()
                {
                    Label = () => app.L.T("settings.mouse", OnOff(app, s.Mouse)),
                    Adjust = _ => { s.Mouse = !s.Mouse; Changed(); },
                },
                new()
                {
                    Label = () => app.L.T("settings.sensitivity", s.MouseSensitivity),
                    Adjust = d => { s.MouseSensitivity = Math.Clamp(s.MouseSensitivity + d, 1, 10); Changed(); },
                },
                new()
                {
                    Label = () => app.L.T("settings.turning", app.L.T(s.SteppedTurning ? "turning.stepped" : "turning.smooth")),
                    Adjust = _ => { s.SteppedTurning = !s.SteppedTurning; Changed(); },
                },
                new()
                {
                    Label = () => app.L.T("settings.lockTone", OnOff(app, s.LockTone)),
                    Adjust = _ => { s.LockTone = !s.LockTone; Changed(); },
                },
                new()
                {
                    Label = () => app.L.T("settings.compass", OnOff(app, s.CompassClicks)),
                    Adjust = _ => { s.CompassClicks = !s.CompassClicks; Changed(); },
                },
                new()
                {
                    Label = () => app.L.T("settings.layout", app.L.T(s.Wasd ? "layout.wasd" : "layout.arrows")),
                    Adjust = _ => { s.Wasd = !s.Wasd; Changed(); },
                },
                new()
                {
                    Label = () => app.L.T("settings.invertWheel", OnOff(app, s.InvertWheel)),
                    Adjust = _ => { s.InvertWheel = !s.InvertWheel; Changed(); },
                },
                MenuItem.Of(app.L.T("settings.listen"), () => scene.Open(ListeningRoom(app, scene))),
                Back(scene, app),
            },
        };
    }

    // ================================================================== the shelter

    public static MenuScene Shelter(GameApp app)
    {
        MenuScene scene = null!;
        var hub = app.Hub;
        var root = new Menu
        {
            Title = app.L.T("hub.title"),
            OnEscape = () => { },
            Build = () =>
            {
                var l = app.L;
                return new List<MenuItem>
                {
                    MenuItem.Of(l.T("hub.menu.mission"), () => scene.Open(Missions(app, scene))),
                    MenuItem.Of(l.T("hub.menu.online"), () => scene.Open(Online.Connect(app, scene))),
                    MenuItem.Of(l.T("hub.menu.wit"), () => scene.Open(Npc(app, scene, "wit"))),
                    MenuItem.Of(l.T("hub.menu.red"), () => scene.Open(Npc(app, scene, "red"))),
                    MenuItem.Of(l.T("hub.menu.ton"), () => scene.Open(Npc(app, scene, "ton"))),
                    MenuItem.Of(l.T("hub.menu.nid"), () => scene.Open(Npc(app, scene, "nid"))),
                    MenuItem.Of(l.T("hub.menu.locker"), () => scene.Open(Locker(app, scene))),
                    MenuItem.Of(l.T("hub.menu.status"), () => scene.Open(Status(app, scene))),
                    MenuItem.Of(l.T("menu.settings"), () => scene.Open(Settings(app, scene))),
                    MenuItem.Of(l.T("hub.menu.save"), () => { app.Save(); app.Say(l.T("hub.saved")); app.Reset(MainMenu(app)); }),
                };
            },
        };
        var greeting = app.L.T("hub.welcome", hub.Have("scrap"), MathF.Round(hub.BackpackWeight, 1), (int)hub.Capacity);
        if (!app.Profile.IntroHeard)
        {
            greeting += ". " + app.L.T(hub.TalkKey("wit"));
            app.Profile.IntroHeard = true;
            app.Save();
        }
        scene = new MenuScene(app, root) { Ambience = "hub_ambience", Greeting = greeting };
        return scene;
    }

    private static string ItemName(GameApp app, string id) =>
        app.Data.Items.TryGetValue(id, out var d) ? app.L.T(d.NameKey) : id;

    private static Menu Missions(GameApp app, MenuScene scene)
    {
        var hub = app.Hub;
        return new Menu
        {
            Title = app.L.T("hub.menu.mission"),
            Build = () =>
            {
                var l = app.L;
                var items = new List<MenuItem>();
                string WithBag(MissionDef m, string label) =>
                    hub.BagFor(m.Map) != null ? label + ", " + l.T("hub.missionBag") : label;

                if (hub.NextStoryMission is { } next)
                    items.Add(MenuItem.Of(WithBag(next, l.T("hub.missionStory", l.T(next.TitleKey))),
                        () => scene.Open(Briefing(app, scene, next, scavenge: false))));
                else
                    items.Add(MenuItem.Of(l.T("hub.chapterDone")));

                foreach (var m in hub.ReplayableMissions)
                    items.Add(MenuItem.Of(WithBag(m, l.T("hub.missionReplay", l.T(m.TitleKey))),
                        () => scene.Open(Briefing(app, scene, m, scavenge: true))));
                items.Add(Back(scene, app));
                return items;
            },
        };
    }

    private static Menu Briefing(GameApp app, MenuScene scene, MissionDef m, bool scavenge) => new()
    {
        Title = scavenge ? app.L.T("hub.missionReplay", app.L.T(m.TitleKey)) : app.L.T(m.TitleKey),
        IntroKey = scavenge ? null : m.BriefingKey,
        Intro = scavenge ? app.L.T("stage.scavenge") : null,
        Build = () =>
        {
            var items = new List<MenuItem> { MenuItem.Of(app.L.T("hub.go"), () => app.StartMission(m, scavenge)) };
            if (!scavenge) items.Add(MenuItem.Of(app.L.T("hub.briefAgain"), () => app.SayKey(m.BriefingKey)));
            items.Add(Back(scene, app));
            return items;
        },
    };

    // ------------------------------------------------------------------ NPCs

    private static Menu Npc(GameApp app, MenuScene scene, string npc)
    {
        var hub = app.Hub;
        return new Menu
        {
            Title = app.L.T("hub.menu." + npc),
            Build = () =>
            {
                var l = app.L;
                var items = new List<MenuItem> { MenuItem.Of(l.T("hub.talk"), () => app.SayKey(hub.TalkKey(npc))) };
                switch (npc)
                {
                    case "red":
                        items.Add(MenuItem.Of(l.T("hub.buy"), () => scene.Open(Recipes(app, scene, "trader", l.T("hub.buy")))));
                        items.Add(MenuItem.Of(l.T("hub.sell"), () => scene.Open(Sell(app, scene))));
                        break;
                    case "ton":
                        items.Add(MenuItem.Of(l.T("hub.craft"), () => scene.Open(Recipes(app, scene, "mechanic", l.T("hub.craft")))));
                        items.Add(MenuItem.Of(l.T("hub.upgrade"), () => scene.Open(Upgrades(app, scene))));
                        break;
                    case "nid":
                        items.Add(MenuItem.Of(l.T("hub.medicine"), () => scene.Open(Recipes(app, scene, "doctor", l.T("hub.medicine")))));
                        break;
                    case "wit":
                        items.Add(MenuItem.Of(l.T("hub.tapes"), () => scene.Open(Tapes(app, scene))));
                        if (app.Hub.ChaptersDone >= app.Data.Missions.Max(m => m.Chapter))
                            items.Add(MenuItem.Of(l.T("ending.again"), () => app.Push(Ending(app, () => app.Pop()))));
                        break;
                }
                items.Add(Back(scene, app));
                return items;
            },
        };
    }

    private static MenuItem Wallet(GameApp app) =>
        new() { Label = () => app.L.T("hub.amount", ItemName(app, "scrap"), app.Hub.Have("scrap")) };

    private static void Report(GameApp app, HubResult result)
    {
        app.Audio.PlayRelative(result.Ok ? "pickup" : "menu_edge", gain: 0.7f);
        app.Say(app.Hub.Format(app.L, result));
        if (result.Ok) app.Save();
    }

    private static Menu Recipes(GameApp app, MenuScene scene, string station, string title)
    {
        var hub = app.Hub;
        return new Menu
        {
            Title = title,
            Build = () =>
            {
                var items = new List<MenuItem> { Wallet(app) };
                foreach (var r in hub.RecipesAt(station))
                {
                    var recipe = r;
                    items.Add(new MenuItem
                    {
                        Label = () => RecipeLabel(app, recipe),
                        Activate = () => Report(app, hub.Execute(recipe)),
                    });
                }
                items.Add(Back(scene, app));
                return items;
            },
        };
    }

    private static string RecipeLabel(GameApp app, Recipe r)
    {
        var l = app.L;
        var hub = app.Hub;
        var o = r.Output;
        var cost = hub.CostText(l, r.Cost);
        string text;
        if (o.Weapon != null) text = l.T("hub.recipeWeapon", l.T(app.Data.Weapons[o.Weapon].NameKey), cost);
        else if (o.Mod != null)
        {
            var mod = app.Data.Mods[o.Mod];
            text = l.T("hub.recipeMod", l.T(mod.NameKey), l.T(app.Data.Weapons[mod.Weapon].NameKey), cost);
        }
        else text = l.T("hub.recipeItem", ItemName(app, o.Item ?? ""), o.Amount, cost);

        if (hub.Unmet(r) is { } unmet) text += ". " + l.T(unmet.Key, l.T(unmet.Arg));
        else if (!hub.CanAfford(r)) text += ". " + l.T("hub.short");
        return text;
    }

    private static Menu Sell(GameApp app, MenuScene scene)
    {
        var hub = app.Hub;
        return new Menu
        {
            Title = app.L.T("hub.sell"),
            Build = () =>
            {
                var items = new List<MenuItem> { Wallet(app) };
                foreach (var id in hub.Sellable())
                {
                    var itemId = id;
                    items.Add(new MenuItem
                    {
                        Label = () => app.L.T("hub.sellItem", ItemName(app, itemId), hub.Have(itemId), app.Data.Item(itemId).Value),
                        Activate = () => scene.Open(new Menu
                        {
                            Title = ItemName(app, itemId),
                            Build = () => new List<MenuItem>
                            {
                                MenuItem.Of(app.L.T("hub.sellOne"), () => { Report(app, hub.Sell(itemId, 1)); if (hub.Have(itemId) == 0) scene.Back(false); }),
                                MenuItem.Of(app.L.T("hub.sellAll"), () => { Report(app, hub.Sell(itemId, hub.Have(itemId))); scene.Back(false); }),
                                Back(scene, app),
                            },
                        }),
                    });
                }
                items.Add(Back(scene, app));
                return items;
            },
        };
    }

    private static Menu Upgrades(GameApp app, MenuScene scene)
    {
        var hub = app.Hub;
        return new Menu
        {
            Title = app.L.T("hub.upgrade"),
            Build = () =>
            {
                var items = new List<MenuItem> { Wallet(app) };
                foreach (var w in app.Profile.Weapons)
                {
                    var owned = w;
                    items.Add(new MenuItem
                    {
                        Label = () =>
                        {
                            var l = app.L;
                            var name = l.T(app.Data.Weapons[owned.Id].NameKey);
                            if (hub.UpgradeCost(owned.Id) is not { } cost) return l.T("hub.upgradeMax", name);
                            var text = l.T("hub.upgradeItem", name, owned.Level, hub.CostText(l, cost));
                            return hub.CanPay(cost) ? text : text + ". " + l.T("hub.short");
                        },
                        Activate = () => Report(app, hub.Upgrade(owned.Id)),
                    });
                }
                items.Add(Back(scene, app));
                return items;
            },
        };
    }

    private static Menu Tapes(GameApp app, MenuScene scene) => new()
    {
        Title = app.L.T("hub.tapes"),
        Build = () =>
        {
            var items = new List<MenuItem>();
            if (app.Profile.Tapes.Count == 0) items.Add(MenuItem.Of(app.L.T("hub.noTapes")));
            foreach (var tape in app.Profile.Tapes.OrderBy(t => int.TryParse(t.Replace("tape_", ""), out var n) ? n : 999).ThenBy(t => t))
            {
                var id = tape;
                items.Add(MenuItem.Of(ItemName(app, id), () => app.SayKey(id + ".text")));
            }
            items.Add(Back(scene, app));
            return items;
        },
    };

    // ------------------------------------------------------------------ locker and status

    private static Menu Locker(GameApp app, MenuScene scene)
    {
        var hub = app.Hub;
        return new Menu
        {
            Title = app.L.T("hub.menu.locker"),
            Build = () => new List<MenuItem>
            {
                new()
                {
                    Label = () => app.L.T("hub.lockerBackpack", MathF.Round(hub.BackpackWeight, 1), (int)hub.Capacity),
                    Activate = () => scene.Open(InventoryList(app, scene, inBag: true)),
                },
                new() { Label = () => app.L.T("hub.lockerStash"), Activate = () => scene.Open(InventoryList(app, scene, inBag: false)) },
                new()
                {
                    Label = () => app.L.T("hub.depositLoot"),
                    Activate = () =>
                    {
                        var n = hub.DepositLoot();
                        Report(app, n > 0 ? new HubResult(true, "hub.deposited", n) : new HubResult(false, "hub.nothing"));
                    },
                },
                Back(scene, app),
            },
        };
    }

    private static Menu InventoryList(GameApp app, MenuScene scene, bool inBag)
    {
        var hub = app.Hub;
        var inv = inBag ? app.Profile.Backpack : app.Profile.Stash;
        return new Menu
        {
            Title = inBag ? app.L.T("hub.lockerBackpack", MathF.Round(hub.BackpackWeight, 1), (int)hub.Capacity) : app.L.T("hub.lockerStash"),
            Build = () =>
            {
                var items = new List<MenuItem>();
                foreach (var id in inv.Items.Keys.OrderBy(k => app.Data.Items.TryGetValue(k, out var d) ? d.Category : "").ThenBy(k => k))
                {
                    var itemId = id;
                    items.Add(new MenuItem
                    {
                        Label = () => app.L.T("hub.lockerItem", ItemName(app, itemId), inv.Count(itemId)),
                        Activate = () => scene.Open(new Menu
                        {
                            Title = ItemName(app, itemId),
                            Build = () => new List<MenuItem>
                            {
                                MenuItem.Of(app.L.T(inBag ? "hub.put1" : "hub.take1"), () =>
                                {
                                    Report(app, inBag ? hub.Deposit(itemId, 1) : hub.Withdraw(itemId, 1));
                                    if (inv.Count(itemId) == 0) scene.Back(false);
                                }),
                                MenuItem.Of(app.L.T(inBag ? "hub.putAll" : "hub.takeAll"), () =>
                                {
                                    Report(app, inBag ? hub.Deposit(itemId, inv.Count(itemId)) : hub.Withdraw(itemId, inv.Count(itemId)));
                                    scene.Back(false);
                                }),
                                Back(scene, app),
                            },
                        }),
                    });
                }
                if (items.Count == 0) items.Add(MenuItem.Of(app.L.T("menu.empty")));
                items.Add(Back(scene, app));
                return items;
            },
        };
    }

    private static Menu Status(GameApp app, MenuScene scene)
    {
        var hub = app.Hub;
        var p = app.Profile;
        var l = app.L;
        return new Menu
        {
            Title = l.T("hub.statusText", hub.StoryProgress, app.Data.Missions.Count, p.Kills, p.Deaths, hub.Have("scrap"),
                p.Charm != null ? ItemName(app, p.Charm) : l.T("hub.charmNone")),
            Build = () =>
            {
                var items = new List<MenuItem>();
                foreach (var w in p.Weapons)
                {
                    var def = app.Data.Weapons[w.Id];
                    var st = hub.Stats(w);
                    var mods = w.Mods.Count == 0 ? "" : app.L.T("hub.mods", string.Join(", ", w.Mods.Select(m => app.L.T(app.Data.Mods[m].NameKey))));
                    items.Add(MenuItem.Of(app.L.T("hub.weaponInfo", app.L.T(def.NameKey), w.Level, (int)MathF.Round(st.Damage),
                        def.Melee ? "-" : st.MagSize.ToString(), def.Melee ? "-" : st.ReloadTime.ToString("0.0"),
                        (int)MathF.Round(st.Noise), mods)));
                }
                items.Add(Back(scene, app));
                return items;
            },
        };
    }

    // ================================================================== results

    /// <param name="ending">The story was just finished: the ending plays before going back.</param>
    public static MenuScene Results(GameApp app, bool success, List<string> lines, bool online = false, bool ending = false)
    {
        void Back()
        {
            if (online) app.BackOnline();
            else app.Reset(Shelter(app));
        }
        void Done()
        {
            if (ending) app.Reset(Ending(app, Back));
            else Back();
        }
        var root = new Menu
        {
            Title = app.L.T(success ? "result.success" : "result.failed"),
            Intro = lines.Count > 0 ? string.Join(". ", lines) : null,
            OnEscape = Done,
            Build = () => new List<MenuItem> { MenuItem.Of(app.L.T(online && app.Net != null ? "result.toRoom" : "result.toShelter"), Done) },
        };
        return new MenuScene(app, root) { Ambience = "hub_ambience" };
    }

    /// <summary>
    /// The ending: the first morning, read paragraph by paragraph (arrow down for the next), then the credits.
    /// Each paragraph is a text key, so a recorded voice line can replace speech.
    /// </summary>
    public static MenuScene Ending(GameApp app, Action done)
    {
        MenuScene scene = null!;
        var l = app.L;
        var paragraphs = Enumerable.Range(1, 20).Select(i => "ending." + i).TakeWhile(l.Has).ToList();
        var root = new Menu
        {
            Title = l.T("ending.title"),
            Intro = paragraphs.Count > 0 ? l.T(paragraphs[0]) : null,
            OnEscape = done,
            Build = () =>
            {
                var items = paragraphs.Select(k => MenuItem.Of(l.T(k), () => app.SayKey(k))).ToList();
                items.Add(MenuItem.Of(l.T("ending.credits"), () => scene.Open(new Menu
                {
                    Title = l.T("ending.credits"),
                    Build = () => Enumerable.Range(1, 20).Select(i => "credits." + i).TakeWhile(l.Has)
                        .Select(k => MenuItem.Of(l.T(k))).Concat(SoundCredits().Select(c => MenuItem.Of(c))).Append(Back(scene, app)).ToList(),
                })));
                items.Add(MenuItem.Of(l.T("ending.back"), done));
                return items;
            },
        };
        scene = new MenuScene(app, root) { Ambience = "morning_ambience" };
        return scene;
    }

    /// <summary>
    /// Sound credits from sounds\CREDITS.csv (written by the audio tool): every source that asks for
    /// attribution (CC BY and the like) is named in the credits.
    /// </summary>
    private static IEnumerable<string> SoundCredits()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "sounds", "CREDITS.csv");
        if (!File.Exists(path)) return Array.Empty<string>();
        try
        {
            return File.ReadAllLines(path).Skip(1)
                .Select(line => line.Split(','))
                .Where(c => c.Length >= 4 && c[3].Contains("BY", StringComparison.OrdinalIgnoreCase))
                .Select(c => $"{c[1].Trim('"')}: {c[2].Trim('"')}, {c[3].Trim('"')}")
                .Distinct().ToList();
        }
        catch (IOException) { return Array.Empty<string>(); }
    }

    // ================================================================== in-mission overlays

    /// <summary>In the city: a shop person or the locker, walked up to (E). Closing it hands the new gear to the server.</summary>
    public static MenuScene ShelterSpot(GameApp app, string spot, Action onClose)
    {
        MenuScene scene = null!;
        var root = new Menu
        {
            Title = app.L.T("spot." + spot),
            Build = () =>
            {
                var inner = spot == "locker" ? Locker(app, scene) : Npc(app, scene, spot);
                return inner.Build();
            },
        };
        scene = new MenuScene(app, root)
        {
            OnRootEscape = () =>
            {
                app.Pop();
                onClose();
            },
        };
        return scene;
    }

    public static MenuScene Pause(GameApp app, MissionScene mission)
    {
        MenuScene scene = null!;
        var survival = mission.World.Mode == WorldMode.Survival;
        var city = mission.World.Mode == WorldMode.City;
        var root = new Menu
        {
            Title = app.L.T("pause.title"),
            OnEscape = app.Pop,
            Build = () =>
            {
                var l = app.L;
                if (city)
                {
                    var safe = mission.World.InSafeZone(mission.World.Player.Pos);
                    var question = l.T(safe ? "pause.leaveCityConfirm" : "pause.leaveCityStreet");
                    return new List<MenuItem>
                    {
                        MenuItem.Of(l.T("pause.resume"), app.Pop),
                        MenuItem.Of(l.T("menu.settings"), () => scene.Open(Settings(app, scene))),
                        MenuItem.Of(l.T("menu.help"), () => app.Say(l.T("help.city"))),
                        MenuItem.Of(l.T("pause.leaveCity"), () => scene.Open(Confirm(app, scene, question, mission.Abandon))),
                    };
                }
                return new List<MenuItem>
                {
                    MenuItem.Of(l.T("pause.resume"), app.Pop),
                    MenuItem.Of(l.T("menu.settings"), () => scene.Open(Settings(app, scene))),
                    MenuItem.Of(l.T("menu.help"), () => app.Say(l.T("help"))),
                    survival
                        ? MenuItem.Of(l.T("pause.toMenu"), mission.Abandon)
                        : MenuItem.Of(l.T("pause.abandon"), () => scene.Open(Confirm(app, scene, l.T("pause.abandon"), mission.Abandon))),
                };
            },
        };
        scene = new MenuScene(app, root);
        return scene;
    }

    private static readonly string[] Usable = { "medkit", "bandage", "stim", "battery", "lure", "sound_bomb", "holy_water", "saisin", "shock_mine" };

    public static MenuScene Bag(GameApp app, MissionScene mission)
    {
        var world = mission.World;
        var bag = world.Player.Bag;
        var root = new Menu
        {
            Title = app.L.T("bag.title"),
            Intro = app.L.T("bag.weight", MathF.Round(bag.Weight(app.Data), 1), (int)world.Rules.Player.CarryCapacity),
            OnEscape = app.Pop,
            Build = () =>
            {
                var items = new List<MenuItem>();
                foreach (var id in Usable.Where(bag.Has))
                {
                    var itemId = id;
                    items.Add(MenuItem.Of(app.L.T("bag.item", ItemName(app, itemId), bag.Count(itemId)), () =>
                    {
                        mission.UseItem(itemId);
                        app.Pop();
                    }));
                }
                foreach (var id in bag.Items.Keys.Where(k => !Usable.Contains(k)).OrderBy(k => k))
                    items.Add(MenuItem.Of(app.L.T("bag.item", ItemName(app, id), bag.Count(id))));
                if (items.Count == 0) items.Add(MenuItem.Of(app.L.T("menu.empty")));
                return items;
            },
        };
        return new MenuScene(app, root);
    }
}
