namespace MultiscreenSelector;

/// <summary>Geometry of the panel, in physical pixels. The first <c>minimizedCount</c> rows are the minimized windows.</summary>
internal sealed class PanelLayout(int monitorCount, int rowCount, int minimizedCount, float scale)
{
    readonly int _margin = Scaled(8, scale);
    readonly int _rowHeight = Scaled(28, scale);
    readonly int _iconSize = Scaled(16, scale);
    readonly int _badgeSize = Scaled(20, scale);
    readonly int _badgeSpacing = Scaled(4, scale);
    readonly int _separatorHeight = Scaled(9, scale);
    readonly int _titleGap = Scaled(8, scale);

    readonly bool _hasSeparator = minimizedCount > 0 && minimizedCount < rowCount;

    public int Width { get; } = Scaled(360, scale);

    public int ContentHeight => 2 * _margin + rowCount * _rowHeight + (_hasSeparator ? _separatorHeight : 0);

    public int? SeparatorY => _hasSeparator ? _margin + minimizedCount * _rowHeight + _separatorHeight / 2 : null;

    public Rectangle RowRect(int row)
    {
        int y = _margin + row * _rowHeight + (_hasSeparator && row >= minimizedCount ? _separatorHeight : 0);
        return new Rectangle(0, y, Width, _rowHeight);
    }

    public Rectangle IconRect(int row) =>
        new(_margin, RowRect(row).Y + (_rowHeight - _iconSize) / 2, _iconSize, _iconSize);

    public Rectangle TitleRect(int row)
    {
        int left = IconRect(row).Right + _titleGap;
        int right = BadgeRect(row, 0).Left - _titleGap;
        return new Rectangle(left, RowRect(row).Y, right - left, _rowHeight);
    }

    public Rectangle BadgeRect(int row, int monitorIndex)
    {
        int right = Width - _margin - (monitorCount - 1 - monitorIndex) * (_badgeSize + _badgeSpacing);
        return new Rectangle(right - _badgeSize, RowRect(row).Y + (_rowHeight - _badgeSize) / 2, _badgeSize, _badgeSize);
    }

    public (int Row, int MonitorIndex)? HitTest(Point p)
    {
        for (int row = 0; row < rowCount; row++)
            for (int monitor = 0; monitor < monitorCount; monitor++)
                if (BadgeRect(row, monitor).Contains(p))
                    return (row, monitor);
        return null;
    }

    /// <summary>Bottom-right corner of the work area, no taller than the work area allows.</summary>
    public static Rectangle FormBounds(Rectangle workArea, int width, int contentHeight, float scale)
    {
        int margin = Scaled(8, scale);
        int height = Math.Min(contentHeight, workArea.Height - 2 * margin);
        return new Rectangle(workArea.Right - margin - width, workArea.Bottom - margin - height, width, height);
    }

    static int Scaled(int value, float scale) => (int)Math.Round(value * scale, MidpointRounding.AwayFromZero);
}
