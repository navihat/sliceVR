using NUnit.Framework;
using UnityEngine;

namespace SliceVR.UI.Tests
{
    public class MockLabBackendTests
    {
        [Test]
        public void Paraboloid_ContourAtZ1_ProducesCircleOfRadiusOne()
        {
            var presets = FunctionCatalog.CreateDefaultPresets();
            var paraboloid = presets[1]; // x^2 + y^2

            var backend = new MockLabBackend();
            Assert.That(backend.SetFunction(paraboloid, 1f), Is.Null);
            backend.SetSliceAxis(SliceAxisType.Z);
            backend.SetSliceValue(1f);

            var plot = backend.GetCurrentSlicePlot();
            Assert.That(plot.HorizontalAxisLabel, Is.EqualTo("x"));
            Assert.That(plot.VerticalAxisLabel, Is.EqualTo("y"));
            Assert.That(plot.Segments.Count, Is.GreaterThan(8));

            foreach (var segment in plot.Segments)
            {
                foreach (var pt in segment)
                {
                    var radius = pt.magnitude;
                    Assert.That(radius, Is.EqualTo(1f).Within(0.05f));
                }
            }
        }

        [Test]
        public void Saddle_SliceX1_GeneratesExpectedFormulaAndCurve()
        {
            var presets = FunctionCatalog.CreateDefaultPresets();
            var saddle = presets[0]; // x^2 - y^2

            var backend = new MockLabBackend();
            backend.SetFunction(saddle, 1f);
            backend.SetSliceAxis(SliceAxisType.X);
            backend.SetSliceValue(1f);

            var plot = backend.GetCurrentSlicePlot();
            Assert.That(plot.FormulaText, Does.Contain("x = 1.00"));
            Assert.That(plot.FormulaText, Does.Contain("1.00 − y²"));
            Assert.That(plot.Segments.Count, Is.GreaterThanOrEqualTo(1));
        }
    }
}
