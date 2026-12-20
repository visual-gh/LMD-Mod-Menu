#if DEBUG
using LMDModMenu.Ui;

namespace LMDModMenu;

/// <summary>Checks of the pure logic. Debug builds only.</summary>
internal static class SelfCheck
{
    public static string Run()
    {
        var failed = new List<string>();
        var count = 0;

        void Check(bool ok, string what)
        {
            count++;
            if (!ok)
            {
                failed.Add(what);
            }
        }

        Check(ModSettings.Words("ThirdPersonDistance") == "Third Person Distance", "an identifier splits into words");
        Check(ModSettings.ModeOf("ThirdPersonFov", new[] { "Original", "ThirdPerson" }) == 1 && ModSettings.ModeOf("LookSpeed", new[] { "Original", "ThirdPerson" }) == -1, "an identifier belongs to the mode it starts with");
        Check(ModSettings.ModeOf("AdjustUpKey", Enum.GetNames(typeof(UnityEngine.KeyCode))) == -1 && ModSettings.ModeOf("Simplest", new[] { "Simple" }) == -1, "a mode is a whole word, so key names like A or D own nothing");
        Check(ModSettings.Keys[0] == UnityEngine.KeyCode.A && ModSettings.Keys.Contains(UnityEngine.KeyCode.F12) && !ModSettings.Keys.Contains(UnityEngine.KeyCode.Mouse0) && !ModSettings.Keys.Contains(UnityEngine.KeyCode.Underscore),
            "key rows list keyboard keys, letters first");
        Check(ModSettings.KeysWith(UnityEngine.KeyCode.Underscore, UnityEngine.KeyCode.Alpha1).Contains(UnityEngine.KeyCode.Underscore), "a key outside the list still shows");
        Check(ModSettings.KeyName(UnityEngine.KeyCode.Alpha1) == "1" && ModSettings.KeyName(UnityEngine.KeyCode.Keypad5) == "Num 5" && ModSettings.KeyName(UnityEngine.KeyCode.UpArrow) == "Up Arrow", "keys read as on the keyboard");
        Check(ModSettings.PageName("LMD Custom Rides") == "Custom Rides" && ModSettings.PageName("Other Mod") == "Other Mod", "a page name drops a leading LMD");
        var held = 1;
        var waits = new Setting("x", null, () => held, v => held = v);
        waits.Set(0);
        Check(waits.Waiting && waits.Get() == 0 && held == 1, "a change waits, and shows");
        waits.Set(1);
        Check(!waits.Waiting, "changed back, nothing waits");
        waits.Set(0);
        waits.Apply();
        Check(!waits.Waiting && held == 0, "apply sets it");
        waits.Set(1);
        waits.Discard();
        Check(!waits.Waiting && waits.Get() == 0 && held == 0, "discard drops it");
        Check(ModSettings.Steps(0f, 1f).SequenceEqual(new[] { 0, 0.1, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8, 0.9, 1 }), "0 to 1 goes by 0.1");
        Check(ModSettings.Steps(70f, 120f).SequenceEqual(new double[] { 70, 75, 80, 85, 90, 95, 100, 105, 110, 115, 120 }), "70 to 120 by 5");
        Check(ModSettings.Steps(0f, 16f)[1] == 2 && ModSettings.Steps(0f, 16f)[^1] == 16, "0 to 16 by 2, and always to the top");
        Check(ModSettings.Nearest(new double[] { 0, 5, 10 }, 6) == 1, "a value between shows the nearest");
        Setting Named(string name) => new(name, null, () => 0, _ => { });
        var choice = Named("Choice");
        var shared = Named("Shared");
        var rows = new List<Setting> { choice, shared };
        ModSettings.Arrange(rows, choice, new List<Setting> { Named("Revealed") });
        Check(rows.Select(r => r.Label).SequenceEqual(new[] { "Shared", "Choice", "Revealed" }), "shared rows go above the mode row, what it reveals right under it");
        rows = new List<Setting> { choice, shared };
        ModSettings.Arrange(rows, choice, new List<Setting>());
        Check(rows[0] == choice, "a mode row that reveals nothing stays where it was declared");
        var page = new ModSettings();
        var shown = new Setting("Shown", new[] { "a", "b", "c" }, () => 0, _ => { }) { Default = 2 };
        var cfgOnly = new Setting("CfgOnly", null, () => 1, _ => { }) { Default = 0 };
        var atDefault = new Setting("AtDefault", null, () => 1, _ => { }) { Default = 1 };
        page.Rows.Add(shown);
        page.Rows.Add(atDefault);
        page.Hidden.Add(cfgOnly);
        page.FillDefaults();
        Check(shown.Waiting && shown.Get() == 2 && cfgOnly.Waiting && cfgOnly.Get() == 0 && !atDefault.Waiting, "Select fills the page and its cfg-only entries with defaults, waiting for Apply");
        Check(ModSettings.Listed(new ListedSteps(), out var listed, out var listedLabel) && listedLabel(listed[1]) == "two" && ModSettings.ListedMode(new ListedSteps()) == "ThirdPerson"
            && !ModSettings.Listed(new MelonLoader.Preferences.ValueRange<float>(0f, 1f), out _, out _) && ModSettings.ListedMode(null) == null, "a validator can list its own steps, labels and mode");

        Check(RowOrder.Fine(new[] { -28f, -92f, -156f }, 64f, 0) && RowOrder.Fine(new[] { -28f, -156f, -220f }, 64f, 1), "rows a pitch apart, a chevron's place kept");
        Check(!RowOrder.Fine(new[] { -28f, -92f, -28f }, 64f, 0) && !RowOrder.Fine(new[] { -28f, -28f }, 64f, 0), "a row on top of another is out of order");

        var window = new ScrollWindow(9);
        window.Follow(0, 5);
        Check(!window.ArrowAbove && !window.ArrowBelow && window.Shows(4), "what fits doesn't scroll");
        window.Follow(0, 20);
        Check(!window.ArrowAbove && window.ArrowBelow && window.Shows(7) && !window.Shows(8), "at the top: 8 rows and a chevron down");
        window.Follow(10, 20);
        Check(window.ArrowAbove && window.ArrowBelow && window.Shows(10) && window.InView.Last - window.InView.First == 6, "in the middle: 7 rows between two chevrons");
        window.Follow(19, 20);
        Check(window.ArrowAbove && !window.ArrowBelow && window.Shows(19), "at the end: a chevron up and no chevron down");
        window.Follow(0, 20);
        Check(!window.ArrowAbove && window.Shows(0), "and back to the top");

        const string loader = "[loader]\ndebug_mode = false\n\n[console]\nhide_warnings = false\nhide_console = false\nconsole_on_top = false\n";
        Check(!LogWindow.Hidden(loader), "the log window's switch reads off");
        Check(LogWindow.Hidden(LogWindow.WithHidden(loader, true)) && LogWindow.WithHidden(loader, true).Contains("console_on_top = false") && LogWindow.WithHidden(LogWindow.WithHidden(loader, true), false) == loader, "and sets, leaving the rest as it was");
        Check(LogWindow.Hidden(LogWindow.WithHidden("[console]\r\nhide_warnings = false\r\n", true)) && LogWindow.Hidden(LogWindow.WithHidden("", true)), "and is added where it's missing");
        return failed.Count == 0 ? $"selfcheck ok ({count} checks)" : $"selfcheck FAILED {failed.Count}/{count}: {string.Join("; ", failed)}";
    }

    private sealed class ListedSteps : MelonLoader.Preferences.ValueValidator
    {
        public object[] Steps => new object[] { 1f, 2f };

        public string Mode => "ThirdPerson";

        public string Label(object value) => (float)value == 1f ? "one" : "two";

        public override bool IsValid(object value) => true;

        public override object EnsureValid(object value) => value;
    }
}
#endif
