using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Devices.Radios;
using Windows.Devices.Enumeration;

namespace PocketPane.Input;

internal static class Compatibility
{
    public static async Task<string> CheckAsync()
    {
        var adapter = await BluetoothAdapter.GetDefaultAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(8));
        if (adapter == null) return "No Bluetooth adapter found.";
        var radio = await adapter.GetRadioAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        string info = $"Radio {radio?.State}   •   BLE {adapter.IsLowEnergySupported}   •   Peripheral {adapter.IsPeripheralRoleSupported}";
        if (radio?.State != RadioState.On) return info + "\nTurn on Bluetooth in Windows Settings, then check again.";
        if (!adapter.IsLowEnergySupported || !adapter.IsPeripheralRoleSupported) return info + "\nA BLE peripheral adapter is required.";
        var probe = await GattServiceProvider.CreateAsync(new Guid("ab4ca3d6-f17c-4d36-95cc-ef8a397bb069"))
            .AsTask().WaitAsync(TimeSpan.FromSeconds(8));
        var selector = BluetoothLEDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected);
        var devices = await DeviceInformation.FindAllAsync(selector, new[] { "System.Devices.Aep.IsPaired" },
            DeviceInformationKind.AssociationEndpoint).AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        return info + $"\nPrivate GATT service    {probe.Error}\nConnected BLE devices    {devices.Count}" +
            "\nA Bluetooth connection alone does not confirm HID subscriptions.";
    }
}
