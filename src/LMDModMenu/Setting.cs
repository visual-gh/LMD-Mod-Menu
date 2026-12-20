namespace LMDModMenu;

/// <summary>One setting of any type, as the labels of its values and the index it holds, with a change held until Apply.</summary>
internal sealed class Setting
{
    private readonly Func<int> _get;
    private readonly Action<int> _set;
    private int? _waiting;

    public Setting(string label, string[] values, Func<int> get, Action<int> set)
    {
        Label = label;
        Values = values;
        _get = get;
        _set = set;
    }

    /// <summary>Null for a toggle.</summary>
    public string[] Values { get; }
    public string Label { get; }

    public bool Waiting => _waiting != null;

    /// <summary>Null if it always shows, otherwise whether its mode is the one chosen.</summary>
    public Func<bool> ShowsWhen { get; set; }

    public bool Shows() => ShowsWhen == null || ShowsWhen();

    /// <summary>The value the mod ships with, as an index like <see cref="Get"/>'s.</summary>
    public int Default { get; set; }

    public bool NeedsRestart { get; set; }

    public int Get() => _waiting ?? _get();
    public void Set(int value) => _waiting = value == _get() ? null : value;

    public void Apply()
    {
        if (_waiting != null)
        {
            _set(_waiting.Value);
            _waiting = null;
        }
    }

    public void Discard() => _waiting = null;
}
