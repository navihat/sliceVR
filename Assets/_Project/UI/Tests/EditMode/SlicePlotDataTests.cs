using NUnit.Framework;

namespace SliceVR.UI.Tests
{
    public class SlicePlotDataTests
    {
        // c = −0.5 để phân biệt c với c² = 0.25; p = −1 để kiểm tra dấu ngoặc quanh số âm.
        [TestCase(0, SliceAxisType.X, "x = -0.50  →  z = 0.25 − y²")]
        [TestCase(0, SliceAxisType.Y, "y = -0.50  →  z = x² − 0.25")]
        [TestCase(0, SliceAxisType.Z, "z = -0.50  →  x² − y² = -0.50")]
        [TestCase(1, SliceAxisType.X, "x = -0.50  →  z = 0.25 + y²")]
        [TestCase(1, SliceAxisType.Y, "y = -0.50  →  z = x² + 0.25")]
        [TestCase(1, SliceAxisType.Z, "z = -0.50  →  x² + y² = -0.50")]
        [TestCase(2, SliceAxisType.X, "x = -0.50  →  z = sin(-0.50)·cos(y)")]
        [TestCase(2, SliceAxisType.Y, "y = -0.50  →  z = sin(x)·cos(-0.50)")]
        [TestCase(2, SliceAxisType.Z, "z = -0.50  →  sin(x)·cos(y) = -0.50")]
        [TestCase(3, SliceAxisType.X, "x = -0.50  →  z = √(0.25 + y²)")]
        [TestCase(3, SliceAxisType.Y, "y = -0.50  →  z = √(x² + 0.25)")]
        [TestCase(3, SliceAxisType.Z, "z = -0.50  →  √(x² + y²) = -0.50")]
        [TestCase(4, SliceAxisType.X, "x = -0.50  →  z = 0.25 + (-1)·y²")]
        [TestCase(4, SliceAxisType.Y, "y = -0.50  →  z = x² + (-1)·0.25")]
        [TestCase(4, SliceAxisType.Z, "z = -0.50  →  x² + (-1)·y² = -0.50")]
        public void BuildFormulaText_SubstitutesSliceValue(int presetIndex, SliceAxisType axis, string expected)
        {
            var preset = FunctionCatalog.CreateDefaultPresets()[presetIndex];

            Assert.That(SlicePlotData.BuildFormulaText(preset, axis, -0.5f, -1f), Is.EqualTo(expected));
        }
    }
}
