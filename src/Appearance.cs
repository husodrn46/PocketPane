using System.Text.Json;

namespace PocketPane;

internal record Appearance(bool AutoHide = true, bool Dark = true)
{
    public static Appearance Load(string path)
    {
        try { return JsonSerializer.Deserialize<Appearance>(File.ReadAllText(path)) ?? new(); }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { return new(); }
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(this));
        File.Move(path + ".tmp", path, true);
    }
}

internal sealed class AutoHide
{
    private long? left;
    private long start;
    private double from;
    private bool show;
    public double Opacity { get; private set; }

    public void Update(long now, bool enabled, bool inside, bool interacting, bool motion)
    {
        if (!enabled || inside || interacting) left = null;
        else left ??= now;
        bool target = left == null || (show && now - left < 800);
        if (show != target)
        {
            show = target;
            start = now;
            from = Opacity;
        }
        double t = motion && enabled ? Math.Clamp((now - start) / 180d, 0, 1) : 1;
        Opacity = from + ((show ? 1 : 0) - from) * t;
    }
}

internal static class Layout
{
    public static Rectangle Fit(Rectangle window, Rectangle area, Size frame, int dpi)
    {
        double ratio = frame.Width / (double)frame.Height;
        int longest = Math.Max(window.Width, window.Height);
        double height = Math.Min(longest / Math.Max(1, ratio), Math.Min(area.Height, area.Width / ratio));
        int w = Math.Min(area.Width, Math.Max(248 * dpi / 96, (int)Math.Round(height * ratio)));
        int h = Math.Min(area.Height, Math.Max(200 * dpi / 96, (int)Math.Round(height)));
        return new Rectangle(
            Math.Clamp(window.Left + (window.Width - w) / 2, area.Left, area.Right - w),
            Math.Clamp(window.Top + (window.Height - h) / 2, area.Top, area.Bottom - h), w, h);
    }

    public static (Rectangle Top, Rectangle Bottom) Bars(Rectangle video, int dpi)
    {
        int h = (int)Math.Round(56 * dpi / 96d);
        return (new(video.Left, video.Top, video.Width, h),
                new(video.Left, video.Bottom - h, video.Width, h));
    }
}
