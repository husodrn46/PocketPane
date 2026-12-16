// Adapted from OpeniPhone (MIT). See licenses/ and THIRD-PARTY.md.
namespace PocketPane.Input;

public readonly record struct Viewport(double X, double Y, double Width, double Height)
{
    public static Viewport Fit(double containerWidth, double containerHeight, double sourceWidth, double sourceHeight)
    {
        if (containerWidth <= 0 || containerHeight <= 0 || sourceWidth <= 0 || sourceHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(sourceWidth));
        double scale = Math.Min(containerWidth / sourceWidth, containerHeight / sourceHeight);
        double w = sourceWidth * scale, h = sourceHeight * scale;
        return new((containerWidth - w) / 2, (containerHeight - h) / 2, w, h);
    }

    public (double X, double Y)? Normalize(double x, double y)
    {
        if (Width <= 0 || Height <= 0 || x < X || x > X + Width || y < Y || y > Y + Height) return null;
        return (Math.Clamp((x - X) / Width, 0, 1), Math.Clamp((y - Y) / Height, 0, 1));
    }
}
