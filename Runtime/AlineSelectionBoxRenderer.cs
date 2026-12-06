using Drawing;
using UnityEngine;

namespace MUD.Modules.SelectionBox.Render.Aline
{
    /// <summary>
    /// Thin ALINE adapter. Solid fill + outline; dashed stroke; no CPU mesh. Works on Screen or world XZ.
    /// ALINE <c>Draw.ingame</c> batches; we draw in <see cref="LateUpdate"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("MUD/SelectionBox/ALINE Selection Box Renderer")]
    public sealed class AlineSelectionBoxRenderer : MonoBehaviour, ISelectionBoxRenderer, IWorldRectCapable, IScreenOverlayCapable, ISpriteLayeredCapable, IStyleCapable, IDashAnimatedCapable
    {
        [SerializeField] private Camera targetCamera;
        [SerializeField] private float worldY = 0f;
        [SerializeField] private float screenDistance = 10f;

        private const SelectionBoxFeature Features =
            SelectionBoxFeature.Screen | SelectionBoxFeature.WorldXZ |
            SelectionBoxFeature.Fill | SelectionBoxFeature.Stroke |
            SelectionBoxFeature.DashedStroke | SelectionBoxFeature.AnimatedDash |
            SelectionBoxFeature.ScreenPixelStroke | SelectionBoxFeature.WorldUnitStroke | SelectionBoxFeature.Layering;

        private SelectionBoxSnapshot _snapshot;
        private bool _visible;
        private float _dashOffset;
        private Camera _cachedMainCamera;

        public bool IsSupported => true;
        public bool IsVisible => _visible;
        public bool Supports(SelectionBoxFeature feature) => (Features & feature) == feature;

        private Camera Cam => targetCamera != null ? targetCamera : (_cachedMainCamera != null ? _cachedMainCamera : (_cachedMainCamera = Camera.main));

        private void Update()
        {
            if (!_visible) return;
            var s = _snapshot.Style;
            if (s.LineMode == SelectionBoxLineMode.Solid || !s.DashAnimated) return;
            float dt = s.DashTimeSource == DashTimeSource.UnscaledDeltaTime ? Time.unscaledDeltaTime
                     : s.DashTimeSource == DashTimeSource.Manual ? 0f : Time.deltaTime;
            _dashOffset += dt * s.DashSpeed * (s.DashDirection == 0f ? 1f : Mathf.Sign(s.DashDirection));
        }

        public void ConfigureWorld(Camera worldCamera, float worldY = 0f) { targetCamera = worldCamera; _cachedMainCamera = null; this.worldY = worldY; }
        public void ConfigureScreenOverlay(Canvas canvas)
        {
            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay && canvas.worldCamera != null)
            { targetCamera = canvas.worldCamera; _cachedMainCamera = null; }
        }

        public void SetLayering(SelectionBoxLayering layering) => _snapshot.Layering = layering;
        public void SetStyle(SelectionBoxStyle style) { _snapshot.Style = style; _dashOffset = style.DashOffset; }
        public void SetDashAnimation(bool enabled, float speed, float direction, DashTimeSource timeSource)
        {
            var s = _snapshot.Style;
            s.DashAnimated = enabled; s.DashSpeed = speed;
            s.DashDirection = direction == 0f ? 1f : direction; s.DashTimeSource = timeSource;
            _snapshot.Style = s;
        }
        public void SetVisible(bool visible) => _visible = visible;
        public void Apply(in SelectionBoxSnapshot snapshot) { _snapshot = snapshot; _visible = snapshot.IsVisible; _dashOffset = snapshot.Style.DashOffset; }
        public void Dispose() { if (this != null) Destroy(gameObject); }

        private void LateUpdate()
        {
            if (!_visible || !_snapshot.IsVisible) return;
            var cam = Cam;
            if (cam == null) return;

            var style = _snapshot.Style;
            float opacity = SelectionBoxRenderMath.ResolveOpacity(style);
            Color fill = SelectionBoxRenderMath.WithOpacity(style.FillColor, opacity);
            Color stroke = SelectionBoxRenderMath.WithOpacity(style.StrokeColor, opacity);
            float strokeWidth = Mathf.Max(0.0001f, style.StrokeWidth);
            bool xz = _snapshot.Rect.Space == SelectionBoxSpace.WorldXZ;

            Rect rect = GetWorldRect(cam);
            float y = worldY + _snapshot.Layering.Outline.ZOffset;

            // px -> world for stroke width + dash
            float ppu = 1f;
            Vector3 center = xz ? new Vector3(rect.center.x, y, rect.center.y) : cam.ScreenToWorldPoint(new Vector3(rect.center.x, rect.center.y, screenDistance));
            ppu = xz ? SelectionBoxRenderMath.PixelsPerUnitOnXZ(cam, center) : SelectionBoxRenderMath.PixelsPerUnitFacingCamera(cam, center, screenDistance);
            if (style.StrokeSpace == StrokeSpace.ScreenPixels && ppu > SelectionBoxRenderMath.MinSize)
            { strokeWidth /= ppu; }

            // ALINE 2D draws in its own space; use `.xy` for screen/flat and `.xz` for worldXZ
            var draw = xz ? Draw.ingame.xz : Draw.ingame.xy;

            // --- fill ---
            if (style.FillEnabled && fill.a > 0.001f)
            {
                using (Draw.ingame.WithColor(fill))
                    draw.SolidRectangle(new Rect(rect.xMin, rect.yMin, rect.width, rect.height));
            }

            // --- outline ---
            if (style.StrokeEnabled && stroke.a > 0.001f)
            {
                using (Draw.ingame.WithLineWidth(strokeWidth))
                using (Draw.ingame.WithColor(stroke))
                {
                    var r = new Rect(rect.xMin, rect.yMin, rect.width, rect.height);
                    if (style.LineMode == SelectionBoxLineMode.Solid)
                    {
                        draw.WireRectangle(r);
                    }
                    else
                    {
                        float dash = Mathf.Max(0.0001f, style.DashLength);
                        float gap = Mathf.Max(0.0001f, style.GapLength);
                        if (style.StrokeSpace == StrokeSpace.ScreenPixels && ppu > SelectionBoxRenderMath.MinSize) { dash /= ppu; gap /= ppu; }
                        if (style.LineMode == SelectionBoxLineMode.Dotted) { dash = Mathf.Max(0.0001f, strokeWidth); gap = dash * 1.5f; }
                        float scale = Mathf.Max(0.0001f, style.DashScale);
                        dash *= scale; gap *= scale;
                        float offset = _dashOffset + style.DashOffset;

                        // draw dashed edges
                        Vector2 a = new Vector2(r.xMin, r.yMin), b = new Vector2(r.xMin, r.yMax), c = new Vector2(r.xMax, r.yMax), d = new Vector2(r.xMax, r.yMin);
                        DrawDashed(draw, a, b, dash, gap, offset);
                        DrawDashed(draw, b, c, dash, gap, offset);
                        DrawDashed(draw, c, d, dash, gap, offset);
                        DrawDashed(draw, d, a, dash, gap, offset);
                    }
                }
            }
        }

        private static void DrawDashed(Drawing.CommandBuilder2D draw, Vector2 from, Vector2 to, float dash, float gap, float offset)
        {
            Vector2 dir = to - from;
            float len = dir.magnitude;
            if (len <= 0.0001f) return;
            dir /= len;
            float period = dash + gap;
            float t = -((offset % period) + period) % period;
            while (t < len)
            {
                float s0 = Mathf.Max(t, 0f);
                float s1 = Mathf.Min(t + dash, len);
                if (s1 > s0) draw.Line(from + dir * s0, from + dir * s1);
                t += period;
            }
        }

        private Rect GetWorldRect(Camera cam)
        {
            var sr = _snapshot.Rect.Rect;
            if (_snapshot.Rect.Space == SelectionBoxSpace.WorldXZ)
                return sr;
            // screen -> world on the camera plane at screenDistance
            var bl = cam.ScreenToWorldPoint(new Vector3(sr.xMin, sr.yMin, screenDistance));
            var tr = cam.ScreenToWorldPoint(new Vector3(sr.xMax, sr.yMax, screenDistance));
            return Rect.MinMaxRect(Mathf.Min(bl.x, tr.x), Mathf.Min(bl.y, tr.y), Mathf.Max(bl.x, tr.x), Mathf.Max(bl.y, tr.y));
        }
    }
}

