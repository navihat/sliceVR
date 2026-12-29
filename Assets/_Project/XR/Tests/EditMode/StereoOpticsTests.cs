using NUnit.Framework;
using SliceVR.Core;
using UnityEngine;

namespace SliceVR.XR.Tests
{
    public sealed class StereoOpticsTests
    {
        private static readonly Rect Left = new Rect(0, 0, .5f, 1);
        private static readonly Rect Right = new Rect(.5f, 0, .5f, 1);
        private static readonly Vector2 ScreenSize = new Vector2(3040, 1440);

        [TestCase(58.5f, 6.75f)]
        [TestCase(64.5f, 3.75f)]
        [TestCase(70.5f, 0.75f)]
        public void CentersMatchPhysicalLenses(float lens, float inset)
        {
            var p = new OpticalProfile(144, true, lens);
            var a = StereoOptics.Center(p, false, ScreenSize, Left);
            var b = StereoOptics.Center(p, true, ScreenSize, Right);
            Assert.That((a.x - .25f) * 144, Is.EqualTo(inset).Within(.001));
            Assert.That((b.x - .75f) * 144, Is.EqualTo(-inset).Within(.001));
            Assert.That((b.x - a.x) * 144, Is.EqualTo(lens).Within(.001));
        }

        [TestCase(2, -1)]
        [TestCase(-3, 4)]
        [TestCase(0, 0)]
        public void ProjectedAxisHitsTargetWithoutChangingDepthOrFov(float x, float y)
        {
            var original = Matrix4x4.Perspective(80, 1.05f, .05f, 1000);
            var p = new OpticalProfile(144, true, 64.5f, x, y);
            foreach (var viewport in new[] { new Rect(.01f, .01f, .485f, .98f), Right })
            {
                var center = StereoOptics.Center(p, viewport == Right, ScreenSize, viewport);
                var m = StereoOptics.Project(original, viewport, center);
                var clip = m * new Vector4(0, 0, -2.55f, 1);
                var screen = viewport.center + new Vector2(clip.x * viewport.width, clip.y * viewport.height) / (2 * clip.w);
                Assert.That((screen.x - .5f) * 144, Is.EqualTo(x + (viewport == Right ? 32.25f : -32.25f)).Within(.001));
                Assert.That((screen.y - .5f) * 144 * ScreenSize.y / ScreenSize.x, Is.EqualTo(y).Within(.001));
                Assert.AreEqual(original.m00, m.m00);
                Assert.AreEqual(original.m11, m.m11);
                Assert.AreEqual(original.GetRow(2), m.GetRow(2));
            }
        }

        [Test]
        public void DisabledMatchingOrInvalidGeometryUsesOriginalProjection()
        {
            var original = Matrix4x4.Perspective(80, 1, .05f, 1000);
            foreach (var p in new[] { new OpticalProfile(144, false), new OpticalProfile(129, true),
                         new OpticalProfile(0, true), new OpticalProfile(144, true, float.NaN) })
            {
                var center = StereoOptics.Center(p, false, ScreenSize, Left);
                Assert.AreEqual(original, StereoOptics.Project(original, Left, center));
            }
            Assert.AreEqual(original, StereoOptics.Project(original, default, Vector2.zero));
            Assert.AreEqual(Left.center, StereoOptics.Center(new OpticalProfile(144, true), false, Vector2.zero, Left));
        }

        [TestCase("Google Pixel 4 XL")]
        [TestCase("Pixel 4 XL")]
        public void PixelKeepsApprovedProfile(string model)
        {
            var p = StereoOptics.DefaultFor(model);
            Assert.AreEqual(new OpticalProfile(144, true, 64.5f, 0, 0), p);
            var center = StereoOptics.Center(p, false, ScreenSize, Left);
            Assert.That(center.x, Is.EqualTo(.25f + 3.75f / 144f).Within(.00001f));
            Assert.That(center.y, Is.EqualTo(.5f));
        }

        [TestCase(null)]
        [TestCase("Pixel 4")]
        public void UnknownDisplayKeepsViewportCenter(string model)
        {
            var p = StereoOptics.DefaultFor(model);
            Assert.IsFalse(p.Enabled);
            Assert.AreEqual(Right.center, StereoOptics.Center(p, true, ScreenSize, Right));
        }
    }
}
