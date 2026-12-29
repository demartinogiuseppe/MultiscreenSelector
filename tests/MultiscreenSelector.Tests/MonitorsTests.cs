namespace MultiscreenSelector.Tests;

public class MonitorsTests
{
    [Theory]
    [InlineData(@"\\.\DISPLAY1", 1)]
    [InlineData(@"\\.\DISPLAY12", 12)]
    public void ParseNumber_ReadsTrailingDigits(string name, int expected) =>
        Assert.Equal(expected, Monitors.ParseNumber(name, 99));

    [Fact] public void ParseNumber_NoDigits_UsesFallback() =>
        Assert.Equal(3, Monitors.ParseNumber("WinDisc", 3));

    [Fact] public void GetAll_ReturnsAtLeastOneMonitorWithUniqueNumbers()
    {
        var all = Monitors.GetAll();
        Assert.NotEmpty(all);
        Assert.Equal(all.Count, all.Select(m => m.Number).Distinct().Count());
        Assert.All(all, m => Assert.True(m.Dpi >= 96 && m.WorkArea.Width > 0));
    }
}
