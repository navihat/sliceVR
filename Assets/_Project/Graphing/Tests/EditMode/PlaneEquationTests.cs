using NUnit.Framework;
using SliceVR.Core;
using UnityEngine;

namespace SliceVR.Graphing.Tests
{
    public sealed class PlaneEquationTests
    {
        [TestCase("x + z = 1", 1f, 0f, 1f, 1f)]
        [TestCase("2x - y + 3z = 4", 2f, -1f, 3f, 4f)]
        [TestCase("z = x + 1", -1f, 0f, 1f, 1f)]
        [TestCase("2(x+y)=z/2", 2f, 2f, -0.5f, 0f)]
        [TestCase("1 = x", -1f, 0f, 0f, -1f)]
        [TestCase("0,5x = 1.5", 0.5f, 0f, 0f, 1.5f)]
        public void Parse_ReadsCoefficients(string text, float a, float b, float c, float d)
        {
            Assert.IsNull(PlaneEquation.Parse(text, out var normal, out var value));
            Assert.AreEqual(a, normal.x, 1e-5f);
            Assert.AreEqual(b, normal.y, 1e-5f);
            Assert.AreEqual(c, normal.z, 1e-5f);
            Assert.AreEqual(d, value, 1e-5f);
        }

        [TestCase("")]
        [TestCase("x + z")]
        [TestCase("x = y = z")]
        [TestCase("x =")]
        [TestCase("x^2 + z = 1")]
        [TestCase("xy = 1")]
        [TestCase("sin(x) = z")]
        [TestCase("|x| = 1")]
        [TestCase("1/x = z")]
        [TestCase("1 = 2")]
        [TestCase("x = x")]
        [TestCase("x + w = 1")]
        public void Parse_InvalidPlane_ReturnsError(string text) =>
            Assert.IsNotEmpty(PlaneEquation.Parse(text, out _, out _));

        [Test]
        public void Frame_OfAxisPlanes_KeepsUsual2DAxes()
        {
            Vector3 x = new Vector3(1, 0, 0), y = new Vector3(0, 1, 0), z = new Vector3(0, 0, 1);
            AssertFrame(SectionAxis.X, y, z);
            AssertFrame(SectionAxis.Y, x, z);
            AssertFrame(SectionAxis.Z, x, y);
        }

        private static void AssertFrame(SectionAxis axis, Vector3 u, Vector3 v)
        {
            var frame = new SectionFrame(SectionFrame.AxisNormal(axis));
            Assert.Less((frame.U - u).magnitude, 1e-6f, axis + " U");
            Assert.Less((frame.V - v).magnitude, 1e-6f, axis + " V");
        }

        [TestCase(1f, 2f, 3f)]
        [TestCase(-2f, 1f, 0f)]
        [TestCase(0f, 0f, -5f)]
        public void Frame_IsOrthonormal(float a, float b, float c)
        {
            var frame = new SectionFrame(new Vector3(a, b, c));
            Assert.AreEqual(1f, frame.Normal.magnitude, 1e-5f);
            Assert.AreEqual(1f, frame.U.magnitude, 1e-5f);
            Assert.AreEqual(1f, frame.V.magnitude, 1e-5f);
            Assert.AreEqual(0f, Vector3.Dot(frame.U, frame.V), 1e-5f);
            Assert.AreEqual(0f, Vector3.Dot(frame.U, frame.Normal), 1e-5f);
            Assert.AreEqual(0f, Vector3.Dot(frame.V, frame.Normal), 1e-5f);
        }
    }
}
