using System.Runtime.InteropServices;
using System.Text;

namespace PocketPane;

internal sealed partial class Pane : Form, IMessageFilter
{
    private static readonly string preferences = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PocketPane", "appearance.json");
    private Appearance appearance = Appearance.Load(preferences);
    private readonly Panel screen = new() { AccessibleName = "Mirrored video", BackColor = Color.Black, Enabled = false, Visible = false, Dock = DockStyle.Fill };
    private readonly PictureBox mark = new() { SizeMode = PictureBoxSizeMode.Zoom, Image = Image.FromStream(Theme.Asset("Mark")) };
    private readonly Label pairing = LabelFor(20, true);
    private readonly Label title = LabelFor(28, true), detail = LabelFor(14), note = LabelFor(12);
    private readonly ActionButton settings, action;
    private readonly Receiver receiver;
    private readonly Font pinFont = Theme.Face(28, true);
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 15 };
    private string state = "starting", device = "iPhone", metrics = "";
    private long since, opened, sample, lastCount, frames, first, startupMs;
    private int sessions;
    private bool closing, restarting;

    private static Label LabelFor(int size, bool bold = false) => new()
    {
        Font = Theme.Face(size, bold), TextAlign = ContentAlignment.MiddleCenter, UseMnemonic = false
    };

    public Pane()
    {
        Text = "PocketPane";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        Font = Theme.Face(14);
        DoubleBuffered = true;
        settings = new("Settings", Settings);
        action = new("Retry", () => _ = Restart()) { Active = true };
        Controls.AddRange([mark, title, detail, note, pairing, settings, action, screen]);
        receiver = new(this);
        receiver.Message += Receive;
        SetupBars();
        SetupControl();
        Resize += (_, _) => Arrange();
        DpiChanged += (_, _) => BeginInvoke(Arrange);
        Shown += (_, _) =>
        {
            ClientSize = new(Px(512), Px(640));
            CenterToScreen();
            ApplyTheme();
            Application.AddMessageFilter(this);
            timer.Tick += (_, _) => Tick();
            timer.Start();
            _ = Restart();
        };
        FormClosing += async (_, e) =>
        {
            if (!closing && hid != null)
            {
                e.Cancel = true;
                closing = true;
                await StopBluetooth();
                BeginInvoke(Close);
                return;
            }
            closing = true;
            Application.RemoveMessageFilter(this);
            timer.Dispose();
            pinFont.Dispose();
            receiver.Dispose();
            top.Dispose();
            bottom.Dispose();
            menu.Dispose();
        };
    }

    private int Px(int value) => LogicalToDeviceUnits(value);
    private void Arrange()
    {
        MinimumSize = state == "live" ? new(Px(248), Px(200)) : new(Px(432), Px(480));
        int w = ClientSize.Width, h = ClientSize.Height;
        int y = Math.Max(Px(60), (h - Px(288)) / 2);
        mark.SetBounds((w - Px(96)) / 2, y, Px(96), Px(96));
        title.SetBounds(0, y + Px(116), w, Px(44));
        detail.SetBounds(Px(16), y + Px(164), w - Px(32), Px(72));
        pairing.SetBounds(0, y + Px(224), w, Px(36));
        action.SetBounds((w - Px(120)) / 2, y + Px(264), Px(120), Px(40));
        settings.SetBounds(w - Px(112), Px(16), Px(96), Px(40));
        note.SetBounds(0, h - Px(44), w, Px(32));
    }

    private void ApplyTheme()
    {
        Theme.Dark = appearance.Dark;
        BackColor = Theme.ColorOf("canvas");
        ForeColor = Theme.ColorOf("text");
        detail.ForeColor = note.ForeColor = Theme.ColorOf("secondary");
        pairing.ForeColor = Theme.ColorOf("accent");
        title.ForeColor = Theme.ColorOf(state == "error" ? "error" : "text");
        foreach (var bar in new[] { top, bottom })
        {
            bar.BackColor = Theme.ColorOf("surface");
            bar.ForeColor = Theme.ColorOf("text");
            bar.Invalidate(true);
        }
        int dark = appearance.Dark ? 1 : 0;
        DwmSetWindowAttribute(Handle, 20, ref dark, 4);
        Invalidate(true);
    }

    private async Task Restart()
    {
        if (closing || restarting) return;
        restarting = true;
        SetState("starting");
        try
        {
            await receiver.Stop();
            if (!closing) receiver.Start(screen.Handle);
        }
        catch (Exception e) when (e is IOException or System.ComponentModel.Win32Exception or UnauthorizedAccessException)
        {
            SetState("error", "Receiver files unavailable. Run build.ps1 and retry.");
        }
        finally { restarting = false; }
    }

    private void SetState(string value, string reason = "")
    {
        bool leaving = state == "live" && value != "live";
        state = value;
        if (leaving) LeaveVideo();
        since = Environment.TickCount64;
        pairing.Text = value is "ready" or "open" or "ended" ? $"AirPlay code   {receiver.Code}" : "";
        if (value == "live")
        {
            first = sample = since;
            startupMs = since - opened;
            sessions++;
            EnterVideo();
            return;
        }
        if (state is "starting" or "ended" or "ready")
        {
            device = "iPhone";
            lastCount = frames = 0;
        }
        (title.Text, detail.Text) = value switch
        {
            "ready" => ("Ready to connect", "1.  Open Control Center on your iPhone.\n2.  Tap Screen Mirroring and select PocketPane."),
            "open" => ("Connecting…", "Enter the AirPlay code on your iPhone if prompted."),
            "pin" => ("Enter code on iPhone", reason),
            "ended" => ("Disconnected", "Ready for another session."),
            "error" => ("Receiver unavailable", reason),
            _ => ("Starting receiver…", "Preparing AirPlay on your local network.")
        };
        detail.Font = value == "pin" ? pinFont : Font;
        note.Text = "Local network only   ·   No recording";
        action.Visible = value is "error" or "open" or "pin";
        action.Text = value == "error" ? "Retry" : "Cancel";
        action.AccessibleName = action.Text;
        ApplyTheme();
    }

    private void Receive(string line)
    {
        if (closing || restarting) return;
        switch (line)
        {
            case "ready" when state is "starting" or "ended": SetState("ready"); break;
            case "open" when state != "live":
                opened = Environment.TickCount64;
                SetState("open");
                break;
            case "ended": SetState("ended"); break;
            case "exit": SetState("error", "Receiver stopped. Check GStreamer and ports 35000–35002, then retry."); break;
            default:
                if (line.Split(' ') is ["size", var width, var height] &&
                    int.TryParse(width, out int w) && int.TryParse(height, out int h) &&
                    w is > 0 and <= 16384 && h is > 0 and <= 16384)
                {
                    frame = new Size(w, h);
                    if (state == "live") FitVideo();
                }
                if (line.StartsWith("pin ") && line.Length == 8 && line[4..].All(char.IsAsciiDigit) && state != "live")
                    SetState("pin", line[4..]);
                if (line.StartsWith("name "))
                {
                    try
                    {
                        device = string.Concat(Encoding.UTF8.GetString(Convert.FromBase64String(line[5..])).Where(c => !char.IsControl(c)));
                        top.Caption.Text = device;
                    }
                    catch (FormatException) { device = "iPhone"; }
                }
                if (state is "open" or "pin" or "live" && line.StartsWith("frames ") &&
                    long.TryParse(line[7..], out long count) && count > 0)
                {
                    if (state != "live") SetState("live");
                    frames += count >= lastCount ? count - lastCount : count;
                    lastCount = count;
                }
                break;
        }
    }

    private void Tick()
    {
        long now = Environment.TickCount64;
        if (state == "ended" && now - since >= 1800) SetState("ready");
        if (state == "starting" && now - since > 30000)
        {
            _ = receiver.Stop();
            SetState("error", "Discovery timed out. Check your network and retry.");
        }
        if (state is "open" or "pin" && now - since > 90000) _ = Restart();
        if (state != "live") return;
        if (now - sample >= 1000)
        {
            metrics = $"#{sessions}   {TimeSpan.FromMilliseconds(now - first):hh\\:mm\\:ss}   {1000d * frames / (now - sample):F1} FPS   {receiver.Sample()}   First frame {startupMs} ms";
            frames = 0;
            sample = now;
            stats.Text = metrics;
            screen.AccessibleDescription = metrics;
        }
        UpdateBars(now);
    }
}
