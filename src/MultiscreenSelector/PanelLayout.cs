namespace MultiscreenSelector;

/// <summary>
/// Geometry of the panel, in physical pixels. The first <c>minimizedCount</c> rows are the minimized windows.
/// Each monitor has a badge for its number followed by one per area; the area index -1 is the number.
/// </summary>
internal sealed class PanelLayout
{
    public const int Number = -1;

    readonly int _rowCount;
    readonly int _minimizedCount;
    readonly int _margin;
    readonly int _rowHeight;
    readonly int _iconSize;
    readonly int _badgeSize;
    readonly int _separatorHeight;
    readonly int _titleGap;
    readonly bool _hasSeparator;
    readonly List<(int Monitor, int Area, int X, int Width)> _badges = [];

    public PanelLayout(IReadOnlyList<int> areaCounts, int rowCount, int minimizedCount, float scale)
    {
        _rowCount = rowCount;
        _minimizedCount = minimizedCount;
        _margin = Scaled(8, scale);
        _rowHeight = Scaled(28, scale);
        _iconSize = Scaled(16, scale);
        _badgeSize = Scaled(20, scale);
        _separatorHeight = Scaled(9, scale);
        _titleGap = Scaled(8, scale);
        _hasSeparator = minimizedCount > 0 && minimizedCount < rowCount;

        int spacing = Scaled(4, scale);
        // Wider than a number: the label is "1a".
        int areaWidth = Scaled(26, scale);
        // With areas, the monitors are set apart so that each number reads with its own areas.
        int monitorSpacing = areaCounts.Any(count => count > 0) ? Scaled(12, scale) : spacing;

        int x = 0;
        for (int monitor = 0; monitor < areaCounts.Count; monitor++)
        {
            if (monitor > 0) x += monitorSpacing;
            _badges.Add((monitor, Number, x, _badgeSize));
            x += _badgeSize;
            for (int area = 0; area < areaCounts[monitor]; area++)
            {
                x += spacing;
                _badges.Add((monitor, area, x, areaWidth));
                x += areaWidth;
            }
        }

        // Grows with the badges, so that the title always keeps a readable width.
        Width = Math.Max(Scaled(360, scale), 2 * _margin + _iconSize + 2 * _titleGap + Scaled(200, scale) + x);
        int left = Width - _margin - x;
        for (int i = 0; i < _badges.Count; i++)
            _badges[i] = _badges[i] with { X = _badges[i].X + left };
    }

    public int Width { get; }

    public int ContentHeight => 2 * _margin + _rowCount * _rowHeight + (_hasSeparator ? _separatorHeight : 0);

    public int? SeparatorY => _hasSeparator ? _margin + _minimizedCount * _rowHeight + _separatorHeight / 2 : null;

    public Rectangle RowRect(int row)
    {
        int y = _margin + row * _rowHeight + (_hasSeparator && row >= _minimizedCount ? _separatorHeight : 0);
        return new Rectangle(0, y, Width, _rowHeight);
    }

    public Rectangle IconRect(int row) =>
        new(_margin, RowRect(row).Y + (_rowHeight - _iconSize) / 2, _iconSize, _iconSize);

    public Rectangle TitleRect(int row)
    {
        int left = IconRect(row).Right + _titleGap;
        int right = _badges[0].X - _titleGap;
        return new Rectangle(left, RowRect(row).Y, right - left, _rowHeight);
    }

    public Rectangle BadgeRect(int row, int monitorIndex, int areaIndex = Number)
    {
        var badge = _badges.First(b => b.Monitor == monitorIndex && b.Area == areaIndex);
        return BadgeAt(row, badge.X, badge.Width);
    }

    public (int Row, int MonitorIndex, int AreaIndex)? HitTest(Point p)
    {
        for (int row = 0; row < _rowCount; row++)
            foreach (var badge in _badges)
                if (BadgeAt(row, badge.X, badge.Width).Contains(p))
                    return (row, badge.Monitor, badge.Area);
        return null;
    }

    /// <summary>
    /// Bottom-right corner of the work area, no taller than the work area allows. With an anchor,
    /// centred on it and just above it instead, as far as the work area allows.
    /// </summary>
    public static Rectangle FormBounds(Rectangle workArea, int width, int contentHeight, float scale, Point? anchor = null)
    {
        int margin = Scaled(8, scale);
        int height = Math.Min(contentHeight, workArea.Height - 2 * margin);
        int x = workArea.Right - margin - width;
        int y = workArea.Bottom - margin - height;
        if (anchor is { } a)
        {
            x = Math.Max(workArea.X + margin, Math.Min(a.X - width / 2, x));
            y = Math.Max(workArea.Y + margin, Math.Min(a.Y - margin - height, y));
        }
        return new Rectangle(x, y, width, height);
    }

    Rectangle BadgeAt(int row, int x, int width) =>
        new(x, RowRect(row).Y + (_rowHeight - _badgeSize) / 2, width, _badgeSize);

    static int Scaled(int value, float scale) => (int)Math.Round(value * scale, MidpointRounding.AwayFromZero);
}
