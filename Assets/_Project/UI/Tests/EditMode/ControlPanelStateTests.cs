using NUnit.Framework;
using SliceVR.Core;

namespace SliceVR.UI.Tests
{
    public class ControlPanelStateTests
    {
        [Test]
        public void DefaultState_InitializesWithFivePresetsAndAxisX()
        {
            var state = new ControlPanelState(null);

            Assert.That(state.Presets.Count, Is.EqualTo(5));
            Assert.That(state.FunctionIndex, Is.EqualTo(0));
            Assert.That(state.SliceAxis, Is.EqualTo(SliceAxisType.X));
            Assert.That(state.SliceValue, Is.EqualTo(0f));
            Assert.That(state.HiddenHalf, Is.EqualTo(HiddenHalf.None));
            Assert.That(state.HeightColoringEnabled, Is.False);
            Assert.That(state.StereoEnabled, Is.True);
        }

        [Test]
        public void StepSliceValue_ClampsWithinRangeAndZLimit()
        {
            var state = new ControlPanelState(null);

            for (var i = 0; i < 20; i++)
            {
                state.StepSliceValue(1, 0.25f);
            }

            Assert.That(state.SliceValue, Is.EqualTo(2f).Within(1e-4f));

            state.SelectAxis(SliceAxisType.Z);
            for (var i = 0; i < 30; i++)
            {
                state.StepSliceValue(1, 0.25f);
            }

            Assert.That(state.SliceValue, Is.EqualTo(4f).Within(1e-4f));

            // Quay lại trục X thì c phải tự kẹp về [-Range, Range]
            state.SelectAxis(SliceAxisType.X);
            Assert.That(state.SliceValue, Is.EqualTo(2f).Within(1e-4f));
        }

        [Test]
        public void RotateModel_WrapsCleanlyIn45DegreeSteps()
        {
            var state = new ControlPanelState(null);

            Assert.That(state.RotateModel(-1, 45f), Is.EqualTo(315f).Within(1e-4f));
            Assert.That(state.RotateModel(1, 45f), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(state.RotateModel(1, 45f), Is.EqualTo(45f).Within(1e-4f));
        }

        [Test]
        public void StepParameterP_OnlyChangesWhenPresetHasParameter()
        {
            var state = new ControlPanelState(null);
            Assert.That(state.CurrentPreset.HasParameterP, Is.False);

            var before = state.ParameterP;
            state.StepParameterP(-1, 0.5f);
            Assert.That(state.ParameterP, Is.EqualTo(before));

            // Hàm số 4: x^2 + p*y^2
            Assert.That(state.SelectFunction(4), Is.True);
            Assert.That(state.CurrentPreset.HasParameterP, Is.True);
            Assert.That(state.ParameterP, Is.EqualTo(1f).Within(1e-4f));

            Assert.That(state.StepParameterP(-1, 0.5f), Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(state.StepParameterP(-1, 0.5f), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(state.StepParameterP(-1, 0.5f), Is.EqualTo(-0.5f).Within(1e-4f));
            Assert.That(state.StepParameterP(-1, 0.5f), Is.EqualTo(-1f).Within(1e-4f));
            Assert.That(state.StepParameterP(-1, 0.5f), Is.EqualTo(-1f).Within(1e-4f));
        }

        [Test]
        public void Toggles_FlipStateCorrectly()
        {
            var state = new ControlPanelState(null);

            Assert.That(state.CycleHiddenHalf(), Is.EqualTo(HiddenHalf.Above));
            Assert.That(state.CycleHiddenHalf(), Is.EqualTo(HiddenHalf.Below));
            Assert.That(state.CycleHiddenHalf(), Is.EqualTo(HiddenHalf.None));

            Assert.That(state.ToggleHeightColoring(), Is.True);
            Assert.That(state.ToggleStereo(), Is.False);
        }
    }
}
