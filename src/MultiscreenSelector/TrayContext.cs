namespace MultiscreenSelector;

internal sealed class TrayContext : ApplicationContext
{
    const string AppName = "MultiscreenSelector";
    const int HotKeyId = 1;
    const uint HotKey = 0x20; // VK_SPACE, with Ctrl+Alt
    const int BalloonMs = 5000;
    const int TitleMaxLength = 40;
    // A tray click deactivates the panel, which closes itself just before the click is delivered.
    const int JustClosedMs = 250;
    // How long after a move that seems to have failed the window is looked at again.
    const int ArrivalCheckMs = 2000;

    static readonly (SplitMode Mode, string Label)[] SplitLabels =
    [
        (SplitMode.None, "Whole"),
        (SplitMode.Columns, "Two side by side"),
        (SplitMode.Rows, "Two stacked"),
        (SplitMode.Quad, "Four"),
    ];

    readonly Settings _settings = Settings.Load(Settings.DefaultPath);
    readonly NotifyIcon _tray;
    readonly ContextMenuStrip _menu = new();
    readonly HotKeyWindow _hotKeyWindow;
    readonly TaskbarHook _taskbarHook;
    readonly IntPtr _iconHandle = DrawIcon();
    PanelForm? _panel;
    Task _moves = Task.CompletedTask;
    long _panelClosedAt = -JustClosedMs;
    bool _trayClickCloses;
    bool _disposed;

    public TrayContext()
    {
        // The executable may have been moved since the setting was turned on: store where it is now.
        if (Startup.IsEnabled()) Startup.SetEnabled(true);
        BuildMenu();
        // Rebuilt every time: monitors come and go, and the ticks follow the settings.
        _menu.Opening += (_, e) =>
        {
            BuildMenu();
            e.Cancel = false;
        };
        _hotKeyWindow = new HotKeyWindow(TogglePanel);
        _taskbarHook = new TaskbarHook(OpenForTaskbarButton);

        _tray = new NotifyIcon
        {
            Text = AppName,
            Icon = Icon.FromHandle(_iconHandle),
            ContextMenuStrip = _menu,
            Visible = true,
        };
        _tray.MouseDown += (_, _) =>
            _trayClickCloses = _panel is not null || Environment.TickCount64 - _panelClosedAt < JustClosedMs;
        _tray.MouseClick += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            if (_trayClickCloses) _panel?.Close();
            else TogglePanel();
        };

        bool hotKey = Native.RegisterHotKey(_hotKeyWindow.Handle, HotKeyId,
            Native.MOD_CONTROL | Native.MOD_ALT | Native.MOD_NOREPEAT, HotKey);
        bool taskbar = _taskbarHook.Installed;
        // One message at most: a second balloon would replace the first.
        if (!hotKey && !taskbar)
            Warn("The Ctrl+Alt+Space shortcut is already used by another program, and Windows does not let this app recognise Ctrl+right-click on the taskbar. Open the panel from the icon.");
        else if (!hotKey)
            Warn("The Ctrl+Alt+Space shortcut is already used by another program. Open the panel from the icon.");
        else if (!taskbar)
            Warn("Windows does not let this app recognise Ctrl+right-click on the taskbar. Open the panel from the icon or with Ctrl+Alt+Space.");
    }

    internal static string Truncate(string title)
    {
        if (title.Length <= TitleMaxLength) return title;
        // Never leave half of a surrogate pair.
        int length = char.IsHighSurrogate(title[TitleMaxLength - 1]) ? TitleMaxLength - 1 : TitleMaxLength;
        return title[..length];
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !_disposed)
        {
            _disposed = true;
            _taskbarHook.Dispose();
            Native.UnregisterHotKey(_hotKeyWindow.Handle, HotKeyId);
            _hotKeyWindow.DestroyHandle();
            _panel?.Close();
            _tray.Visible = false;
            _tray.Dispose();
            _menu.Dispose();
            Native.DestroyIcon(_iconHandle);
        }
        base.Dispose(disposing);
    }

    void BuildMenu()
    {
        while (_menu.Items.Count > 0)
        {
            var old = _menu.Items[0];
            _menu.Items.RemoveAt(0);
            old.Dispose();
        }

        foreach (var monitor in Monitors.GetAll())
        {
            var item = new ToolStripMenuItem($"Monitor {monitor.Number}");
            foreach (var (mode, label) in SplitLabels)
            {
                var choice = new ToolStripMenuItem(label) { Checked = _settings.GetSplit(monitor.Number) == mode };
                choice.Click += (_, _) => _settings.SetSplit(monitor.Number, mode);
                item.DropDownItems.Add(choice);
            }
            _menu.Items.Add(item);
        }
        _menu.Items.Add(new ToolStripSeparator());

        var startup = new ToolStripMenuItem("Start with Windows") { CheckOnClick = true, Checked = Startup.IsEnabled() };
        startup.Click += (_, _) =>
        {
            // The tick is read again from the registry the next time the menu opens.
            if (!Startup.SetEnabled(startup.Checked))
                Warn("Windows does not let this app change the start-with-Windows setting on this PC.");
        };
        _menu.Items.Add(startup);
        _menu.Items.Add("Exit", null, (_, _) => ExitThread());
    }

    void TogglePanel()
    {
        if (_panel is not null)
        {
            _panel.Close();
            return;
        }

        var monitors = Monitors.GetAll();
        ShowPanel(monitors, WindowList.GetAll(monitors), anchor: null);
    }

    // Ctrl+right click on a taskbar button: the panel for that button's windows, right above it.
    void OpenForTaskbarButton(Point point)
    {
        _panel?.Close();

        var monitors = Monitors.GetAll();
        var windows = WindowList.GetAll(monitors);
        if (TaskbarButton.NameAt(point) is { } name)
            windows = TaskbarButton.Filter(name, windows, TaskbarButton.AppNames);
        ShowPanel(monitors, windows, point);
    }

    void ShowPanel(IReadOnlyList<MonitorInfo> monitors, IReadOnlyList<WindowInfo> windows, Point? anchor)
    {
        // By monitor, not by work area: a click on the taskbar leaves the pointer outside every work area.
        var pointer = Native.MonitorFromPoint(anchor ?? Cursor.Position, Native.MONITOR_DEFAULTTONEAREST);
        var monitor = monitors.FirstOrDefault(m => m.Handle == pointer) ?? monitors[0];
        var areas = monitors.Select(m => Areas.Split(m.WorkArea, _settings.GetSplit(m.Number))).ToList();

        var panel = new PanelForm(windows, monitors, areas, monitor.WorkArea, monitor.Dpi / 96f, anchor);
        panel.BadgeClicked += (window, target, area) => OnBadgeClicked(window, target, area, monitors);
        panel.FormClosed += (_, _) =>
        {
            _panel = null;
            _panelClosedAt = Environment.TickCount64;
        };
        _panel = panel;
        panel.Show();
        panel.Activate();
        // The app has no foreground window of its own: without this the panel may never get Deactivate.
        if (_panel is not null) Native.SetForegroundWindow(_panel.Handle);
    }

    void OnBadgeClicked(WindowInfo window, MonitorInfo monitor, Area? area, IReadOnlyList<MonitorInfo> monitors)
    {
        _panel?.Close();

        // Already there (the highlighted badge): only bring it to the front.
        bool inPlace = area is null ? monitor.Number == window.MonitorNumber : Areas.Fills(window.Frame, area.Bounds);
        // Off the UI thread: a move waits for the other program, a second and more. One at a time,
        // so that two moves of the same window do not interleave.
        var context = SynchronizationContext.Current!;
        _moves = _moves.ContinueWith(_ =>
        {
            bool done = inPlace ? WindowMover.Activate(window.Handle)
                : area is null ? WindowMover.MoveTo(window.Handle, monitor, monitors)
                : WindowMover.MoveToArea(window.Handle, area.Bounds, monitor, monitors);
            if (done) return;
            try
            {
                context.Post(_ => AfterFailedMove(window, monitor, area, monitors, inPlace), null);
            }
            catch (InvalidOperationException)
            {
                // The app closed in the meantime: there is no UI thread left to warn from.
            }
        }, TaskScheduler.Default);
    }

    void AfterFailedMove(WindowInfo window, MonitorInfo monitor, Area? area, IReadOnlyList<MonitorInfo> monitors, bool inPlace)
    {
        if (_disposed) return;

        string message = $"Could not move \"{Truncate(window.Title)}\". If the program runs as administrator, Windows does not allow it.";
        if (inPlace)
        {
            Warn(message);
            return;
        }

        // A slow program may still be acting on the move: look again before warning.
        var timer = new System.Windows.Forms.Timer { Interval = ArrivalCheckMs };
        timer.Tick += (_, _) =>
        {
            timer.Dispose();
            if (!_disposed && !WindowMover.HasArrived(window.Handle, window.Frame, area is not null, monitor, monitors))
                Warn(message);
        };
        timer.Start();
    }

    void Warn(string message) => _tray.ShowBalloonTip(BalloonMs, AppName, message, ToolTipIcon.Warning);

    // Two monitors side by side. The caller owns the handle and must destroy it.
    static IntPtr DrawIcon()
    {
        using var bitmap = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bitmap))
        {
            using var frame = new SolidBrush(ColorTranslator.FromHtml("#26262C"));
            using var screen = new SolidBrush(ColorTranslator.FromHtml("#FFD400"));
            foreach (int x in new[] { 0, 17 })
            {
                g.FillRectangle(frame, x, 6, 15, 17);
                g.FillRectangle(screen, x + 2, 8, 11, 13);
                g.FillRectangle(frame, x + 5, 23, 5, 4);
            }
        }
        return bitmap.GetHicon();
    }

    sealed class HotKeyWindow : NativeWindow
    {
        readonly Action _pressed;

        public HotKeyWindow(Action pressed)
        {
            _pressed = pressed;
            CreateHandle(new CreateParams());
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_HOTKEY) _pressed();
            else base.WndProc(ref m);
        }
    }
}
