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
            var normal = Vector3.zero;
            normal[component] = 1f;
            Assert.IsTrue(SectionGeometry.Intersect(a, b, c, normal, .5f, out var p, out var q));
            Assert.AreEqual(.5f, p[component], 1e-5f);
            Assert.AreEqual(.5f, q[component], 1e-5f);
            Assert.AreEqual(p.x, p.z, 1e-5f);
            Assert.AreEqual(q.x, q.z, 1e-5f);
            Assert.AreNotEqual(p, q);
        }

        [Test]
        public void TiltedCut_LiesOnPlaneAndTriangle()
        {
            // Tam giác nằm trên mặt y = 0, cắt bởi x + z = 1 (dạng chuẩn hóa).
            var normal = new Vector3(1, 0, 1).normalized;
            var offset = 1f / Mathf.Sqrt(2f);
            Assert.IsTrue(SectionGeometry.Intersect(Vector3.zero, Vector3.right * 2, Vector3.forward * 2,
                normal, offset, out var p, out var q));
            Assert.AreEqual(1f, p.x + p.z, 1e-5f);
            Assert.AreEqual(1f, q.x + q.z, 1e-5f);
            Assert.AreEqual(Mathf.Sqrt(2f), (q - p).magnitude, 1e-5f);
        }

        [Test]
        public void CoincidentEdgeIsVisibleButSinglePointIsNotALine()
        {
            Assert.IsTrue(SectionGeometry.Intersect(Vector3.zero, Vector3.right, Vector3.up,
                Vector3.up, 0, out _, out _));
            Assert.IsFalse(SectionGeometry.Intersect(Vector3.zero, Vector3.right, Vector3.up,
                Vector3.up, 1, out _, out _));
            Assert.IsFalse(SectionGeometry.Intersect(Vector3.zero, Vector3.right, Vector3.up,
                Vector3.up, 2, out _, out _));
        }
    }
}
