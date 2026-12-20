using Il2CppDG.Tweening;
using Il2CppMegagon.Downhill.UI.Screens;
using Il2CppMegagon.Downhill.UI.Screens.Helper;
using Il2CppMegagon.Downhill.UI.Screens.Settings;
using UnityEngine;

namespace LMDModMenu.Ui;

/// <summary>
/// A row of a page. Hidden, it leaves the layout. Disabled, it stays in place, greyed like Custom Rides' rows, and the input skips it.
/// The grey goes on the row's children, because the row's own alpha belongs to the game's slide-in.
/// </summary>
internal sealed class SettingsRow
{
    private const float Dimmed = 0.35f; // Custom Rides' Tokens.Dimmed

    private readonly Func<bool> _visible;
    private readonly Func<bool> _enabled;
    private readonly List<CanvasGroup> _parts = new();
    private readonly SettingsEnum _choice;
    private readonly SettingsToggle _toggle;

    public BaseSettingsEntry Entry { get; }
    public ScreenElement Element { get; }
    public GameObject Root { get; }
    public bool Enabled { get; private set; } = true;

    public bool Visible { get; private set; } = true;

    /// <summary>On the page now, in the window or out of it.</summary>
    public bool OnPage { get; set; } = true;

    /// <summary>Laid out once, so its slide knows where to come to.</summary>
    public bool Placed { get; set; }

    public SettingsRow(GameObject root, Func<bool> visible, Func<bool> enabled)
    {
        Root = root;
        _visible = visible;
        _enabled = enabled;
        Entry = root.GetComponent<BaseSettingsEntry>();
        _choice = Entry.TryCast<SettingsEnum>();
        _toggle = Entry.TryCast<SettingsToggle>();
        Element = root.GetComponent<ScreenElement>();
        for (var i = 0; i < root.transform.childCount; i++)
        {
            var child = root.transform.GetChild(i).gameObject;
            _parts.Add(child.GetComponent<CanvasGroup>() ?? child.AddComponent<CanvasGroup>());
        }
    }

    public bool WantsVisible => _visible();

    public void Settle()
    {
        ToRest();
        var group = Root.GetComponent<CanvasGroup>();
        if (group != null)
        {
            group.alpha = 1f;
        }
    }

    public void ToRest()
    {
        var rect = Root.GetComponent<RectTransform>();
        DOTween.Kill(rect, false);
        if (Rest is { } rest)
        {
            rect.anchoredPosition = rest;
        }
    }

    /// <summary>A slide cut short by another leaves the row off by what was left, so once nothing moves it, it goes back to rest.</summary>
    public void RestWhenStill()
    {
        var rect = Root.GetComponent<RectTransform>();
        if (Rest is { } rest && rect.anchoredPosition != rest && !DOTween.IsTweening(rect, false))
        {
            rect.anchoredPosition = rest;
        }
    }

    /// <summary>Hides it until its turn in the list's slide-in, so it doesn't sit at rest and then jump out to slide in.</summary>
    public void WaitUnseen()
    {
        var group = Root.GetComponent<CanvasGroup>();
        if (group != null)
        {
            DOTween.Kill(group, false);
            group.alpha = 0f;
        }
    }

    private float? _slideX;

    public void KeepSlide()
    {
        var rect = Root.GetComponent<RectTransform>();
        _slideX = Visible && DOTween.IsTweening(rect, false) ? rect.anchoredPosition.x : null;
    }

    /// <summary>
    /// Runs after the canvas layout and before drawing, putting the row back where its slide had it. A layout rebuild resets every row's x,
    /// and the slide carries on by its distance from there, which overshoots and snaps.
    /// </summary>
    public void HoldSlide()
    {
        if (_slideX is { } x && Root.activeInHierarchy)
        {
            var rect = Root.GetComponent<RectTransform>();
            var at = rect.anchoredPosition;
            if (at.x != x)
            {
                rect.anchoredPosition = new Vector2(x, at.y);
            }
        }
    }

    public float? SlideX
    {
        get
        {
            var rect = Root.GetComponent<RectTransform>();
            return DOTween.IsTweening(rect, false) ? rect.anchoredPosition.x : null;
        }
    }

    public void PutAt(float x)
    {
        var rect = Root.GetComponent<RectTransform>();
        rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
        _slideX = x;
    }

    // Where the game's slide-in brings the row, kept by its slide once laid out.
    private Vector2? Rest => Placed ? (_slide ??= Root.GetComponents<UIAnimation_MoveContainer>().FirstOrDefault(m => m.m_moveIn))?.m_rectPosition : null;

    private UIAnimation_MoveContainer _slide;

    /// <summary>
    /// Right after a layout, takes where the row stands now as its rest. The slide remembers the first place it saw, and a row first laid out
    /// under other rows would slide back there.
    /// </summary>
    public void TakeRest()
    {
        if (Rest != null)
        {
            _slide.m_rectPosition = Root.GetComponent<RectTransform>().anchoredPosition;
        }
    }

    /// <summary>Its rest height, which the order guard reads.</summary>
    public float RestY => Rest?.y ?? Root.GetComponent<RectTransform>().anchoredPosition.y;

    public void Show(bool visible)
    {
        Visible = visible;
        Root.SetActive(visible);
    }

    /// <summary>Keeps a hidden row off, since a slide-in started before it hid still switches it on at the end.</summary>
    public void StayHidden()
    {
        if (!Visible && Root.activeSelf)
        {
            Root.SetActive(false);
        }
    }

    /// <summary>True if it has just been enabled or disabled.</summary>
    public bool Refresh()
    {
        var enabled = _enabled();
        if (enabled == Enabled)
        {
            return false;
        }

        Enabled = enabled;
        foreach (var part in _parts)
        {
            part.alpha = enabled ? 1f : Dimmed;
            part.interactable = enabled;
            part.blocksRaycasts = enabled;
        }

        // Out of the screen's list, it would never be told to put its chevrons out.
        if (_choice != null && !enabled)
        {
            _choice.m_leftArrow.interactable = false;
            _choice.m_rightArrow.interactable = false;
        }

        return true;
    }

    public void ShowValue()
    {
        _choice?.Method_Public_Virtual_Void_3();
        _toggle?.Method_Public_Virtual_Void_3();
    }

    /// <summary>
    /// Tells a row that missed the screen's notice that the page got or lost the input, or its chevrons stay wrong. Only on a change, since it
    /// also sets the label's colour and would take the green off the selected row.
    /// </summary>
    public void TellInput(bool on)
    {
        if (HasInput == on)
        {
            return;
        }

        if (on)
        {
            _choice?.Method_Public_Virtual_Void_1();
            _toggle?.Method_Public_Virtual_Void_1();
            ShowValue();
        }
        else
        {
            _choice?.Method_Public_Virtual_Void_2();
            _toggle?.Method_Public_Virtual_Void_2();
        }
    }

    /// <summary>The same flag on either kind of row, where the game sets it as the row gets the input.</summary>
    public bool HasInput => _choice != null ? _choice.field_Private_Boolean_0 : _toggle != null && _toggle.field_Private_Boolean_2;
}
