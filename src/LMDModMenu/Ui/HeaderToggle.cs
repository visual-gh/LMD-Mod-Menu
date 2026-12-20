using Il2CppMegagon.Downhill.UI;
using Il2CppMegagon.Downhill.UI.Screens;
using Il2CppRewired;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.UI;
using RewiredAction = Il2CppRewiredConsts.Action;

namespace LMDModMenu.Ui;

/// <summary>A switch at the right of the page's title line, written like "[C] Enabled", toggled by X, C or a click. The label is a copy of the screen's Back hint, so the game draws the pad's button itself.</summary>
internal sealed class HeaderToggle
{
    private const KeyCode Key = KeyCode.C;
    private const string OrangeHex = "#e9ac50";

    // The title line sits this far above the rows, and the box lines up with the rows' boxes on the right.
    private const float AboveRows = 86f;
    private const float RightEdge = 64f;
    private const float BoxSize = 40f;
    private const float Gap = 16f;

    // How far below the line's middle the text's baseline goes, so "[C] Enabled" sits where centring would put it.
    private const float BaselineOffset = -16.1f;

    private static readonly Color Grey = new(0.75f, 0.75f, 0.75f);

    private readonly GameObject _root;
    private readonly RectTransform _rect;
    private readonly Image _box;
    private readonly Image _mark;
    private readonly TextMeshProUGUI _text;
    private readonly InteractiveUIElement _input;
    private readonly string _line;
    private bool _lined;
    private TextMeshProUGUI _worked;

    public HeaderToggle(SettingsScreen screen, RectTransform page, string label)
    {
        _root = new GameObject("HeaderToggle");
        _rect = _root.AddComponent<RectTransform>();
        _rect.SetParent(page, false);
        _root.AddComponent<LayoutElement>().ignoreLayout = true;
        _rect.anchorMin = _rect.anchorMax = Vector2.one;
        _rect.pivot = new Vector2(1f, 0.5f);
        _rect.anchoredPosition = new Vector2(-RightEdge, AboveRows);
        _rect.sizeDelta = new Vector2(400f, 56f);

        var box = UnityEngine.Object.Instantiate(screen.m_settingsEntryToggle.transform.Find("Toggle_On/Background").gameObject, _rect, false);
        var boxRect = box.GetComponent<RectTransform>();
        boxRect.anchorMin = boxRect.anchorMax = boxRect.pivot = new Vector2(1f, 0.5f);
        boxRect.anchoredPosition = Vector2.zero;
        boxRect.sizeDelta = new Vector2(BoxSize, BoxSize);
        _box = box.GetComponent<Image>();
        _mark = box.transform.Find("Checkmark").GetComponent<Image>();

        var hint = UnityEngine.Object.Instantiate(screen.transform.Find("SettingsMenu/BackButton/Image_ControlsExplanationLeftBackground/TextMeshPro Text_Back").gameObject, _rect, false);
        hint.name = "Label";
        UnityEngine.Object.DestroyImmediate(hint.GetComponent<ContentSizeFitter>());
        _input = hint.GetComponent<InteractiveUIElement>();
        if (_input != null)
        {
            // A copy of the Back hint would go back.
            if (_input.m_delegatesOnActivate != null)
            {
                _input.m_delegatesOnActivate.callback = new UnityEngine.EventSystems.EventTrigger.TriggerEvent();
            }

            _input.m_rewiredActionID = RewiredAction.UI_ACTION_1;

            // The element writes its text late, whenever its refresh finishes, so it gets a hidden text of its own. Otherwise it would
            // overwrite the label (Left Ctrl over "[C]").
            var worked = new GameObject("KeyText");
            worked.SetActive(false);
            worked.transform.SetParent(hint.transform, false);
            _worked = worked.AddComponent<TextMeshProUGUI>();
            _input.field_Private_TextMeshProUGUI_0 = _worked;
        }

        var textRect = hint.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.pivot = new Vector2(1f, 0.5f);
        textRect.anchoredPosition = new Vector2(-(BoxSize + Gap), BaselineOffset);
        textRect.sizeDelta = new Vector2(-(BoxSize + Gap), 0f);
        _text = hint.GetComponent<TextMeshProUGUI>();

        // Baseline aligned, because a pad's glyph is taller than "[C]" and centring would lift the words.
        _text.alignment = TextAlignmentOptions.BaselineRight;

        var rowLabel = screen.m_settingsEntryToggle.transform.Find("TextMeshPro Text_SettingsLabel").GetComponent<TextMeshProUGUI>();
        _text.fontSize = rowLabel.enableAutoSizing ? rowLabel.fontSizeMax : rowLabel.fontSize;
        _text.enableWordWrapping = false;
        _label = label;
        _line = Lines.Key("{0} " + label);
        _popUp = screen.transform.Find("SettingsMenu/WarningPopUp").gameObject;
        _root.SetActive(false);
    }

    private readonly GameObject _popUp;

    private readonly string _label;

    /// <summary>Per frame, with the picked mod's switch (or null) and whether the page has the input.</summary>
    public void Update(Setting setting, bool focused)
    {
        var show = setting != null;
        if (_root.activeSelf != show)
        {
            _root.SetActive(show);
            _lined = false;
        }

        if (!show || !_root.activeInHierarchy)
        {
            return;
        }

        // X is also the unsaved-changes pop-up's Discard.
        var gamepad = UsingGamepad;
        var free = !_popUp.activeInHierarchy;
        var click = Input.GetMouseButtonDown(0) && MouseOver();
        if (free && (click || (focused && ((gamepad && Pressed(RewiredAction.UI_ACTION_1)) || Input.GetKeyDown(Key)))))
        {
            setting.Set(setting.Get() != 0 ? 0 : 1);
        }

        var on = setting.Get() != 0;
        _mark.enabled = on;
        var shade = focused ? Color.white : Grey;
        _box.color = new Color(shade.r, shade.g, shade.b, _box.color.a);
        _mark.color = new Color(shade.r, shade.g, shade.b, _mark.color.a);
        WriteLabel();
    }

    // The game's glyph on a pad, "[C]" on the keyboard where X's action is Left Ctrl.
    private void WriteLabel()
    {
        var keyboard = $"<color={OrangeHex}>[{Key}]</color>";
        var text = $"{keyboard} {_label}";
        if (_input != null)
        {
            if (!_lined)
            {
                _lined = true;
                _input.Method_Public_Virtual_Final_New_Void_String_0(_line);

                // A copy works its glyph out for the source's action, and only again when the device changes.
                _input.Method_Private_Void_Boolean_Boolean_0(true, true);
            }

            var format = _input.field_Private_String_0;
            var key = _input.field_Private_String_1;
            if (format != null && !format.Contains("{0}") && key != null && key.Contains("{0}"))
            {
                (format, key) = (key, format);
            }

            // A keyboard key comes in brackets (Left Ctrl here) and a pad's is a glyph from the element's sprite asset.
            if (!string.IsNullOrEmpty(format) && format.Contains("{0}") && key != null)
            {
                text = format.Replace("{0}", key.Contains('[') ? keyboard : key);
            }

            if (_worked.spriteAsset != null && _text.spriteAsset != _worked.spriteAsset)
            {
                _text.spriteAsset = _worked.spriteAsset;
            }
        }

        if (_text.text != text)
        {
            _text.text = text;
        }
    }

    private bool MouseOver()
    {
        var canvas = _rect.GetComponentInParent<Canvas>();
        var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        return RectTransformUtility.RectangleContainsScreenPoint(_rect, Input.mousePosition, camera);
    }

    private static Player Player
    {
        get
        {
            // Rewired can throw before it's ready.
            try
            {
                return ReInput.players?.GetPlayer(0);
            }
            catch
            {
                return null;
            }
        }
    }

    private static bool Pressed(int action) => Player != null && Player.GetButtonDown(action);

    internal static bool UsingGamepad
    {
        get
        {
            var controller = Player?.controllers.GetLastActiveController();
            return controller != null && controller.type == ControllerType.Joystick;
        }
    }
}
