using System.Collections.Generic;
using Drawing;
using UnityEngine;

namespace MUD.Modules.Box.Renderer.Aline
{
    /// <summary>
    /// Thin ALINE adapter. Draws in <see cref="LateUpdate"/> into <c>Draw.ingame</c>.
    /// ALINE line widths are screen pixels. Screen rects are drawn in screen-pixel space;
    /// WorldXZ rects lie on the XZ plane at worldY plus per-layer ZOffset.
    /// Stroke is inside the rect (edge path inset by half the stroke width); dashes run around the perimeter
    /// in bottom-left → bottom-right → top-right → top-left order.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("MUD/SelectionBox/ALINE Selection Box Renderer")]
    public sealed class AlineSelectionBoxRenderer : MonoBehaviour, IBoxRenderer, IWorldRectCapable, IScreenOverlayCapable, ISpriteLayeredCapable, IStyleCapable, IDashAnimatedCapable
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private float worldY = 0f;
        [SerializeField] private float screenDistance = 10f;

        private const BoxFeature Features =
            BoxFeature.Screen | BoxFeature.WorldXZ |
            BoxFeature.Fill | BoxFeature.Stroke |
            BoxFeature.DashedStroke | BoxFeature.AnimatedDash |
            BoxFeature.ScreenPixelStroke | BoxFeature.WorldUnitStroke | BoxFeature.Layering |
            BoxFeature.CornerRadius | BoxFeature.DashShape | BoxFeature.StrokeOffset;

        private BoxSnapshot _snapshot;
        private bool _visible;
        private float _animOffset;

        private bool IsCurrentlyVisible => _visible && _snapshot.IsVisible;

        public bool IsSupported => ResolveCamera() != null;
        public bool IsVisible => IsCurrentlyVisible;
        public bool Supports(BoxFeature feature) => (Features & feature) == feature;

        private Camera ResolveCamera()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            return targetCamera;
        }

        private void Update()
        {
            if (!IsCurrentlyVisible) return;
            BoxRenderMath.AdvanceDash(ref _animOffset, _snapshot.Style);
        }

        public void ConfigureWorld(Camera worldCamera, float worldY = 0f) { targetCamera = worldCamera; this.worldY = worldY; }
        public void ConfigureScreenOverlay(Canvas canvas)
        {
            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay && canvas.worldCamera != null)
            { targetCamera = canvas.worldCamera; }
        }

        public void SetLayering(BoxLayering layering) => _snapshot.Layering = layering;
        public void SetStyle(BoxStyle style) => _snapshot.Style = style;
        public void SetDashAnimation(bool enabled, float speed, float direction, DashTimeSource timeSource)
        {
            var s = _snapshot.Style;
            s.DashAnimated = enabled; s.DashSpeed = speed;
            s.DashDirection = direction == 0f ? 1f : direction; s.DashTimeSource = timeSource;
            _snapshot.Style = s;
        }
        public void SetVisible(bool visible) => _visible = visible;
        public void Apply(in BoxSnapshot snapshot) { _snapshot = snapshot; _visible = snapshot.IsVisible; }
        public void Dispose() { _visible = false; }

        private void LateUpdate()
        {
            if (!IsCurrentlyVisible) return;
            var cam = ResolveCamera();
            if (cam == null) return;

            var style = _snapshot.Style;
            var rect = _snapshot.Rect.Rect;
            bool xz = _snapshot.Rect.Space == BoxSpace.WorldXZ;

            float opacity = BoxRenderMath.ResolveOpacity(style);
            Color fill = BoxRenderMath.WithOpacity(style.FillColor, opacity);
            Color stroke = BoxRenderMath.WithOpacity(style.StrokeColor, opacity);

            float ppu = xz
                ? BoxRenderMath.PixelsPerUnitOnXZ(cam, new Vector3(rect.center.x, worldY, rect.center.y))
                : BoxRenderMath.PixelsPerUnitFacingCamera(cam, cam.ScreenToWorldPoint(new Vector3(rect.center.x, rect.center.y, screenDistance)), screenDistance);

            // Draw units: world units for WorldXZ, screen pixels for Screen.
            float widthDraw = xz
                ? BoxRenderMath.LengthFromPixels(style.StrokeWidth, style.StrokeSpace, ppu)
                : BoxRenderMath.LengthToPixels(style.StrokeWidth, style.StrokeSpace, ppu);
            float offsetDraw = ToDrawUnits(style.StrokeOffset, style.StrokeSpace, xz, ppu);
            float lineWidthPx = xz ? widthDraw * ppu : widthDraw;
            float corner = BoxRenderMath.ResolveCornerRadius(style, rect.width, rect.height);
            float inset = widthDraw * 0.5f;
            var edge = Rect.MinMaxRect(rect.xMin + inset, rect.yMin + inset, rect.xMax - inset, rect.yMax - inset);
            bool strokeVisible = style.StrokeEnabled && stroke.a > 0.001f && widthDraw > 0.0001f
                && edge.width > 0f && edge.height > 0f;
            float pathCorner = Mathf.Max(0f, corner - inset);

            if (xz)
            {
                if (style.FillEnabled && fill.a > 0.001f)
                {
                    float fillY = worldY + _snapshot.Layering.Fill.ZOffset;
                    using (Draw.ingame.WithMatrix(Matrix4x4.Translate(new Vector3(0f, fillY, 0f))))
                    using (Draw.ingame.WithColor(fill))
                        DrawFill(Draw.ingame.xz, rect, corner, strokeVisible, widthDraw + offsetDraw);
                }
                if (strokeVisible)
                {
                    float outlineY = worldY + _snapshot.Layering.Outline.ZOffset;
                    using (Draw.ingame.WithMatrix(Matrix4x4.Translate(new Vector3(0f, outlineY, 0f))))
                        DrawOutline(Draw.ingame.xz, edge, pathCorner, style, stroke, widthDraw, lineWidthPx, xz: true, ppu);
                }
            }
            else
            {
                // Screen overlay: ALINE's InScreenSpace maps pixel coordinates onto the camera plane, exact for any lens/rotation.
                using (Draw.ingame.InScreenSpace(cam))
                {
                    if (style.FillEnabled && fill.a > 0.001f)
                        using (Draw.ingame.WithColor(fill))
                            DrawFill(Draw.ingame.xy, rect, corner, strokeVisible, widthDraw + offsetDraw);
                    if (strokeVisible)
                        DrawOutline(Draw.ingame.xy, edge, pathCorner, style, stroke, widthDraw, lineWidthPx, xz: false, ppu);
                }
            }
        }

        private static void DrawFill(CommandBuilder2D draw, Rect rect, float corner, bool strokeVisible, float strokeAndOffset)
        {
            float fillInset = strokeVisible ? Mathf.Max(0f, strokeAndOffset) : 0f;
            var r = Rect.MinMaxRect(rect.xMin + fillInset, rect.yMin + fillInset, rect.xMax - fillInset, rect.yMax - fillInset);
            if (r.width <= 0.0001f || r.height <= 0.0001f) return;

            float cr = Mathf.Clamp(corner - fillInset, 0f, 0.5f * Mathf.Min(r.width, r.height));
            if (cr <= 0.0001f)
            {
                draw.SolidRectangle(r);
                return;
            }

            // Rounded fill: full-height band between the corner centers plus the left/right bands,
            // then four quarter discs for the corners.
            draw.SolidRectangle(Rect.MinMaxRect(r.xMin + cr, r.yMin, r.xMax - cr, r.yMax));
            draw.SolidRectangle(Rect.MinMaxRect(r.xMin, r.yMin + cr, r.xMin + cr, r.yMax - cr));
            draw.SolidRectangle(Rect.MinMaxRect(r.xMax - cr, r.yMin + cr, r.xMax, r.yMax - cr));
            const float halfPi = Mathf.PI * 0.5f;
            draw.SolidCircle(new Vector2(r.xMin + cr, r.yMin + cr), cr, Mathf.PI, Mathf.PI + halfPi);
            draw.SolidCircle(new Vector2(r.xMax - cr, r.yMin + cr), cr, Mathf.PI + halfPi, Mathf.PI * 2f);
            draw.SolidCircle(new Vector2(r.xMax - cr, r.yMax - cr), cr, 0f, halfPi);
            draw.SolidCircle(new Vector2(r.xMin + cr, r.yMax - cr), cr, halfPi, Mathf.PI);
        }

        private void DrawOutline(CommandBuilder2D draw, Rect edge, float corner, in BoxStyle style, Color stroke,
                                 float widthDraw, float lineWidthPx, bool xz, float ppu)
        {
            using (Draw.ingame.WithColor(stroke))
            using (Draw.ingame.WithLineWidth(Mathf.Max(0.0001f, lineWidthPx)))
            {
                if (style.LineMode == BoxLineMode.Solid)
                {
                    DrawRoundedWire(draw, edge, corner);
                    return;
                }

                float scale = Mathf.Max(0.0001f, style.DashScale);
                float dash = style.LineMode == BoxLineMode.Dotted
                    ? widthDraw
                    : ToDrawUnits(style.DashLength, style.StrokeSpace, xz, ppu);
                float gap = style.LineMode == BoxLineMode.Dotted
                    ? widthDraw * 1.5f
                    : ToDrawUnits(style.GapLength, style.StrokeSpace, xz, ppu);
                dash = Mathf.Max(0.0001f, dash * scale);
                gap = Mathf.Max(0.0001f, gap * scale);
                float offset = ToDrawUnits(_animOffset + style.DashOffset, style.StrokeSpace, xz, ppu);

                if (style.LineMode == BoxLineMode.Dotted)
                    DrawDottedLoop(draw, edge, corner, widthDraw * 0.5f, dash, gap, offset);
                else
                    DrawDashedLoop(draw, edge, corner, dash, gap, offset,
                        style.DashShape == DashShape.Rounded ? widthDraw * 0.5f : 0f);
            }
        }

        private static void DrawRoundedWire(CommandBuilder2D draw, Rect r, float corner)
        {
            float cr = Mathf.Clamp(corner, 0f, 0.5f * Mathf.Min(r.width, r.height));
            if (cr <= 0.0001f)
            {
                // Start/end at top edge midpoint so the closure is on a straight edge, not a corner.
                var midTop = new Vector2((r.xMin + r.xMax) * 0.5f, r.yMax);
                draw.Polyline(new Vector2[]
                {
                    midTop,
                    new Vector2(r.xMax, r.yMax),
                    new Vector2(r.xMax, r.yMin),
                    new Vector2(r.xMin, r.yMin),
                    new Vector2(r.xMin, r.yMax),
                }, cycle: true);
                return;
            }

            const int Steps = 6;
            var pts = new List<Vector2>(4 * (Steps + 2));
            // Start/end at top edge midpoint so the closure is on a straight edge, not a corner.
            AddPoint(pts, new Vector2((r.xMin + r.xMax) * 0.5f, r.yMax));
            AddPoint(pts, new Vector2(r.xMax - cr, r.yMax));
            AddArcPoints(pts, new Vector2(r.xMax - cr, r.yMax - cr), cr, 0.5f * Mathf.PI, 0f, Steps);
            AddPoint(pts, new Vector2(r.xMax, r.yMin + cr));
            AddArcPoints(pts, new Vector2(r.xMax - cr, r.yMin + cr), cr, 0f, -0.5f * Mathf.PI, Steps);
            AddPoint(pts, new Vector2(r.xMin + cr, r.yMin));
            AddArcPoints(pts, new Vector2(r.xMin + cr, r.yMin + cr), cr, -0.5f * Mathf.PI, -Mathf.PI, Steps);
            AddPoint(pts, new Vector2(r.xMin, r.yMax - cr));
            AddArcPoints(pts, new Vector2(r.xMin + cr, r.yMax - cr), cr, Mathf.PI, 0.5f * Mathf.PI, Steps);
            AddPoint(pts, new Vector2(r.xMin + cr, r.yMax));
            if (pts.Count > 1 && (pts[pts.Count - 1] - pts[0]).sqrMagnitude < 0.000001f)
                pts.RemoveAt(pts.Count - 1);
            draw.Polyline(pts, cycle: true);
        }

        private static void AddPoint(List<Vector2> pts, Vector2 p)
        {
            if (pts.Count == 0 || (pts[pts.Count - 1] - p).sqrMagnitude > 0.000001f)
                pts.Add(p);
        }

        private static void AddArcPoints(List<Vector2> pts, Vector2 center, float radius, float a0, float a1, int steps)
        {
            for (int i = 1; i <= steps; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)steps);
                AddPoint(pts, center + radius * new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
            }
        }

        private static float ToDrawUnits(float value, StrokeSpace space, bool xz, float ppu)
            => xz
                ? BoxRenderMath.LengthFromPixels(value, space, ppu)
                : BoxRenderMath.LengthToPixels(value, space, ppu);

        private static void DrawDashedLoop(CommandBuilder2D draw, Rect r, float corner, float dash, float gap, float offset, float capRadius)
        {
            float perimeter = BoxRenderMath.RoundedRectPerimeterLength(r, corner);
            float period = dash + gap;
            if (perimeter <= 0.0001f || dash <= 0f || period <= 0.0001f) return;

            // Keep the loop bounded by scaling the pattern up instead of truncating the outline.
            const int MaxDashes = 2048;
            float minPeriod = perimeter / MaxDashes;
            if (period < minPeriod)
            {
                dash *= minPeriod / period;
                period = minPeriod;
            }

            float phase = offset % period;
            if (phase < 0f) phase += period;

            // Start one period before 0 so a dash crossing the start corner is split into two clips.
            int dashes = 0;
            for (float start = phase - period; start < perimeter && dashes < MaxDashes; start += period, dashes++)
            {
                float s0 = Mathf.Max(start, 0f);
                float s1 = Mathf.Min(start + dash, perimeter);
                if (s1 <= s0) continue;
                DrawSpan(draw, r, corner, s0, s1);
                if (capRadius > 0.0001f)
                {
                    draw.SolidCircle(BoxRenderMath.RoundedRectPerimeterPoint(r, corner, s0), capRadius);
                    draw.SolidCircle(BoxRenderMath.RoundedRectPerimeterPoint(r, corner, s1), capRadius);
                }
            }
        }

        private static void DrawSpan(CommandBuilder2D draw, Rect r, float corner, float s0, float s1)
        {
            float len = s1 - s0;
            if (len <= 0.0001f) return;
            int steps = Mathf.Clamp(Mathf.CeilToInt(len), 1, 16);
            Vector2 prev = BoxRenderMath.RoundedRectPerimeterPoint(r, corner, s0);
            for (int i = 1; i <= steps; i++)
            {
                Vector2 next = BoxRenderMath.RoundedRectPerimeterPoint(r, corner, s0 + len * i / steps);
                draw.Line(prev, next);
                prev = next;
            }
        }

        private static void DrawDottedLoop(CommandBuilder2D draw, Rect r, float corner, float radius, float dash, float gap, float offset)
        {
            float perimeter = BoxRenderMath.RoundedRectPerimeterLength(r, corner);
            float period = dash + gap;
            if (perimeter <= 0.0001f || period <= 0.0001f || radius <= 0f) return;

            const int MaxDots = 2048;
            period = Mathf.Max(period, perimeter / MaxDots);
            float phase = offset % period;
            if (phase < 0f) phase += period;
            int dots = 0;
            for (float s = phase; s < perimeter && dots < MaxDots; s += period, dots++)
                draw.SolidCircle(BoxRenderMath.RoundedRectPerimeterPoint(r, corner, s), radius);
        }
    }
}
