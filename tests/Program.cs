using Appearance = PocketPane.Appearance;
using PocketPane;
using PocketPane.Input;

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
var portrait = Viewport.Fit(640, 640, 393, 852);
Check(portrait.Normalize(0, 0) == null);
Check(portrait.Normalize(320, 320) == (.5, .5));
Check(Viewport.Fit(640, 640, 852, 393).Normalize(320, 0) == null);
Check(HidReports.Pointer(1, 0, true).SequenceEqual(new byte[] { 1, 255, 127, 0, 0 }));
Check(PhysicalKeys.Usage(16, false) == 20 && PhysicalKeys.Usage(26, false) == 47);
Check(PhysicalKeys.Usage(39, false) == 51 && PhysicalKeys.Usage(40, false) == 52);
Check(PhysicalKeys.Usage(51, false) == 54 && PhysicalKeys.Usage(52, false) == 55);
// This console test has no WinForms message pump.
SynchronizationContext.SetSynchronizationContext(null);
var transport = new TestTransport();
var controller = new InputController(transport) { Enabled = true };
await controller.KeyAsync(20, 2);
await controller.ScrollAsync(-1);
await controller.HomeAsync();
Check(transport.Packets[0].Equals((1, "0200140000000000")));
Check(transport.Packets[1].Equals((1, "0000000000000000")));
Check(transport.Packets[2].Equals((2, "000000FF")));
Check(transport.Packets[3].Equals((4, "04")) && transport.Packets[4].Equals((4, "00")));
await controller.PointerAsync(.5, .5, true);
await controller.PointerAsync(.51, .5, false);
Check(transport.Packets[5].Equals((3, "0000400040")));
Check(transport.Packets[6].Equals((3, "0100400040")));
Check(transport.Packets[7].Equals((2, "00030000")));
Check(transport.Packets.Last().Item1 == 3 && transport.Packets.Last().Item2.StartsWith("00"));
var pending = controller.PointerAsync(.1, .1, true);
await controller.StopAsync();
await pending;
Check(!controller.Enabled);
Check(transport.Packets.TakeLast(4).Select(packet => packet.Item1).SequenceEqual(new[] { 3, 2, 1, 4 }));
Check(transport.Packets.TakeLast(4).All(packet => packet.Item2.StartsWith("00")));
Console.WriteLine("Coordinate mapping, scan codes, HID report order and cancellation passed.");
Console.WriteLine("Overlay timing, button bounds, theme contrast, four DPI layouts, both orientations and preference persistence passed.");
