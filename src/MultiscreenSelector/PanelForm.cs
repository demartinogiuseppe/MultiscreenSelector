namespace MultiscreenSelector;

internal sealed class PanelForm : Form
{
    static readonly Color Background = ColorTranslator.FromHtml("#26262C");
    static readonly Color Border = ColorTranslator.FromHtml("#44444C");
    static readonly Color TextColor = ColorTranslator.FromHtml("#EEEEEE");
    static readonly Color Badge = ColorTranslator.FromHtml("#3A3A42");
    static readonly Color BadgeText = ColorTranslator.FromHtml("#C8C8D0");
    static readonly Color Highlight = ColorTranslator.FromHtml("#FFD400");
    static readonly Color HighlightText = ColorTranslator.FromHtml("#000000");

    readonly IReadOnlyList<WindowInfo> _windows;
    readonly IReadOnlyList<MonitorInfo> _monitors;
    readonly IReadOnlyList<IReadOnlyList<Area>> _areas;
    readonly PanelLayout _layout;
    readonly Canvas _canvas = new();
    readonly Font _font;
    readonly Font _badgeFont;
    readonly Bitmap?[] _icons;
    readonly System.Windows.Forms.Timer? _previewTimer;
    bool _closing;

    /// <summary>The area is null when the monitor's number was clicked.</summary>
    public event Action<WindowInfo, MonitorInfo, Area?>? BadgeClicked;

    /// <param name="areas">The areas of each monitor, in the same order as <paramref name="monitors"/>.</param>
    public PanelForm(IReadOnlyList<WindowInfo> windows, IReadOnlyList<MonitorInfo> monitors,
        IReadOnlyList<IReadOnlyList<Area>> areas, Rectangle workArea, float scale, Point? anchor = null)
    {
        _windows = windows;
        _monitors = monitors;
        _areas = areas;
        // With no windows there is still one row, for the message.
        _layout = new PanelLayout(areas.Select(a => a.Count).ToArray(), Math.Max(windows.Count, 1), windows.Count(w => w.IsMinimized), scale);
        // 9 pt = 12 px at scale 1. In pixels, so that it follows the scale of the target monitor.
        _font = new Font("Segoe UI", 12 * scale, GraphicsUnit.Pixel);
        _badgeFont = new Font(_font, FontStyle.Bold);
        // Copied now: the handles belong to other applications, which may close while the panel is open.
        _icons = windows.Select((w, row) => TryToBitmap(w.Icon, _layout.IconRect(row).Width)).ToArray();

        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        KeyPreview = true;
        BackColor = Background;

        var bounds = PanelLayout.FormBounds(workArea, _layout.Width, _layout.ContentHeight, scale, anchor);
        bool scrolls = _layout.ContentHeight > bounds.Height;
        if (scrolls)
        {
            int scrollBarWidth = SystemInformation.GetVerticalScrollBarWidthForDpi((int)Math.Round(96 * scale));
            bounds = PanelLayout.FormBounds(workArea, _layout.Width + scrollBarWidth, _layout.ContentHeight, scale, anchor);
        }
        Bounds = bounds;

        _canvas.Size = new Size(_layout.Width, Math.Max(_layout.ContentHeight, bounds.Height));
        _canvas.Paint += PaintCanvas;
        _canvas.MouseMove += (_, e) => _canvas.Cursor = HitTest(e.Location) is null ? Cursors.Default : Cursors.Hand;
        _canvas.MouseClick += ClickCanvas;
        // Scrolling moves the canvas: repaint so the border stays on the visible edges.
        _canvas.LocationChanged += (_, _) => _canvas.Invalidate();
        Controls.Add(_canvas);
        AutoScroll = scrolls;

        if (anchor is not null)
        {
            // Opened on a taskbar button: the pointer rests there, and Windows shows the preview with a delay.
            TaskbarButton.HidePreview();
            _previewTimer = new System.Windows.Forms.Timer { Interval = 100 };
            _previewTimer.Tick += (_, _) => TaskbarButton.HidePreview();
            _previewTimer.Start();
        }
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= Native.WS_EX_TOOLWINDOW;
            return cp;
        }
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        // Closing the form deactivates it too: do not close it twice.
        if (!_closing) Close();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _closing = true;
        base.OnFormClosing(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape) Close();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _previewTimer?.Dispose();
            _font.Dispose();
            _badgeFont.Dispose();
            foreach (var icon in _icons) icon?.Dispose();
        }
        base.Dispose(disposing);
    }

    (int Row, int MonitorIndex, int AreaIndex)? HitTest(Point p) => _windows.Count == 0 ? null : _layout.HitTest(p);

    void ClickCanvas(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && HitTest(e.Location) is var (row, monitorIndex, areaIndex))
            BadgeClicked?.Invoke(_windows[row], _monitors[monitorIndex],
                areaIndex == PanelLayout.Number ? null : _areas[monitorIndex][areaIndex]);
    }

    void PaintCanvas(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Background);

        using var borderPen = new Pen(Border);
        using var badgeBrush = new SolidBrush(Badge);
        using var highlightBrush = new SolidBrush(Highlight);

        if (_windows.Count == 0)
            TextRenderer.DrawText(g, "Nessuna finestra aperta", _font, _layout.RowRect(0), TextColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

        for (int row = 0; row < _windows.Count; row++)
        {
            var window = _windows[row];
            if (_icons[row] is { } icon)
                g.DrawImage(icon, _layout.IconRect(row));
            else
                g.FillRectangle(badgeBrush, _layout.IconRect(row));
            TextRenderer.DrawText(g, window.Title, _font, _layout.TitleRect(row), TextColor,
                TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            for (int i = 0; i < _monitors.Count; i++)
            {
                var rect = _layout.BadgeRect(row, i);
                bool current = _monitors[i].Number == window.MonitorNumber;
                g.FillRectangle(current ? highlightBrush : badgeBrush, rect);
                TextRenderer.DrawText(g, _monitors[i].Number.ToString(), _badgeFont, rect,
                    current ? HighlightText : BadgeText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                for (int a = 0; a < _areas[i].Count; a++)
                {
                    var area = _areas[i][a];
                    var areaRect = _layout.BadgeRect(row, i, a);
                    bool filled = Areas.Fills(window.Frame, area.Bounds);
                    g.FillRectangle(filled ? highlightBrush : badgeBrush, areaRect);
                    TextRenderer.DrawText(g, $"{_monitors[i].Number}{area.Letter}", _badgeFont, areaRect,
                        filled ? HighlightText : BadgeText,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            }
        }

        if (_layout.SeparatorY is int y)
            g.DrawLine(borderPen, 0, y, _layout.Width, y);

        // The border goes around the visible part of the canvas.
        g.DrawRectangle(borderPen, 0, -_canvas.Top, _canvas.Width - 1, ClientSize.Height - 1);
    }

    /// <summary>A copy of the icon at the given size, or null if there is no icon or it cannot be read.</summary>
    internal static Bitmap? TryToBitmap(Icon? icon, int size)
    {
        if (icon is null) return null;
        try
        {
            using var original = icon.ToBitmap();
            return new Bitmap(original, size, size);
        }
        catch (Exception)
        {
            // Deliberately broad: GDI+ reports a dead handle with unrelated exception types
            // (ArgumentException, DivideByZeroException), and an icon must never crash the panel.
            return null;
        }
    }

    sealed class Canvas : Control
    {
        public Canvas() => DoubleBuffered = true;
    }
}
