using NUnit.Framework;
using UnityEngine;
using MUD.Modules.Box;

namespace MUD.Modules.Box.Renderer.Aline.Tests
{
    public sealed class CapabilityMatrixTests
    {
        [Test]
        public void Supports_Exact_Matrix()
        {
            var go = new GameObject("SelectionBoxCapabilityTest");
            var r = go.AddComponent<AlineSelectionBoxRenderer>();
            try
            {
                var expected = new[]
                {
                    BoxFeature.Screen,
                    BoxFeature.WorldXZ,
                    BoxFeature.Fill,
                    BoxFeature.Stroke,
                    BoxFeature.DashedStroke,
                    BoxFeature.AnimatedDash,
                    BoxFeature.ScreenPixelStroke,
                    BoxFeature.WorldUnitStroke,
                    BoxFeature.Layering,
                    BoxFeature.CornerRadius,
                    BoxFeature.DashShape,
                    BoxFeature.StrokeOffset,
                };

                foreach (BoxFeature f in System.Enum.GetValues(typeof(BoxFeature)))
                {
                    if (f == BoxFeature.None) continue;
                    bool want = System.Array.IndexOf(expected, f) >= 0;
                    Assert.AreEqual(want, r.Supports(f), f.ToString());
                }

                Assert.IsTrue(r.Supports(BoxFeature.Screen | BoxFeature.Stroke));
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
