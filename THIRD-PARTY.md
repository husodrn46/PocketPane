# Third-party notices and packaging gate

This repository builds a separate, modified UxPlay executable locally.
It does not redistribute Apple's SDK, codec packs or a signed installer.
This inventory is a development notice. Do not publish a binary from this tree
until its actual dependency closure and source delivery have been reviewed.

| Component | Terms and required handling |
| --- | --- |
| [UxPlay](https://github.com/FDH2/UxPlay/tree/90adc43ffe041434cc14a4591c9758771b1c2da1), F. Duncanh and contributors, derived from RPiPlay | GPLv3. PocketPane's receiver adapter and patch are GPL-3.0-or-later. Retain upstream notices, identify changes, supply the license, scripts and complete corresponding source with distributed builds. |
| ShairPlay, AirplayServer, internal mDNS responder | LGPL-2.1-or-later portions in UxPlay. Keep notices and applicable source available. |
| llhttp | MIT. Include its copyright and permission notice (lib/llhttp/LICENSE-MIT). |
| PlayFair and related upstream code | GPL portions. UxPlay explicitly flags legal uncertainty in its README. Obtain legal review before binary distribution. Protected playback is unsupported. |
| [GStreamer](https://gstreamer.freedesktop.org/) core and plugins | Core LGPL-2.1-or-later. Preserve notices, provide matching source as required and permit library replacement and debugging. Audit each plugin and linked library separately. |
| [FFmpeg](https://ffmpeg.org/legal.html) via gst-libav | Build-dependent LGPL/GPL and possible additional restrictions. Inspect build configuration, codec patent rights and destination markets before distribution. Do not bundle the full MSYS2 tree. |
| [libplist](https://github.com/libimobiledevice/libplist) | LGPL-2.1-or-later library. Preserve notices and source/relink rights. |
| [OpenSSL](https://www.openssl.org/) 3 or newer | Apache-2.0. Include license and applicable notices and mark changes. Avoid older incompatible releases. |
| GCC/MinGW-w64 runtimes and GLib | GCC Runtime Library Exception where applicable, mixed permissive MinGW terms, LGPL GLib. Retain per-file notices and check each runtime DLL. |
| [.NET and Windows Forms](https://github.com/dotnet/winforms) | MIT with separate third-party notices. Framework-dependent app requires a separately installed Microsoft Windows Desktop Runtime. |

## Bluetooth source attribution

The files in src/Control/BleHid.cs, Geometry.cs and HidReports.cs adapt
[OpeniPhone](https://github.com/wds3817/OpeniPhone/tree/0c58cfb5d45bd7a4763abc4f3a8c194e4fa6c530)
under the [MIT license](licenses/OpeniPhone-MIT.txt), copyright 2026
OpeniPhone contributors. The BLE transport is derived from
[phoneuse-windows](https://github.com/Azulitoquintero/phoneuse-windows/tree/83fc918afd1b7013c2132de61cd5594229221097),
phoneuse and TypeOver. See the [retained MIT notice](licenses/phoneuse-windows-MIT.txt)
for Azulitoquintero, Aleksey Smolenchuk and Saqib Shaikh. Changes include
targeted single-peer delivery, orientation-aware mapping, local controls,
focus handling and English diagnostics. windows-ble-hid was reviewed under
MIT and no code was imported from it. WinRT projections use the Microsoft
Windows SDK and C#/WinRT runtime. Review the SDK redistribution list and
retain the [C#/WinRT MIT notice](https://github.com/microsoft/CsWinRT/blob/master/LICENSE)
when packaging.

The build exports the installed MSYS2 package versions and UxPlay and llhttp licenses.
Package inventory includes development tools and is not a runtime bill of materials.
The PocketPane shell and branding have no general redistribution license selected.
This does not change the terms of the GPL receiver modifications.
