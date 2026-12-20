using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using MelonLoader;
using MelonLoader.Utils;

namespace LMDModMenu;

/// <summary>MelonLoader's log window as a setting. Loader.cfg stays the truth, read once at start, and the setting only writes to it.</summary>
internal static class LogWindow
{
    private const string Key = "hide_console";

    public static void Init()
    {
        var path = Path.Combine(MelonEnvironment.UserDataDirectory, "Loader.cfg");
        var category = MelonPreferences.CreateCategory("LMDModMenu", "LMD Mod Menu");
        category.SetFilePath(Path.Combine(MelonEnvironment.UserDataDirectory, "LMDModMenu.cfg"));
        var show = category.CreateEntry("ShowLogWindow", false, "Show Log Window", "MelonLoader's log window. Off hides it at once. On shows it again, or from the next start if the game started without it.");
        var version = category.CreateEntry("SettingsVersion", 0, description: "Which version of these settings this file holds. Not a setting: leave it be.", is_hidden: true);
        ValueDisplay.Init(category);
        if (File.Exists(path))
        {
            show.Value = !Hidden(File.ReadAllText(path));
        }

        show.OnEntryValueChanged.Subscribe((_, value) =>
        {
            try
            {
                File.WriteAllText(path, WithHidden(File.Exists(path) ? File.ReadAllText(path) : "", !value));

                // A game started without the window has none to show, and neither does anything but Windows.
                if (OperatingSystem.IsWindows() && GetConsoleWindow() is var window && window != IntPtr.Zero)
                {
                    ShowWindow(window, value ? 5 : 0);
                }
                else if (value)
                {
                    ModsCategory.NeedsRestart("Mod Menu");
                }
            }
            catch (Exception e)
            {
                Mod.Log.Warning("couldn't change the log window: " + e.Message);
            }
        });

        // Once per file. Files from before version 1 still hold the old defaults, window shown and values off.
        if (version.Value < 1)
        {
            show.Value = false;
            ValueDisplay.TurnOn();
            version.Value = 1;
            category.SaveToFile(false);
        }
    }

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetConsoleWindow();

    // command 5 shows, 0 hides
    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr window, int command);

    public static bool Hidden(string config) => Regex.IsMatch(config, $@"(?m)^\s*{Key}\s*=\s*true\b");

    /// <summary>Loader.cfg text with the switch set and the rest untouched. MelonLoader fills in whatever a short file leaves out.</summary>
    public static string WithHidden(string config, bool hidden)
    {
        var value = hidden ? "true" : "false";
        var line = new Regex($@"(?m)^\s*{Key}\s*=.*?(\r?)$");
        if (line.IsMatch(config))
        {
            return line.Replace(config, m => $"{Key} = {value}{m.Groups[1].Value}");
        }

        var section = new Regex(@"(?m)^\[console\][ \t]*(\r?)$");
        return section.IsMatch(config)
            ? section.Replace(config, m => $"[console]{m.Groups[1].Value}\n{Key} = {value}{m.Groups[1].Value}", 1)
            : config + $"\n[console]\n{Key} = {value}\n";
    }
}
