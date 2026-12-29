using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MultiscreenSelector;

internal static class WindowMover
{
    // Every change to another process's window is posted, never sent: a hung target must not block this app.
    const uint MoveFlags = Native.SWP_NOZORDER | Native.SWP_NOACTIVATE | Native.SWP_ASYNCWINDOWPOS;
    const int StateTimeoutMs = 500;

    public static bool MoveTo(IntPtr hwnd, MonitorInfo target, IReadOnlyList<MonitorInfo> monitors)
    {
        if (!Native.IsWindow(hwnd)) return false;
        var source = Monitors.FromWindow(hwnd, monitors);
        if (source is null) return false;
        if (source.Handle == target.Handle) return Activate(hwnd);

        bool moved = Native.IsIconic(hwnd) ? MoveMinimized(hwnd, source, target) : MoveShown(hwnd, source, target);
        if (!moved) return false;

        Native.SetForegroundWindow(hwnd);
        return true;
    }

    public static bool Activate(IntPtr hwnd)
    {
        if (!Native.IsWindow(hwnd)) return false;
        if (Native.IsIconic(hwnd)) Native.ShowWindowAsync(hwnd, Native.SW_RESTORE);
        Native.SetForegroundWindow(hwnd);
        return true;
    }

    public static Rectangle ClampInto(Rectangle window, Rectangle work)
    {
        int width = Math.Min(window.Width, work.Width);
        int height = Math.Min(window.Height, work.Height);
        return new Rectangle(
            Math.Clamp(window.X, work.X, work.Right - width),
            Math.Clamp(window.Y, work.Y, work.Bottom - height),
            width, height);
    }

    static bool MoveShown(IntPtr hwnd, MonitorInfo source, MonitorInfo target)
    {
        bool maximized = Native.IsZoomed(hwnd);
        if (maximized)
        {
            Native.ShowWindowAsync(hwnd, Native.SW_RESTORE);
            WaitUntil(() => !Native.IsZoomed(hwnd));
        }

        var before = GetRect(hwnd);
        if (!SetRect(hwnd, Placement.Compute(before, source.WorkArea, source.Dpi, target.WorkArea, target.Dpi)))
            return false;
        bool applied = WaitUntil(() => GetRect(hwnd) != before);

        if (maximized)
        {
            Native.ShowWindowAsync(hwnd, Native.SW_MAXIMIZE);
            return true;
        }
        // If the move has not happened yet, the current rect is stale and correcting it would undo the move.
        return !applied || KeepInside(hwnd, target);
    }

    static bool MoveMinimized(IntPtr hwnd, MonitorInfo source, MonitorInfo target)
    {
        var placement = new Native.WINDOWPLACEMENT { Length = Marshal.SizeOf<Native.WINDOWPLACEMENT>() };
        if (!Native.GetWindowPlacement(hwnd, ref placement)) return false;

        // NormalPosition is in workspace coordinates, offset from screen ones by the primary monitor's taskbar.
        var primary = Screen.PrimaryScreen!;
        var offset = new Size(primary.WorkingArea.X - primary.Bounds.X, primary.WorkingArea.Y - primary.Bounds.Y);

        var normal = ToRectangle(placement.NormalPosition);
        normal.Location += offset;
        var dest = Placement.Compute(normal, source.WorkArea, source.Dpi, target.WorkArea, target.Dpi);
        dest.Location -= offset;

        placement.NormalPosition = new Native.RECT { Left = dest.Left, Top = dest.Top, Right = dest.Right, Bottom = dest.Bottom };
        placement.Flags |= Native.WPF_ASYNCWINDOWPLACEMENT;
        if (!Native.SetWindowPlacement(hwnd, ref placement)) return false;

        Native.ShowWindowAsync(hwnd, Native.SW_RESTORE);
        return !WaitUntil(() => !Native.IsIconic(hwnd)) || KeepInside(hwnd, target);
    }

    // Second pass: the target application may resize itself, e.g. when it reacts to the new DPI.
    static bool KeepInside(IntPtr hwnd, MonitorInfo target)
    {
        if (Native.IsZoomed(hwnd)) return true;
        var rect = GetRect(hwnd);
        var clamped = ClampInto(rect, target.WorkArea);
        return clamped == rect || SetRect(hwnd, clamped);
    }

    static bool SetRect(IntPtr hwnd, Rectangle rect) =>
        Native.SetWindowPos(hwnd, IntPtr.Zero, rect.X, rect.Y, rect.Width, rect.Height, MoveFlags);

    static Rectangle GetRect(IntPtr hwnd)
    {
        Native.GetWindowRect(hwnd, out var rect);
        return ToRectangle(rect);
    }

    static Rectangle ToRectangle(Native.RECT rect) => Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);

    static bool WaitUntil(Func<bool> condition)
    {
        var elapsed = Stopwatch.StartNew();
        while (!condition())
        {
            if (elapsed.ElapsedMilliseconds >= StateTimeoutMs) return false;
            Thread.Sleep(10);
        }
        return true;
    }
}
