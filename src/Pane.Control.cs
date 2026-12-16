using PocketPane.Input;

namespace PocketPane;

internal sealed partial class Pane
{
    private readonly ToolStripMenuItem pairingButton = new("Start pairing");
    private readonly ToolStripMenuItem enableInput = new("Enable control");
    private readonly ToolStripMenuItem deviceStatus = new("Off") { Enabled = false };
    private BleHid? hid;
    private InputController? input;
    private bool dragging, switching;
    private int generation;
    private Task release = Task.CompletedTask;
    private bool CanSend => !closing && state == "live" && ActiveForm == this &&
        !menu.Visible && !keyboard && input?.Enabled == true;

    private void SetupControl()
    {
        var section = new ToolStripMenuItem("Device Control");
        section.DropDownItems.Add(deviceStatus);
        section.DropDownItems.Add("Check Bluetooth", null, async (_, _) =>
        {
            try { MessageBox.Show(this, await Compatibility.CheckAsync(), "Bluetooth compatibility"); }
            catch (Exception e) { ShowControlError(e); }
        });
        section.DropDownItems.Add("Pairing steps", null, (_, _) => Instructions());
        section.DropDownItems.Add(pairingButton);
        section.DropDownItems.Add(enableInput);
        section.DropDownItems.Add("Home  •  Ctrl+Home", null, (_, _) => BeginInvoke(() =>
        {
            Activate();
            keyboard = false;
            Forward(c => c.HomeAsync());
        }));
        section.DropDownItems.Add("Keyboard layout", null, (_, _) =>
            MessageBox.Show(this, "Match your iPhone hardware keyboard layout to Windows (US or Turkish Q). " +
                "Letters and punctuation use physical keys. Modified shortcuts stay on Windows. Press Esc to pause.", "Keyboard"));
        menu.Items.Add(section);
        menu.Opening += (_, _) => UpdateControl();
        pairingButton.Click += async (_, _) => await PairingAsync();
        enableInput.Click += async (_, _) =>
        {
            if (input?.Enabled == true) { await PauseAsync(); return; }
            await release;
            try
            {
                if (state != "live" || hid?.SinglePeer() is not string peer || input == null) return;
                if (MessageBox.Show(this, "Send mouse and keyboard input to the single subscribed Bluetooth device? " +
                    "Verify it is your iPhone. AirPlay and Bluetooth are paired separately.", "Enable device control",
                    MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK) return;
                if (state != "live" || hid?.SinglePeer() != peer || input == null) return;
                hid.Target = peer;
                Activate();
                keyboard = false;
                input.Enabled = true;
                UpdateControl();
            }
            catch (Exception e) { ShowControlError(e); }
        };
        void CheckFocus(object? sender, EventArgs e)
        {
            if (!closing && IsHandleCreated) BeginInvoke(() =>
            {
                if (!closing && ActiveForm != this && ActiveForm != top && ActiveForm != bottom && !menu.Visible)
                    _ = PauseAsync();
            });
        }
        Deactivate += CheckFocus;
        top.Deactivate += CheckFocus;
        bottom.Deactivate += CheckFocus;
        menu.Closed += (_, _) => CheckFocus(null, EventArgs.Empty);
        MouseDown += (_, e) =>
        {
            if (!CanSend || e.Button != MouseButtons.Left || Map(e.Location) is not { } point) return;
            Capture = dragging = true;
            input!.Landscape = frame.Width > frame.Height;
            Forward(c => c.PointerAsync(point.X, point.Y, true));
        };
        MouseMove += (_, e) =>
        {
            if (dragging && CanSend && Map(e.Location) is { } point) QueueMove(point);
        };
        MouseUp += (_, e) =>
        {
            if (!dragging || e.Button != MouseButtons.Left) return;
            dragging = Capture = false;
            if (!CanSend || Map(e.Location) is not { } point) { _ = PauseAsync(); return; }
            Forward(c => c.PointerAsync(point.X, point.Y, false));
        };
        MouseCaptureChanged += (_, _) => { if (dragging && !Capture && MouseButtons != MouseButtons.None) _ = PauseAsync(); };
        MouseWheel += (_, e) => Forward(c => c.ScrollAsync(Math.Sign(e.Delta)));
    }

    private (double X, double Y)? Map(Point p) => frame.IsEmpty || ClientSize.Width <= 0 || ClientSize.Height <= 0
        ? null : Viewport.Fit(ClientSize.Width, ClientSize.Height, frame.Width, frame.Height).Normalize(p.X, p.Y);

    private bool moveBusy;
    private (double X, double Y)? pending;
    private async void QueueMove((double X, double Y) point)
    {
        pending = point;
        if (moveBusy) return;
        moveBusy = true;
        try
        {
            while (CanSend && dragging && pending is { } next)
            {
                pending = null;
                await input!.PointerAsync(next.X, next.Y, true);
            }
        }
        catch (Exception) { _ = PauseAsync(); }
        finally { moveBusy = false; }
    }

    private bool InputKey(Message m)
    {
        if (!CanSend) return false;
        if ((Keys)m.WParam == Keys.Escape) { _ = PauseAsync(); return true; }
        if ((Keys)m.WParam == Keys.Home && ModifierKeys == Keys.Control) { Forward(c => c.HomeAsync()); return true; }
        if ((ModifierKeys & (Keys.Control | Keys.Alt)) != 0) return false;
        int scan = (int)((m.LParam.ToInt64() >> 16) & 255);
        byte key = PhysicalKeys.Usage(scan, (m.LParam.ToInt64() & 0x1000000) != 0);
        if (key == 0) return false;
        byte modifier = ModifierKeys.HasFlag(Keys.Shift) ? (byte)2 : (byte)0;
        Forward(c => c.KeyAsync(key, modifier));
        return true;
    }

    private async void Forward(Func<InputController, Task> action)
    {
        if (!CanSend) return;
        int current = generation;
        try { await action(input!); }
        catch (Exception) { if (current == generation) _ = PauseAsync(); }
    }

    private void Instructions() => MessageBox.Show(this,
        $"1. Choose Start pairing. On iPhone open Settings → Bluetooth and select {Environment.MachineName}. Confirm both prompts.\n\n" +
        "2. Turn on Settings → Accessibility → Touch → AssistiveTouch. Connect Screen Mirroring to PocketPane.\n\n" +
        "3. Wait for 4/4 channels, choose Enable control, then click or drag in the video. Ctrl+Home sends Home. Esc pauses.",
        "Device Control");

    private void ShowControlError(Exception e)
    {
        if (!closing) MessageBox.Show(this, e is InvalidOperationException ? e.Message :
            "Bluetooth is unavailable. Check the Windows radio and pairing.", "Device Control");
    }

    private void UpdateControl()
    {
        if (closing) return;
        try
        {
            string? peer = hid?.SinglePeer();
            if (input?.Enabled == true && (peer == null || peer != hid?.Target)) _ = PauseAsync();
            enableInput.Enabled = !switching && state == "live" && peer != null;
            enableInput.Checked = input?.Enabled == true;
            deviceStatus.Text = hid == null ? "Off" : !hid.Advertising && peer == null ? "Bluetooth advertising stopped" :
                hid.Channels == 0 ? "0/4  •  Waiting for iPhone HID subscriptions" :
                peer == null ? $"{hid.Channels}/4  •  Waiting for one device" :
                enableInput.Checked ? "4/4  •  Control on" : "4/4  •  Ready to enable";
            pairingButton.Text = hid == null ? "Start pairing" : "Stop Bluetooth";
            pairingButton.Enabled = !switching;
        }
        catch (Exception) { if (input?.Enabled == true) _ = PauseAsync(); deviceStatus.Text = "Bluetooth unavailable"; }
    }

    private async Task PairingAsync()
    {
        if (switching) return;
        switching = true;
        try
        {
            if (hid != null) { await StopBluetooth(); return; }
            var server = new BleHid { IsFocused = () => CanSend };
            hid = server;
            server.Changed += () =>
            {
                try { if (IsHandleCreated && !closing) BeginInvoke(UpdateControl); }
                catch (InvalidOperationException) { }
            };
            await server.StartAsync();
            if (closing || hid != server) { server.Dispose(); return; }
            input = new InputController(server);
            UpdateControl();
        }
        catch (Exception e) { await StopBluetooth(); ShowControlError(e); }
        finally { switching = false; UpdateControl(); }
    }

    private Task PauseAsync()
    {
        if (input?.Enabled != true) return release;
        generation++;
        dragging = false;
        Capture = false;
        pending = null;
        release = input.StopAsync();
        enableInput.Checked = false;
        return release;
    }

    private async Task StopBluetooth()
    {
        await PauseAsync();
        hid?.Dispose();
        hid = null;
        input = null;
    }
}
