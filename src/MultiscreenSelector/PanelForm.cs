using System.Runtime.InteropServices;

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
    readonly PanelLayout _layout;
    readonly Canvas _canvas = new();
    readonly Font _font;
    readonly Font _badgeFont;
    bool _closing;

    public event Action<WindowInfo, MonitorInfo>? BadgeClicked;

    public PanelForm(IReadOnlyList<WindowInfo> windows, IReadOnlyList<MonitorInfo> monitors, Rectangle workArea, float scale)
    {
        _windows = windows;
        _monitors = monitors;
        // With no windows there is still one row, for the message.
        _layout = new PanelLayout(monitors.Count, Math.Max(windows.Count, 1), windows.Count(w => w.IsMinimized), scale);
        // 9 pt = 12 px at scale 1. In pixels, so that it follows the scale of the target monitor.
        _font = new Font("Segoe UI", 12 * scale, GraphicsUnit.Pixel);
        _badgeFont = new Font(_font, FontStyle.Bold);

        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        KeyPreview = true;
        BackColor = Background;

        var bounds = PanelLayout.FormBounds(workArea, _layout.Width, _layout.ContentHeight, scale);
        bool scrolls = _layout.ContentHeight > bounds.Height;
        if (scrolls)
        {
            int scrollBarWidth = SystemInformation.GetVerticalScrollBarWidthForDpi((int)Math.Round(96 * scale));
            bounds = PanelLayout.FormBounds(workArea, _layout.Width + scrollBarWidth, _layout.ContentHeight, scale);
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
            _font.Dispose();
            _badgeFont.Dispose();
        }
        base.Dispose(disposing);
    }

    (int Row, int MonitorIndex)? HitTest(Point p) => _windows.Count == 0 ? null : _layout.HitTest(p);

    void ClickCanvas(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && HitTest(e.Location) is var (row, monitorIndex))
            BadgeClicked?.Invoke(_windows[row], _monitors[monitorIndex]);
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
            DrawIcon(g, window.Icon, _layout.IconRect(row), badgeBrush);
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
            }
        }

        if (_layout.SeparatorY is int y)
            g.DrawLine(borderPen, 0, y, _layout.Width, y);

        // The border goes around the visible part of the canvas.
        g.DrawRectangle(borderPen, 0, -_canvas.Top, _canvas.Width - 1, ClientSize.Height - 1);
    }

    static void DrawIcon(Graphics g, Icon? icon, Rectangle rect, Brush placeholder)
    {
        if (icon is not null)
        {
            try
            {
                g.DrawIcon(icon, rect);
                return;
            }
            catch (Exception e) when (e is ArgumentException or ExternalException)
            {
                // The application that owns the icon has closed: fall through to the placeholder.
            }
        }
        g.FillRectangle(placeholder, rect);
    }

    sealed class Canvas : Control
    {
        public Canvas() => DoubleBuffered = true;
    }
}
