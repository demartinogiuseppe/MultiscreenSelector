using Microsoft.Win32;

namespace MultiscreenSelector;

/// <summary>Start with Windows, for the current user only: a value under the Run key.</summary>
internal static class Startup
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string ValueName = "MultiscreenSelector";

    public static bool IsEnabled(string name = ValueName)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(name) is not null;
    }

    public static void SetEnabled(bool enabled, string name = ValueName)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled) key.SetValue(name, $"\"{Environment.ProcessPath}\"");
        else key.DeleteValue(name, throwOnMissingValue: false);
    }
}
