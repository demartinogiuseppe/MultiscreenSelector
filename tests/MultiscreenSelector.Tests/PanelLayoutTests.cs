using System.Drawing;

namespace MultiscreenSelector.Tests;

public class PanelLayoutTests
{
    static PanelLayout L(int monitors = 3, int rows = 4, int minimized = 2) => new(monitors, rows, minimized, 1f);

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

    [Fact] public void HitTest_OnBadge_ReturnsRowAndMonitor() => Assert.Equal((0, 2), L().HitTest(new Point(340, 20)));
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

    [Fact] public void FormBounds_ManyWindows_CappedToWorkArea() =>
        Assert.Equal(new Rectangle(1552, 8, 360, 1024),
            PanelLayout.FormBounds(new Rectangle(0, 0, 1920, 1040), 360, 2000, 1f));

    [Fact] public void Scale150_ScalesAllMeasures() =>
        Assert.Equal(new Rectangle(498, 18, 30, 30), new PanelLayout(3, 4, 2, 1.5f).BadgeRect(0, 2));
}
