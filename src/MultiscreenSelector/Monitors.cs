namespace MultiscreenSelector;

internal sealed record MonitorInfo(IntPtr Handle, int Number, Rectangle WorkArea, int Dpi);

internal static class Monitors
{
    public static IReadOnlyList<MonitorInfo> GetAll() =>
        Screen.AllScreens.Select((screen, index) =>
        {
            var center = new Point(screen.Bounds.X + screen.Bounds.Width / 2, screen.Bounds.Y + screen.Bounds.Height / 2);
            var handle = Native.MonitorFromPoint(center, Native.MONITOR_DEFAULTTONEAREST);
            int dpi = Native.GetDpiForMonitor(handle, Native.MDT_EFFECTIVE_DPI, out uint dpiX, out _) == 0 ? (int)dpiX : 96;
            return new MonitorInfo(handle, ParseNumber(screen.DeviceName, index + 1), screen.WorkingArea, dpi);
        })
        .OrderBy(m => m.Number)
        .ToList();

    public static int ParseNumber(string deviceName, int fallback)
    {
        int start = deviceName.Length;
        while (start > 0 && char.IsAsciiDigit(deviceName[start - 1])) start--;
        return int.TryParse(deviceName.AsSpan(start), out int number) ? number : fallback;
    }

    public static MonitorInfo? FromWindow(IntPtr hwnd, IReadOnlyList<MonitorInfo> monitors)
    {
        var handle = Native.MonitorFromWindow(hwnd, Native.MONITOR_DEFAULTTONEAREST);
        return monitors.FirstOrDefault(m => m.Handle == handle);
    }
}
