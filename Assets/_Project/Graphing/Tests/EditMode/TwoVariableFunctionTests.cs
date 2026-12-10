using System;
using NUnit.Framework;

namespace SliceVR.Graphing.Tests
{
    /// <summary>S1-07: biểu thức z = f(x, y), với y khai báo là hệ số của CompiledFunction.</summary>
    public class TwoVariableFunctionTests
    {
        private const double Tolerance = 1e-9;

        private static double Evaluate(string input, double x, double y)
        {
            Assert.IsTrue(CompiledFunction.TryCompile(input, out var function, out var error,
                SurfaceRenderer.SecondVariable), error);
            function.SetParameter(SurfaceRenderer.SecondVariable, y);
            return function.Evaluate(x);
        }

        [TestCase("xy", 2.0, 3.0, 6.0)]
        [TestCase("x^2 - y^2", 2.0, 3.0, -5.0)]
        [TestCase("x² + y²", 1.0, 2.0, 5.0)]
        [TestCase("2xy + 1", 1.5, 2.0, 7.0)]
        public void Evaluate_Polynomial_ReturnsExpectedValue(string input, double x, double y, double expected)
        {
            Assert.AreEqual(expected, Evaluate(input, x, y), Tolerance);
        }

        [Test]
        public void Evaluate_SinXCosY_ReadsAsProduct()
        {
            const double x = 0.7;
            const double y = 1.3;
            var expected = Math.Sin(x) * Math.Cos(y);
            Assert.AreEqual(expected, Evaluate("sin(x)cos(y)", x, y), Tolerance);
            Assert.AreEqual(expected, Evaluate("sin x cos y", x, y), Tolerance);
        }

        [Test]
        public void Evaluate_ChangingY_UpdatesResult()
        {
            Assert.IsTrue(CompiledFunction.TryCompile("x + y", out var function, out _,
                SurfaceRenderer.SecondVariable));
            function.SetParameter(SurfaceRenderer.SecondVariable, 1.0);
            Assert.AreEqual(3.0, function.Evaluate(2.0), Tolerance);
            function.SetParameter(SurfaceRenderer.SecondVariable, -4.0);
            Assert.AreEqual(-2.0, function.Evaluate(2.0), Tolerance);
        }

        [Test]
        public void TryCompile_WithoutDeclaringY_Fails()
        {
            Assert.IsFalse(CompiledFunction.TryCompile("x + y", out _, out var error));
            Assert.IsNotNull(error);
        }
    }
}
