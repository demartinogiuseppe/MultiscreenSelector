namespace MultiscreenSelector;

internal static class Placement
{
    public static Rectangle Compute(Rectangle window, Rectangle sourceWork, int sourceDpi, Rectangle targetWork, int targetDpi)
    {
        double scale = targetDpi / (double)sourceDpi;
        var (x, width) = ComputeAxis(window.X, window.Width, sourceWork.X, sourceWork.Width, targetWork.X, targetWork.Width, scale);
        var (y, height) = ComputeAxis(window.Y, window.Height, sourceWork.Y, sourceWork.Height, targetWork.Y, targetWork.Height, scale);
        return new Rectangle(x, y, width, height);
    }

    static (int Position, int Size) ComputeAxis(int position, int size, int sourceStart, int sourceLength, int targetStart, int targetLength, double scale)
    {
        int newSize = Math.Min(Round(size * scale), targetLength);
        int freeSource = sourceLength - size;
        double fraction = freeSource <= 0 ? 0 : Math.Clamp((position - sourceStart) / (double)freeSource, 0, 1);
        return (targetStart + Round(fraction * (targetLength - newSize)), newSize);
    }

    static int Round(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
}
