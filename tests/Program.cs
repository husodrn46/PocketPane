using Appearance = PocketPane.Appearance;
using PocketPane;

static void Check(bool condition)
{
    if (!condition) throw new Exception("Acceptance check failed");
}
foreach (int dpi in new[] { 96, 120, 144, 192 })
foreach (var size in new[] { new Size(480, 860), new Size(860, 480) })
{
    var video = new Rectangle(8, 16, size.Width * dpi / 96, size.Height * dpi / 96);
    var original = video;
    var work = new Rectangle(-1920, 0, 1920, 1080);
    var fit = Layout.Fit(new Rectangle(-1800, 60, 512 * dpi / 96, 640 * dpi / 96),
        work, size, dpi);
    Check(work.Contains(fit));
    Check(Math.Abs(fit.Width - fit.Height * size.Width / (double)size.Height) <= 1);
    var rotated = Layout.Fit(fit, work, new Size(size.Height, size.Width), dpi);
    Check(work.Contains(rotated));
    Check(Math.Abs(rotated.Width - rotated.Height * size.Height / (double)size.Width) <= 1);
    var state = new AutoHide();
    void Tick(long now, bool inside, double expected, bool busy = false, bool motion = true)
    {
        state.Update(now, true, inside, busy, motion);
        Check(state.Opacity == expected);
        var (top, bottom) = Layout.Bars(video, dpi);
        Check(video == original && video.Contains(top) && video.Contains(bottom) && !top.IntersectsWith(bottom));
    }
    Tick(0, false, 0);
    Tick(10, true, 0);
    Tick(100, true, .5);
    Tick(190, true, 1);
    Tick(10000, true, 1);
    Tick(11000, false, 1);
    Tick(11500, true, 1);
    Tick(12000, true, 1);
    Tick(13000, false, 1);
    Tick(13799, false, 1);
    Tick(13800, false, 1);
    Tick(13890, false, .5);
    Tick(13980, false, 0);
    Tick(14000, false, 1, true, false);
    Tick(15500, false, 1, true);
    Tick(16000, false, 1);
    Tick(16800, false, 0, false, false);
    state.Update(17000, false, false, false, true);
    Check(state.Opacity == 1);
}
foreach (var dark in new[] { true, false })
{
    Theme.Dark = dark;
    static double Luminance(Color value)
    {
        static double Linear(double c) => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        return .2126 * Linear(value.R / 255d) + .7152 * Linear(value.G / 255d) + .0722 * Linear(value.B / 255d);
    }
    foreach (var (ink, paper) in new[] { ("text", "surface"), ("text", "canvas"),
        ("error", "canvas"), ("secondary", "canvas"), ("onAccent", "accent"), ("accent", "canvas") })
    {
        double a = Luminance(Theme.ColorOf(ink)), b = Luminance(Theme.ColorOf(paper));
        Check((Math.Max(a, b) + .05) / (Math.Min(a, b) + .05) >= 4.5);
    }
}
foreach (int dpi in new[] { 96, 120, 144, 192 })
foreach (int width in new[] { 248, 295, 415, 416, 640, 1080 })
foreach (bool bottom in new[] { true, false })
{
    using var bar = new Overlay { ClientSize = new Size(width * dpi / 96, 56 * dpi / 96) };
    bar.Caption.Text = new string('X', 240);
    var items = bottom ? new[] { ("Pin", 60), ("Audio", 76), ("Full screen", 104), ("Disconnect", 108) }
                       : new[] { ("Settings", 80), ("−", 40), ("□", 40), ("×", 40) };
    foreach (var (text, units) in items) bar.Add(text, () => { }, units);
    bar.Actions[0].Active = true;
    bar.Arrange(dpi, bottom);
    Check(bar.Caption.AutoEllipsis && bar.Caption.Right <= bar.Actions[0].Left);
    for (int i = 0; i < bar.Actions.Count; i++)
    {
        var button = bar.Actions[i];
        Check(bar.ClientRectangle.Contains(button.Bounds));
        Check(button.Height == 40 * dpi / 96 && button.Width >= button.Height);
        if (i > 0) Check(button.Left >= bar.Actions[i - 1].Right + 8 * dpi / 96);
        if (width < 416) Check(button.Symbol != null);
    }
}
var path = Path.GetTempFileName();
try
{
    Check(Appearance.Load(path).AutoHide);
    new Appearance(false, false).Save(path);
    Check(Appearance.Load(path) == new Appearance(false, false));
}
finally { File.Delete(path); }
Console.WriteLine("Overlay timing, button bounds, theme contrast, four DPI layouts, both orientations and preference persistence passed.");
