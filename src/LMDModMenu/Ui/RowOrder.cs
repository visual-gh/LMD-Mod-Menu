namespace LMDModMenu.Ui;

/// <summary>The order guard's arithmetic, apart so SelfCheck can run it.</summary>
internal static class RowOrder
{
    /// <summary>Resting Y of each visible row, top first.</summary>
    public static bool Fine(float[] restY, float pitch, int extrasAfterFirst)
    {
        for (var i = 1; i < restY.Length; i++)
        {
            var want = pitch * (i == 1 ? 1 + extrasAfterFirst : 1);
            if (Math.Abs(restY[i - 1] - restY[i] - want) > 1f)
            {
                return false;
            }
        }

        return true;
    }
}
