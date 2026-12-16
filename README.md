<img src="design/PocketPane.png" width="112" alt="PocketPane">

# PocketPane

**Your iPhone, in a Windows window.**

PocketPane is an experimental AirPlay receiver for Windows 11. The goal is to put a live view of your iPhone next to your work, whether you're demoing a mobile app, following a tutorial or checking a layout.

> **Planning stage.** This repository currently contains the project brief and [design system](design/README.md). There is no installer or working receiver yet.

## The experience we're building

1. Open PocketPane on your PC with both devices on the same local network.
2. On your iPhone, open Control Center → Screen Mirroring → PocketPane.
3. Resize the window, pin it above other apps or rotate your phone. Stop mirroring from Control Center when you're done.

## First milestone · One real session

We'll evaluate [UxPlay](https://github.com/FDH2/UxPlay) as the receiver before building the Windows interface. Our first test target is an iPhone 16 and a Windows 11 PC.

- [ ] Discover the PC from the iPhone without a companion app.
- [ ] Display live video for ten minutes and verify audio separately.
- [ ] Switch between portrait and landscape without stretching the picture.
- [ ] Disconnect and reconnect three times without restarting the receiver.
- [ ] Publish reproducible setup steps, device versions, measurements and known issues.

## Can I control my iPhone?

The first milestone is **view only**. We'll investigate Bluetooth keyboard and pointer input separately. AirPlay mirroring alone does not provide touch control. Locked-screen operation and protected video playback are outside the initial scope.

## Design goals

Local network only. No account, cloud relay or telemetry. Recording off by default. Clear feedback when discovery fails or a session ends.

## Project notes

No third-party binaries are bundled. Dependency licenses and redistribution requirements will be reviewed before packaging. No project license has been selected yet.

PocketPane is an independent project and is not affiliated with Apple or Microsoft.
