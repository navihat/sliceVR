using NUnit.Framework;
using UnityEngine;

namespace SliceVR.XR.Tests
{
    public class VRControlsTests
    {
        [Test]
        public void DownAndUpInOneFrameStillMakeOneVirtualPress()
        {
            var filter = new ButtonPulseFilter();
            filter.Update(true, false, 0, out bool down, out bool held, out bool up);
            Assert.IsTrue(down && held && !up);
            filter.Update(false, false, 0.33f, out down, out held, out up);
            Assert.IsTrue(!down && held && !up);
            filter.Update(false, false, 0.34f, out down, out held, out up);
            Assert.IsTrue(!down && !held && up);
            filter.Update(false, false, 0.35f, out down, out held, out up);
            Assert.IsFalse(down || held || up);
        }

        [TestCase(250, 0)]
        [TestCase(250, 67)]
        [TestCase(265, 0)]
        public void RepeatedPulsesProduceOneContinuousHold(int intervalMs, int durationMs)
        {
            var filter = new ButtonPulseFilter();
            int last = 0;
            int downs = 0;
            int ups = 0;
            for (int ms = 0; ms <= 1950; ms++)
            {
                bool pulse = ms <= 1500 && ms % intervalMs == 0;
                bool pressed = ms <= 1500 && ms % intervalMs < durationMs;
                if (pressed || pulse) last = ms;
                filter.Update(pulse, pressed, ms / 1000f, out bool down, out bool held, out bool up);
                if (down) downs++;
                if (up) ups++;
                if (ms == 0) Assert.IsTrue(down);
                if (ms < last + 340) Assert.IsTrue(held && !up);
                if (ms > last + 340) Assert.IsFalse(held);
            }
            Assert.AreEqual(1, downs);
            Assert.AreEqual(1, ups);
        }

        [Test]
        public void RecordedButton2SequenceKeepsOneVirtualHold()
        {
            // Windows @+C, Btn_D, session 21:07:43. Relative ms include one down/up in the same frame.
            int[] offsets = { 0, 251, 516, 752, 997, 1258, 1512, 1740, 2001, 2265, 2528, 2780, 3019 };
            int[] lengths = { 0, 29, 15, 26, 35, 27, 28, 27, 27, 17, 26, 28, 24 };
            var filter = new ButtonPulseFilter();
            int pulses = 0;
            int releases = 0;
            int index = 0;
            for (int ms = 0; ms < 3500; ms++)
            {
                if (index + 1 < offsets.Length && ms == offsets[index + 1]) index++;
                bool pressed = ms - offsets[index] < lengths[index];
                filter.Update(ms == offsets[index], pressed, ms / 1000f, out bool down, out bool held, out bool up);
                if (down) pulses++;
                if (up) releases++;
                if (ms <= 3042) Assert.IsTrue(held);
            }
            Assert.AreEqual(1, pulses);
            Assert.AreEqual(1, releases);
        }

        [Test]
        public void SeparateTapsHalfASecondApartRemainSeparate()
        {
            var filter = new ButtonPulseFilter();
            int count = 0;
            for (int i = 0; i <= 60; i++)
            {
                filter.Update(i == 0 || i == 30, false, i / 60f, out bool down, out _, out _);
                if (down) count++;
            }
            Assert.AreEqual(2, count);
        }

        [Test]
        public void ResetReleasesImmediatelyAndBridgeIsClamped()
        {
            var filter = new ButtonPulseFilter(0.05f);
            Assert.AreEqual(0.25f, filter.PulseBridgeSeconds);
            filter.PulseBridgeSeconds = 2f;
            Assert.AreEqual(0.6f, filter.PulseBridgeSeconds);
            filter.Update(false, true, 0, out bool down, out _, out _);
            Assert.IsTrue(down);
            filter.Reset();
            filter.Update(false, false, 0.01f, out down, out bool held, out bool up);
            Assert.IsFalse(down || held || up);
        }

        [Test]
        public void AmbiguousUpSampleDoesNotChangeCalibration()
        {
            var setup = new VRControlsCalibration();
            var draft = new VRControlsProfile();
            setup.BeginAxes();
            // Pixel and PC both recorded down and left in the Up row.
            setup.Update(draft, 0, true, "", new Vector2(-1, -1).normalized);
            Assert.AreEqual(VRControlsCalibration.Stage.Up, setup.Step);
            setup.Update(draft, 1, true, "", Vector2.up);
            setup.Cancel();
            Assert.IsTrue(draft.swapXY && draft.invertV);
        }

        [TestCase(-1, 0, 0, 1)]
        [TestCase(1, 0, 0, -1)]
        [TestCase(0, -1, -1, 0)]
        [TestCase(0, 1, 1, 0)]
        [TestCase(-2, 0.14f, 0, 1)]
        public void ModeCMeasuredDirections(float x, float y, float h, float v)
        {
            var profile = VRControlsProfile.CreatePlatformDefault();
            var axis = RotationAxisProcessor.TransformAxes(new Vector2(x, y), profile);
            Assert.AreEqual(new Vector2(h, v), axis);
        }

        [Test]
        public void TravelKeepsSamplesWithoutCreatingIntermediatePositions()
        {
            var travel = new JoystickTravel();
            travel.Record(Vector2.zero);
            travel.Record(Vector2.one);
            travel.Record(Vector2.zero);
            Assert.IsTrue(travel.ReachedEdge);
            Assert.AreEqual(0, travel.IntermediateLevels);
            Assert.AreEqual(2, travel.Positions.Count);
            travel.Record(new Vector2(0.25f, 0));
            travel.Record(new Vector2(-0.25f, 0));
            travel.Record(new Vector2(0, 0.51f));
            Assert.AreEqual(2, travel.IntermediateLevels);
            Assert.AreEqual(0.51f, travel.Current.y);
            travel.Clear();
            Assert.AreEqual(0, travel.IntermediateLevels);
            Assert.IsFalse(travel.ReachedEdge);
            Assert.IsEmpty(travel.Positions);
        }

        [Test]
        public void DigitalStepAcceleratesAndReturnsToZero()
        {
            var rotation = new RotationAxisProcessor();
            var profile = VRControlsProfile.CreatePlatformDefault();
            rotation.Update(Vector2.up, profile, 0.016f, out var raw, out var smooth, out float snap);
            Assert.AreEqual(Vector2.right, raw);
            Assert.That(smooth.x, Is.EqualTo(0.104f).Within(0.0001f));
            Assert.AreEqual(0, snap);
            rotation.Update(Vector2.zero, profile, 0.016f, out _, out smooth, out _);
            Assert.AreEqual(Vector2.zero, smooth);
        }

        [Test]
        public void SnapTurnWaitsForReleaseOrCooldown()
        {
            var rotation = new RotationAxisProcessor();
            var profile = new VRControlsProfile { rotationMode = RotationMode.SnapTurn };
            float Step(float y, float dt)
            {
                rotation.Update(new Vector2(0, y), profile, dt, out _, out _, out float snap);
                return snap;
            }

            Assert.AreEqual(0, Step(0.64f, 0));
            Assert.AreEqual(30, Step(0.65f, 0.01f));
            Assert.AreEqual(0, Step(1f, 0.2f));
            Assert.AreEqual(0, Step(0.25f, 0.01f));
            Assert.AreEqual(0, Step(-1f, 0.01f));
            Assert.AreEqual(0, Step(0.24f, 0.01f));
            Assert.AreEqual(-30, Step(-1f, 0.01f));
            Assert.AreEqual(0, Step(-1f, 0.44f));
            Assert.AreEqual(-30, Step(-1f, 0.02f));
            rotation.Reset();
            Assert.AreEqual(30, Step(1f, 0));
        }

        [Test]
        public void AssigningAnOccupiedControlSwapsWithoutChangingOriginalDraftSource()
        {
            var profile = VRControlsProfile.CreatePlatformDefault();
            var draft = profile.Copy();
            Assert.AreEqual("button5", profile.tabControlName);
            Assert.AreEqual("trigger", profile.selectControlName);
            StringAssert.Contains("hoán đổi", draft.AssignBindingWithAutoSwap(VRControlActionId.Tab, "trigger"));
            Assert.AreEqual("trigger", draft.tabControlName);
            Assert.AreEqual("button5", draft.selectControlName);
            draft.AssignBindingWithAutoSwap(VRControlActionId.Select, "button2");
            Assert.AreEqual("button2", draft.selectControlName);
            Assert.AreEqual("button5", profile.tabControlName);
            Assert.AreEqual("trigger", profile.selectControlName);
        }

        [Test]
        public void RecenterCanSwapWithSelectWithoutEditingActiveProfile()
        {
            var original = new VRControlsProfile();
            var draft = original.Copy();
            Assert.AreEqual("button2", draft.GetBinding(VRControlActionId.Recenter));
            draft.AssignBindingWithAutoSwap(VRControlActionId.Recenter, "button4");
            StringAssert.Contains("hoán đổi", draft.AssignBindingWithAutoSwap(VRControlActionId.Recenter, "trigger"));
            Assert.AreEqual("button4", draft.selectControlName);
            Assert.AreEqual("trigger", draft.GetBinding(VRControlActionId.Recenter));
            Assert.AreEqual("trigger", original.selectControlName);
            Assert.AreEqual("button2", original.GetBinding(VRControlActionId.Recenter));
        }

        [Test]
        public void CaptureRecenterWaitsForReleaseAndUsesNewButton()
        {
            var setup = new VRControlsCalibration();
            var draft = new VRControlsProfile();
            setup.BeginBinding(VRControlActionId.Recenter, 0);
            Assert.IsFalse(setup.Update(draft, .1f, false, "trigger", Vector2.zero));
            Assert.IsTrue(setup.Update(draft, .6f, false, "button7", Vector2.zero));
            Assert.AreEqual("button7", draft.GetBinding(VRControlActionId.Recenter));
            Assert.AreEqual(VRControlsCalibration.Stage.Idle, setup.Step);
        }

        [Test]
        public void RebindRejectsOldPulsesUntilQuietAndCancelsAtFiveSeconds()
        {
            var profile = new VRControlsProfile();
            var setup = new VRControlsCalibration();
            setup.BeginBinding(VRControlActionId.Tab, 0);
            for (int i = 0; i <= 4; i++)
            {
                Assert.IsFalse(setup.Update(profile, i * 0.25f, false, "trigger", Vector2.zero));
                Assert.IsFalse(setup.Update(profile, i * 0.25f + 0.2f, true, "", Vector2.zero));
            }
            Assert.AreEqual("button5", profile.tabControlName);
            setup.Update(profile, 1.36f, true, "", Vector2.zero);
            Assert.IsTrue(setup.Update(profile, 1.4f, false, "trigger", Vector2.zero));
            Assert.AreEqual("trigger", profile.tabControlName);
            Assert.AreEqual("button5", profile.selectControlName);
            setup.BeginBinding(VRControlActionId.Select, 2);
            Assert.IsFalse(setup.Update(profile, 7, false, "button2", Vector2.zero));
            Assert.AreEqual("button5", profile.selectControlName);
            Assert.AreEqual(VRControlsCalibration.Stage.Idle, setup.Step);
        }

        [TestCase(-1, 0, 0, 1)]
        [TestCase(0, -1, -1, 0)]
        [TestCase(1, 0, 0, -1)]
        [TestCase(0, 1, 1, 0)]
        public void QuickCalibrationRequiresNeutralAndPerpendicularSecondDirection(int x, int y, int u, int v)
        {
            var draft = new VRControlsProfile();
            var up = new Vector2(x, y);
            var right = new Vector2(u, v);
            var setup = new VRControlsCalibration();
            setup.BeginAxes();
            Assert.IsFalse(setup.Update(draft, 0, true, "", up));
            Assert.IsFalse(setup.Update(draft, 1, true, "", right));
            Assert.IsFalse(setup.Update(draft, 2, true, "", Vector2.zero));
            Assert.IsFalse(setup.Update(draft, 3, true, "", up));
            Assert.IsTrue(setup.Update(draft, 4, true, "", right));
            Assert.AreEqual(Vector2.up, RotationAxisProcessor.TransformAxes(up, draft));
            Assert.AreEqual(Vector2.right, RotationAxisProcessor.TransformAxes(right, draft));
        }
    }
}
