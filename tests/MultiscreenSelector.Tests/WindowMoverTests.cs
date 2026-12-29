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
}
