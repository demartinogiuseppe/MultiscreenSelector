using Microsoft.Win32;

namespace MultiscreenSelector;

/// <summary>Start with Windows, for the current user only: a value under the Run key.</summary>
internal static class Startup
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string ValueName = "MultiscreenSelector";

    /// <summary>False also when Windows does not let the key be read.</summary>
    public static bool IsEnabled(string name = ValueName)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(name) is not null;
        }
        catch (Exception e) when (IsAccessError(e))
        {
            return false;
        }
    }

    /// <summary>False if Windows does not let the key be written, e.g. because of a policy.</summary>
    public static bool SetEnabled(bool enabled, string name = ValueName)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (enabled) key.SetValue(name, $"\"{Environment.ProcessPath}\"");
            else key.DeleteValue(name, throwOnMissingValue: false);
            return true;
        }
        catch (Exception e) when (IsAccessError(e))
        {
            return false;
        }
    }

    static bool IsAccessError(Exception e) =>
        e is UnauthorizedAccessException or System.Security.SecurityException or IOException;
}
