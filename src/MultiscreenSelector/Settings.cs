using System.Text.Json;

namespace MultiscreenSelector;

/// <summary>How each monitor is split, by monitor number. Saved on every change.</summary>
internal sealed class Settings
{
    readonly string _path;
    readonly Dictionary<int, SplitMode> _splits = [];

    Settings(string path) => _path = path;

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MultiscreenSelector", "settings.json");

    /// <summary>Never fails: a missing or unreadable file, or an unknown entry, means "not split".</summary>
    public static Settings Load(string path)
    {
        var settings = new Settings(path);
        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            if (document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("splits", out var splits) && splits.ValueKind == JsonValueKind.Object)
            {
                foreach (var entry in splits.EnumerateObject())
                    if (int.TryParse(entry.Name, out int monitor) && entry.Value.ValueKind == JsonValueKind.String &&
                        Enum.TryParse(entry.Value.GetString(), out SplitMode mode) &&
                        // TryParse also accepts numbers: only the names are valid.
                        entry.Value.GetString() == mode.ToString())
                        settings._splits[monitor] = mode;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
        }
        return settings;
    }

    public SplitMode GetSplit(int monitor) => _splits.GetValueOrDefault(monitor);

    public void SetSplit(int monitor, SplitMode mode)
    {
        _splits[monitor] = mode;
        var splits = _splits.OrderBy(s => s.Key).ToDictionary(s => s.Key.ToString(), s => s.Value.ToString());
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, JsonSerializer.Serialize(new Dictionary<string, Dictionary<string, string>> { ["splits"] = splits }));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The choice still holds until the app closes; a setting that cannot be saved must not crash it.
        }
    }
}
