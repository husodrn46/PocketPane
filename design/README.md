# PocketPane design guide · 02

![PocketPane geometry and palette](identity.svg)

The mint P folds back like a pocket. The vertical opening echoes a phone screen. Keep the mark static during pairing and show connection status in a separate text label.

## Geometry

Use [tokens.json](tokens.json) as the source of truth. Dimensions are Windows effective pixels. Align to a 4-unit grid. Use 24 for the app's inner shell radius, 16 for panels and 8 for buttons. For nested outlines subtract the inset from the outer radius, down to zero. A 24-radius shell with an 8 inset contains a 16-radius panel. Keep native Windows outer corners and snap behavior. Do not round or crop the actual video.

## Mark

Use the [original PNG](PocketPane.png) for high-resolution artwork and the [multi-size Windows icon](PocketPane.ico) for the executable and taskbar. [PocketPane.svg](PocketPane.svg) embeds a 256 px raster preview for compatibility. Preserve the fold, aspect ratio and dark tile in both themes. Keep the spelling PocketPane.

## Interface

- Segoe UI Variable with Segoe UI fallback. Title 28/36 semibold, section 20/28 semibold, body 14/20 regular, caption 12/16 regular. Respect OS scaling.
- Mint signals an active connection or the primary action. Use onAccent for its label. Use error for failure text and an explicit retry action. No gradients or decorative glow.
- Use 40 minimum control height, 8 between related actions, 16 inside cards and 24 between sections. Use a 2-unit visible keyboard focus outline. Respect system contrast and reduced motion.
- Waiting: centered mark, “Ready to connect”, receiver name and two steps. Connecting: show progress and Cancel. Connected: follow the auto-hide behavior below. Ended: return to waiting. Error: show what failed and one next step.
- Use 120 ms for feedback and 200 ms for transitions. Avoid looping decoration. Never animate the stream itself.

## Connected view · Auto-hide controls

Enable **Settings → Appearance → Auto-hide controls** by default. Persist the preference. When disabled, keep both bars visible. This setting applies only while mirroring.

- **Idle.** Show only the phone screen with a subtle window shadow and rounded outer corners. Hide the title bar, window buttons and bottom toolbar. Reserve no empty strips. Keep the video aspect ratio and preserve all source pixels.
- **Pointer enters.** Reveal both translucent overlays together over 180 ms, overriding the standard 200 ms transition. The top bar contains the device name, a drag region and native minimize, maximize/restore and close actions. The bottom bar contains Pin, Audio, Full screen and Disconnect.
- **Pointer leaves.** Start one 800 ms timer after the pointer leaves the entire window, including the overlays. Then fade both bars out over 180 ms. Cancel hiding on re-entry. Moving between the video and either bar must never restart the animation or cause flicker.
- **Interaction.** Keep controls visible during a drag, while a menu is open or while a control has keyboard focus. Tab reveals controls before focus moves to them. A touch tap on the video reveals hidden controls. Hidden overlays must not intercept pointer input. Respect reduced motion with instant transitions.
- **Layout invariant.** Showing or hiding controls must never move or resize the window or video, change the video scale or interrupt playback. Animate only the overlays.

### Acceptance checks

Compare the video bounds before, during and after hover in portrait and landscape. Verify that re-entry after 500 ms cancels hiding, that a stationary pointer inside keeps controls visible, and that disabling auto-hide survives a restart. Confirm keyboard access with the pointer outside the window.

## Review

Check 100%, 125%, 150% and 200% DPI, both themes, keyboard navigation, long device names and portrait/landscape transitions. Verify text contrast of at least 4.5:1. Do not commit personal screen captures.
