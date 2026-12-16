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
var path = Path.GetTempFileName();
try
{
    Check(Appearance.Load(path).AutoHide);
    new Appearance(false, false).Save(path);
    Check(Appearance.Load(path) == new Appearance(false, false));
}
finally { File.Delete(path); }
Console.WriteLine("Overlay timing, interaction, four DPI layouts, two orientations and preference persistence passed.");
