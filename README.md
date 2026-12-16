<img src="design/PocketPane.png" width="112" alt="PocketPane">

# PocketPane

**Your iPhone, in a Windows window.**

PocketPane 0.1.0-alpha is an experimental local AirPlay receiver for
Windows 11 x64. Real iPhone 16 video has reached the embedded Direct3D
surface. See [validation](docs/validation.md) for measured results, pending
checks and limitations. This is a source build. No installer or release
has been published.

## Build and run

Use Windows 11 x64 with Git for Windows, a .NET 10 x64 SDK with the Windows
Desktop runtime and an updated [MSYS2 UCRT64](https://www.msys2.org/)
installation. Update MSYS2 using `pacman -Syu` in its terminal, reopening
the terminal and repeating if prompted. From the repository in PowerShell:

```powershell
./build.ps1 -Msys C:\msys64 -Install
./artifacts/win-x64/PocketPane.exe
```

The first build downloads UxPlay at the pinned commit, applies the local
adapter, compiles Release with CMake and Ninja, publishes a framework-dependent
desktop app, and runs the overlay checks. The optional `-Install` installs
compiler, media and runtime packages in that MSYS2 tree. Omit it on subsequent
builds. Close the app before rebuilding into its directory. The default MSYS2
path is `%LOCALAPPDATA%\PocketPaneDev\msys64`. Keep the MSYS2 installation
in place. The generated runtime.txt points to its UCRT64 prefix. Build tools
and packages are rolling dependencies, so repeatable steps do not guarantee
byte-identical outputs. The output includes the package inventory.

## Mirror

1. Connect the PC and iPhone to the same trusted local network. Ethernet
   and Wi-Fi can coexist if multicast and client-to-client traffic are allowed.
2. Open PocketPane and wait for **Ready to connect**. In iPhone Control
   Center choose **Screen Mirroring → PocketPane**.
3. When prompted, enter the six-digit AirPlay code shown in PocketPane.
   A code lasts for the receiver process. A phone may remember it across
   reconnects. Use Disconnect or restart the app to rotate it.
4. Hover or press Tab for Pin, Audio, Full screen and Disconnect.
   F11 toggles full screen. Escape leaves it or releases toolbar focus.
   Settings shows session performance. Under Appearance you can switch
   themes and turn off Auto-hide controls. Preferences live in
   `%LOCALAPPDATA%\PocketPane\appearance.json`.
5. Stop mirroring from the iPhone to keep the same receiver listening.
   Cancel, Disconnect and Retry replace the receiver process.

Discovery uses UDP 5353. The native worker uses TCP and UDP 35000–35002.
If discovery stalls, wait for multicast caches to refresh and check LAN
isolation, VPN routing and the active firewall product. If the phone sees
the name but setup stalls, check inbound access for PocketPane.Receiver.exe
on that LAN. Any permission should be restricted to the app, local subnet,
interface and required ports. Never disable the firewall. PocketPane does
not change network profiles, firewall policies or Bluetooth settings.

## Privacy and scope

No account, telemetry, recording feature, Internet relay or companion app.
Discovery shares the receiver name and protocol identifiers on the local
network. Device names and passcodes are used in memory. The receiver may
listen on multiple adapters. Only run it on a trusted network. The alpha
does not support protected playback, locked-screen operation or remote unlock. [Device Control](docs/input.md) is experimental and off by default.
Use Settings → Device Control to check Bluetooth and start pairing.
Input requires AssistiveTouch, four encrypted subscriptions, live mirroring
and explicit confirmation. Physical control validation is still pending.

[Architecture](docs/architecture.md) · [Design](design/README.md) ·
[Third-party terms](THIRD-PARTY.md) · [Validation](docs/validation.md)

PocketPane is independent of Apple and Microsoft.
