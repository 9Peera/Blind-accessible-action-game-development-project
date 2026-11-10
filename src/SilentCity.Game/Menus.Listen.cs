namespace SilentCity.Game;

/// <summary>
/// The listening room (Settings): every recorded voice line and every sound effect, playable on demand, so the
/// sound team can hear their files in the game without playing up to that point in the story.
/// </summary>
internal static partial class Menus
{
    private static string VoiceFile(GameApp app, string key) =>
        Path.Combine(AppContext.BaseDirectory, "sounds", "voice", app.L.Code, key + ".wav");

    public static Menu ListeningRoom(GameApp app, MenuScene scene)
    {
        var l = app.L;
        return new Menu
        {
            Title = l.T("settings.listen"),
            IntroKey = "listen.help",
            Build = () =>
            {
                var all = SilentCity.Core.VoiceGroups.AllKeys(app.L);
                var done = all.Count(k => File.Exists(VoiceFile(app, k)));
                var sfx = SoundSynth.All.Keys.Count(app.Audio.IsRecorded);
                return new List<MenuItem>
                {
                    MenuItem.Of(app.L.T("listen.voice", done, all.Count), () => scene.Open(VoiceGroupsMenu(app, scene))),
                    MenuItem.Of(app.L.T("listen.sfx", sfx, SoundSynth.All.Count), () => scene.Open(SoundsMenu(app, scene))),
                    Back(scene, app),
                };
            },
        };
    }

    private static Menu VoiceGroupsMenu(GameApp app, MenuScene scene) => new()
    {
        Title = app.L.T("listen.voiceTitle"),
        Build = () =>
        {
            var items = new List<MenuItem>();
            foreach (var (key, pattern) in SilentCity.Core.VoiceGroups.All)
            {
                var keys = SilentCity.Core.VoiceGroups.Keys(app.L, pattern);
                if (keys.Count == 0) continue;
                var done = keys.Count(k => File.Exists(VoiceFile(app, k)));
                items.Add(MenuItem.Of(app.L.T("listen.group", app.L.T(key), done, keys.Count),
                    () => scene.Open(VoiceLinesMenu(app, scene, app.L.T(key), keys))));
            }
            items.Add(Back(scene, app));
            return items;
        },
    };

    private static Menu VoiceLinesMenu(GameApp app, MenuScene scene, string title, List<string> keys) => new()
    {
        Title = title,
        Build = () =>
        {
            var items = keys.Select(k => MenuItem.Of(
                app.L.T(File.Exists(VoiceFile(app, k)) ? "listen.recorded" : "listen.missing", k),
                // A recording plays; a line not yet recorded is read by the screen reader, as in the game.
                () => app.SayLine(app.L.Raw(k) ?? k, k, true))).ToList();
            items.Add(Back(scene, app));
            return items;
        },
    };

    private static Menu SoundsMenu(GameApp app, MenuScene scene)
    {
        var picked = new Dictionary<string, int>();
        string Label(string name)
        {
            var n = app.Audio.VariantCount(name);
            var i = picked.GetValueOrDefault(name) + 1;
            return app.L.T(app.Audio.IsRecorded(name) ? "listen.real" : "listen.synth", name, i, n);
        }
        void Play(string name, int step)
        {
            var n = Math.Max(1, app.Audio.VariantCount(name));
            var i = ((picked.GetValueOrDefault(name) + step) % n + n) % n;
            picked[name] = i;
            app.Audio.PlayVariant(name, i);
        }
        return new Menu
        {
            Title = app.L.T("listen.sfxTitle"),
            Build = () =>
            {
                var items = SoundSynth.All.Keys.Select(name => new MenuItem
                {
                    Label = () => Label(name),
                    // Enter plays the version shown; Left and Right step through the versions.
                    Activate = () => Play(name, 0),
                    Adjust = d => Play(name, d),
                }).ToList();
                items.Add(Back(scene, app));
                return items;
            },
        };
    }
}
