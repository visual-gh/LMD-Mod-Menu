using System.Reflection;
using Il2CppTMPro;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;

namespace LMDModMenu;

internal enum ValuesPosition
{
    Top,
    Bottom,
}

/// <summary>What a mod reports through <see cref="Mod.Show"/>, as one short line at the top or bottom of the screen that fades after a moment. Hidden while a menu is up and while LMD VR has the headset on.</summary>
internal static class ValueDisplay
{
    private const float HoldSeconds = 1.2f;
    private const float FadeSeconds = 0.35f;
    private const float Margin = 48f;

    private const float BottomMargin = 150f;

    private static MelonPreferences_Entry<bool> _show;
    private static MelonPreferences_Entry<ValuesPosition> _position;
    private static GameObject _root;
    private static Canvas _canvas;
    private static TextMeshProUGUI _text;
    private static float _shownAt = float.NegativeInfinity;
    private static Transform _wrapper;
    private static PropertyInfo _headsetOn;
    private static bool _vrLooked;

    public static void Init(MelonPreferences_Category category)
    {
        _show = category.CreateEntry("ShowValues", true, "Show Values", "Camera changes from other mods, like LMD Drone's camera tilt, show as short text on screen for a moment.");
        _position = category.CreateEntry("ValuesPosition", ValuesPosition.Top, "Values Position", "Where Show Values puts its text: Top or Bottom, in the middle.");
    }

    public static void TurnOn() => _show.Value = true;

    public static void Show(string text)
    {
        if (_show == null || !_show.Value || string.IsNullOrEmpty(text))
        {
            return;
        }

        Build();
        _text.text = text;
        _shownAt = Time.unscaledTime;
    }

    public static void Update()
    {
        // Built ahead, so the first value shown costs no more than the next.
        if (_root == null && _show != null && _show.Value)
        {
            Build();
        }

        if (_root == null)
        {
            return;
        }

        var age = Time.unscaledTime - _shownAt;
        var alpha = age < HoldSeconds ? 1f : 1f - ((age - HoldSeconds) / FadeSeconds);
        var visible = alpha > 0f && _show.Value && !MenuOpen && !HeadsetOn;
        // Toggles the canvas, not the object, which would rebuild canvas and text and drop a frame right as a camera switch starts.
        if (_canvas.enabled != visible)
        {
            _canvas.enabled = visible;
        }

        if (!visible)
        {
            return;
        }

        if (_text.font == null || _text.font.name.StartsWith("LiberationSans"))
        {
            var font = GameFont();
            if (font != null)
            {
                _text.font = font;
            }
        }

        _text.alpha = Mathf.Clamp01(alpha) * 0.9f;
        var top = _position.Value == ValuesPosition.Top;
        var rect = _text.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, top ? 1f : 0f);
        rect.anchoredPosition = new Vector2(0f, top ? -Margin : BottomMargin);
        _text.alignment = top ? TextAlignmentOptions.Top : TextAlignmentOptions.Bottom;
    }

    private static void Build()
    {
        if (_root != null)
        {
            return;
        }

        _root = new GameObject("LMDModMenu_Values");
        UnityEngine.Object.DontDestroyOnLoad(_root);
        var canvas = _canvas = _root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        // Over LMD Drone's feed (900).
        canvas.sortingOrder = 950;
        var scaler = _root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;

        var go = new GameObject("text");
        go.transform.SetParent(_root.transform, false);
        _text = go.AddComponent<TextMeshProUGUI>();
        var font = GameFont();
        if (font != null)
        {
            _text.font = font;
        }

        _text.fontSize = 28f;
        _text.color = new Color(1f, 1f, 1f, 0.9f);
        _text.enableWordWrapping = false;
        _text.raycastTarget = false;
        _text.rectTransform.sizeDelta = new Vector2(1200f, 60f);
        canvas.enabled = false;
    }

    // The HUD's font, as LMD Drone's readout uses. It only exists while riding, so it's looked for until found.
    private static TMP_FontAsset GameFont()
    {
        var screen = GameObject.Find("PlayScreen(Clone)");
        var text = screen == null ? null : screen.GetComponentInChildren<TextMeshProUGUI>(true);
        return text == null ? null : text.font;
    }

    // Any active child of the UI's Wrapper besides the permanent ones.
    private static bool MenuOpen
    {
        get
        {
            if (_wrapper == null)
            {
                _wrapper = GameObject.Find("Wrapper")?.transform;
                if (_wrapper == null)
                {
                    return false;
                }
            }

            for (var i = 0; i < _wrapper.childCount; i++)
            {
                var child = _wrapper.GetChild(i).gameObject;
                if (child.activeSelf && !child.name.StartsWith("BlackBorder") && !child.name.StartsWith("SplashScreen") && !child.name.StartsWith("PlayScreen"))
                {
                    return true;
                }
            }

            return false;
        }
    }

    // LMD VR's headset flag, read by name, keeps the values out of the headset.
    private static bool HeadsetOn
    {
        get
        {
            if (!_vrLooked)
            {
                _vrLooked = true;
                _headsetOn = MelonBase.RegisteredMelons.FirstOrDefault(m => m.Info.Name == "LMD VR")?.GetType().GetProperty("HeadsetOn", BindingFlags.Static | BindingFlags.Public);
            }

            try
            {
                return _headsetOn != null && (bool)_headsetOn.GetValue(null);
            }
            catch
            {
                return false;
            }
        }
    }
}
