namespace MultiscreenSelector.Tests;

public class WindowListTests
{
    const int ToolWindow = 0x80;
    const int NoActivate = 0x08000000;
    const int AppWindow = 0x40000;

    [Fact] public void IsListable_NormalWindow() => Assert.True(WindowList.IsListable(true, false, 0, "Blocco note", false));
    [Fact] public void IsListable_Invisible() => Assert.False(WindowList.IsListable(false, false, 0, "x", false));
    [Fact] public void IsListable_Owned() => Assert.False(WindowList.IsListable(true, true, 0, "x", false));
    [Fact] public void IsListable_ToolWindow() => Assert.False(WindowList.IsListable(true, false, ToolWindow, "x", false));
    [Fact] public void IsListable_EmptyTitle() => Assert.False(WindowList.IsListable(true, false, 0, "", false));
    [Fact] public void IsListable_Cloaked() => Assert.False(WindowList.IsListable(true, false, 0, "x", true));
    [Fact] public void IsListable_NoActivate() => Assert.False(WindowList.IsListable(true, false, NoActivate, "x", false));
    [Fact] public void IsListable_NoActivateAppWindow() => Assert.True(WindowList.IsListable(true, false, NoActivate | AppWindow, "x", false));

    [Fact] public void Order_MinimizedFirst_OtherwiseStable()
    {
        WindowInfo W(int h, bool min) => new((IntPtr)h, h.ToString(), null, min, 1, default);
        var ordered = WindowList.Order(new[] { W(1, false), W(2, true), W(3, false), W(4, true) });
        Assert.Equal(new[] { 2, 4, 1, 3 }, ordered.Select(w => (int)w.Handle));
    }

    [Fact] public void GetAll_DoesNotThrow_AndTitlesAreNonEmpty()
    {
        var list = WindowList.GetAll(Monitors.GetAll());
        Assert.All(list, w => Assert.NotEqual("", w.Title));
    }
}
