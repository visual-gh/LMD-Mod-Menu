using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using MelonLoader;
using MelonLoader.Preferences;
using UnityEngine;

namespace LMDModMenu;

/// <summary>
/// A mod's settings page: its title, its rows, and the Enabled switch, which sits on the title line and takes the rest off the page when off.
/// The first enum that isn't a key is the mode row. An entry whose name starts with one of its values, as a whole word, or whose validator names
/// one as its Mode, shows only while that value is chosen.
/// </summary>
internal sealed class ModSettings
{
    public string Title;
    public Setting Enabled;

    /// <summary>Why the Enabled switch is held on just now, read from the mod's <see cref="LockedEntry"/>, or empty.</summary>
    public Func<string> Locked = () => null;

    public const string LockedEntry = "EnabledLocked";
    public readonly List<Setting> Rows = new();

    /// <summary>Cfg-only entries, reset by Defaults too. Each is 0 at its default and 1 otherwise. Entries marked "Not a setting" are left out.</summary>
    public readonly List<Setting> Hidden = new();

    /// <summary>Puts every setting at its default as a change waiting for Apply, leaving Enabled as it is.</summary>
    public void FillDefaults()
    {
        foreach (var setting in Rows.Concat(Hidden))
        {
            setting.Set(setting.Default);
        }
    }

    /// <summary>The phrase in an entry's description that asks for a restart hint once a change of it is applied.</summary>
    public const string RestartPhrase = "Needs a restart";

    /// <summary>The phrase in a hidden entry's description that marks state kept in the cfg, which Defaults leaves alone.</summary>
    public const string NotSettingPhrase = "Not a setting";

    /// <summary>The settings of a category, or null if it has none to show.</summary>
    public static ModSettings From(MelonPreferences_Category category)
    {
        var mod = new ModSettings { Title = PageName(string.IsNullOrEmpty(category.DisplayName) ? Words(category.Identifier) : category.DisplayName) };
        Setting modeRow = null;
        string[] modes = null;
        var ofModes = new List<Setting>();
        foreach (var entry in category.Entries)
        {
            if (entry.Identifier == LockedEntry && entry.BoxedValue is string)
            {
                mod.Locked = () => entry.BoxedValue as string;
                continue;
            }

            if (entry.IsHidden && !Has(entry.Description, NotSettingPhrase))
            {
                mod.Hidden.Add(HiddenSetting(category, entry));
            }

            var row = entry.IsHidden ? null : Row(category, entry);
            if (row == null)
            {
                continue;
            }

            row.NeedsRestart = Has(entry.Description, RestartPhrase);

            var mode = modes == null ? -1 : ModeOf(ListedMode(entry.Validator) ?? entry.Identifier, modes);
            if (entry.Identifier == "Enabled" && entry.BoxedValue is bool)
            {
                mod.Enabled = row;
            }
            else if (mode >= 0)
            {
                row.ShowsWhen = () => modeRow.Get() == mode;
                ofModes.Add(row);
            }
            else
            {
                mod.Rows.Add(row);
                if (modes == null && entry.BoxedValue is Enum and not KeyCode)
                {
                    modeRow = row;
                    modes = Enum.GetNames(entry.BoxedValue.GetType());
                }
            }
        }

        Arrange(mod.Rows, modeRow, ofModes);
        return mod.Enabled == null && mod.Rows.Count == 0 ? null : mod;
    }

    private static bool Has(string description, string phrase) => description != null && description.Contains(phrase, StringComparison.OrdinalIgnoreCase);

    // The typed entry's DefaultValue, read by name.
    private static object DefaultOf(MelonPreferences_Entry entry) => entry.GetType().GetProperty("DefaultValue")?.GetValue(entry);

    private static Setting HiddenSetting(MelonPreferences_Category category, MelonPreferences_Entry entry) =>
        new(entry.Identifier, null, () => Equals(entry.BoxedValue, DefaultOf(entry)) ? 0 : 1, v =>
        {
            if (v == 0)
            {
                entry.ResetToDefault();
                category.SaveToFile(false);
            }
        });

    /// <summary>Puts the mode row under the shared rows and its mode's rows under it. A mode row that reveals nothing stays where it was declared.</summary>
    public static void Arrange(List<Setting> rows, Setting modeRow, List<Setting> ofModes)
    {
        if (ofModes.Count > 0)
        {
            rows.Remove(modeRow);
            rows.Add(modeRow);
        }

        rows.AddRange(ofModes);
    }

    /// <summary>Whole words only: "SimpleSpeed" is Simple's, "Simplest" isn't.</summary>
    public static int ModeOf(string identifier, string[] modes) => Array.FindIndex(modes, m =>
        identifier.StartsWith(m, StringComparison.Ordinal) && (identifier.Length == m.Length || !char.IsLower(identifier[m.Length])));

    private static Setting Row(MelonPreferences_Category category, MelonPreferences_Entry entry)
    {
        var label = !string.IsNullOrEmpty(entry.DisplayName) && entry.DisplayName != entry.Identifier ? entry.DisplayName : Words(entry.Identifier);
        void Save(object value)
        {
            entry.BoxedValue = value;
            category.SaveToFile(false);
        }

        switch (entry.BoxedValue)
        {
            case KeyCode key:
                var shipped = DefaultOf(entry) is KeyCode d ? d : KeyCode.None;
                var keys = KeysWith(key, shipped);
                return new Setting(label, keys.Select(KeyName).ToArray(), () => Array.IndexOf(keys, (KeyCode)entry.BoxedValue), v => Save(keys[v]))
                {
                    Default = Array.IndexOf(keys, shipped),
                };
            case bool:
                return new Setting(label, null, () => (bool)entry.BoxedValue ? 1 : 0, v => Save(v != 0)) { Default = DefaultOf(entry) is true ? 1 : 0 };
            case Enum value:
                var type = value.GetType();
                var names = Enum.GetNames(type);
                return new Setting(label, names.Select(n => type.GetField(n).GetCustomAttribute<DescriptionAttribute>()?.Description ?? Words(n)).ToArray(), () => Array.IndexOf(names, entry.BoxedValue.ToString()), v => Save(Enum.Parse(type, names[v])))
                {
                    Default = Math.Max(0, Array.IndexOf(names, DefaultOf(entry)?.ToString())),
                };
        }

        if (Listed(entry.Validator, out var steps, out var name))
        {
            var values = steps.Select(s => Convert.ToDouble(s, CultureInfo.InvariantCulture)).ToArray();
            return new Setting(label, steps.Select(name).ToArray(), () => Nearest(values, Convert.ToDouble(entry.BoxedValue, CultureInfo.InvariantCulture)), v => Save(steps[v]))
            {
                Default = Nearest(values, Convert.ToDouble(DefaultOf(entry), CultureInfo.InvariantCulture)),
            };
        }

        return Range(entry.Validator, out var min, out var max) && IsNumber(entry.BoxedValue) ? Number(label, entry, min, max, Save) : null;
    }

    /// <summary>Keyboard keys in the order a player looks for them. KeyCode itself has some 300 names, mouse and joystick buttons and shifted symbols among them.</summary>
    public static readonly KeyCode[] Keys = Enumerable.Range(0, 26).Select(i => KeyCode.A + i)
        .Concat(Enumerable.Range(0, 10).Select(i => KeyCode.Alpha0 + i))
        .Concat(Enumerable.Range(0, 12).Select(i => KeyCode.F1 + i))
        .Concat(new[] { KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow })
        .Concat(Enumerable.Range(0, 10).Select(i => KeyCode.Keypad0 + i))
        .Concat(new[]
        {
            KeyCode.KeypadPlus, KeyCode.KeypadMinus, KeyCode.KeypadMultiply, KeyCode.KeypadDivide, KeyCode.KeypadPeriod, KeyCode.KeypadEnter,
            KeyCode.Space, KeyCode.Return, KeyCode.Tab, KeyCode.Backspace, KeyCode.Delete, KeyCode.Insert, KeyCode.Home, KeyCode.End, KeyCode.PageUp, KeyCode.PageDown,
            KeyCode.LeftShift, KeyCode.RightShift, KeyCode.LeftControl, KeyCode.RightControl, KeyCode.LeftAlt, KeyCode.RightAlt,
            KeyCode.Minus, KeyCode.Equals, KeyCode.LeftBracket, KeyCode.RightBracket, KeyCode.Semicolon, KeyCode.Quote, KeyCode.BackQuote,
            KeyCode.Comma, KeyCode.Period, KeyCode.Slash, KeyCode.Backslash, KeyCode.None,
        }).ToArray();

    /// <summary>Controller buttons in the order Unity numbers them on an Xbox controller.</summary>
    public static readonly KeyCode[] PadButtons = Enumerable.Range(0, 10).Select(i => KeyCode.JoystickButton0 + i).ToArray();
    private static readonly string[] PadButtonNames = { "A", "B", "X", "Y", "LB", "RB", "Back", "Start", "LS", "RS" };

    /// <summary>The list, plus the current and shipped keys if they aren't in it, so the row shows what the cfg holds. Controller keys list the buttons.</summary>
    public static KeyCode[] KeysWith(KeyCode current, KeyCode shipped) =>
        (IsPadButton(shipped) ? PadButtons : Keys).Concat(new[] { current, shipped }).Distinct().ToArray();

    public static bool IsPadButton(KeyCode key) => key >= KeyCode.JoystickButton0 && key <= KeyCode.JoystickButton19;

    public static string KeyName(KeyCode key) => key switch
    {
        >= KeyCode.JoystickButton0 and <= KeyCode.JoystickButton9 => PadButtonNames[key - KeyCode.JoystickButton0],
        >= KeyCode.Alpha0 and <= KeyCode.Alpha9 => ((int)(key - KeyCode.Alpha0)).ToString(CultureInfo.InvariantCulture),
        >= KeyCode.Keypad0 and <= KeyCode.Keypad9 => "Num " + (int)(key - KeyCode.Keypad0),
        _ => Words(key.ToString()),
    };

    /// <summary>A validator that lists its values by name, with <c>object[] Steps</c> and <c>string Label(object)</c>, so a mod needs no reference to this one.</summary>
    internal static bool Listed(ValueValidator validator, out object[] steps, out Func<object, string> label)
    {
        steps = null;
        label = null;
        var type = validator?.GetType();
        var labelMethod = type?.GetMethod("Label", new[] { typeof(object) });
        if (type?.GetProperty("Steps")?.GetValue(validator) is not object[] listed || listed.Length == 0 || labelMethod?.ReturnType != typeof(string))
        {
            return false;
        }

        steps = listed;
        label = value => (string)labelMethod.Invoke(validator, new[] { value });
        return true;
    }

    /// <summary>A validator's <c>string Mode</c>, naming the mode its row shows under when the identifier doesn't start with it.</summary>
    public static string ListedMode(ValueValidator validator) => validator?.GetType().GetProperty("Mode")?.GetValue(validator) as string;

    private static Setting Number(string label, MelonPreferences_Entry entry, double min, double max, Action<object> save)
    {
        var steps = Steps(min, max);
        var type = entry.BoxedValue.GetType();
        return new Setting(label, steps.Select(s => s.ToString("0.##", CultureInfo.InvariantCulture)).ToArray(),
            () => Nearest(steps, Convert.ToDouble(entry.BoxedValue, CultureInfo.InvariantCulture)),
            v => save(Convert.ChangeType(steps[v], type, CultureInfo.InvariantCulture)))
        {
            Default = Nearest(steps, Convert.ToDouble(DefaultOf(entry), CultureInfo.InvariantCulture)),
        };
    }

    private static bool IsNumber(object value) => value is float or double or int or long or short or byte or decimal or uint;

    // ValueRange<T> of any number, read by name since T is the entry's type.
    private static bool Range(ValueValidator validator, out double min, out double max)
    {
        min = max = 0;
        var type = validator?.GetType();
        if (type == null || !type.IsGenericType || type.GetGenericTypeDefinition() != typeof(ValueRange<>))
        {
            return false;
        }

        min = Convert.ToDouble(type.GetProperty(nameof(ValueRange<int>.MinValue)).GetValue(validator), CultureInfo.InvariantCulture);
        max = Convert.ToDouble(type.GetProperty(nameof(ValueRange<int>.MaxValue)).GetValue(validator), CultureInfo.InvariantCulture);
        return max > min;
    }

    /// <summary>From the bottom of the range to the top, by a round number near a tenth of it.</summary>
    public static double[] Steps(double min, double max)
    {
        var tenth = (max - min) / 10.0;
        var power = Math.Pow(10.0, Math.Floor(Math.Log10(tenth)));
        var step = new[] { 1.0, 2.0, 2.5, 5.0, 10.0 }.Select(n => n * power).OrderBy(s => Math.Abs(s - tenth)).First();
        var steps = new List<double>();
        for (var i = 0; ; i++)
        {
            var value = min + i * step;
            if (value >= max - step * 0.01)
            {
                break;
            }

            steps.Add(Math.Round(value, 6));
        }

        steps.Add(max);
        return steps.ToArray();
    }

    /// <summary>Shows the nearest step, so a hand-edited config isn't changed until it's stepped.</summary>
    public static int Nearest(double[] values, double value)
    {
        var best = 0;
        for (var i = 1; i < values.Length; i++)
        {
            if (Math.Abs(values[i] - value) < Math.Abs(values[best] - value))
            {
                best = i;
            }
        }

        return best;
    }

    /// <summary>Drops a leading "LMD ", since every page is a mod and the row is short.</summary>
    public static string PageName(string name) => Regex.Replace(name, "^LMD ", "");

    public static string Words(string identifier) => Regex.Replace(identifier, "(?<=[a-z0-9])(?=[A-Z])", " ");
}
