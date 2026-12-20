using Il2CppInterop.Runtime;
using Il2Cpp;
using Il2CppMegagon.Downhill.UI.Screens;
using Il2CppMegagon.Downhill.UI.Screens.Helper;
using Il2CppMegagon.Downhill.UI.Screens.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace LMDModMenu.Ui;

/// <summary>
/// A category of the Options screen, a copy of its layout filled by the game's row builders, so slides, navigation and sounds are the game's.
/// It stays one page so nothing loses the input. Rows past what fits scroll under the first, with chevron rows for the rest.
/// </summary>
internal sealed class SettingsPage
{
    private readonly List<SettingsRow> _rows = new();
    private readonly SettingsScreen _screen;
    private readonly RectTransform _layout;
    private readonly SettingsSubScreen _sub;
    private readonly AnimatedList _list;
    private readonly AnimatedList _timing;
    private readonly int _buttonsBefore;
    private bool _buttonTaken;
    private int _tellAgain;
    private readonly ScrollWindow _window = new(Slots);
    private readonly HashSet<SettingsRow> _inWindow = new();
    private GameObject _chevronUp;
    private GameObject _chevronDown;
    private SettingsRow _followed;

    // What fits above Apply under the first row, chevrons included.
    private const int Slots = 9;

    private const string ChevronSprite = "ArrowButton";
    private const float ChevronSize = 20f;
    private const float ChevronScale = 1.5f;

    private const float RowHeight = 56f; // px, the Options rows' height

    public SettingsPage(SettingsScreen screen, string titleKey, string name)
    {
        _screen = screen;
        _timing = screen.m_settingsEntries.GetChild(0).GetComponent<AnimatedList>();
        var layout = UnityEngine.Object.Instantiate(screen.m_settingsLayout.gameObject, screen.m_settingsEntries, false);
        layout.name = name;
        layout.SetActive(true);
        _layout = layout.GetComponent<RectTransform>();
        _sub = layout.GetComponent<SettingsSubScreen>() ?? layout.AddComponent<SettingsSubScreen>();

        // The template is empty, and the game's builders add to this list.
        _sub.m_entries ??= new Il2CppSystem.Collections.Generic.List<BaseSettingsEntry>();
        _list = layout.AddComponent<AnimatedList>();
        _list.m_onActivateInterval = _timing.m_onActivateInterval;
        _list.m_onDeactivateInterval = _timing.m_onDeactivateInterval;

        _buttonsBefore = screen.m_categoriesLayout.childCount;
        var slot = screen.field_Private_List_1_SettingsSubScreen_0.Count;
        screen.field_Private_List_1_SettingsSubScreen_0.Add(_sub);
        screen.Method_Private_Void_String_Int32_0(titleKey, slot);
    }

    public void AddToggle(string labelKey, Func<bool> get, Action<bool> set, Func<bool> visible, Func<bool> enabled)
    {
        _screen.Method_Private_Void_String_Func_1_Boolean_Action_1_Boolean_Transform_0(labelKey,
            DelegateSupport.ConvertDelegate<Il2CppSystem.Func<bool>>(get),
            DelegateSupport.ConvertDelegate<Il2CppSystem.Action<bool>>(new Action<bool>(v =>
            {
                // The game's row reports its value as it builds and more than once per press. Only a change counts.
                if (v != get())
                {
                    set(v);
                }
            })), _layout);
        AddLast(visible, enabled);
    }

    /// <summary>A choice row. The values are line keys, in order.</summary>
    public void AddChoice(string labelKey, string[] values, Func<int> get, Action<int> set, Func<bool> visible, Func<bool> enabled)
    {
        var options = new ObjectPublicDi2StInLi1InDi2StUnique
        {
            field_Public_Dictionary_2_String_Int32_0 = new Il2CppSystem.Collections.Generic.Dictionary<string, int>(),
            field_Public_List_1_Int32_0 = new Il2CppSystem.Collections.Generic.List<int>(),
        };
        for (var i = 0; i < values.Length; i++)
        {
            options.field_Public_Dictionary_2_String_Int32_0[values[i]] = i;
            options.field_Public_List_1_Int32_0.Add(i);
        }

        _screen.Method_Private_Void_String_ObjectPublicDi2StInLi1InDi2StUnique_Boolean_Func_1_Int32_Action_1_Int32_Transform_0(labelKey, options, false,
            DelegateSupport.ConvertDelegate<Il2CppSystem.Func<int>>(get),
            DelegateSupport.ConvertDelegate<Il2CppSystem.Action<int>>(new Action<int>(v =>
            {
                if (v != get())
                {
                    set(v);
                }
            })), _layout);
        AddLast(visible, enabled);
    }

    private void AddLast(Func<bool> visible, Func<bool> enabled) =>
        _rows.Add(new SettingsRow(_layout.GetChild(_layout.childCount - 1).gameObject, visible, enabled));

    public void Finish()
    {
        foreach (var row in _rows)
        {
            row.Root.transform.SetParent(_layout.parent, false);
        }

        _list.Method_Public_Virtual_Void_Action_1_ScreenElement_Action_1_ScreenElement_0(_timing.m_lockFunction, _timing.m_unlockFunction);
        _list.Method_Public_Virtual_New_Void_0();
        foreach (var row in _rows)
        {
            row.Root.transform.SetParent(_layout, false);
        }

        _chevronUp = Chevron(true);
        _chevronDown = Chevron(false);
        Refresh(false);
        _layout.gameObject.SetActive(false);

        // Now, while the screen is still being built. On the first frame shown the first button would be mid-slide and stay off its place.
        TakeButton();
    }

    private GameObject _note;
    private Il2CppTMPro.TextMeshProUGUI _noteLine;
    private Func<string> _noteText;

    /// <summary>A line in the rows' place, styled like a row label, showing what text returns or gone while it returns null. The input never stops on it.</summary>
    public void AddNote(Func<string> text)
    {
        _note = new GameObject("Note");
        _note.SetActive(false);
        var rect = _note.AddComponent<RectTransform>();
        rect.SetParent(_layout, false);
        var size = _note.AddComponent<LayoutElement>();
        size.minHeight = size.preferredHeight = RowHeight;

        // Its Awake waits for the line to show, so the copy's own line key goes first.
        var label = UnityEngine.Object.Instantiate(_screen.m_settingsEntryToggle.transform.Find("TextMeshPro Text_SettingsLabel").gameObject, rect, false);
        foreach (var part in label.GetComponents<MonoBehaviour>().Where(c => c.GetIl2CppType().Name == "TextMeshProLocalized" || c.GetIl2CppType().Name == "ContentSizeFitter"))
        {
            UnityEngine.Object.DestroyImmediate(part);
        }

        var labelRect = label.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0f, 0f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.sizeDelta = new Vector2(-labelRect.anchoredPosition.x, labelRect.sizeDelta.y);
        _noteLine = label.GetComponent<Il2CppTMPro.TextMeshProUGUI>();
        _noteLine.color = new Color(0.75f, 0.75f, 0.75f);
        _noteText = text;
    }

    public void Update()
    {
        TakeButton();
        var note = _note == null ? null : _noteText();
        if (note != null && _noteLine.text != note)
        {
            _noteLine.text = note;
        }

        if (_note != null && _note.activeSelf != (note != null))
        {
            _note.SetActive(!_note.activeSelf);
            _note.transform.SetSiblingIndex(_rows[0].Root.transform.GetSiblingIndex() + 1);

            var model = _rows[0].Root.GetComponent<RectTransform>();
            var rect = _note.GetComponent<RectTransform>();
            rect.anchorMin = model.anchorMin;
            rect.anchorMax = model.anchorMax;
            rect.pivot = model.pivot;
            rect.sizeDelta = model.sizeDelta;
        }

        var shown = _layout.gameObject.activeInHierarchy;
        if (shown)
        {
            ReadScroll();
        }

        // A row shown while the page was hidden (a mode changed in game) hasn't been laid out, so its rest is taken now.
        if (shown && !_wasShown)
        {
            RetakeRests();
        }

        _wasShown = shown;

        Refresh(shown);
    }

    private GameObject Chevron(bool up)
    {
        var row = new GameObject(up ? "ChevronUp" : "ChevronDown");
        var rect = row.AddComponent<RectTransform>();
        rect.SetParent(_layout, false);
        var icon = new GameObject("Arrow");
        var iconRect = icon.AddComponent<RectTransform>();
        iconRect.SetParent(rect, false);
        iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(ChevronSize, ChevronSize);
        iconRect.localScale = Vector3.one * ChevronScale;
        iconRect.localEulerAngles = new Vector3(0f, 0f, up ? 90f : 270f);
        var image = icon.AddComponent<Image>();
        image.sprite = Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(s => s.name == ChevronSprite);
        image.preserveAspect = true;
        image.raycastTarget = false;
        row.SetActive(false);
        return row;
    }

    // The wheel over the page, or a click on a chevron, scrolls. The selection brings the window back when it next moves.
    private void ReadScroll()
    {
        if (!_window.Scrolls)
        {
            return;
        }

        var camera = _layout.GetComponentInParent<Canvas>().worldCamera;
        bool Over(GameObject go) => go.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(go.GetComponent<RectTransform>(), Input.mousePosition, camera);
        var by = 0;
        if (Input.GetMouseButtonDown(0))
        {
            by = Over(_chevronUp) ? -1 : Over(_chevronDown) ? 1 : 0;
        }

        var wheel = Input.mouseScrollDelta.y;
        if (wheel != 0f && RectTransformUtility.RectangleContainsScreenPoint(_layout, Input.mousePosition, camera))
        {
            by = wheel > 0f ? -1 : 1;
        }

        if (by != 0)
        {
            _window.Scroll(by);
        }
    }

    private void UpdateWindow(bool newPage)
    {
        var below = _rows.Skip(1).Where(r => r.OnPage).ToList();
        if (newPage)
        {
            _window.Scroll(-below.Count - _rows.Count);
            _followed = null;
        }

        var selectable = _rows.Where(r => r.OnPage && r.Enabled).ToList();
        var selected = selectable[Mathf.Clamp(_sub.field_Private_Int32_0, 0, selectable.Count - 1)];
        var entry = _window.First;
        if (selected != _followed)
        {
            _followed = selected;
            if (selected != _rows[0])
            {
                entry = below.IndexOf(selected);
            }
        }

        _window.Follow(entry, below.Count);
        _inWindow.Clear();
        _inWindow.Add(_rows[0]);
        for (var i = 0; i < below.Count; i++)
        {
            if (_window.Shows(i))
            {
                _inWindow.Add(below[i]);
            }
        }
    }

    private void ShowChevrons()
    {
        // A row's size is only known once it has been laid out. A chevron row takes its place exactly.
        var model = _rows[0].Root.GetComponent<RectTransform>();
        foreach (var chevron in new[] { _chevronUp, _chevronDown })
        {
            var rect = chevron.GetComponent<RectTransform>();
            rect.anchorMin = model.anchorMin;
            rect.anchorMax = model.anchorMax;
            rect.pivot = model.pivot;
            rect.sizeDelta = model.sizeDelta;
        }

        if (_chevronUp.activeSelf != _window.ArrowAbove)
        {
            _chevronUp.SetActive(_window.ArrowAbove);
        }

        if (_chevronDown.activeSelf != _window.ArrowBelow)
        {
            _chevronDown.SetActive(_window.ArrowBelow);
        }

        _chevronUp.transform.SetSiblingIndex(_rows[0].Root.transform.GetSiblingIndex() + 1);
        _chevronDown.transform.SetAsLastSibling();
    }

    /// <summary>Runs after the game's animations and before the layout, so a stray row is never drawn.</summary>
    public void LateUpdate()
    {
        foreach (var row in _rows)
        {
            row.StayHidden();
            if (row.Visible)
            {
                row.RestWhenStill();
            }

            row.KeepSlide();
        }

        HookPreCull();
    }

    private static SettingsPage _holding;
    private static Camera.CameraCallback _preCull;
    private static bool _preCullFailed;

    // The canvas lays out after the late update and before the cameras, and HoldSlide has to run in between.
    private void HookPreCull()
    {
        _holding = this;
        if (_preCull != null || _preCullFailed)
        {
            return;
        }

        try
        {
            var callback = DelegateSupport.ConvertDelegate<Camera.CameraCallback>(new Action<Camera>(_ => _holding?.HoldSlides()));
            Camera.onPreCull = Il2CppSystem.Delegate.Combine(Camera.onPreCull, callback).Cast<Camera.CameraCallback>();
            _preCull = callback;
        }
        catch (Exception e)
        {
            _preCullFailed = true;
            Mod.Log.Warning("rows may shake as they slide in: " + e.Message);
        }
    }

    // Every camera comes through here, and an exception would land in the game's render.
    private void HoldSlides()
    {
        try
        {
            if (_layout != null && _layout.gameObject.activeInHierarchy)
            {
                foreach (var row in _rows)
                {
                    row.HoldSlide();
                }
            }
        }
        catch
        {
        }
    }

    private void Refresh(bool play)
    {
        if (_tellAgain > 0 && --_tellAgain == 0)
        {
            TellRows(HasFocus);
        }

        var newPage = false;
        foreach (var row in _rows)
        {
            var onPage = row.WantsVisible;
            newPage |= onPage != row.OnPage;
            row.OnPage = onPage;
        }

        UpdateWindow(newPage);
        var firstChange = -1;
        for (var i = 0; i < _rows.Count; i++)
        {
            var wanted = _rows[i].OnPage && _inWindow.Contains(_rows[i]);
            if (wanted != _rows[i].Visible || !_rows[i].Placed && wanted)
            {
                firstChange = firstChange < 0 ? i : firstChange;
                _rows[i].Show(wanted);
            }
        }

        ShowChevrons();

        var enabledChanged = false;
        foreach (var row in _rows)
        {
            enabledChanged |= row.Refresh();
        }

        if (firstChange >= 0)
        {
            Place();
            TellList();
            if (play && newPage)
            {
                FinishSlides(firstChange);
                PlayIn(firstChange);
            }
            else if (play)
            {
                // A row scrolled into view just appears, without a slide.
                foreach (var row in _rows.Skip(firstChange).Where(r => r.Visible))
                {
                    row.Settle();
                }
            }
        }

        if (newPage || enabledChanged)
        {
            SyncEntries();
        }
    }

    // Each row is handed to the list once, since a second time doubles its slide.
    private void Place()
    {
        LayoutRebuilder.ForceRebuildLayoutImmediate(_layout);
        foreach (var row in _rows.Where(r => r.Visible))
        {
            if (row.Placed)
            {
                // Scrolled or under other rows than last time, a row's rest moves with it.
                row.TakeRest();
                continue;
            }

            row.Placed = true;
            row.Element.Method_Public_Virtual_New_Void_Action_1_ScreenElement_Action_1_ScreenElement_0(_timing.m_lockFunction, _timing.m_unlockFunction);
            row.Element.Method_Public_Virtual_New_Void_0();
        }

        // A hidden layout doesn't run, so the rests are taken again when the page shows.
        if (_layout.gameObject.activeInHierarchy)
        {
            GuardOrder();
        }
    }

    private bool _wasShown;

    private void RetakeRests()
    {
        // When Options opens on this page the first slide has already started, and a rebuild would send it 71 px past its place.
        // The rests come from the layout, then each sliding row goes back where its slide had it.
        var sliding = _rows.Where(r => r.Visible).Select(r => (Row: r, X: r.SlideX)).Where(s => s.X != null).ToList();
        LayoutRebuilder.ForceRebuildLayoutImmediate(_layout);
        foreach (var row in _rows.Where(r => r.Visible))
        {
            row.TakeRest();
        }

        GuardOrder();
        foreach (var (row, x) in sliding)
        {
            row.PutAt(x.Value);
        }
    }

    // Rows on show must rest in list order, a pitch apart. If not, it's logged and they are put back in order and laid out again.
    private void GuardOrder()
    {
        var shown = _rows.Where(r => r.Visible).ToList();
        if (RowOrder.Fine(shown.Select(r => r.RestY).ToArray(), _layout.GetComponent<VerticalLayoutGroup>().spacing + RowHeight, ShownExtras()))
        {
            return;
        }

        Mod.Log.Warning("rows out of order: " + string.Join(", ", shown.Select(r => $"{r.Root.name}@{r.RestY:0}")) + ". Put back in order.");
        foreach (var row in _rows)
        {
            row.Root.transform.SetAsLastSibling();
        }

        _note?.transform.SetSiblingIndex(1);
        _chevronUp.transform.SetSiblingIndex(1);
        _chevronDown.transform.SetAsLastSibling();
        LayoutRebuilder.ForceRebuildLayoutImmediate(_layout);
        foreach (var row in shown)
        {
            row.TakeRest();
        }
    }

    // The chevron above and the note sit between the first and second row, each in a row's place.
    private int ShownExtras() => (_chevronUp != null && _chevronUp.activeSelf ? 1 : 0) + (_note != null && _note.activeSelf ? 1 : 0);

    // The list times the rows it holds but plays animations collected once from its children, so those must change with the rows.
    private void Hold(IEnumerable<SettingsRow> rows)
    {
        var held = _list.field_Private_List_1_ScreenElement_0;
        held.Clear();
        foreach (var kind in AnimationKinds)
        {
            kind(_list).Clear();
        }

        foreach (var row in rows)
        {
            held.Add(row.Element);
            foreach (var kind in AnimationKinds)
            {
                var ofRow = kind(row.Element);
                for (var i = 0; i < ofRow.Count; i++)
                {
                    kind(_list).Add(ofRow[i]);
                }
            }
        }
    }

    private static readonly Func<ScreenElement, Il2CppSystem.Collections.Generic.List<UIAnimation>>[] AnimationKinds =
    {
        e => e.m_onShowAnimations,
        e => e.m_onHideAnimations,
        e => e.m_onChangeForwardsAnimations,
        e => e.m_onChangeBackwardsAnimations,
        e => e.m_onActivateAnimations,
        e => e.m_onDeactivateAnimations,
        e => e.m_uiAnimations,
    };

    // The list holds the rows on show, which is how a category's slide-in gets all of them, whichever mod is picked.
    private void TellList() => Hold(_rows.Where(r => r.Visible));

    private void PlayIn(int from)
    {
        Hold(_rows.Skip(from).Where(r => r.Visible));
        _list.Method_Public_Virtual_Void_Action_Action_0(null, null);
        TellList();
    }

    // The game slides a row by a distance, not to a place. Before each slide-in every row goes back to rest and the ones coming in wait unseen.
    private void FinishSlides(int from)
    {
        for (var i = 0; i < _rows.Count; i++)
        {
            _rows[i].ToRest();
            if (i >= from && _rows[i].Visible)
            {
                _rows[i].WaitUnseen();
            }
        }
    }

    // The screen moves through the rows it's told of. It skips rows off the page or disabled, but not ones scrolled out of view.
    private void SyncEntries()
    {
        var focused = HasFocus;
        _sub.m_entries.Clear();
        foreach (var row in _rows.Where(r => r.OnPage && r.Enabled))
        {
            _sub.m_entries.Add(row.Entry);
        }

        _sub.field_Private_Int32_0 = Mathf.Min(_sub.field_Private_Int32_0, _sub.m_entries.Count - 1);

        TellRows(focused);

        // A row's own first start comes a frame or two later, and undoes it.
        _tellAgain = 2;
    }

    private void TellRows(bool focused)
    {
        if (focused)
        {
            foreach (var row in _rows)
            {
                row.TellInput(row.OnPage && row.Enabled);
            }
        }
    }

    /// <summary>Whether the page has the input, asked of the mod picker, which is always there.</summary>
    public bool HasFocus => _rows.Count > 0 && _rows[0].HasInput;

    public RectTransform Layout => _layout;

    public void ShowValues()
    {
        foreach (var row in _rows)
        {
            row.ShowValue();
        }
    }

    // The buttons' list took its children before this category existed, and taking one twice doubles its slide. It takes this button alone.
    private void TakeButton()
    {
        if (_buttonTaken)
        {
            return;
        }

        var parent = _screen.m_categoriesLayout;
        var buttons = parent.GetComponent<AnimatedList>();
        if (buttons == null || parent.childCount <= _buttonsBefore)
        {
            return;
        }

        _buttonTaken = true;

        var others = new List<Transform>();
        for (var i = 0; i < parent.childCount - 1; i++)
        {
            others.Add(parent.GetChild(i));
        }

        var taken = buttons.field_Private_List_1_ScreenElement_0;
        var theirs = new List<ScreenElement>();
        for (var i = 0; i < taken.Count; i++)
        {
            theirs.Add(taken[i]);
        }

        others.ForEach(t => t.SetParent(parent.parent, false));
        taken.Clear();
        buttons.m_isInitialized = false;
        buttons.Method_Public_Virtual_Void_Action_1_ScreenElement_Action_1_ScreenElement_0(buttons.m_lockFunction, buttons.m_unlockFunction);
        for (var i = 0; i < others.Count; i++)
        {
            others[i].SetParent(parent, false);
            others[i].SetSiblingIndex(i);
            taken.Insert(i, theirs[i]);
        }
    }
}
