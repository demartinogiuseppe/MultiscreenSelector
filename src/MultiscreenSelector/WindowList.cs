using System.Text;

namespace MultiscreenSelector;

/// <param name="Frame">The visible bounds, without the invisible resize borders. Empty when minimized.</param>
internal sealed record WindowInfo(IntPtr Handle, string Title, Icon? Icon, bool IsMinimized, int MonitorNumber, Rectangle Frame);

internal static class WindowList
{
    public static IReadOnlyList<WindowInfo> GetAll(IReadOnlyList<MonitorInfo> monitors)
    {
        var windows = new List<WindowInfo>();
        Native.EnumWindows((hwnd, _) =>
        {
            string title = GetTitle(hwnd);
            if (IsListable(
                Native.IsWindowVisible(hwnd),
                Native.GetWindow(hwnd, Native.GW_OWNER) != IntPtr.Zero,
                (int)Native.GetWindowLongPtr(hwnd, Native.GWL_EXSTYLE),
                title,
                IsCloaked(hwnd)))
            {
                int number = (Monitors.FromWindow(hwnd, monitors) ?? monitors[0]).Number;
                bool minimized = Native.IsIconic(hwnd);
                var frame = minimized ? Rectangle.Empty : WindowMover.GetFrame(hwnd);
                windows.Add(new WindowInfo(hwnd, title, GetIcon(hwnd), minimized, number, frame));
            }
            return true;
        }, IntPtr.Zero);
        return Order(windows);
    }

    public static bool IsListable(bool visible, bool hasOwner, int exStyle, string title, bool cloaked) =>
        visible && !hasOwner && (exStyle & Native.WS_EX_TOOLWINDOW) == 0 &&
        (exStyle & (Native.WS_EX_NOACTIVATE | Native.WS_EX_APPWINDOW)) != Native.WS_EX_NOACTIVATE && title.Length > 0 && !cloaked;

    public static IReadOnlyList<WindowInfo> Order(IEnumerable<WindowInfo> windows) =>
        windows.OrderByDescending(w => w.IsMinimized).ToList();

    static string GetTitle(IntPtr hwnd)
    {
        var title = new StringBuilder(Native.GetWindowTextLength(hwnd) + 1);
        Native.GetWindowText(hwnd, title, title.Capacity);
        return title.ToString();
    }

    static bool IsCloaked(IntPtr hwnd) =>
        Native.DwmGetWindowAttribute(hwnd, Native.DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0;

    // The icon handle belongs to the other application: never destroy it.
    static Icon? GetIcon(IntPtr hwnd)
    {
        // Always with a timeout: a hung application must not block the list.
        if (Native.SendMessageTimeout(hwnd, Native.WM_GETICON, Native.ICON_SMALL2, IntPtr.Zero,
                Native.SMTO_ABORTIFHUNG, 50, out IntPtr icon) == IntPtr.Zero)
            icon = IntPtr.Zero;
        if (icon == IntPtr.Zero)
            icon = Native.GetClassLongPtr(hwnd, Native.GCLP_HICONSM);
        return icon == IntPtr.Zero ? null : Icon.FromHandle(icon);
    }
}
