using System.Drawing;

namespace MultiscreenSelector.Tests;

public class PanelLayoutTests
{
    static PanelLayout L(int monitors = 3, int rows = 4, int minimized = 2) => new(new int[monitors], rows, minimized, 1f);

    // Monitor 1 split in four, monitor 2 whole, monitor 3 split in two.
    static PanelLayout Split() => new(new[] { 4, 0, 2 }, 4, 2, 1f);

    [Fact] public void Areas_FollowTheirMonitorNumber_AndMonitorsAreSetApart()
    {
        // From the right: 3b, 3a, 3, wider gap, 2, wider gap, 1d, 1c, 1b, 1a, 1.
        Assert.Equal(new Rectangle(478, 12, 26, 20), Split().BadgeRect(0, 2, 1));
        Assert.Equal(new Rectangle(448, 12, 26, 20), Split().BadgeRect(0, 2, 0));
        Assert.Equal(new Rectangle(424, 12, 20, 20), Split().BadgeRect(0, 2));
        Assert.Equal(new Rectangle(392, 12, 20, 20), Split().BadgeRect(0, 1));
        Assert.Equal(new Rectangle(354, 12, 26, 20), Split().BadgeRect(0, 0, 3));
        Assert.Equal(new Rectangle(240, 12, 20, 20), Split().BadgeRect(0, 0));
    }

    [Fact] public void Width_GrowsSoThatTheTitleKeepsTwoHundredPixels()
    {
        Assert.Equal(512, Split().Width);
        Assert.Equal(new Rectangle(32, 8, 200, 28), Split().TitleRect(0));
    }

    [Fact] public void Width_StaysAtTheDefault_WhileTheBadgesFit() =>
        Assert.Equal(360, new PanelLayout(new[] { 2, 0 }, 1, 0, 1f).Width);

    [Fact] public void HitTest_OnArea_ReturnsItsIndex() => Assert.Equal((0, 0, 3), Split().HitTest(new Point(360, 20)));
    [Fact] public void HitTest_OnNumberOfASplitMonitor_ReturnsNumber() => Assert.Equal((0, 2, PanelLayout.Number), Split().HitTest(new Point(430, 20)));

    [Fact] public void BadgeRects_AreRightAligned()
    {
        Assert.Equal(new Rectangle(332, 12, 20, 20), L().BadgeRect(0, 2));
        Assert.Equal(new Rectangle(284, 12, 20, 20), L().BadgeRect(0, 0));
    }

    [Fact] public void TitleRect_FillsSpaceBetweenIconAndBadges() =>
        Assert.Equal(new Rectangle(32, 8, 244, 28), L().TitleRect(0));

    [Fact] public void SeparatorSitsBetweenGroups()
    {
        Assert.Equal(new Rectangle(0, 36, 360, 28), L().RowRect(1));
        Assert.Equal(new Rectangle(0, 73, 360, 28), L().RowRect(2));
        Assert.Equal(68, L().SeparatorY);
        Assert.Equal(137, L().ContentHeight);
    }

    [Theory]
    [InlineData(4, 0)]   // nessuna finestra ridotta
    [InlineData(4, 4)]   // tutte ridotte
    public void NoSeparator_WhenOneGroupIsEmpty(int rows, int minimized)
    {
        var l = L(3, rows, minimized);
        Assert.Null(l.SeparatorY);
        Assert.Equal(8 + rows * 28 + 8, l.ContentHeight);
    }

    [Fact] public void HitTest_OnBadge_ReturnsRowAndMonitor() => Assert.Equal((0, 2, PanelLayout.Number), L().HitTest(new Point(340, 20)));
    [Fact] public void HitTest_OnTitle_ReturnsNull() => Assert.Null(L().HitTest(new Point(100, 20)));
    [Fact] public void HitTest_BetweenBadges_ReturnsNull() => Assert.Null(L().HitTest(new Point(306, 20)));

    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(4)] [InlineData(6)]
    public void TitleNeverOverlapsBadges(int monitors)
    {
        var l = L(monitors);
        Assert.True(l.TitleRect(0).Width > 0);
        Assert.True(l.TitleRect(0).Right <= l.BadgeRect(0, 0).Left);
    }

    [Fact] public void FormBounds_BottomRightOfWorkArea() =>
        Assert.Equal(new Rectangle(1552, 895, 360, 137),
            PanelLayout.FormBounds(new Rectangle(0, 0, 1920, 1040), 360, 137, 1f));

    [Theory]
    [InlineData(800, 1060, 620, 895)]   // on the taskbar: centred, right above it
    [InlineData(50, 1060, 8, 895)]      // near the left edge
    [InlineData(1900, 1060, 1552, 895)] // near the right edge
    [InlineData(800, 500, 620, 355)]    // anywhere else: above the anchor
    [InlineData(800, 20, 620, 8)]       // taskbar at the top
    public void FormBounds_WithAnchor_StaysInTheWorkArea(int anchorX, int anchorY, int x, int y) =>
        Assert.Equal(new Rectangle(x, y, 360, 137),
            PanelLayout.FormBounds(new Rectangle(0, 0, 1920, 1040), 360, 137, 1f, new Point(anchorX, anchorY)));

    [Fact] public void FormBounds_ManyWindows_CappedToWorkArea() =>
        Assert.Equal(new Rectangle(1552, 8, 360, 1024),
            PanelLayout.FormBounds(new Rectangle(0, 0, 1920, 1040), 360, 2000, 1f));

    [Fact] public void Scale150_ScalesAllMeasures() =>
        Assert.Equal(new Rectangle(498, 18, 30, 30), new PanelLayout(new int[3], 4, 2, 1.5f).BadgeRect(0, 2));
}
