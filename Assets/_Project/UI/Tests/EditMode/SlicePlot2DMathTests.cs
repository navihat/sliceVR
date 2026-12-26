using NUnit.Framework;
using UnityEngine;

namespace SliceVR.UI.Tests
{
    public class SlicePlot2DMathTests
    {
        [Test]
        public void MapToRect_MapsOriginToCenter()
        {
            var rect = new Rect(-100f, -50f, 200f, 100f);
            var mapped = SlicePlot2DMath.MapToRect(Vector2.zero, -2f, 2f, -4f, 4f, rect, padding: 10f);

            Assert.That(mapped.x, Is.EqualTo(0f).Within(1e-3f));
            Assert.That(mapped.y, Is.EqualTo(0f).Within(1e-3f));
        }

        [Test]
        public void MapToRect_RespectsPaddingAtCorners()
        {
            var rect = new Rect(0f, 0f, 200f, 100f);
            var bottomLeft = SlicePlot2DMath.MapToRect(new Vector2(-2f, -4f), -2f, 2f, -4f, 4f, rect, padding: 20f);
            var topRight = SlicePlot2DMath.MapToRect(new Vector2(2f, 4f), -2f, 2f, -4f, 4f, rect, padding: 20f);

            Assert.That(bottomLeft.x, Is.EqualTo(20f).Within(1e-3f));
            Assert.That(bottomLeft.y, Is.EqualTo(20f).Within(1e-3f));
            Assert.That(topRight.x, Is.EqualTo(180f).Within(1e-3f));
            Assert.That(topRight.y, Is.EqualTo(80f).Within(1e-3f));
        }

        [Test]
        public void IsFinite_RejectsNaNAndInfinity()
        {
            Assert.That(SlicePlot2DMath.IsFinite(new Vector2(1f, -2f)), Is.True);
            Assert.That(SlicePlot2DMath.IsFinite(new Vector2(float.NaN, 0f)), Is.False);
            Assert.That(SlicePlot2DMath.IsFinite(new Vector2(0f, float.PositiveInfinity)), Is.False);
        }
    }
}
