// Adapted from OpeniPhone (MIT). See licenses/ and THIRD-PARTY.md.
namespace PocketPane.Input;

public static class HidReports
{
    public static byte[] Pointer(double x, double y, bool down)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y)) throw new ArgumentOutOfRangeException(nameof(x));
        ushort hx = (ushort)Math.Round(Math.Clamp(x, 0, 1) * 32767);
        ushort hy = (ushort)Math.Round(Math.Clamp(y, 0, 1) * 32767);
        return [(byte)(down ? 1 : 0), (byte)(hx & 255), (byte)(hx >> 8), (byte)(hy & 255), (byte)(hy >> 8)];
    }
    public static byte[] Mouse(int dx, int dy, int wheel = 0, bool down = false) =>
        [(byte)(down ? 1 : 0), unchecked((byte)(sbyte)Math.Clamp(dx, -127, 127)),
         unchecked((byte)(sbyte)Math.Clamp(dy, -127, 127)), unchecked((byte)(sbyte)Math.Clamp(wheel, -127, 127))];

    public static byte[] Key(byte key, byte modifiers = 0) => [modifiers, 0, key, 0, 0, 0, 0, 0];
    public static byte[] ReleaseKey() => new byte[8];

}

public interface IHidTransport
{
    bool IsSubscribed(byte reportId);
    Task SendAsync(byte reportId, byte[] payload);
}

public sealed class InputController(IHidTransport transport)
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private double lastX = .5, lastY = .5;
    private bool pointerDown;
    // AssistiveTouch tracking speed changes this relationship.
    public double PointsPerRelativeUnit { get; set; } = .4;
    public bool Landscape { get; set; }
    public bool Enabled { get; set; }

    private int epoch;
    private async Task Execute(Func<Task> action)
    {
        int ticket = epoch;
        if (!Enabled) throw new InvalidOperationException("Connect your iPhone and enable control first.");
        await gate.WaitAsync();
        try
        {
            if (epoch != ticket || !Enabled) throw new InvalidOperationException("Control has stopped.");
            await action();
        }
        finally { gate.Release(); }
    }
    public Task PointerAsync(double x, double y, bool down) => Execute(async () =>
    {
        HidReports.Pointer(x, y, down); // Validate coordinates before sending anything.
        x = Math.Clamp(x, 0, 1); y = Math.Clamp(y, 0, 1);
        if (down && !pointerDown)
        {
            await transport.SendAsync(3, HidReports.Pointer(x, y, false));
            await Task.Delay(200); // Let the iOS pointer settle before starting the touch.
            if (!Enabled) return;
            await transport.SendAsync(3, HidReports.Pointer(x, y, true));
            pointerDown = true;
            await Task.Delay(70); // Quick desktop clicks still need a physical BLE hold.
        }
        else if (pointerDown)
        {
            await MoveHeldPointer(x - lastX, y - lastY);
            if (!down)
            {
                await transport.SendAsync(3, HidReports.Pointer(x, y, false));
                pointerDown = false;
                await Task.Delay(30);
            }
        }
        lastX = x; lastY = y;
    });
    private async Task MoveHeldPointer(double dx, double dy)
    {
        if (PointsPerRelativeUnit is < .2 or > 30 || !double.IsFinite(PointsPerRelativeUnit))
            throw new ArgumentOutOfRangeException(nameof(PointsPerRelativeUnit));
        // The first supported physical target is iPhone 16 (393 x 852 logical points).
        int ux = (int)Math.Round(dx * (Landscape ? 852 : 393) / PointsPerRelativeUnit);
        int uy = (int)Math.Round(dy * (Landscape ? 393 : 852) / PointsPerRelativeUnit);
        int steps = (int)Math.Ceiling(Math.Max(Math.Abs(ux), Math.Abs(uy)) / 4.0);
        int sentX = 0, sentY = 0;
        for (int i = 1; i <= steps && Enabled; i++)
        {
            int targetX = (int)Math.Round((double)ux * i / steps);
            int targetY = (int)Math.Round((double)uy * i / steps);
            // Absolute moves while held terminate touches on iOS 26. Use tiny relative moves.
            await transport.SendAsync(2, HidReports.Mouse(targetX - sentX, targetY - sentY));
            sentX = targetX; sentY = targetY;
            await Task.Delay(15);
        }
    }
    public Task ScrollAsync(int delta) => Execute(() => transport.SendAsync(2, HidReports.Mouse(0, 0, delta)));
    public Task KeyAsync(byte key, byte modifiers = 0) => Execute(async () =>
    {
        try { await transport.SendAsync(1, HidReports.Key(key, modifiers)); await Task.Delay(20); }
        finally { await ReleaseReport(1, HidReports.ReleaseKey()); }
    });
    public Task HomeAsync() => Execute(async () =>
    {
        try { await transport.SendAsync(4, [4]); await Task.Delay(60); }
        finally { await ReleaseReport(4, [0]); }
    });
    public async Task StopAsync()
    {
        epoch++;
        Enabled = false;
        await gate.WaitAsync();
        try
        {
            await ReleaseReport(3, HidReports.Pointer(lastX, lastY, false));
            await ReleaseReport(2, new byte[4]);
            await ReleaseReport(1, new byte[8]);
            await ReleaseReport(4, [0]); pointerDown = false;
        }
        finally { gate.Release(); }
    }
    private async Task ReleaseReport(byte reportId, byte[] payload)
    {
        if (!transport.IsSubscribed(reportId)) return;
        try { await transport.SendAsync(reportId, payload); }
        catch (Exception) { /* Disconnects must not prevent releasing the other reports. */ }
    }
}
