using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace MultiscreenSelector;

/// <summary>Ctrl+right click on a button of the Windows taskbar. A plain right click is left to Windows.</summary>
internal sealed class TaskbarHook : IDisposable
{
    const int WH_MOUSE_LL = 14;
    const int WM_RBUTTONDOWN = 0x204;
    const int WM_RBUTTONUP = 0x205;
    const int VK_CONTROL = 0x11;
    // The window that holds the buttons, on the main taskbar and on those of the other monitors.
    const string TaskListClass = "MSTaskListWClass";

    readonly Action<Point> _clicked;
    // Kept in a field: the hook holds a native pointer to it.
    readonly Native.HookProc _callback;
    readonly IntPtr _hook;
    bool _swallowUp;

    /// <param name="clicked">Called on the thread that created the hook, after the click has been dealt with.</param>
    public TaskbarHook(Action<Point> clicked)
    {
        _clicked = clicked;
        _callback = Callback;
        _hook = Native.SetWindowsHookEx(WH_MOUSE_LL, _callback, Native.GetModuleHandle(null), 0);
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero) Native.UnhookWindowsHookEx(_hook);
    }

    // Runs for every mouse event of the system: it must stay quick and never call into other processes.
    IntPtr Callback(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0)
        {
            int message = (int)wParam;
            if (message == WM_RBUTTONDOWN && Native.GetAsyncKeyState(VK_CONTROL) < 0)
            {
                // The point is the first field of MSLLHOOKSTRUCT.
                var point = Marshal.PtrToStructure<Point>(lParam);
                if (IsTaskList(point) && SynchronizationContext.Current is { } context)
                {
                    _swallowUp = true;
                    context.Post(_ => _clicked(point), null);
                    return 1;
                }
            }
            else if (message == WM_RBUTTONUP && _swallowUp)
            {
                // The button went down for us: Windows must not see it come up either.
                _swallowUp = false;
                return 1;
            }
        }
        return Native.CallNextHookEx(_hook, code, wParam, lParam);
    }

    static bool IsTaskList(Point point)
    {
        var name = new StringBuilder(64);
        Native.GetClassName(Native.WindowFromPoint(point), name, name.Capacity);
        return name.ToString() == TaskListClass;
    }
}

/// <summary>Which windows a taskbar button stands for, from the name Windows gives it.</summary>
internal static partial class TaskbarButton
{
    // "Blocco note - 2 finestre in esecuzione": Windows appends the count in the system's language.
    [GeneratedRegex(@" - \d+ [^-]+$")]
    private static partial Regex Count();

    public static string WithoutCount(string buttonName) => Count().Replace(buttonName, "");

    /// <summary>
    /// The windows with the button's title; failing that, those of the application it names;
    /// failing that, all of them: the name is the only clue Windows gives.
    /// </summary>
    public static IReadOnlyList<WindowInfo> Filter(string buttonName, IReadOnlyList<WindowInfo> windows,
        Func<WindowInfo, IEnumerable<string>> appNames)
    {
        string name = WithoutCount(buttonName);
        if (name.Length == 0) return windows;

        var sameTitle = windows.Where(w => w.Title == name || w.Title == buttonName).ToList();
        if (sameTitle.Count > 0) return sameTitle;

        // A grouped button carries the application's name, which most titles end with.
        var sameApp = windows.Where(w =>
            w.Title.EndsWith(name, StringComparison.OrdinalIgnoreCase) ||
            appNames(w).Any(app => app.Equals(name, StringComparison.OrdinalIgnoreCase))).ToList();
        return sameApp.Count > 0 ? sameApp : windows;
    }

    /// <summary>The name of the button under the point, or null if Windows does not tell.</summary>
    public static string? NameAt(Point point)
    {
        try
        {
            if (Native.AccessibleObjectFromPoint(point, out var accessible, out object? child) != 0 || accessible is null)
                return null;
            return accessible.get_accName(child ?? 0);
        }
        catch (Exception e) when (e is COMException or ArgumentException or InvalidCastException or NotImplementedException)
        {
            return null;
        }
    }

    /// <summary>
    /// Hides the thumbnail preview Windows shows while the pointer rests on a button: it is
    /// topmost too, and would cover a panel opened right above that button. Windows shows it
    /// again by itself the next time the pointer rests on a button.
    /// </summary>
    public static void HidePreview()
    {
        IntPtr preview = Native.FindWindow("TaskListThumbnailWnd", null);
        if (preview != IntPtr.Zero && Native.IsWindowVisible(preview))
            Native.ShowWindowAsync(preview, Native.SW_HIDE);
    }

    /// <summary>The names an application may go by on the taskbar: its process and its file description.</summary>
    public static IEnumerable<string> AppNames(WindowInfo window)
    {
        Native.GetWindowThreadProcessId(window.Handle, out uint processId);
        var names = new List<string>();
        try
        {
            using var process = Process.GetProcessById((int)processId);
            names.Add(process.ProcessName);
            // Not readable for a program run as administrator.
            if (process.MainModule?.FileVersionInfo.FileDescription is { Length: > 0 } description)
                names.Add(description);
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or Win32Exception)
        {
        }
        return names;
    }
}
