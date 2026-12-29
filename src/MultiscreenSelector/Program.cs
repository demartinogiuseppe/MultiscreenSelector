namespace MultiscreenSelector;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(false, "MultiscreenSelector.SingleInstance", out bool isFirst);
        if (!isFirst) return;

        // Sets PerMonitorV2: must come before any window or Screen access.
        ApplicationConfiguration.Initialize();
        using var context = new TrayContext();
        Application.Run(context);
    }
}
