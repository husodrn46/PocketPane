# Alpha validation

## Evidence and limits

The initial Windows 11 x64 / Intel Graphics / iPhone 16 test on 2026-12-16
confirmed discovery, authentication and live video in the embedded window.
The first timed session was manually stopped at about 4 minutes 8 seconds.
A sample at 4:05 showed 59.0 rendered FPS, 1.4% combined CPU, 222 MiB combined
working set and 813 ms from the first control connection to the first observed
frame. Pairing time can contribute to this interval. Windows reported VideoDecode
activity for the receiver process. The session used IPv6. The phone's iOS build
was not collected. No screenshots or packet contents are stored in the repository.

A subsequent iPhone 16 run reached **10 minutes 31 seconds** in the same
desktop and native receiver processes. Two transport connections stayed up
for the sampled interval. The first frame took 656 ms. The fitted portrait
surface was 295 × 640 px. Across 619 connected process samples the average
normalized CPU was 0.32% and mean combined working set was 163 MiB
(range 141–206 MiB). This was a mostly stationary screen. Of 563 video
samples starting about 57 seconds into playback, 93 showed new frames.
Motion reached about 60 FPS and the final sample showed 32 FPS. These numbers
are not a sustained full-motion benchmark. No glass-to-glass latency or
audio quality measurement is inferred. Three consecutive reconnections
without replacing the receiver remain a separate acceptance check.

Separate hardware and UI checks:

* Local Ethernet DNS-SD returned both service types. On this multi-adapter
  machine the default-interface query sometimes missed the response. Discovery
  after a receiver restart sometimes took about a minute.
* A separate GStreamer test source rendered portrait and landscape frames
  through the same HWND bridge. It cannot prove AirPlay performance.
* Logic checks cover 100%, 125%, 150% and 200% scale, portrait and landscape,
  overlay timing, keyboard hold, re-entry, reduced motion and preference reload.
  Physical multi-monitor DPI transitions and touch need manual testing.
* Live screenshots supplied by the tester showed video with both bars present
  and hidden at the same bounds. The next build fits the window on caps changes.
* The disabled Bluetooth radio caused RadioNotAvailable. After turning it on,
  the custom UUID, HID service and advertising probes passed. See [input](input.md).

## Reproduction

Run these from the repository root. The media check needs an interactive
Windows desktop and working Direct3D hardware. The discovery check needs a
running receiver and Python 3. Supply the LAN adapter IPv4 address on a
multi-homed PC.

```powershell
dotnet run --project tests -c Release
./tests/media.ps1 -Msys C:\msys64
python tests/discovery.py (Get-NetIPAddress -InterfaceAlias Ethernet -AddressFamily IPv4).IPAddress
dotnet run --project experiments/Hid -c Release
# Optional with the app open, from Windows PowerShell 5.1
./tests/measure.ps1 -Seconds 900 | Export-Csv -NoTypeInformation artifacts/session.csv
```

The optional measurement script reads the video panel's accessibility
description once per second. It reports process identifiers, session number,
elapsed times, rendered FPS, CPU, memory and surface dimensions locally.
Empty video fields indicate no accessible video panel. A value of zero FPS
can mean a stationary screen or interrupted frames. Use motion to distinguish them.

## Physical acceptance procedure

1. Record OS versions, GPU, package inventory and network topology without
   addresses or personal names. Use a non-sensitive, moving local test scene.
2. Start Screen Mirroring. Verify video for 600 uninterrupted seconds, listen
   separately to non-protected audio, mute and unmute, then rotate both ways.
   Verify circles stay round and no source pixels are clipped.
3. Use Settings for current FPS, CPU, memory and time to first frame.
   FPS uses the sink's rendered count, sampled every 50 ms and aggregated over
   approximately one second. A static iPhone can send few frames. CPU is
   normalized by logical processor count. Summed working sets can double-count
   shared pages. To measure glass-to-glass latency, film both displays with a
   local high-speed camera and compare a shared moving timer over multiple frames.
4. Leave the pointer outside for 800 ms. Check the 180 ms fade, re-enter after
   500 ms, stay still inside, drag, open menus and Tab from outside. Check that
   showing controls leaves window and video bounds unchanged. Restart after
   disabling auto-hide and verify both bars remain visible.
5. Stop from Control Center and reconnect three times. Check the same desktop
   and worker process IDs throughout. Confirm a fresh frame after every restart
   of the stream. Test network loss separately. A socket alone is insufficient
   evidence of live playback.
