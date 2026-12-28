using NUnit.Framework;
using UnityEngine;

namespace SliceVR.Graphing.Tests
{
    public sealed class SectionGeometryTests
    {
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void CutLiesOnBothTriangleAndPlane(int component)
        {
            var a = Vector3.zero;
            var b = Vector3.one;
            var c = Vector3.up * 2;
            Assert.IsTrue(SectionGeometry.Intersect(a, b, c, component, .5f, out var p, out var q));
            Assert.AreEqual(.5f, p[component], 1e-5f);
            Assert.AreEqual(.5f, q[component], 1e-5f);
            Assert.AreEqual(p.x, p.z, 1e-5f);
            Assert.AreEqual(q.x, q.z, 1e-5f);
            Assert.AreNotEqual(p, q);
        }

        [Test]
        public void CoincidentEdgeIsVisibleButSinglePointIsNotALine()
        {
            Assert.IsTrue(SectionGeometry.Intersect(Vector3.zero, Vector3.right, Vector3.up,
                1, 0, out _, out _));
            Assert.IsFalse(SectionGeometry.Intersect(Vector3.zero, Vector3.right, Vector3.up,
                1, 1, out _, out _));
            Assert.IsFalse(SectionGeometry.Intersect(Vector3.zero, Vector3.right, Vector3.up,
                1, 2, out _, out _));
        }
    }
}
