namespace MultiscreenSelector.Tests;

public class TrayContextTests
{
    [Fact]
    public void Truncate_KeepsATitleOfFortyCharacters()
    {
        var title = new string('a', 40);

        Assert.Equal(title, TrayContext.Truncate(title));
    }

    [Fact]
    public void Truncate_CutsALongerTitleToFortyCharacters()
    {
        Assert.Equal(new string('a', 40), TrayContext.Truncate(new string('a', 41)));
    }

    [Fact]
    public void Truncate_DoesNotSplitASurrogatePair()
    {
        var title = new string('a', 39) + "\U0001F600";

        Assert.Equal(new string('a', 39), TrayContext.Truncate(title));
    }
}
