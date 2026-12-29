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

    readonly NotifyIcon _tray;
    readonly ContextMenuStrip _menu = new();
    readonly HotKeyWindow _hotKeyWindow;
    readonly IntPtr _iconHandle = DrawIcon();
    PanelForm? _panel;
    long _panelClosedAt = -JustClosedMs;
    bool _trayClickCloses;
    bool _disposed;

    public TrayContext()
    {
        bool startsWithWindows = Startup.IsEnabled();
        // The executable may have been moved since the setting was turned on: store where it is now.
        if (startsWithWindows) Startup.SetEnabled(true);
        var startup = new ToolStripMenuItem("Avvia con Windows") { CheckOnClick = true, Checked = startsWithWindows };
        startup.Click += (_, _) => Startup.SetEnabled(startup.Checked);
        _menu.Items.Add(startup);
        _menu.Items.Add("Esci", null, (_, _) => ExitThread());
        _hotKeyWindow = new HotKeyWindow(TogglePanel);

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

        if (!Native.RegisterHotKey(_hotKeyWindow.Handle, HotKeyId,
                Native.MOD_CONTROL | Native.MOD_ALT | Native.MOD_NOREPEAT, HotKey))
            Warn("La scorciatoia Ctrl+Alt+Spazio è già usata da un altro programma. Apri il pannello dall'icona.");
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

    void TogglePanel()
    {
        if (_panel is not null)
        {
            _panel.Close();
            return;
        }

        var monitors = Monitors.GetAll();
        var windows = WindowList.GetAll(monitors);
        // By monitor, not by work area: a tray click leaves the pointer on the taskbar.
        var pointer = Native.MonitorFromPoint(Cursor.Position, Native.MONITOR_DEFAULTTONEAREST);
        var monitor = monitors.FirstOrDefault(m => m.Handle == pointer) ?? monitors[0];

        var panel = new PanelForm(windows, monitors, monitor.WorkArea, monitor.Dpi / 96f);
        panel.BadgeClicked += (window, target) => OnBadgeClicked(window, target, monitors);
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

    void OnBadgeClicked(WindowInfo window, MonitorInfo monitor, IReadOnlyList<MonitorInfo> monitors)
    {
        _panel?.Close();

        bool done = monitor.Number == window.MonitorNumber
            ? WindowMover.Activate(window.Handle)
            : WindowMover.MoveTo(window.Handle, monitor, monitors);
        if (!done)
            Warn($"Impossibile spostare «{Truncate(window.Title)}». Se il programma è avviato come amministratore, Windows non lo permette.");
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
