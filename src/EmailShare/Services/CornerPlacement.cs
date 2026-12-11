using EmailShare.Models;

namespace EmailShare.Services;

public readonly record struct PixelRect(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;

    public int Bottom => Y + Height;
}

public static class CornerPlacement
{
    public const int ButtonDip = 112;

    public const int MarginDip = 16;

    public static PixelRect Place(PixelRect workArea, ScreenCorner corner, int buttonSize, int margin)
    {
        if (workArea.Width <= 0 || workArea.Height <= 0)
            throw new ArgumentOutOfRangeException(nameof(workArea));
        if (buttonSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(buttonSize));
        if (margin < 0)
            throw new ArgumentOutOfRangeException(nameof(margin));

        var preferredX = corner is ScreenCorner.TopLeft or ScreenCorner.BottomLeft
            ? workArea.X + margin
            : workArea.X + workArea.Width - margin - buttonSize;
        var preferredY = corner is ScreenCorner.TopLeft or ScreenCorner.TopRight
            ? workArea.Y + margin
            : workArea.Y + workArea.Height - margin - buttonSize;

        var minX = workArea.X;
        var minY = workArea.Y;
        var maxX = workArea.X + Math.Max(0, workArea.Width - buttonSize);
        var maxY = workArea.Y + Math.Max(0, workArea.Height - buttonSize);

        return new PixelRect(
            Math.Clamp(preferredX, minX, maxX),
            Math.Clamp(preferredY, minY, maxY),
            buttonSize,
            buttonSize);
    }
}
