using SkylanderTools.Common.Avalonia.Controls;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Controls;

public sealed class SliderScaleTests
{
    private static readonly double[] Marks = [0, 1000, 2200, 3800];

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(0, 0)]
    [InlineData(500, 0.5)]
    [InlineData(1000, 1)]
    [InlineData(1600, 1.5)]
    [InlineData(3799, 2.999375)]
    [InlineData(3800, 3)]
    [InlineData(99999, 3)]
    public void GetPosition_GivesEveryPartTheSameWidth(double value, double expected)
        => Assert.Equal(expected, new SliderScale(Marks).GetPosition(value), precision: 6);

    [Fact]
    public void GetValue_ReachesEveryMark()
    {
        var scale = new SliderScale(Marks);

        Assert.Equal(Marks, Enumerable.Range(0, Marks.Length).Select(position => scale.GetValue(position)));
        Assert.Equal(0, scale.GetValue(-1));
        Assert.Equal(3800, scale.GetValue(4));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(15, 1)]
    [InlineData(1000, 1)]
    [InlineData(7500, 5)]
    [InlineData(33000, 20)]
    [InlineData(65535, 50)]
    public void GetValue_OnlyGivesRoundNumbersAndTheMaximum(double maximum, double step)
    {
        var scale = new SliderScale([0, maximum]);
        var values = Enumerable.Range(0, 100_001).Select(index => scale.GetValue(index / 100_000.0)).ToList();

        Assert.All(values.Distinct(), value => Assert.True(value == maximum || value % step == 0));
        Assert.Equal(Enumerable.Range(0, (int)(maximum / step)).Select(index => index * step), values.Distinct().Take((int)(maximum / step)));
        Assert.Equal(maximum, values[^1]);
        Assert.Equal(values.Order(), values);
    }

    [Fact]
    public void GetValue_FindsTheValueOfAPositionAgain()
    {
        var scale = new SliderScale([0, 1000]);

        Assert.All(Enumerable.Range(0, 1001), value => Assert.Equal(value, scale.GetValue(scale.GetPosition(value))));
    }

    [Fact]
    public void TheStops_AreTheMarks()
    {
        var scale = new SliderScale(Marks);

        Assert.Equal([0, 1000, 2200, 3800, 3800], new[] { -5.0, 0, 1000, 2201, 3800 }.Select(scale.GetStopAbove));
        Assert.Equal([0, 0, 1000, 2200, 3800], new[] { 0.0, 1000, 1001, 3800, 9999 }.Select(scale.GetStopBelow));
    }

    [Theory]
    [InlineData(5, 1)]
    [InlineData(999, 10)]
    [InlineData(33000, 500)]
    [InlineData(65535, 1000)]
    public void WithoutMarksInBetween_TheStopsAreRoundNumbersAndTheEnds(double maximum, double distance)
    {
        var scale = new SliderScale([0, maximum]);
        IReadOnlyList<double> expected = [.. Enumerable.Range(0, (int)Math.Ceiling(maximum / distance)).Select(index => index * distance), maximum];

        Assert.Equal(expected.Skip(1), Walk(0, scale.GetStopAbove));
        Assert.Equal(expected.Reverse().Skip(1), Walk(maximum, scale.GetStopBelow));
        Assert.Equal((2 * distance, distance), (scale.GetStopAbove(distance * 1.5), scale.GetStopBelow(distance * 1.5)));
    }

    [Fact]
    public void AnEmptyScale_IsAlwaysAtZero()
    {
        var scale = new SliderScale([0, 0]);

        Assert.Equal(0, scale.GetPosition(0));
        Assert.Equal(0, scale.GetValue(0.5));
        Assert.Equal((0, 0), (scale.GetStopAbove(0), scale.GetStopBelow(0)));
    }

    private static IEnumerable<double> Walk(double start, Func<double, double> getNext)
    {
        for (var (value, next) = (start, getNext(start)); next != value; (value, next) = (next, getNext(next)))
            yield return next;
    }
}
