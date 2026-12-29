using NUnit.Framework;
using UnityEngine;

namespace SliceVR.UI.Tests
{
    public class UIAttentionFaderTests
    {
        [Test]
        public void ComputeTargetAlpha_WithinActiveUiArc_ReturnsFullOpacity()
        {
            Assert.That(UIAttentionFader.ComputeTargetAlpha(0f, 62f, 92f, 0.25f), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(UIAttentionFader.ComputeTargetAlpha(48f, 62f, 92f, 0.25f), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(UIAttentionFader.ComputeTargetAlpha(62f, 62f, 92f, 0.25f), Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void ComputeTargetAlpha_BeyondFullDimAngle_ReturnsDimmedAlpha()
        {
            Assert.That(UIAttentionFader.ComputeTargetAlpha(92f, 62f, 92f, 0.25f), Is.EqualTo(0.25f).Within(1e-4f));
            Assert.That(UIAttentionFader.ComputeTargetAlpha(135f, 62f, 92f, 0.25f), Is.EqualTo(0.25f).Within(1e-4f));
            Assert.That(UIAttentionFader.ComputeTargetAlpha(180f, 62f, 92f, 0.25f), Is.EqualTo(0.25f).Within(1e-4f));
        }

        [Test]
        public void ComputeTargetAlpha_InTransitionZone_InterpolatesSmoothly()
        {
            var midAlpha = UIAttentionFader.ComputeTargetAlpha(77f, 62f, 92f, 0.25f);
            Assert.That(midAlpha, Is.EqualTo(0.625f).Within(1e-3f));
        }

        [Test]
        public void ApplyAlphaImmediate_UpdatesAllConfiguredCanvasGroups()
        {
            var root = new GameObject("FaderTestRoot");
            var child1 = new GameObject("CanvasA");
            var child2 = new GameObject("CanvasB");
            try
            {
                var fader = root.AddComponent<UIAttentionFader>();
                var g1 = child1.AddComponent<CanvasGroup>();
                var g2 = child2.AddComponent<CanvasGroup>();

                fader.Configure(new[] { g1, g2 });
                fader.ApplyAlphaImmediate(0.35f);

                Assert.That(fader.CurrentAlpha, Is.EqualTo(0.35f).Within(1e-4f));
                Assert.That(g1.alpha, Is.EqualTo(0.35f).Within(1e-4f));
                Assert.That(g2.alpha, Is.EqualTo(0.35f).Within(1e-4f));
            }
            finally
            {
                Object.DestroyImmediate(child2);
                Object.DestroyImmediate(child1);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ComputePanelDirectionFlat_TracksMovedPanelWorldPosition()
        {
            var dir = UIAttentionFader.ComputePanelDirectionFlat(
                new Vector3(0f, 0f, 0f),
                new Vector3(2f, 0.5f, 0f),
                Vector3.forward);

            Assert.That(dir.x, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(dir.y, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(dir.z, Is.EqualTo(0f).Within(1e-4f));
        }
    }
}
