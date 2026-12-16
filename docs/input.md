# Device Control on Windows 11

AirPlay carries video and audio. Input is a separate, optional Windows BLE
HID peripheral. It requires Bluetooth LE peripheral support, an enabled radio,
permission to publish a GATT service, encrypted report subscriptions and an
unlocked iPhone. AirPlay and Bluetooth have separate identities. Check both
devices before enabling input.

## Pair and test

1. Enable [AssistiveTouch](https://support.apple.com/en-us/111775) in
   Settings → Accessibility → Touch on the iPhone. Leave the phone unlocked.
2. In PocketPane open Settings → Device Control → Check Bluetooth, then
   Start pairing. The PC advertises using the Windows Bluetooth name.
   Select it on the iPhone and confirm both OS prompts yourself.
3. Start mirroring from Control Center. Look for 4/4 subscribed channels
   in Device Control. A Bluetooth pairing record alone is insufficient.
4. Choose Enable control and confirm the recipient. Keep the video window
   focused. Click a non-sensitive target such as Clock. Drag a short distance
   to swipe, try the wheel on a scrollable page and use Ctrl+Home to return
   Home. In a disposable, offline text field test letters, Shift and Backspace.
   With the Turkish Q hardware layout selected on iPhone and Windows, try
   ğ ü ş i ö ç ı and their uppercase versions. Do not type credentials.
5. Press Escape to pause. Changing apps or ending the mirror also pauses
   input. Stop Bluetooth ends advertising. Control is off on launch.
   To reconnect after restarting PocketPane, start pairing again and select
   the existing Bluetooth entry. The app never removes pairings.

The first version maps Windows physical scan codes to HID keyboard usages.
The iPhone hardware keyboard layout determines the resulting characters.
US and Turkish Q share the relevant key positions. Windows-only shortcuts,
IME composition, AltGr symbols, clipboard transfer and key chords are not
forwarded. [Full Keyboard Access](https://support.apple.com/guide/iphone/use-a-keyboard-to-control-your-iphone-iphf2e19b342/ios)
is an optional iOS navigation feature. No remote unlock, security prompts,
background key capture or Apple private APIs are part of the implementation.

## Radio investigation

On Windows 11 build 26300 the Realtek Bluetooth Adapter (USB VID 13D3,
PID 3600, driver 18.4036.2601.1300 dated 2026-01-13) had no PnP error.
Classic, LE, central and peripheral capabilities were all true. The system
Bluetooth service was running even when the radio was off.

| Probe | Radio off | Radio on |
| --- | --- | --- |
| WinRT adapter radio | Off | On |
| Private 128-bit service | RadioNotAvailable | Success |
| Standard 0x1812 HID service | RadioNotAvailable | Success |
| Full four-report service advertising | Not attempted | Started |

The same driver succeeded after the operator authorized turning on the radio
through the Windows Radio API. The cause was the disabled radio. No driver
or security policy was changed. Run `dotnet run --project experiments/Hid -c Release`
for service creation without advertising. Append `-- --advertise` for a
three-second advertisement using the production transport. Close other HID
publishers before testing. Neither probe changes radio state.
[Microsoft's GATT server guide](https://learn.microsoft.com/en-us/windows/uwp/devices-sensors/gatt-server)
describes reserved services and policy constraints.

## Reference review

* [OpeniPhone 0c58cfb](https://github.com/wds3817/OpeniPhone/tree/0c58cfb5d45bd7a4763abc4f3a8c194e4fa6c530)
  checked the adapter and actual radio before creating service 0x1812.
  It handles offset reads, protocol mode, control point, output LEDs,
  encrypted descriptors and report subscriptions. It waits through
  transient advertisement failures. Its author reports iPhone 16 / iOS
  26.5.2 taps, Clock tabs, typing, Home and swipe. Wheel behavior was
  unverified. These are upstream observations. PocketPane adapts the MIT
  transport, input sequencing and geometry, keeping the existing GStreamer
  HWND path instead of capturing a separate receiver window.
* [windows-ble-hid 6a1affb](https://github.com/abhishek-raj/windows-ble-hid/tree/6a1affbdd12fe2bf774ec75327c0a71b955a47c1)
  separates adapter capabilities, enabled radio count, service creation and
  advertising diagnostics. Its multi-radio caveat applies to PCs with a
  second USB adapter. Reviewed only.
* [phoneuse-windows 83fc918](https://github.com/Azulitoquintero/phoneuse-windows/tree/83fc918afd1b7013c2132de61cd5594229221097)
  uses a Realtek-tested four-report HID design inherited by OpeniPhone.
  PocketPane exposes no HTTP control endpoint, screenshot service or agent bridge.

## Mapping and limitations

The video rectangle is the largest centered rectangle with the current
negotiated aspect ratio. Normalize clicks inside that rectangle to 0–1.
Ignore letterbox padding. Channel 3 scales absolute X/Y to unsigned 0–32767.
After a 200 ms settle, hold for at least 70 ms. While pressed, use channel 2
relative movements of up to four units every 15 ms. Absolute movement during
a hold can cancel a touch on iOS. The starting calibration is 0.4 points per
unit for a 393 × 852 point display. Rotated axes swap the logical dimensions.
Display Zoom, tracking speed and iOS versions can change alignment.
Channel 1 carries eight-byte keyboard reports. Channel 4 uses a consumer
Home press and release. Input is serialized and pointer motion is coalesced.
Releases after radio loss are best effort. Only one common peer across all
four encrypted subscriptions qualifies. The desktop app does not log key
values, Bluetooth identifiers, pairing codes or phone contents.

Local verification covers report bytes, drag order, coordinate mapping,
key release and advertising. Physical delivery of clicks, scrolling, Home,
swipes and Turkish Q characters must be verified independently on this setup.
