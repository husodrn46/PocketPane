# PocketPane design guide · 01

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
- Waiting: centered mark, “Ready to connect”, receiver name and two steps. Connecting: show progress and Cancel. Connected: prioritize the stream, with Pin, Audio and Disconnect in one compact toolbar. Ended: return to waiting. Error: show what failed and one next step.
- Use 120 ms for feedback and 200 ms for transitions. Avoid looping decoration. Never animate the stream itself.

## Review

Check 100%, 125%, 150% and 200% DPI, both themes, keyboard navigation, long device names and portrait/landscape transitions. Verify text contrast of at least 4.5:1. Do not commit personal screen captures.
