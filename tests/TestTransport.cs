using PocketPane.Input;

// Protocol fixture only. No hardware or Bluetooth is used in this test.
internal sealed class TestTransport : IHidTransport
{
    public readonly List<(int, string)> Packets = [];
    public bool IsSubscribed(byte reportId) => reportId is >= 1 and <= 4;
    public Task SendAsync(byte reportId, byte[] payload)
    {
        Packets.Add((reportId, Convert.ToHexString(payload)));
        return Task.CompletedTask;
    }
}
