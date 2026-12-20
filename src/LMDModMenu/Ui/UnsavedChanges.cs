using HarmonyLib;
using Il2CppMegagon.Downhill.UI.Screens;
using UnityEngine;

namespace LMDModMenu.Ui;

/// <summary>
/// Changes that wait for the Options screen's own Apply button and unsaved-changes pop-up. The screen checks two "unsaved" flags: one is held up
/// while something here waits, so the screen's buttons act on these changes too.
/// </summary>
internal sealed class UnsavedChanges
{
    private static UnsavedChanges _current;

    private readonly SettingsScreen _screen;
    private readonly Func<bool> _waiting;
    private readonly Action _apply;
    private readonly Action _discard;
    private bool _holding;
    private GameObject _popUp;

    /// <summary>The screen's "unsaved changes" pop-up is up: its buttons have the input.</summary>
    public bool PopUpShown => (_popUp ??= _screen.transform.Find("SettingsMenu/WarningPopUp")?.gameObject) != null && _popUp.activeInHierarchy;

    public UnsavedChanges(SettingsScreen screen, Func<bool> waiting, Action apply, Action discard)
    {
        _screen = screen;
        _waiting = waiting;
        _apply = apply;
        _discard = discard;
        _current = this;
    }

    /// <summary>Per frame. The game clears the flag when its settings return to what they were, so it is held up again while something waits.</summary>
    public void Update()
    {
        var settings = _screen.field_Private_UserSettings_0;
        var waiting = _waiting();
        if (waiting && !settings.isDirty)
        {
            _holding = true;
            settings.isDirty = true;
            _screen.Method_Private_Void_0();
        }
        else if (!waiting && _holding)
        {
            _holding = false;
            settings.isDirty = settings.Method_Private_Boolean_PDM_0();
            _screen.Method_Private_Void_0();
        }
    }

    private static void Applied(SettingsScreen screen)
    {
        if (_current != null && _current._screen.Pointer == screen.Pointer)
        {
            _current._apply();
            _current.Update();
        }
    }

    [HarmonyPatch(typeof(SettingsScreen), nameof(SettingsScreen.OnButton_ApplyChanges))]
    private static class Apply
    {
        private static void Postfix(SettingsScreen __instance) => Applied(__instance);
    }

    [HarmonyPatch(typeof(SettingsScreen), nameof(SettingsScreen.OnButton_PopUpApplyChanges))]
    private static class PopUpApply
    {
        private static void Postfix(SettingsScreen __instance) => Applied(__instance);
    }

    [HarmonyPatch(typeof(SettingsScreen), nameof(SettingsScreen.OnButton_PopUpDiscard))]
    private static class PopUpDiscard
    {
        private static void Postfix(SettingsScreen __instance)
        {
            if (_current != null && _current._screen.Pointer == __instance.Pointer)
            {
                _current._discard();
                _current.Update();
            }
        }
    }
}
