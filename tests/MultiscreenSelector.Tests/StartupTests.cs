using Microsoft.Win32;

namespace MultiscreenSelector.Tests;

public class StartupTests
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    [Fact]
    public void SetEnabled_WritesAndRemovesTheQuotedExecutablePath()
    {
        // A name of its own: the test must never touch the real setting.
        string name = "MultiscreenSelector.Test." + Guid.NewGuid().ToString("N");
        try
        {
            Assert.False(Startup.IsEnabled(name));

            Startup.SetEnabled(true, name);

            Assert.True(Startup.IsEnabled(name));
            using (var key = Registry.CurrentUser.OpenSubKey(RunKey))
                Assert.Equal($"\"{Environment.ProcessPath}\"", key!.GetValue(name));

            Startup.SetEnabled(false, name);

            Assert.False(Startup.IsEnabled(name));
        }
        finally
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            key?.DeleteValue(name, throwOnMissingValue: false);
        }
    }

    [Fact]
    public void SetEnabled_False_DoesNothingWhenAlreadyDisabled()
    {
        string name = "MultiscreenSelector.Test." + Guid.NewGuid().ToString("N");

        Startup.SetEnabled(false, name);

        Assert.False(Startup.IsEnabled(name));
    }
}
