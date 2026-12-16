using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Storage.Streams;

internal static class Program
{
    private static readonly List<GattLocalCharacteristic> reports = [];
    private static Guid Id(int id) => new($"{id:x8}-0000-1000-8000-00805f9b34fb");
    private static IBuffer Buffer(params byte[] bytes)
    {
        using var writer = new DataWriter();
        writer.WriteBytes(bytes);
        return writer.DetachBuffer();
    }

    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        var form = new Form { Text = "PocketPane • HID lab", Width = 520, Height = 220, KeyPreview = true };
        var status = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
        form.Controls.Add(status);
        form.Shown += async (_, _) =>
        {
            try
            {
                var adapter = await BluetoothAdapter.GetDefaultAsync();
                Console.WriteLine($"Peripheral support = {adapter?.IsPeripheralRoleSupported}");
                if (adapter?.IsPeripheralRoleSupported != true) { form.Close(); return; }
                var result = await GattServiceProvider.CreateAsync(Id(0x1812));
                Console.WriteLine($"HID service creation = {result.Error}");
                if (result.Error != BluetoothError.Success || !args.SequenceEqual(["--advertise"])) { form.Close(); return; }
                var provider = result.ServiceProvider;
                await Configure(provider.Service);
                form.FormClosed += (_, _) => provider.StopAdvertising();
                provider.AdvertisementStatusChanged += (_, e) =>
                    form.BeginInvoke(() => status.Text = $"{e.Status}\nPair in iOS Bluetooth settings. Keep this window focused.\nArrows send keyboard input. WASD moves the pointer.\nSpace clicks. Escape stops.");
                provider.StartAdvertising(new GattServiceProviderAdvertisingParameters { IsConnectable = true, IsDiscoverable = true });
            }
            catch (Exception e) { Console.WriteLine(e.GetType().Name); Environment.ExitCode = 1; form.Close(); }
        };
        bool sending = false;
        form.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Escape) { form.Close(); return; }
            if (sending || reports.Count != 2) return;
            byte key = e.KeyCode switch { Keys.Right => 79, Keys.Left => 80, Keys.Down => 81, Keys.Up => 82, _ => 0 };
            if (key == 0 && e.KeyCode is not (Keys.W or Keys.A or Keys.S or Keys.D or Keys.Space)) return;
            var report = reports[key != 0 ? 0 : 1];
            if (report.SubscribedClients.Count != 1) return;
            byte[] data = key != 0 ? [0, 0, key, 0, 0, 0, 0, 0] :
                [(byte)(e.KeyCode == Keys.Space ? 1 : 0),
                 (byte)(e.KeyCode == Keys.A ? 248 : e.KeyCode == Keys.D ? 8 : 0),
                 (byte)(e.KeyCode == Keys.W ? 248 : e.KeyCode == Keys.S ? 8 : 0)];
            sending = true;
            try
            {
                await report.NotifyValueAsync(Buffer(data));
                await report.NotifyValueAsync(Buffer(new byte[data.Length]));
            }
            catch (Exception ex) { status.Text = ex.GetType().Name; }
            finally { sending = false; }
        };
        Application.Run(form);
    }

    private static async Task Configure(GattLocalService service)
    {
        async Task<GattLocalCharacteristic> Add(int id, GattCharacteristicProperties flags, params byte[] value)
        {
            var options = new GattLocalCharacteristicParameters
            {
                CharacteristicProperties = flags,
                ReadProtectionLevel = GattProtectionLevel.EncryptionRequired,
                WriteProtectionLevel = GattProtectionLevel.EncryptionRequired
            };
            if (value.Length != 0) options.StaticValue = Buffer(value);
            var created = await service.CreateCharacteristicAsync(Id(id), options);
            if (created.Error != BluetoothError.Success) throw new InvalidOperationException(created.Error.ToString());
            return created.Characteristic;
        }
        const GattCharacteristicProperties read = GattCharacteristicProperties.Read;
        await Add(0x2a4a, read, 0x11, 1, 0, 2);
        var control = await Add(0x2a4c, GattCharacteristicProperties.WriteWithoutResponse);
        control.WriteRequested += async (_, args) =>
        {
            var deferral = args.GetDeferral();
            try { await args.GetRequestAsync(); }
            finally { deferral.Complete(); }
        };
        // Report 1 is a keyboard. Report 2 has three buttons and relative X/Y.
        await Add(0x2a4b, read,
            5,1,9,6,0xa1,1,0x85,1,5,7,0x19,0xe0,0x29,0xe7,0x15,0,0x25,1,0x75,1,0x95,8,0x81,2,
            0x95,1,0x75,8,0x81,1,0x95,6,0x75,8,0x15,0,0x25,0x65,0x19,0,0x29,0x65,0x81,0,0xc0,
            5,1,9,2,0xa1,1,0x85,2,9,1,0xa1,0,5,9,0x19,1,0x29,3,0x15,0,0x25,1,0x95,3,0x75,1,
            0x81,2,0x95,1,0x75,5,0x81,1,5,1,9,0x30,9,0x31,0x15,0x81,0x25,0x7f,0x75,8,0x95,2,0x81,6,0xc0,0xc0);
        for (byte id = 1; id <= 2; id++)
        {
            int size = id == 1 ? 8 : 3;
            var report = await Add(0x2a4d, read | GattCharacteristicProperties.Notify, new byte[size]);
            var descriptor = await report.CreateDescriptorAsync(Id(0x2908), new GattLocalDescriptorParameters
            {
                StaticValue = Buffer(id, 1), ReadProtectionLevel = GattProtectionLevel.EncryptionRequired
            });
            if (descriptor.Error != BluetoothError.Success) throw new InvalidOperationException();
            reports.Add(report);
        }
    }
}
