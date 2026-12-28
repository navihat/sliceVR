using NUnit.Framework;
using UnityEngine;

namespace SliceVR.UI.Tests
{
    public sealed class CustomInputTests
    {
        [Test]
        public void SelectPlane_OutsideBox_KeepsPreviousCut()
        {
            var state = new ControlPanelState(null);
            // |x| ≤ 2, |z| ≤ 4 nên x + z lớn nhất là 6.
            Assert.IsFalse(state.SelectPlane(new Vector3(1f, 0f, 1f), 6.5f));
            Assert.IsFalse(state.IsCustomPlane);
            Assert.AreEqual(0f, state.SliceValue);

            Assert.IsTrue(state.SelectPlane(new Vector3(1f, 0f, 1f), 1f));
            Assert.AreEqual(1.25f, state.StepSliceValue(1, .25f), 1e-5f);
            for (var i = 0; i < 40; i++) state.StepSliceValue(1, .25f);
            Assert.AreEqual(6f, state.SliceValue, 1e-5f);

            state.SelectAxis(SliceAxisType.X);
            Assert.IsFalse(state.IsCustomPlane);
            Assert.AreEqual(2f, state.SliceValue);
        }

        [TestCase(1f, 0f, 1f, 1f, "x + z = 1")]
        [TestCase(2f, -1f, 3f, 4f, "2x − y + 3z = 4")]
        [TestCase(-1f, 0.5f, 0f, -0.25f, "−x + 0.5y = −0.25")]
        [TestCase(0f, 0f, 1f, 0f, "z = 0")]
        public void PlaneText_ShowsEquation(float a, float b, float c, float d, string expected) =>
            Assert.AreEqual(expected, SlicePlotData.BuildPlaneText(new Vector3(a, b, c), d));

        [Test]
        public void CustomFunction_ReplacesPresetUntilPresetIsSelected()
        {
            var state = new ControlPanelState(null);
            var custom = new FunctionPreset("Hàm tự nhập", "z = xy", "xy", string.Empty);
            state.SelectCustomFunction(custom);
            Assert.IsTrue(state.IsCustomFunction);
            Assert.AreSame(custom, state.CurrentPreset);
            state.SelectFunction(1);
            Assert.IsFalse(state.IsCustomFunction);
            Assert.AreSame(state.Presets[1], state.CurrentPreset);
        }

        [Test]
        public void CustomPlane_DoesNotCompleteAxisAlignedChallenge()
        {
            var state = new ControlPanelState(null);
            var tracker = new DiscoveryChallengeTracker();
            state.SelectAxis(SliceAxisType.Z);
            state.SelectPlane(new Vector3(1f, 0f, 1f), 0f);
            Assert.IsFalse(tracker.Evaluate(state));
            state.SelectAxis(SliceAxisType.Z);
            Assert.IsTrue(tracker.Evaluate(state));
        }

        [Test]
        public void ExpressionInput_BackspaceRemovesWholeKey_AndLengthIsLimited()
        {
            var input = new ExpressionInput();
            input.Append("2");
            input.Append("sin(");
            input.Append("x");
            Assert.AreEqual("2sin(x", input.Text);
            input.Backspace();
            input.Backspace();
            Assert.AreEqual("2", input.Text);
            while (input.Append("exp(")) { }
            Assert.LessOrEqual(input.Text.Length, ExpressionInput.MaxLength);
            input.Clear();
            input.Backspace();
            Assert.AreEqual(string.Empty, input.Text);
        }
    }
}
