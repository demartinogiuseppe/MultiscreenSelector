namespace MultiscreenSelector.Tests;

public sealed class SettingsTests : IDisposable
{
    readonly string _folder = Path.Combine(Path.GetTempPath(), "MultiscreenSelector.Test." + Guid.NewGuid().ToString("N"));
    string FilePath => Path.Combine(_folder, "settings.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Fact] public void Load_MissingFile_EveryMonitorIsWhole() =>
        Assert.Equal(SplitMode.None, Settings.Load(FilePath).GetSplit(1));

    [Fact] public void SetSplit_IsReadBackByALaterLoad()
    {
        var settings = Settings.Load(FilePath);
        settings.SetSplit(1, SplitMode.Quad);
        settings.SetSplit(3, SplitMode.Rows);

        var reloaded = Settings.Load(FilePath);

        Assert.Equal(SplitMode.Quad, reloaded.GetSplit(1));
        Assert.Equal(SplitMode.Rows, reloaded.GetSplit(3));
        Assert.Equal(SplitMode.None, reloaded.GetSplit(2));
    }

    [Fact] public void SetSplit_WritesTheDocumentedFormat()
    {
        Settings.Load(FilePath).SetSplit(1, SplitMode.Columns);

        Assert.Equal("""{"splits":{"1":"Columns"}}""", File.ReadAllText(FilePath));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{"splits": 5}""")]
    [InlineData("""{"splits": {"1": "Diagonal", "x": "Quad", "2": 7, "4": "3"}}""")]
    public void Load_BadContent_IsIgnored(string content)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath, content);

        var settings = Settings.Load(FilePath);

        Assert.All(new[] { 1, 2, 4 }, monitor => Assert.Equal(SplitMode.None, settings.GetSplit(monitor)));
    }

    [Fact] public void Load_KeepsTheValidEntriesNextToABadOne()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath, """{"splits": {"1": "Diagonal", "3": "Quad"}}""");

        Assert.Equal(SplitMode.Quad, Settings.Load(FilePath).GetSplit(3));
    }

    [Fact] public void SetSplit_UnwritablePath_DoesNotThrow()
    {
        // The folder's name is taken by a file: the settings file cannot be created.
        Directory.CreateDirectory(_folder);
        string blocker = Path.Combine(_folder, "blocker");
        File.WriteAllText(blocker, "");
        var settings = Settings.Load(Path.Combine(blocker, "settings.json"));

        settings.SetSplit(1, SplitMode.Quad);

        Assert.Equal(SplitMode.Quad, settings.GetSplit(1));
    }
}
