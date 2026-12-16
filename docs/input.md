# Keyboard and pointer research

AirPlay provides no general remote touch channel. iOS supports a paired physical
keyboard and [Full Keyboard Access](https://support.apple.com/guide/iphone/use-a-keyboard-to-control-your-iphone-iphf2e19b342/ios).
For a paired pointing device enable [AssistiveTouch](https://support.apple.com/en-us/111775).
These are iOS accessibility features. They do not grant background control,
unlock the phone, provide arbitrary touch gestures or expose protected content.

A Windows PC acting as a BLE HID device needs a radio and driver implementing
the peripheral role, an enabled Bluetooth stack, permission to create a local
GATT service and advertise it, a compatible report map, encrypted subscription
and successful iOS pairing. A PC capable of using a Bluetooth mouse may still
lack peripheral support. Microsoft's [GATT server documentation](https://learn.microsoft.com/en-us/windows/uwp/devices-sensors/gatt-server)
lists reserved services and policy failures. Service creation alone cannot
establish HID compatibility. A packaged app may also need Bluetooth capabilities.

Run `dotnet run --project experiments/Hid -c Release` for a non-advertising
role and service creation probe. The separate experimental `-- --advertise`
option attempts a connectable HID service (0x1812) with encrypted input
characteristics and report references. Only test in a controlled environment
with your own paired device. Windows controls the pairing identity. While
focused, the lab window maps arrows to keyboard reports, WASD to relative
pointer movement and Space to a primary click. Escape closes the lab.
It uses no global input hooks. No input forwarding runs in PocketPane.

On the Windows 11 test host the Realtek adapter reported peripheral support
but service creation returned RadioNotAvailable. The probe did not change
radio settings. Advertising, pairing, physical key delivery and pointer
behavior remain unverified. If the stack cannot expose HID, a separate
standards-compliant hardware peripheral is a possible future alternative.
No jailbreak, private Apple API or security bypass is required or attempted.
