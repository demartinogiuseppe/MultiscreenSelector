using System.Drawing;

namespace MultiscreenSelector.Tests;

public class AreasTests
{
    static readonly Rectangle Work = new(1680, 0, 1680, 1010);

    [Fact] public void Split_None_HasNoAreas() => Assert.Empty(Areas.Split(Work, SplitMode.None));

    [Fact] public void Split_Columns_LeftThenRight() =>
        Assert.Equal(
            new[] { new Area('a', new Rectangle(1680, 0, 840, 1010)), new Area('b', new Rectangle(2520, 0, 840, 1010)) },
            Areas.Split(Work, SplitMode.Columns));

    [Fact] public void Split_Rows_TopThenBottom() =>
        Assert.Equal(
            new[] { new Area('a', new Rectangle(1680, 0, 1680, 505)), new Area('b', new Rectangle(1680, 505, 1680, 505)) },
            Areas.Split(Work, SplitMode.Rows));

    [Fact] public void Split_Quad_RowByRow() =>
        Assert.Equal(
            new[]
            {
                new Area('a', new Rectangle(1680, 0, 840, 505)), new Area('b', new Rectangle(2520, 0, 840, 505)),
                new Area('c', new Rectangle(1680, 505, 840, 505)), new Area('d', new Rectangle(2520, 505, 840, 505)),
            },
            Areas.Split(Work, SplitMode.Quad));

    [Fact] public void Split_OddSize_ExtraPixelGoesToTheLastArea()
    {
        var areas = Areas.Split(new Rectangle(0, 0, 1681, 1011), SplitMode.Quad);

        Assert.Equal(new Rectangle(0, 0, 840, 505), areas[0].Bounds);
        Assert.Equal(new Rectangle(840, 505, 841, 506), areas[3].Bounds);
    }

    [Fact] public void WithBorders_GrowsByTheInvisibleBorders()
    {
        var window = new Rectangle(93, 100, 814, 507);
        var frame = new Rectangle(100, 100, 800, 500);

        Assert.Equal(new Rectangle(-7, 0, 854, 512), Areas.WithBorders(new Rectangle(0, 0, 840, 505), window, frame));
    }

    [Fact] public void WithBorders_NoBorders_IsTheArea()
    {
        var window = new Rectangle(100, 100, 800, 500);

        Assert.Equal(new Rectangle(0, 0, 840, 505), Areas.WithBorders(new Rectangle(0, 0, 840, 505), window, window));
    }

    [Theory]
    [InlineData(0, 0, 840, 505, true)]
    [InlineData(2, 1, 837, 503, true)]    // within a few pixels
    [InlineData(0, 0, 1680, 505, false)]  // twice as wide
    [InlineData(100, 0, 840, 505, false)] // same size, elsewhere
    [InlineData(0, 0, 0, 0, false)]       // minimized: no frame
    public void Fills_ComparesEveryEdge(int x, int y, int width, int height, bool expected) =>
        Assert.Equal(expected, Areas.Fills(new Rectangle(x, y, width, height), new Rectangle(0, 0, 840, 505)));
}
