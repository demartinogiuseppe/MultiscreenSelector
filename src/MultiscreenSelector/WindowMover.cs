using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MultiscreenSelector;

internal static class WindowMover
{
    // Every change to another process's window is posted, never sent: a hung target must not block this app.
    const uint MoveFlags = Native.SWP_NOZORDER | Native.SWP_NOACTIVATE | Native.SWP_ASYNCWINDOWPOS;
    const int StateTimeoutMs = 500;
    // How long the rect must stay unchanged before the target is considered done with a move or a DPI resize.
    const int SettleMs = 120;

    public static bool MoveTo(IntPtr hwnd, MonitorInfo target, IReadOnlyList<MonitorInfo> monitors)
    {
        if (!Native.IsWindow(hwnd)) return false;
        var source = Monitors.FromWindow(hwnd, monitors);
        if (source is null) return false;
        if (source.Handle == target.Handle) return Activate(hwnd);

        bool moved = Native.IsIconic(hwnd) ? MoveMinimized(hwnd, source, target) : MoveShown(hwnd, source, target);
        if (!moved) return false;
        // The requests are posted: a target that ignores them, or is hung, is still on the source monitor.
        if (Monitors.FromWindow(hwnd, monitors)?.Handle != target.Handle) return false;

        Native.SetForegroundWindow(hwnd);
        return true;
    }

    /// <summary>Moves and resizes the window so that its visible frame fills the area, on the target monitor.</summary>
    public static bool MoveToArea(IntPtr hwnd, Rectangle area, MonitorInfo target, IReadOnlyList<MonitorInfo> monitors)
    {
        if (!Native.IsWindow(hwnd)) return false;

        bool filled = Native.IsIconic(hwnd) ? FillMinimized(hwnd, area, target) : FillShown(hwnd, area, target);
        if (!filled) return false;
        if (Monitors.FromWindow(hwnd, monitors)?.Handle != target.Handle) return false;

        Native.SetForegroundWindow(hwnd);
        return true;
    }

    /// <summary>
    /// Whether a move that reported failure has gone through after all: a slow program acts on the
    /// requests after this app has stopped waiting.
    /// </summary>
    /// <param name="frameBefore">The frame before the move; only looked at for an area.</param>
    public static bool HasArrived(IntPtr hwnd, Rectangle frameBefore, bool toArea, MonitorInfo target, IReadOnlyList<MonitorInfo> monitors) =>
        Native.IsWindow(hwnd) && !Native.IsIconic(hwnd) &&
        Monitors.FromWindow(hwnd, monitors)?.Handle == target.Handle &&
        // An area may be on the monitor the window was already on: there, it must at least have moved.
        (!toArea || GetFrame(hwnd) != frameBefore);

    /// <summary>The visible bounds: the window rectangle without the invisible resize borders.</summary>
    internal static Rectangle GetFrame(IntPtr hwnd) =>
        Native.DwmGetWindowAttribute(hwnd, Native.DWMWA_EXTENDED_FRAME_BOUNDS, out Native.RECT frame, Marshal.SizeOf<Native.RECT>()) == 0
            ? ToRectangle(frame)
            : GetRect(hwnd);

    public static bool Activate(IntPtr hwnd)
    {
        if (!Native.IsWindow(hwnd)) return false;
        if (Native.IsIconic(hwnd) && !Native.ShowWindowAsync(hwnd, Native.SW_RESTORE)) return false;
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
        var dest = Placement.Compute(before, source.WorkArea, source.Dpi, target.WorkArea, target.Dpi);
        if (!SetRect(hwnd, dest)) return false;

        if (maximized)
        {
            WaitForSettle(hwnd, before);
            Native.ShowWindowAsync(hwnd, Native.SW_MAXIMIZE);
            return true;
        }
        return Enforce(hwnd, before, dest, target);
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
        var stored = dest with { Location = dest.Location - offset };

        placement.NormalPosition = new Native.RECT { Left = stored.Left, Top = stored.Top, Right = stored.Right, Bottom = stored.Bottom };
        placement.Flags |= Native.WPF_ASYNCWINDOWPLACEMENT;
        if (!Native.SetWindowPlacement(hwnd, ref placement)) return false;

        var iconic = GetRect(hwnd);
        Native.ShowWindowAsync(hwnd, Native.SW_RESTORE);
        return !WaitUntil(() => !Native.IsIconic(hwnd)) || Enforce(hwnd, iconic, dest, target);
    }

    static bool FillShown(IntPtr hwnd, Rectangle area, MonitorInfo target)
    {
        if (Native.IsZoomed(hwnd))
        {
            Native.ShowWindowAsync(hwnd, Native.SW_RESTORE);
            WaitUntil(() => !Native.IsZoomed(hwnd));
        }

        var before = GetRect(hwnd);
        var dest = Areas.WithBorders(area, before, GetFrame(hwnd));
        if (dest == before) return true;
        if (!SetRect(hwnd, dest)) return false;
        return EnforceArea(hwnd, before, area, target);
    }

    static bool FillMinimized(IntPtr hwnd, Rectangle area, MonitorInfo target)
    {
        var placement = new Native.WINDOWPLACEMENT { Length = Marshal.SizeOf<Native.WINDOWPLACEMENT>() };
        if (!Native.GetWindowPlacement(hwnd, ref placement)) return false;

        // NormalPosition is in workspace coordinates, offset from screen ones by the primary monitor's taskbar.
        var primary = Screen.PrimaryScreen!;
        var stored = area;
        stored.Offset(primary.Bounds.X - primary.WorkingArea.X, primary.Bounds.Y - primary.WorkingArea.Y);

        placement.NormalPosition = new Native.RECT { Left = stored.Left, Top = stored.Top, Right = stored.Right, Bottom = stored.Bottom };
        // It must come back in the area even if it was maximized before being minimized.
        placement.Flags = (placement.Flags & ~Native.WPF_RESTORETOMAXIMIZED) | Native.WPF_ASYNCWINDOWPLACEMENT;
        if (!Native.SetWindowPlacement(hwnd, ref placement)) return false;

        var iconic = GetRect(hwnd);
        Native.ShowWindowAsync(hwnd, Native.SW_RESTORE);
        // The borders are unknown until the window is shown: the second pass accounts for them.
        return !WaitUntil(() => !Native.IsIconic(hwnd)) || EnforceArea(hwnd, iconic, area, target);
    }

    // Second pass for an area: the borders may have changed (new DPI, or unknown while minimized)
    // and the application may refuse the size.
    static bool EnforceArea(IntPtr hwnd, Rectangle before, Rectangle area, MonitorInfo target)
    {
        if (!WaitForSettle(hwnd, before)) return false;

        var rect = GetRect(hwnd);
        var dest = Areas.WithBorders(area, rect, GetFrame(hwnd));
        if (rect != dest)
        {
            if (!SetRect(hwnd, dest)) return false;
            WaitForSettle(hwnd, rect);
            rect = GetRect(hwnd);
        }

        // A window that cannot be as small as the area sticks out: keep what is visible on the monitor.
        var frame = GetFrame(hwnd);
        var inside = ClampInto(frame, target.WorkArea);
        if (inside.Location == frame.Location) return true;
        rect.Offset(inside.X - frame.X, inside.Y - frame.Y);
        return SetRect(hwnd, rect);
    }

    // Second pass: the target application may resize itself, e.g. when it reacts to the new DPI.
    static bool Enforce(IntPtr hwnd, Rectangle before, Rectangle dest, MonitorInfo target)
    {
        // If nothing has happened yet, the current rect is stale (or the iconic placeholder): correcting it would undo the move.
        if (!WaitForSettle(hwnd, before) || Native.IsZoomed(hwnd)) return true;

        var rect = GetRect(hwnd);
        if (rect != dest)
        {
            // A DPI-aware target scales the size a second time: put back the computed one.
            if (!SetRect(hwnd, dest)) return false;
            WaitForSettle(hwnd, rect);
            rect = GetRect(hwnd);
        }

        var clamped = ClampInto(rect, target.WorkArea);
        return clamped == rect || SetRect(hwnd, clamped);
    }

    // Waits for the rect to leave `before` and stop changing, up to the cap. False if it is still `before`.
    static bool WaitForSettle(IntPtr hwnd, Rectangle before)
    {
        var detector = new SettleDetector(before, SettleMs);
        var elapsed = Stopwatch.StartNew();
        WaitUntil(() => detector.Add(GetRect(hwnd), elapsed.ElapsedMilliseconds));
        return GetRect(hwnd) != before;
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

    internal sealed class SettleDetector(Rectangle start, int settleMs)
    {
        readonly Rectangle start = start;
        Rectangle last = start;
        long since;

        public bool Add(Rectangle rect, long elapsedMs)
        {
            if (rect != last) (last, since) = (rect, elapsedMs);
            return last != this.start && elapsedMs - since >= settleMs;
        }
    }
}
