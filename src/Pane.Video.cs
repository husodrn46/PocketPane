using System.Runtime.InteropServices;

namespace PocketPane;

internal sealed partial class Pane
{
    [DllImport("user32.dll")] private static extern bool SetPropW(nint hwnd, [MarshalAs(UnmanagedType.LPWStr)] string name, nint value);
    [DllImport("user32.dll")] private static extern nint SendMessageW(nint hwnd, int msg, nint w, nint l);
    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(nint hwnd, int key, ref int value, int size);
    [DllImport("dwmapi.dll")] private static extern int DwmExtendFrameIntoClientArea(nint hwnd, ref Padding margins);

    private readonly Overlay top = new(), bottom = new();
    private readonly ContextMenuStrip menu = new();
    private readonly ToolStripMenuItem stats = new("Waiting for video") { Enabled = false };
    private AutoHide fade = new();
    private bool moving, full, muted, keyboard;
    private long tapped;
    private Rectangle saved;
    private FormWindowState prior;
    private ActionButton audio = null!, pin = null!, expand = null!, maximize = null!;

    private void SetupBars()
    {
        top.Add("Settings", Settings, 80);
        top.Add("−", () => WindowState = FormWindowState.Minimized, 40).AccessibleName = "Minimize";
        maximize = top.Add("□", MaximizeRestore, 40);
        maximize.AccessibleName = "Maximize or restore";
        top.Add("×", Close, 40).AccessibleName = "Close";
        top.Caption.DoubleClick += (_, _) => MaximizeRestore();
        top.Caption.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left || full || e.Clicks > 1) return;
            ReleaseCapture();
            SendMessageW(Handle, 0xA1, 2, 0);
        };
        pin = bottom.Add("Pin", () =>
        {
            TopMost = !TopMost;
            pin.Active = TopMost;
            pin.Invalidate();
        }, 60);
        audio = bottom.Add("Audio", () =>
        {
            if (!SetPropW(screen.Handle, "PocketPane.Mute", muted ? 0 : 1)) return;
            muted = !muted;
            audio.Text = muted ? "Unmute" : "Audio";
            audio.AccessibleName = muted ? "Unmute" : "Mute";
            audio.Active = muted;
            audio.Invalidate();
        }, 76);
        audio.AccessibleName = "Mute";
        expand = bottom.Add("Full screen", FullScreen, 104);
        bottom.Add("Disconnect", () => _ = Restart(), 108);
        ResizeBegin += (_, _) => moving = true;
        ResizeEnd += (_, _) => moving = false;
        var visual = new ToolStripMenuItem("Appearance");
        var hide = new ToolStripMenuItem("Auto-hide controls") { Checked = appearance.AutoHide };
        var dark = new ToolStripMenuItem("Dark theme") { Checked = appearance.Dark };
        hide.Click += (_, _) => Change(appearance with { AutoHide = !appearance.AutoHide });
        dark.Click += (_, _) => Change(appearance with { Dark = !appearance.Dark });
        visual.DropDownItems.AddRange(new ToolStripItem[] { hide, dark });
        menu.Items.Add(visual);
        menu.Items.Add(stats);
        menu.Opening += (_, _) =>
        {
            hide.Checked = appearance.AutoHide;
            dark.Checked = appearance.Dark;
            stats.Visible = state == "live";
        };
    }

    private void Change(Appearance next)
    {
        try { next.Save(preferences); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, "Could not save appearance settings.", Text);
            return;
        }
        appearance = next;
        ApplyTheme();
    }

    private void Settings()
    {
        var anchor = state == "live" ? top.Actions[0] : settings;
        menu.Show(anchor, new Point(0, anchor.Height));
    }

    private Size frame;
    private Rectangle waitingBounds;
    private void FitVideo()
    {
        if (frame.IsEmpty || full || moving || WindowState != FormWindowState.Normal) return;
        Bounds = PocketPane.Layout.Fit(Bounds, Screen.FromControl(this).WorkingArea, frame, DeviceDpi);
    }

    private void EnterVideo()
    {
        waitingBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        fade = new();
        foreach (var control in new Control[] { mark, title, detail, note, settings, action, pairing })
            control.Visible = false;
        Arrange();
        top.Caption.Text = device;
        detail.Text = "";
        screen.BringToFront();
        screen.Visible = true;
        FormBorderStyle = FormBorderStyle.None;
        int round = 2;
        DwmSetWindowAttribute(Handle, 33, ref round, 4);
        var margins = new Padding(1);
        DwmExtendFrameIntoClientArea(Handle, ref margins);
        FitVideo();
        UpdateBars(Environment.TickCount64);
    }

    private void LeaveVideo()
    {
        _ = PauseAsync();
        top.Hide();
        bottom.Hide();
        menu.Close();
        keyboard = false;
        if (full) FullScreen();
        var margins = new Padding(0);
        DwmExtendFrameIntoClientArea(Handle, ref margins);
        FormBorderStyle = FormBorderStyle.Sizable;
        screen.Visible = false;
        screen.AccessibleDescription = null;
        frame = Size.Empty;
        foreach (var control in new Control[] { mark, title, detail, note, settings, pairing })
            control.Visible = true;
        if (WindowState == FormWindowState.Normal)
            Bounds = new Rectangle(Location, waitingBounds.Size);
        Arrange();
    }

    private void MaximizeRestore()
    {
        if (full) FullScreen();
        else WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
    }

    private void FullScreen()
    {
        if (!full)
        {
            saved = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            prior = WindowState;
            var display = Screen.FromControl(this).Bounds;
            WindowState = FormWindowState.Normal;
            Bounds = display;
        }
        else
        {
            Bounds = saved;
            WindowState = prior;
        }
        full = !full;
        expand.Text = full ? "Exit full" : "Full screen";
        expand.AccessibleName = expand.Text;
    }

    private void UpdateBars(long now)
    {
        bool inside = Bounds.Contains(Cursor.Position);
        bool interacting = moving || menu.Visible || keyboard || now < tapped || (inside && MouseButtons != MouseButtons.None);
        fade.Update(now, appearance.AutoHide, inside, interacting, SystemInformation.IsMenuAnimationEnabled && !SystemInformation.HighContrast);
        var (upper, lower) = PocketPane.Layout.Bars(RectangleToScreen(ClientRectangle), DeviceDpi);
        double opacity = keyboard ? 1 : fade.Opacity;
        top.Present(this, upper, opacity);
        bottom.Present(this, lower, opacity);
        if (!top.Visible) return;
        top.Arrange(DeviceDpi, false);
        bottom.Arrange(DeviceDpi, true);
        string symbol = WindowState == FormWindowState.Maximized ? "❐" : "□";
        if (maximize.Text != symbol) maximize.Text = symbol;
    }

    public bool PreFilterMessage(ref Message m)
    {
        if (state != "live" || menu.Visible) return false;
        if (m.Msg is 0x201 or 0x246 or 0xA1)
        {
            keyboard = false;
            tapped = Environment.TickCount64 + 1000;
        }
        if (m.Msg == 0x101 && (Keys)m.WParam == Keys.Tab) return true;
        if (m.Msg != 0x100) return false;
        if (InputKey(m)) return true;
        switch ((Keys)m.WParam)
        {
            case Keys.F11: FullScreen(); return true;
            case Keys.Escape:
                if (full) FullScreen();
                keyboard = false;
                Activate();
                return true;
            case Keys.Tab:
                if (dragging) _ = PauseAsync();
                keyboard = true;
                UpdateBars(Environment.TickCount64);
                var controls = top.Actions.Concat(bottom.Actions).ToList();
                int index = controls.FindIndex(b => b.Focused);
                bool reverse = ModifierKeys.HasFlag(Keys.Shift);
                index = index < 0 ? (reverse ? controls.Count - 1 : 0) :
                    (index + (reverse ? -1 : 1) + controls.Count) % controls.Count;
                controls[index].FindForm()!.Activate();
                controls[index].Focus();
                return true;
        }
        return false;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x84 && state == "live" && !full && WindowState == FormWindowState.Normal)
        {
            var p = PointToClient(Cursor.Position);
            int edge = Px(6);
            int x = p.X < edge ? 0 : p.X >= ClientSize.Width - edge ? 2 : 1;
            int y = p.Y < edge ? 0 : p.Y >= ClientSize.Height - edge ? 2 : 1;
            int hit = y == 0 ? (x == 0 ? 13 : x == 1 ? 12 : 14) :
                y == 2 ? (x == 0 ? 16 : x == 1 ? 15 : 17) : (x == 0 ? 10 : x == 1 ? 1 : 11);
            m.Result = hit;
            return;
        }
        base.WndProc(ref m);
    }
}
