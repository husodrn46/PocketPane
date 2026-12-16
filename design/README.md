# PocketPane design guide · 01

![PocketPane geometry and palette](identity.svg)

The landscape frame represents the PC. The upright frame represents the phone. Their shared area lights up in mint. Repeat this idea in the pairing screen: show the outlines while waiting, then fill the intersection when video arrives. Always pair state with text.

## Geometry

Use [tokens.json](tokens.json) as the source of truth. Dimensions are Windows effective pixels. Align to a 4-unit grid. Use 24 for the app's inner shell radius, 16 for panels and 8 for buttons. For nested outlines subtract the inset from the outer radius, down to zero. A 24-radius shell with an 8 inset contains a 16-radius panel. Keep native Windows outer corners and snap behavior. Do not round or crop the actual video.

## Mark

Use [PocketPane.svg](PocketPane.svg) without distortion. Reserve 25% of the mark width as clear space outside app icons. At 16px check that the outlines resolve to one pixel. Use the exact casing PocketPane. Keep the square tile for both themes.

## Interface

- Segoe UI Variable with Segoe UI fallback. Title 28/36 semibold, section 20/28 semibold, body 14/20 regular, caption 12/16 regular. Respect OS scaling.
- Mint signals an active connection or the primary action. Use onAccent for its label. Use error for failure text and an explicit retry action. No gradients or decorative glow.
- Use 40 minimum control height, 8 between related actions, 16 inside cards and 24 between sections. Use a 2-unit visible keyboard focus outline. Respect system contrast and reduced motion.
- Waiting: centered mark, “Ready to connect”, receiver name and two steps. Connecting: show progress and Cancel. Connected: prioritize the stream, with Pin, Audio and Disconnect in one compact toolbar. Ended: return to waiting. Error: show what failed and one next step.
- Use 120 ms for feedback and 200 ms for transitions. Avoid looping decoration. Never animate the stream itself.

## Review

Check 100%, 125%, 150% and 200% DPI, both themes, keyboard navigation, long device names and portrait/landscape transitions. Verify text contrast of at least 4.5:1. Do not commit personal screen captures.
