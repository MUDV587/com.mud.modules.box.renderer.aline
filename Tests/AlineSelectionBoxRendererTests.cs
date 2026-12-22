using NUnit.Framework;
using UnityEngine;

namespace MUD.Modules.SelectionBox.Renderer.Aline.Tests
{
    public sealed class AlineSelectionBoxRendererTests
    {
        private static SelectionBoxSnapshot Snapshot(bool visible)
        {
            return new SelectionBoxSnapshot
            {
                Rect = visible
                    ? new SelectionBoxRectData { State = SelectionBoxState.Dragging, Space = SelectionBoxSpace.Screen, Rect = new Rect(0f, 0f, 10f, 10f) }
                    : SelectionBoxRectData.Hidden,
                Style = SelectionBoxStyle.DefaultScreen,
                Layering = SelectionBoxLayering.Default,
            };
        }

        [Test]
        public void IsSupported_Requires_Target_Camera()
        {
            var go = new GameObject("AlineSelectionBoxRendererTest");
            var camGo = new GameObject("AlineSelectionBoxRendererTestCamera");
            var r = go.AddComponent<AlineSelectionBoxRenderer>();
            var cam = camGo.AddComponent<Camera>();
            try
            {
                Assert.IsFalse(r.IsSupported);
                r.ConfigureWorld(cam);
                Assert.IsTrue(r.IsSupported);
                r.ConfigureWorld(null);
                Assert.IsFalse(r.IsSupported);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(camGo);
            }
        }

        [Test]
        public void Visibility_Follows_Snapshot_And_SetVisible_Gate()
        {
            var go = new GameObject("AlineSelectionBoxRendererTest");
            var r = go.AddComponent<AlineSelectionBoxRenderer>();
            try
            {
                Assert.IsFalse(r.IsVisible);
                r.Apply(Snapshot(true));
                Assert.IsTrue(r.IsVisible);
                r.SetVisible(false);
                Assert.IsFalse(r.IsVisible);
                r.SetVisible(true);
                Assert.IsTrue(r.IsVisible);
                r.Apply(Snapshot(false));
                Assert.IsFalse(r.IsVisible);
                r.SetVisible(true);
                Assert.IsFalse(r.IsVisible);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Dispose_DoesNotDestroyHost()
        {
            var go = new GameObject("AlineSelectionBoxRendererDisposeTest");
            var r = go.AddComponent<AlineSelectionBoxRenderer>();
            try
            {
                r.Apply(Snapshot(true));
                Assert.IsTrue(r.IsVisible);

                r.Dispose();

                Assert.IsTrue(go != null, "Dispose must not destroy the host GameObject");
                Assert.IsFalse(r.IsVisible);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
