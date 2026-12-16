# PocketPane 0.1.0-alpha architecture

## Decision before implementation

Use a C# Windows Forms x64 shell and a supervised, separately built native receiver.
[UxPlay](https://github.com/FDH2/UxPlay/tree/90adc43ffe041434cc14a4591c9758771b1c2da1)
documents Windows 11 x64 with MSYS2 UCRT64. The tagged 1.73.7 needs Apple's
Bonjour SDK and service on Windows. Pin the experimental 1.74 revision above
for native multicast DNS. This trades stable-release coverage for removing a
privileged service and SDK redistribution. Check discovery on multi-adapter
PCs and after sleep before shipping. No Bonjour, AWDL or cloud fallback.

| Option | Benefit | Cost |
| --- | --- | --- |
| C++ Win32 throughout | Direct HWND and GStreamer access | UI lifetime, DPI and accessibility work, native crash takes down shell |
| C# WinUI 3 | Fluent controls, good touch layout | Windows App SDK deployment and child-window interop |
| C# WPF | Vector layout and binding | HwndHost airspace and additional layout bridge |
| C# WinForms | Native child handles, per-monitor DPI, standard focus, small framework-dependent build | Custom theme and scaling checks |
| Media Foundation in place of GStreamer | OS codecs | Requires new clock, audio and renderer integration and still needs an AirPlay receiver |

Keep media out of managed memory. A small GPL patch connects UxPlay's existing
GstVideoOverlay hook to a worker-owned child HWND. The UI owns the containing
panel. Never block the UI waiting for a cross-process window message.
Use a narrow control channel and drop unrecognized logs, which can contain
device names and pairing details. Keep pairing ephemeral, require an on-screen
passcode, ignore global receiver config, omit HLS URLs, recording and forwarding.
Only use trusted LANs. The receiver can listen on multiple interfaces including
VPNs. Local registration success does not demonstrate visibility from iOS.

## Media and discovery

* DNS-SD advertises _airplay._tcp and _raop._tcp over mDNS (UDP 5353).
  Use fixed TCP and UDP 35000–35002. Multicast isolation, VLANs and Windows
  Firewall can prevent discovery or setup. Never switch profiles or add rules automatically.
* UxPlay handles session negotiation, timing, H.264 and audio transport.
  GStreamer decodebin can rank D3D11/D3D12 hardware decoders or use libav.
  Prefer [D3D11](https://gstreamer.freedesktop.org/documentation/d3d11/d3d11videosink.html)
  for HWND embedding, force aspect ratio and renegotiate caps on orientation
  changes. Conversion and scaling may copy frames. GPU presentation alone
  does not prove hardware decoding. Compare avdec_h264 with d3d11h264dec
  on the same moving content. WASAPI plays decoded audio locally.
* Drive session state from the receiver and sink, never from process existence.
  Allow normal phone disconnects to return to listening. Explicit cancel
  or disconnect can recycle the worker while retaining the desktop window.
* Sample combined process CPU and working sets and sink frame counts.
  Measure time to first frame separately from glass-to-glass latency.
  A high-speed camera filming both screens showing a moving timer can measure
  the latter offline. No capture or telemetry in the application.

## Distribution boundary

Build locally from pinned receiver source plus reviewed changes. Keep MSYS2
dependencies external in the alpha. Portable shell deployment is easy to undo.
An MSIX or signed installer should wait for codec review, source delivery,
signing, update ownership and explicit network consent. UxPlay is GPLv3,
GStreamer core and libplist are LGPL, OpenSSL 3+ is Apache-2.0, and plugins,
FFmpeg and their codec dependencies require a per-build inventory. Treat the
integrated distribution conservatively as GPL-compatible pending the owner's
license decision. Do not assume a process boundary settles licensing.
See [GStreamer licensing](https://gstreamer.freedesktop.org/documentation/frequently-asked-questions/licensing.html)
and [FFmpeg legal](https://ffmpeg.org/legal.html).
