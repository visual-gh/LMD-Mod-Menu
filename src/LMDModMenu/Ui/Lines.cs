using HarmonyLib;
using Il2CppMegagon.Downhill;
using Il2CppMegagon.Downhill.Managers;
using Il2CppMegagon.Downhill.UI;
using Il2CppTMPro;
using UnityEngine;

namespace LMDModMenu.Ui;

/// <summary>The game's rows show text by line key only, so each label gets a key here, added to the game's text table and to the lookups that bypass it.</summary>
internal static class Lines
{
    private const string Prefix = "LMDMODS_";

    // A key the game's own table always has. Once it's there but ours are gone, the table was reloaded for another language.
    private const string Probe = "MODIFIER_MIRRORMODE";

    private static readonly Dictionary<string, string> Known = new();
    private static int _published;

    public static string Key(string text)
    {
        var key = Prefix + text.ToUpperInvariant();
        Known[key] = text;
        return key;
    }

    /// <summary>Per frame, since new lines come with each build and the game reloads its table for another language.</summary>
    public static void Publish()
    {
        var manager = Manager<LocalizationManager>.prop_T_0;
        if (manager == null || Known.Count == 0)
        {
            return;
        }

        var fresh = Known.Count != _published;
        _published = Known.Count;
        var any = Known.Keys.First();
        var reloaded = false;
        foreach (var table in new[] { manager.field_Private_Dictionary_2_String_String_0, manager.field_Private_Dictionary_2_String_String_1 })
        {
            if (table == null || !table.ContainsKey(Probe) || (!fresh && table.ContainsKey(any)))
            {
                continue;
            }

            reloaded |= !fresh;
            foreach (var (key, text) in Known)
            {
                table[key] = text;
            }
        }

        if (reloaded)
        {
            Relabel();
        }
    }

    // The game relabelled them while the new table didn't have the lines yet.
    private static void Relabel()
    {
        foreach (var label in Resources.FindObjectsOfTypeAll<TextMeshProLocalized>())
        {
            if (label.m_locaKeyString != null && Known.TryGetValue(label.m_locaKeyString.ToUpperInvariant(), out var text) && label.GetComponent<TMP_Text>() is { } shown)
            {
                shown.text = text;
            }
        }
    }

    // Loads the table for a language and relabels everything, before Update could put the lines back.
    [HarmonyPatch(typeof(LocalizationManager), nameof(LocalizationManager.Method_Private_Void_Language_0))]
    private static class LanguageLoad
    {
        private static void Postfix() => Publish();
    }

    [HarmonyPatch(typeof(LocalizationManager), nameof(LocalizationManager.Method_Public_Static_String_String_0))]
    private static class Lookup
    {
        private static bool Prefix(string __0, ref string __result)
        {
            if (__0 == null || !__0.StartsWith(Lines.Prefix, StringComparison.OrdinalIgnoreCase) || !Known.TryGetValue(__0.ToUpperInvariant(), out var text))
            {
                return true;
            }

            __result = text;
            return false;
        }
    }
}
