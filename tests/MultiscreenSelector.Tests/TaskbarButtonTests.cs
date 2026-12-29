namespace MultiscreenSelector.Tests;

public class TaskbarButtonTests
{
    static WindowInfo W(int handle, string title) => new((IntPtr)handle, title, null, false, 1, default);

    static readonly WindowInfo[] Windows =
    [
        W(1, "appunti.txt - Blocco note"),
        W(2, "lista spesa.txt - Blocco note"),
        W(3, "cueline - Visual Studio Code"),
        W(4, "Calcolatrice"),
        W(5, "Documenti"),
    ];

    static IEnumerable<string> NoAppNames(WindowInfo _) => [];

    static int[] Handles(string buttonName, Func<WindowInfo, IEnumerable<string>>? appNames = null) =>
        TaskbarButton.Filter(buttonName, Windows, appNames ?? NoAppNames).Select(w => (int)w.Handle).ToArray();

    [Theory]
    [InlineData("Blocco note - 2 finestre in esecuzione", "Blocco note")]
    [InlineData("Notepad - 1 running window", "Notepad")]
    [InlineData("cueline - Visual Studio Code - 2 finestre in esecuzione", "cueline - Visual Studio Code")]
    [InlineData("Obsidian", "Obsidian")]
    [InlineData("a - b", "a - b")]
    public void WithoutCount_RemovesOnlyTheTrailingCount(string buttonName, string expected) =>
        Assert.Equal(expected, TaskbarButton.WithoutCount(buttonName));

    [Fact] public void Filter_ButtonOfOneWindow_ReturnsThatWindow() =>
        Assert.Equal(new[] { 3 }, Handles("cueline - Visual Studio Code - 2 finestre in esecuzione"));

    [Fact] public void Filter_TitleEqualToTheWholeName_Matches() =>
        Assert.Equal(new[] { 4 }, Handles("Calcolatrice"));

    [Fact] public void Filter_GroupedButton_ReturnsTheWindowsWhoseTitleEndsWithTheApp() =>
        Assert.Equal(new[] { 1, 2 }, Handles("Blocco note - 2 finestre in esecuzione"));

    [Fact] public void Filter_GroupedButton_MatchesTheAppNameIgnoringCase() =>
        Assert.Equal(new[] { 5 }, Handles("Esplora file - 1 finestra in esecuzione",
            w => (int)w.Handle == 5 ? ["explorer", "esplora FILE"] : []));

    [Fact] public void Filter_ExactTitleWinsOverTheApp() =>
        Assert.Equal(new[] { 4 }, Handles("Calcolatrice - 1 finestra in esecuzione", _ => ["Calcolatrice"]));

    [Theory]
    [InlineData("Obsidian")]   // pinned, not running
    [InlineData("")]
    public void Filter_NothingRecognised_ReturnsEveryWindow(string buttonName) =>
        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, Handles(buttonName));
}
