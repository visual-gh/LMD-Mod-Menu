namespace LMDModMenu.Ui;

/// <summary>A fixed number of slots over a longer list, following the selection, with a chevron in the first or last slot for what's out of view.</summary>
internal sealed class ScrollWindow
{
    public ScrollWindow(int slots) => Slots = slots;

    public int Slots { get; }

    public int Count { get; private set; }

    public int First { get; private set; }

    // Whether the first slot is a chevron up and the last a chevron down, and how many entries show.
    private (bool Up, bool Down, int Shown) Layout(int first)
    {
        var up = first > 0;
        var shown = Slots - (up ? 1 : 0);
        var down = first + shown < Count;
        if (down)
        {
            shown--;
        }

        return (up, down, Math.Max(0, Math.Min(shown, Count - first)));
    }

    public void Follow(int entry, int count)
    {
        Count = count;
        for (var i = 0; i < 4; i++)
        {
            var (_, _, shown) = Layout(First);
            if (entry < First)
            {
                First = entry;
            }
            else if (entry >= First + shown && shown > 0)
            {
                First += entry - (First + shown) + 1;
            }
            else
            {
                break;
            }
        }

        Clamp();
    }

    /// <summary>Scrolls by some entries and returns whether it moved.</summary>
    public bool Scroll(int by)
    {
        var before = First;
        First += by;
        Clamp();
        return First != before;
    }

    public bool Scrolls => Count > Slots;

    // The last window has a chevron up and no chevron down.
    private void Clamp() => First = Math.Clamp(First, 0, Count <= Slots ? 0 : Count - (Slots - 1));

    public bool ArrowAbove => Layout(First).Up;

    public bool ArrowBelow => Layout(First).Down;

    public (int First, int Last) InView
    {
        get
        {
            var (_, _, shown) = Layout(First);
            return (First, First + Math.Max(0, shown - 1));
        }
    }

    public bool Shows(int entry)
    {
        var (first, last) = InView;
        return entry >= first && entry <= last && Count > 0;
    }
}
