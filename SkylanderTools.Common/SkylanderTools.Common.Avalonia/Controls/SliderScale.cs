namespace SkylanderTools.Common.Avalonia.Controls;

/// <summary>Spreads whole numbers over a slider so that the way from one mark to the next is always the same, whatever lies between
/// them. With the start of every level as a mark, each level is as wide as the others.</summary>
/// <param name="marks">At least two values in ascending order.</param>
internal sealed class SliderScale(IReadOnlyList<double> marks)
{
    // More than a slider has pixels, so that no step can be seen.
    private const double StepCount = 1000;

    public double Minimum => marks[0];

    public double Maximum => marks[^1];

    /// <summary>The way from the first mark to the last one, where the way between two marks is 1.</summary>
    public int Length => marks.Count - 1;

    /// <summary>Finds the place of a value. Values outside of the scale are at its ends.</summary>
    public double GetPosition(double value)
    {
        if (value <= Minimum)
            return 0;
        if (value >= Maximum)
            return Length;

        var mark = 0;
        while (value >= marks[mark + 1])
            mark++;
        return mark + ((value - marks[mark]) / (marks[mark + 1] - marks[mark]));
    }

    /// <summary>Finds the value at a place, rounded to a number that is easy to read.</summary>
    public double GetValue(double position)
    {
        if (position >= Length)
            return Maximum;

        var mark = (int)Math.Max(0, position);
        var span = marks[mark + 1] - marks[mark];
        var step = GetStep(span * Length / StepCount);
        var distance = Math.Round((position - mark) * span / step) * step;
        return marks[mark] + Math.Clamp(distance, 0, span);
    }

    // The largest of 1, 2, 5, 10, 20, 50 and so on that isn't above the limit.
    private static double GetStep(double limit)
    {
        if (limit < 1)
            return 1;

        var power = Math.Pow(10, Math.Floor(Math.Log10(limit)));
        return (limit / power) switch
        {
            >= 5 => 5 * power,
            >= 2 => 2 * power,
            _ => power,
        };
    }
}
