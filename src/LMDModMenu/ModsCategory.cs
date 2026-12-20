using HarmonyLib;
using Il2CppMegagon.Downhill.UI.Screens;
using LMDModMenu.Ui;
using MelonLoader;
using UnityEngine;

namespace LMDModMenu;

/// <summary>The Mods category of the current Options screen, with a row to pick the mod and that mod's rows below.</summary>
internal static class ModsCategory
{
    private const string LayoutName = "Layout_Settings_Mods";

    private static SettingsPage _page;
    private static SettingsScreen _screen;
    private static UnsavedChanges _changes;
    private static HeaderToggle _enabled;
    private static List<ModSettings> _mods;
    private static int _picked;
    private static bool _failed;
    private static PageHint _defaultsHint;
    private static PageHint _restartHint;
    private static bool _screenWasShown = true;
    private static bool _idle;

    // Titles of pages with an applied change that needs a restart, for the rest of this run.
    private static readonly HashSet<string> Restart = new();

    public static void NeedsRestart(string title) => Restart.Add(title);

    public static void Guarded(Action work)
    {
        if (_failed)
        {
            return;
        }

        try
        {
            work();
        }
        catch (Exception e)
        {
            // Logged once. The game's settings are untouched.
            _failed = true;
            MelonLogger.Warning("Mods settings off: " + e);
        }
    }

    public static void Update()
    {
        Lines.Publish();
        Pad.Poll();

        // While the settings screen is hidden, one frame settles what hides with it, then nothing runs until it shows again.
        var screenShown = _screen != null && _screen.gameObject.activeInHierarchy;
        _idle = !screenShown && !_screenWasShown;
        _screenWasShown = screenShown;
        if (_idle)
        {
            return;
        }

        if (_screen != null && _page != null)
        {
            _page.Update();
            _enabled.Update(_mods[_picked].Enabled, _page.HasFocus);
            _changes.Update();
            var mod = _mods[_picked];
            var shown = _page.Layout.gameObject.activeInHierarchy;

            var rows = mod.Rows.Count > 0 && (mod.Enabled == null || mod.Enabled.Get() != 0);

            // View or Delete fills the page with defaults that wait for Apply like any change. Backspace is Back here, hence Delete.
            if (rows && _page.HasFocus && !_changes.PopUpShown && (Pad.BackPressed || Input.GetKeyDown(KeyCode.Delete)))
            {
                mod.FillDefaults();
                _page.ShowValues();
            }

            Il2CppTMPro.TMP_SpriteAsset atlas = null;
            _defaultsHint.Update(shown && rows, HeaderToggle.UsingGamepad ? PageHint.Glyph(_screen, "Defaults", out atlas) : PageHint.Key("Del", "Defaults"), atlas);
            _restartHint.Update(shown && Restart.Contains(mod.Title), "Restart the game to apply.");
        }
    }

    public static void LateUpdate()
    {
        if (!_idle && _screen != null && _page != null)
        {
            _page.LateUpdate();
        }
    }

    public static void Build(SettingsScreen screen)
    {
        if (screen.m_categoriesLayout == null || screen.m_categoriesLayout.childCount == 0 || screen.m_settingsEntries.Find(LayoutName) != null)
        {
            return;
        }

        var mods = MelonPreferences.Categories.Select(ModSettings.From).Where(m => m != null).ToList();
        if (mods.Count == 0)
        {
            return;
        }

        _screen = screen;
        _picked = 0;
        _page = new SettingsPage(screen, Lines.Key("Mods"), LayoutName);
        _page.AddChoice(Lines.Key("Mod"), mods.Select(m => Lines.Key(m.Title)).ToArray(), () => _picked, v => _picked = v, () => true, () => true);
        for (var i = 0; i < mods.Count; i++)
        {
            var index = i;
            var mod = mods[i];
            foreach (var row in mod.Rows)
            {
                // A mod switched off takes its rows off the page, and they slide back in when it's switched on.
                Add(row, () => _picked == index && row.Shows() && (mod.Enabled == null || mod.Enabled.Get() != 0), () => true);
            }
        }

        _page.Finish();
        _page.AddNote(() =>
            mods[_picked].Locked() is { Length: > 0 } locked ? locked
            : mods[_picked].Enabled is { } enabled && enabled.Get() == 0 ? "Enable the mod to change its settings."
            : mods[_picked].Rows.Count == 0 ? "No settings to change here."
            : null);
        _mods = mods;
        _enabled = new HeaderToggle(screen, _page.Layout, "Enabled");
        var settings = mods.SelectMany(m => m.Enabled == null ? m.Rows : m.Rows.Prepend(m.Enabled)).ToList();
        var all = settings.Concat(mods.SelectMany(m => m.Hidden)).ToList();
        _changes = new UnsavedChanges(screen, () => all.Any(s => s.Waiting), () =>
        {
            // Restart-only changes the mod kept, the Enabled switch included. A mod may refuse one and put its value back.
            var restarts = mods.SelectMany(m => (m.Enabled == null ? m.Rows : m.Rows.Prepend(m.Enabled)).Where(s => s.Waiting && s.NeedsRestart).Select(s => (m, s, wanted: s.Get()))).ToList();
            all.ForEach(s => s.Apply());
            foreach (var (mod, setting, wanted) in restarts.Where(r => r.s.Get() == r.wanted))
            {
                Restart.Add(mod.Title);
            }
        }, () =>
        {
            all.ForEach(s => s.Discard());
            _page.ShowValues();
        });
        _defaultsHint = PageHint.TopLeft(screen, _page.Layout);
        _restartHint = PageHint.Footer(screen);
        Lines.Publish();
        Mod.Log.Msg($"Mods settings: {string.Join(", ", mods.Select(m => m.Title))}");
    }

    private static void Add(Setting row, Func<bool> visible, Func<bool> enabled)
    {
        if (row.Values == null)
        {
            _page.AddToggle(Lines.Key(row.Label), () => row.Get() != 0, v => row.Set(v ? 1 : 0), visible, enabled);
        }
        else
        {
            _page.AddChoice(Lines.Key(row.Label), row.Values.Select(Lines.Key).ToArray(), row.Get, row.Set, visible, enabled);
        }
    }

    // SettingsScreen.Method_Private_Void_1 builds the categories when the screen starts.
    [HarmonyPatch(typeof(SettingsScreen), nameof(SettingsScreen.Method_Private_Void_1))]
    private static class ScreenInit
    {
        private static void Postfix(SettingsScreen __instance) => Guarded(() => Build(__instance));
    }
}
