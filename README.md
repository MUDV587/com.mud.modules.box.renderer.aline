# MUD.Modules.Box.Renderer.ALINE

Thin [ALINE](https://arongranberg.com/aline/) adapter for `IBoxRenderer` / `BoxSnapshot`. Draws in `LateUpdate` into `Draw.ingame`; no per-box GameObjects or materials are created.

![ALINE Renderer Demo](Documentation~/screenshot.png)

## Requirements

- Unity **2022.3 LTS** or newer.
- [`com.mud.modules.box.core`](https://github.com/MUDV587/com.mud.modules.box.core) 0.2.0
- `com.arongranberg.aline` 1.7.8 (or a compatible ALINE version)

## Installation

### Package Manager (Git URL)

1. Open **Window > Package Manager**.
2. Click **+**.
3. Choose **Add package from git URL...**.
4. Enter:

```text
https://github.com/MUDV587/com.mud.modules.box.renderer.aline.git#v0.1.1
```

### manifest.json

Add this entry to `Packages/manifest.json`:

```json
"com.mud.modules.box.renderer.aline": "https://github.com/MUDV587/com.mud.modules.box.renderer.aline.git#v0.1.1"
```

## Usage

Add `AlineSelectionBoxRenderer` to a GameObject and pass it to a driver (or call `Apply` directly):

```csharp
using MUD.Modules.Box;
using MUD.Modules.Box.Renderer.Aline;
using MUD.Modules.SelectionBox;

var renderer = gameObject.AddComponent<AlineSelectionBoxRenderer>();
driver.SetRenderer(renderer); // SelectionBoxDriver from com.mud.modules.selectionbox.core
```

Assign `targetCamera` (falls back to `Camera.main`) and optionally `worldY` / `screenDistance`. `Screen` rects are drawn with `Draw.ingame.InScreenSpace(camera)` and do not use `screenDistance`; it is kept for scene serialization compatibility.

## Supported features

| Feature | Supported | Notes |
|---|---|---|
| `Screen` | Yes | Drawn in screen-pixel space via `Draw.ingame.InScreenSpace(camera)`; exact for orthographic, perspective and rotated cameras. |
| `WorldXZ` | Yes | Drawn flat on the XZ plane at `worldY + ZOffset`; fill and outline use their own `BoxLayering` ZOffset. |
| `Fill` | Yes | Full rect. |
| `Stroke` | Yes | Inside stroke: outline path is inset by half the stroke width, so the stroke stays inside the rect bounds. |
| `ScreenPixelStroke` / `WorldUnitStroke` | Yes | ALINE line widths are **screen pixels**. `ScreenPixels` widths are passed as-is; `WorldUnits` widths are multiplied by pixels-per-unit. |
| `DashedStroke` (`Dashed`, `Custom`) | Yes | Dash/gap follow `StrokeSpace` and `DashScale`. Pattern runs continuously around the perimeter (bottom-left → bottom-right → top-right → top-left) and wraps across corners. Positive `DashOffset` moves the pattern along that order. |
| `Dotted` | Yes | Drawn as circles (diameter = stroke width) with period = 2.5 × stroke width × `DashScale`, so thin strokes stay visible. |
| `AnimatedDash` | Yes | `DeltaTime`, `UnscaledDeltaTime`, or `Manual`; negative speed reverses. Phase comes from a shared clock, so all boxes animate in sync. |
| `Layering` | Partial | `WorldXZ`: `Fill.ZOffset` / `Outline.ZOffset` shift each layer along Y. `Screen`: sorting layer/order and ZOffset do not apply; fill is drawn before outline. |
| `CornerRadius` | Yes | Rounded outline, dash path, and fill. |
| `DashShape` | Yes | Dots are always circles; `Rounded` adds circle caps to dashes. |
| `StrokeOffset` | Yes | Insets the fill edge from the stroke's inner edge. |

## Notes and limits

- Uses `targetCamera`, falling back to `Camera.main` when it is not assigned. `Screen` uses `Draw.ingame`'s built-in builder, which renders to every active game camera; for multi-camera setups the screen rect is only correct for the configured camera (see TODOs).
- `screenDistance` is retained for scene serialization compatibility; `Screen` mode no longer projects through a world plane.
- Visibility: `Apply` sets visibility from `snapshot.IsVisible`. `SetVisible(false)` hides immediately until the next `Apply`; `SetVisible(true)` cannot show a hidden snapshot.
- For pixel-perfect fill + stroke + corner radius in one draw, use `render.shader` or `render.rendererfeature`.

## TODOs

- [ ] **Multi-camera support (target only `targetCamera`)**: `Draw.ingame` is ALINE's built-in global builder; it submits to every active game camera and throws if `cameraTargets` is set. Switch `LateUpdate` to a custom builder from `DrawingManager.GetBuilder(true)`, set `draw.cameraTargets = new[] { targetCamera }`, and draw through it instead. After this, remove the multi-camera limitation above and verify with two cameras (only the configured one should show the box).

## Sample

`RenderALINEDemo` (in `Samples~/RenderALINEDemo`) is a renderer-only demo: hidden by default, left-drag creates up to eight recycled boxes, and the panel toggles `Space` (Screen/WorldXZ), fill/stroke, colors, line modes, dash controls, caps, corner radius, stroke offset, orders and dash animation. The demo camera is orthographic; the renderer itself also works with perspective cameras.

## License

MIT. See [LICENSE](./LICENSE).
