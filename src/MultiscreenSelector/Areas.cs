namespace MultiscreenSelector;

internal enum SplitMode { None, Columns, Rows, Quad }

/// <summary>One part of a split monitor: "a", "b"… and its rectangle in physical pixels.</summary>
internal sealed record Area(char Letter, Rectangle Bounds);

internal static class Areas
{
    // How far each visible edge may be from the area's for the window to count as filling it.
    const int Tolerance = 4;

    /// <summary>Equal parts of the work area, row by row. An odd pixel goes to the last part.</summary>
    public static IReadOnlyList<Area> Split(Rectangle work, SplitMode mode)
    {
        var areas = new List<Area>();
        if (mode == SplitMode.None) return areas;
        int columns = mode is SplitMode.Columns or SplitMode.Quad ? 2 : 1;
        int rows = mode is SplitMode.Rows or SplitMode.Quad ? 2 : 1;

        for (int row = 0; row < rows; row++)
            for (int column = 0; column < columns; column++)
            {
                int left = work.X + column * (work.Width / columns);
                int top = work.Y + row * (work.Height / rows);
                int right = column == columns - 1 ? work.Right : left + work.Width / columns;
                int bottom = row == rows - 1 ? work.Bottom : top + work.Height / rows;
                areas.Add(new Area((char)('a' + areas.Count), Rectangle.FromLTRB(left, top, right, bottom)));
            }
        return areas;
    }

    /// <summary>
    /// The window rectangle whose visible frame coincides with the area: windows have invisible
    /// resize borders, the difference between <paramref name="window"/> and <paramref name="frame"/>.
    /// </summary>
    public static Rectangle WithBorders(Rectangle area, Rectangle window, Rectangle frame) =>
        Rectangle.FromLTRB(
            area.Left - (frame.Left - window.Left),
            area.Top - (frame.Top - window.Top),
            area.Right + (window.Right - frame.Right),
            area.Bottom + (window.Bottom - frame.Bottom));

    public static bool Fills(Rectangle frame, Rectangle area) =>
        Math.Abs(frame.Left - area.Left) <= Tolerance && Math.Abs(frame.Top - area.Top) <= Tolerance &&
        Math.Abs(frame.Right - area.Right) <= Tolerance && Math.Abs(frame.Bottom - area.Bottom) <= Tolerance;
}
