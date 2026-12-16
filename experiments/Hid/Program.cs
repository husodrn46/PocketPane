using PocketPane.Input;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Devices.Radios;

var timeout = TimeSpan.FromSeconds(8);
var adapter = await BluetoothAdapter.GetDefaultAsync().AsTask().WaitAsync(timeout);
if (adapter == null) { Console.WriteLine("No Bluetooth adapter."); return 1; }
var radio = await adapter.GetRadioAsync().AsTask().WaitAsync(timeout);
Console.WriteLine($"Radio={radio?.State}, LE={adapter.IsLowEnergySupported}, Central={adapter.IsCentralRoleSupported}, Peripheral={adapter.IsPeripheralRoleSupported}, Classic={adapter.IsClassicSupported}");
var probe = await GattServiceProvider.CreateAsync(new Guid("ab4ca3d6-f17c-4d36-95cc-ef8a397bb069")).AsTask().WaitAsync(timeout);
Console.WriteLine($"Private GATT service creation = {probe.Error}");
if (args.SequenceEqual(["--advertise"]))
{
    using var server = new BleHid();
    await server.StartAsync();
    Console.WriteLine($"HID advertising = {server.Advertising}");
    await Task.Delay(3000);
    return server.Advertising ? 0 : 1;
}
var hid = await GattServiceProvider.CreateAsync(GattServiceUuids.HumanInterfaceDevice).AsTask().WaitAsync(timeout);
Console.WriteLine($"HID service creation = {hid.Error}");
return hid.Error == BluetoothError.Success && probe.Error == BluetoothError.Success ? 0 : 1;
