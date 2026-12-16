# MUD.Modules.SelectionBox.Render.ALINE

Thin ALINE adapter for `SelectionBoxSnapshot`.

## Stroke visibility

ALINE's ingame renderer draws the selection fill and the stroke lines in the same command builder.
Measured with the ALINE demo (orthographic size 8, 1080p):

- Stroke only: 2 px, 4 px and 8 px equivalent widths all render (pixel area ≈ perimeter × width).
- With fill enabled: the fill can occlude the stroke line, so a thin stroke may not be visible.

ALINE `WithLineWidth` is world-space. Screen-pixel stroke widths are divided by pixels-per-unit,
world-unit widths are used as-is. No artificial minimum width is applied: below roughly one screen
pixel a line naturally disappears.

For reliable fill + stroke in one box, use `render.shader` or `render.urpfeature`.

## Screen vs WorldXZ

In `Screen` mode the rect is in screen pixels, so moving or zooming the camera does not move or
scale the box. Use `WorldXZ` to see camera motion (the demo switches to a top-down view there).
The demo camera pans with the middle mouse button and zooms with the scroll wheel.
