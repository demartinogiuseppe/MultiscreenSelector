namespace MultiscreenSelector.Tests;

public class WindowMoverTests
{
    static readonly IntPtr Gone = new(0x7FFFFFF0);

    [Fact] public void MoveTo_WindowNoLongerExists_ReturnsFalse()
    {
        var monitors = Monitors.GetAll();
        Assert.False(WindowMover.MoveTo(Gone, monitors[0], monitors));
    }

    [Fact] public void Activate_WindowNoLongerExists_ReturnsFalse() =>
        Assert.False(WindowMover.Activate(Gone));

    [Fact] public void ClampInto_ShiftsBackInside() =>
        Assert.Equal(new Rectangle(1120, 440, 800, 600),
            WindowMover.ClampInto(new Rectangle(1500, 700, 800, 600), new Rectangle(0, 0, 1920, 1040)));

    [Fact] public void ClampInto_ShrinksWhenTooLarge() =>
        Assert.Equal(new Rectangle(0, 0, 1920, 1040),
            WindowMover.ClampInto(new Rectangle(-50, -50, 2500, 1500), new Rectangle(0, 0, 1920, 1040)));

    [Fact] public void ClampInto_AlreadyInside_Unchanged() =>
        Assert.Equal(new Rectangle(10, 10, 100, 100),
            WindowMover.ClampInto(new Rectangle(10, 10, 100, 100), new Rectangle(0, 0, 1920, 1040)));

    static readonly Rectangle Before = new(-32000, -32000, 160, 28);
    static readonly Rectangle Moved = new(100, 100, 800, 600);
    static readonly Rectangle Resized = new(100, 100, 1200, 900);

    [Fact] public void SettleDetector_RectNeverChanges_NeverSettles()
    {
        var detector = new WindowMover.SettleDetector(Before, 120);
        Assert.False(detector.Add(Before, 0));
        Assert.False(detector.Add(Before, 1000));
    }

    [Fact] public void SettleDetector_ChangedAndStable_Settles()
    {
        var detector = new WindowMover.SettleDetector(Before, 120);
        Assert.False(detector.Add(Moved, 10));
        Assert.False(detector.Add(Moved, 129));
        Assert.True(detector.Add(Moved, 130));
    }

    [Fact] public void SettleDetector_LaterResize_RestartsSettlePeriod()
    {
        var detector = new WindowMover.SettleDetector(Before, 120);
        Assert.False(detector.Add(Moved, 10));
        Assert.False(detector.Add(Resized, 100));
        Assert.False(detector.Add(Resized, 200));
        Assert.True(detector.Add(Resized, 220));
    }

    [Fact] public void SettleDetector_BackToStartingRect_DoesNotSettle()
    {
        var detector = new WindowMover.SettleDetector(Before, 120);
        Assert.False(detector.Add(Moved, 10));
        Assert.False(detector.Add(Before, 20));
        Assert.False(detector.Add(Before, 500));
    }
}
