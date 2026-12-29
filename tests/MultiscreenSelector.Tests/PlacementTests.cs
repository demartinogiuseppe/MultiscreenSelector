using System.Drawing;

namespace MultiscreenSelector.Tests;

public class PlacementTests
{
    static readonly Rectangle Src = new(0, 0, 1920, 1040);
    static readonly Rectangle Win = new(100, 200, 800, 600);

    [Fact] public void SameSizeMonitors() =>
        Assert.Equal(new Rectangle(2020, 200, 800, 600),
            Placement.Compute(Win, Src, 96, new Rectangle(1920, 0, 1920, 1040), 96));

    [Fact] public void SmallerTarget_KeepsProportionalPosition() =>
        Assert.Equal(new Rectangle(1963, 175, 800, 600),
            Placement.Compute(Win, Src, 96, new Rectangle(1920, 0, 1280, 984), 96));

    [Fact] public void WindowLargerThanTarget_IsShrunkToWorkArea() =>
        Assert.Equal(new Rectangle(1920, 0, 1280, 984),
            Placement.Compute(new Rectangle(0, 0, 1600, 1000), Src, 96, new Rectangle(1920, 0, 1280, 984), 96));

    [Fact] public void PartiallyOffScreenSource_IsClampedInside() =>
        Assert.Equal(new Rectangle(1920, 440, 800, 600),
            Placement.Compute(new Rectangle(-200, 900, 800, 600), Src, 96, new Rectangle(1920, 0, 1920, 1040), 96));

    [Fact] public void NegativeCoordinatesTarget() =>
        Assert.Equal(new Rectangle(-1820, 200, 800, 600),
            Placement.Compute(Win, Src, 96, new Rectangle(-1920, 0, 1920, 1040), 96));

    [Fact] public void FlushRightBottom_StaysFlush() =>
        Assert.Equal(new Rectangle(2400, 384, 800, 600),
            Placement.Compute(new Rectangle(1120, 440, 800, 600), Src, 96, new Rectangle(1920, 0, 1280, 984), 96));

    [Fact] public void HigherDpiTarget_ScalesSizeUp() =>
        Assert.Equal(new Rectangle(2070, 300, 1200, 900),
            Placement.Compute(Win, Src, 96, new Rectangle(1920, 0, 2880, 1560), 144));

    [Fact] public void LowerDpiTarget_ScalesSizeDown() =>
        Assert.Equal(new Rectangle(100, 200, 800, 600),
            Placement.Compute(new Rectangle(2070, 300, 1200, 900), new Rectangle(1920, 0, 2880, 1560), 144, Src, 96));

    [Fact] public void WindowLargerThanSourceWorkArea_NoDivisionByZero() =>
        Assert.Equal(new Rectangle(1920, 0, 1920, 1040),
            Placement.Compute(new Rectangle(0, 0, 2000, 1100), Src, 96, new Rectangle(1920, 0, 1920, 1040), 96));
}
