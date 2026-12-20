using Il2CppMegagon.Downhill.UI.Screens;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LMDModMenu.Ui;

/// <summary>A line of text on the Options screen, "[Del] Defaults" on the title line or the restart hint in the footer, in the rows' font.</summary>
internal sealed class PageHint
{
    private const string OrangeHex = "#e9ac50";

    // The same title line as HeaderToggle's. The offset puts this full-width label on the same baseline.
    private const float AboveRows = 86f;
    private const float BaselineOffset = -1f;

    // The name of the pad's View button in each atlas the game picks per pad type.
    private static readonly string[] SelectGlyphs = { "Back", "View", "Share", "Switch_Minus", "Select", "Minus" };

    private readonly GameObject _root;
    private readonly TextMeshProUGUI _text;

    private PageHint(SettingsScreen screen, RectTransform parent, Vector2 anchor, Vector2 at, Vector2 size, TextAlignmentOptions alignment, Color color)
    {
        _root = new GameObject("PageHint");
        var rect = _root.AddComponent<RectTransform>();
        rect.SetParent(parent, false);
        _root.AddComponent<LayoutElement>().ignoreLayout = true;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(anchor.x, 0.5f);
        rect.anchoredPosition = at;
        rect.sizeDelta = size;

        var source = screen.m_settingsEntryToggle.transform.Find("TextMeshPro Text_SettingsLabel");
        var label = UnityEngine.Object.Instantiate(source.gameObject, rect, false);
        foreach (var part in label.GetComponents<MonoBehaviour>().Where(c => c.GetIl2CppType().Name == "TextMeshProLocalized" || c.GetIl2CppType().Name == "ContentSizeFitter"))
        {
            UnityEngine.Object.DestroyImmediate(part);
        }

        var labelRect = label.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.pivot = new Vector2(0.5f, 0.5f);
        labelRect.anchoredPosition = new Vector2(0f, BaselineOffset);
        labelRect.sizeDelta = Vector2.zero;
        _text = label.GetComponent<TextMeshProUGUI>();
        var rowLabel = source.GetComponent<TextMeshProUGUI>();
        _text.fontSize = rowLabel.enableAutoSizing ? rowLabel.fontSizeMax : rowLabel.fontSize;
        _text.enableAutoSizing = false;
        _text.enableWordWrapping = false;
        _text.alignment = alignment;
        _text.color = color;
        _text.raycastTarget = false;
        _root.SetActive(false);
    }

    public static PageHint TopLeft(SettingsScreen screen, RectTransform page)
    {
        var inset = screen.m_settingsEntryToggle.transform.Find("TextMeshPro Text_SettingsLabel").GetComponent<RectTransform>().anchoredPosition.x;
        return new PageHint(screen, page, new Vector2(0f, 1f), new Vector2(inset, AboveRows), new Vector2(500f, 56f), TextAlignmentOptions.BaselineLeft, Color.white);
    }

    public static PageHint Footer(SettingsScreen screen)
    {
        var hint = new PageHint(screen, screen.transform.Find("SettingsMenu").GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 101f), new Vector2(800f, 64f),
            TextAlignmentOptions.Baseline, new Color(0.75f, 0.75f, 0.75f));
        hint._text.fontSize *= 0.75f;
        return hint;
    }

    public void Update(bool show, string text, TMP_SpriteAsset atlas = null)
    {
        if (_root.activeSelf != show)
        {
            _root.SetActive(show);
        }

        if (atlas != null && _text.spriteAsset != atlas)
        {
            _text.spriteAsset = atlas;
        }

        if (show && _text.text != text)
        {
            _text.text = text;
        }
    }

    public static string Key(string key, string what) => $"<color={OrangeHex}>[{key}]</color> {what}";

    /// <summary>The pad's View button from the atlas the screen's Back hint uses now (the game picks it per pad), or "[Select]" without one.</summary>
    public static string Glyph(SettingsScreen screen, string what, out TMP_SpriteAsset atlas)
    {
        var back = screen.transform.Find("SettingsMenu/BackButton/Image_ControlsExplanationLeftBackground/TextMeshPro Text_Back")?.GetComponent<TextMeshProUGUI>();
        atlas = back?.spriteAsset;
        var found = atlas;
        var name = found == null ? null : SelectGlyphs.FirstOrDefault(n => found.GetSpriteIndexFromName(n) >= 0);
        return name == null ? Key("Select", what) : $"<sprite name=\"{name}\"> {what}";
    }
}
