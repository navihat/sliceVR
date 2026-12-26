using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace VRControls.Tests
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

    public class VRControlsPersistenceTests
    {
        private string _backup;
        private const string Key = "VRControls_Editor_Profile_v1";

        [SetUp]
        public void Backup()
        {
            _backup = PlayerPrefs.HasKey(Key) ? PlayerPrefs.GetString(Key) : null;
            PlayerPrefs.DeleteKey(Key);
        }

        [TearDown]
        public void Restore()
        {
            if (_backup == null) PlayerPrefs.DeleteKey(Key);
            else PlayerPrefs.SetString(Key, _backup);
            PlayerPrefs.Save();
        }

        [Test]
        public void OldProfilePreservesBindingsAndAcceptsNewRecenterAfterReload()
        {
            PlayerPrefs.SetString(Key, "{\"schemaVersion\":1,\"tabControlName\":\"button2\"," +
                "\"selectControlName\":\"trigger\",\"extraBindings\":[],\"deadzone\":0.21}");
            Assert.IsTrue(VRControlsPersistence.TryLoad(out var draft));
            Assert.IsEmpty(draft.GetBinding(VRControlActionId.Recenter));
            draft.AssignBindingWithAutoSwap(VRControlActionId.Recenter, "trigger");
            Assert.AreEqual("trigger", draft.selectControlName);
            draft.AssignBindingWithAutoSwap(VRControlActionId.Recenter, "button4");
            VRControlsPersistence.Save(draft);
            Assert.IsTrue(VRControlsPersistence.TryLoad(out var saved));
            Assert.AreEqual("button4", saved.GetBinding(VRControlActionId.Recenter));
            Assert.AreEqual("button2", saved.tabControlName);
            Assert.AreEqual("trigger", saved.selectControlName);
            Assert.AreEqual(.21f, saved.deadzone);
        }

        [Test]
        public void SaveLoadAndClearEverySetting()
        {
            var profile = new VRControlsProfile
            {
                tabControlName = "button2", selectControlName = "button4",
                swapXY = false, invertH = true, invertV = false, deadzone = 0.29f,
                rotationMode = RotationMode.SnapTurn, rotationSpeed = 126, smoothAcceleration = 9,
                snapAngleDegrees = 45, snapRepeatSeconds = 0.9f, pulseBridgeSeconds = 0.47f
            };
            VRControlsPersistence.Save(profile);
            Assert.IsTrue(PlayerPrefs.HasKey(Key));
            Assert.IsTrue(VRControlsPersistence.TryLoad(out var loaded));
            Assert.AreEqual(JsonUtility.ToJson(profile), JsonUtility.ToJson(loaded));
            VRControlsPersistence.Clear();
            Assert.IsFalse(VRControlsPersistence.HasSavedProfile());
            Assert.IsFalse(VRControlsPersistence.TryLoad(out _));
        }

        [TestCase("not-json")]
        [TestCase("{")]
        [TestCase("{}")]
        [TestCase("{\"schemaVersion\":9,\"tabControlName\":\"button5\",\"selectControlName\":\"trigger\"}")]
        [TestCase("{\"schemaVersion\":1,\"tabControlName\":\"trigger\",\"selectControlName\":\"trigger\"}")]
        public void CorruptOrIncompatibleProfileIsDiscarded(string json)
        {
            PlayerPrefs.SetString(Key, json);
            Assert.IsFalse(VRControlsPersistence.TryLoad(out _));
            Assert.IsFalse(PlayerPrefs.HasKey(Key));
        }

        [Test]
        public void MissingOptionalFieldsUseDefaultsAndUnsafeValuesAreClamped()
        {
            PlayerPrefs.SetString(Key, "{\"schemaVersion\":1,\"tabControlName\":\"a\",\"selectControlName\":\"b\"," +
                "\"rotationSpeed\":300,\"deadzone\":0,\"smoothAcceleration\":1,\"pulseBridgeSeconds\":2}");
            Assert.IsTrue(VRControlsPersistence.TryLoad(out var loaded));
            Assert.AreEqual(240, loaded.rotationSpeed);
            Assert.AreEqual(0.05f, loaded.deadzone);
            Assert.AreEqual(2, loaded.smoothAcceleration);
            Assert.AreEqual(0.60f, loaded.pulseBridgeSeconds);
            Assert.AreEqual(30, loaded.snapAngleDegrees);
            Assert.AreEqual(0.45f, loaded.snapRepeatSeconds);
        }
    }

    public class VRControlsHardwareTests : InputTestFixture
    {
        [Test]
        public void ExcludesNonControllersAndFindsButtonsAfterReconnect()
        {
            using var adapter = new VRParkDeviceAdapter();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            InputSystem.AddDevice<Touchscreen>();
            InputSystem.AddDevice<Pen>();
            Assert.IsFalse(adapter.IsControllerConnected);
            var first = InputSystem.AddDevice<Gamepad>();
            Assert.IsTrue(adapter.IsControllerConnected);
            Press(first.buttonWest);
            Assert.IsTrue(adapter.TryCapturePressedButton(out var name, out _));
            Assert.AreEqual("buttonWest", name);
            InputSystem.RemoveDevice(first);
            Assert.IsFalse(adapter.IsControllerConnected);
            var second = InputSystem.AddDevice<Gamepad>();
            Press(second.buttonWest);
            adapter.ReadButtonState(name, out bool down, out bool held);
            Assert.IsTrue(down && held);
        }

        [Test]
        public void CapturesPressAndReleaseInOneInputUpdate()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            using var adapter = new VRParkDeviceAdapter();
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.South));
            InputSystem.QueueStateEvent(pad, new GamepadState());
            InputSystem.Update();
            adapter.ReadButtonState("buttonSouth", out bool down, out bool held);
            Assert.IsTrue(down);
            Assert.IsFalse(held);
            Assert.IsFalse(adapter.AreAllControllerButtonsReleased());
            Assert.IsTrue(adapter.TryCapturePressedButton(out var name, out _));
            Assert.AreEqual("buttonSouth", name);
            InputSystem.Update();
            Assert.IsTrue(adapter.AreAllControllerButtonsReleased());
        }

        [Test]
        public void DpadBeatsStickAndNeitherCanRemap()
        {
            using var adapter = new VRParkDeviceAdapter();
            var first = InputSystem.AddDevice<Gamepad>();
            var second = InputSystem.AddDevice<Gamepad>();
            Set(first.leftStick, Vector2.right);
            Assert.AreEqual(Vector2.right, adapter.ReadRotation());
            Assert.IsFalse(adapter.TryCapturePressedButton(out _, out _));
            Press(second.dpad.up);
            Assert.AreEqual(Vector2.up, adapter.ReadRotation());
            Assert.IsFalse(adapter.TryCapturePressedButton(out _, out _));
        }

        [Test]
        public void TravelReadsStickBelowDeadzoneEvenWhenDpadIsActive()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            using var adapter = new VRParkDeviceAdapter();
            InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(0.06f, -0.33f) }
                .WithButton(GamepadButton.DpadUp).WithButton(GamepadButton.DpadLeft));
            InputSystem.Update();
            adapter.ReadTravel(out var dpad, out var stick);
            Assert.AreEqual(new Vector2(-1, 1), dpad);
            Assert.AreEqual(new Vector2(0.06f, -0.33f), stick);
            Assert.AreEqual(dpad.normalized, adapter.ReadRotation());
        }

        [Test]
        public void TravelReadsAndroidHatBeforeButtonThreshold()
        {
            var pad = (Gamepad)InputSystem.AddDevice("AndroidGamepadWithDpadAxes");
            using var adapter = new VRParkDeviceAdapter();
            InputSystem.QueueDeltaStateEvent(pad.dpad.right, -0.35f);
            InputSystem.QueueDeltaStateEvent(pad.dpad.down, 0.7f);
            InputSystem.Update();
            adapter.ReadTravel(out var dpad, out _);
            Assert.AreEqual(new Vector2(-0.35f, -0.7f), dpad);
            Assert.AreEqual(dpad, adapter.ReadRotation());
        }

        [Test]
        public void PixelDpadAxesAndButtonsMatchModeCLog()
        {
            var pad = (Gamepad)InputSystem.AddDevice("AndroidGamepadWithDpadAxes");
            using var adapter = new VRParkDeviceAdapter();
            var profile = new VRControlsProfile { tabControlName = "buttonNorth", selectControlName = "buttonSouth" };
            foreach (var button in new[] { pad.buttonSouth, pad.buttonNorth, pad.buttonWest, pad.buttonEast })
            {
                Press(button);
                Assert.IsTrue(adapter.TryCapturePressedButton(out var name, out _));
                Assert.AreEqual(button.name, name);
                Release(button);
            }

            // Android's opposing dpad buttons share signed HatX/HatY float channels.
            void Check(float hatX, float hatY, Vector2 direction)
            {
                InputSystem.QueueDeltaStateEvent(pad.dpad.right, hatX);
                InputSystem.QueueDeltaStateEvent(pad.dpad.down, hatY);
                InputSystem.Update();
                Assert.AreEqual(direction, RotationAxisProcessor.TransformAxes(adapter.ReadRotation(), profile));
                Assert.IsFalse(adapter.TryCapturePressedButton(out _, out _));
            }

            Check(-1, 0, Vector2.up);
            Check(1, 0, Vector2.down);
            Check(0, 1, Vector2.left);
            Check(0, -1, Vector2.right);
        }

        [Test]
        public void WindowsHatAndTriggerUseRecordedControlNames()
        {
            InputSystem.RegisterLayout(@"{
                ""name"": ""VRParkY1Test"",
                ""extend"": ""Joystick"",
                ""controls"": [
                    { ""name"": ""hat"", ""layout"": ""Dpad"", ""offset"": 32 },
                    { ""name"": ""button2"", ""layout"": ""Button"", ""offset"": 33 },
                    { ""name"": ""button4"", ""layout"": ""Button"", ""offset"": 34 },
                    { ""name"": ""button5"", ""layout"": ""Button"", ""offset"": 35 }
                ]
            }");
            var device = InputSystem.AddDevice("VRParkY1Test");
            using var adapter = new VRParkDeviceAdapter();
            var profile = new VRControlsProfile();
            foreach (string name in new[] { "trigger", "button5", "button4", "button2" })
            {
                var button = device.GetChildControl<UnityEngine.InputSystem.Controls.ButtonControl>(name);
                Press(button);
                adapter.ReadButtonState(name, out bool down, out bool held);
                Assert.IsTrue(down && held);
                Assert.IsTrue(adapter.TryCapturePressedButton(out var captured, out _));
                Assert.AreEqual(name, captured);
                Release(button);
            }
            var hat = device.GetChildControl<UnityEngine.InputSystem.Controls.DpadControl>("hat");
            Press(hat.left);
            Assert.AreEqual(Vector2.up, RotationAxisProcessor.TransformAxes(adapter.ReadRotation(), profile));
            Assert.IsFalse(adapter.TryCapturePressedButton(out _, out _));
        }

        [Test]
        public void TouchBlocksMouseWarningForDebounceWindow()
        {
            var mouse = InputSystem.AddDevice<Mouse>();
            InputSystem.AddDevice<Touchscreen>();
            using var guard = new WrongModeGuard();
            BeginTouch(1, new Vector2(10, 20));
            Set(mouse.delta, Vector2.right);
            guard.Poll(0, false);
            Assert.IsFalse(guard.IsWrongModeSuspected);
            EndTouch(1, new Vector2(10, 20));
            guard.Poll(1, false);
            Set(mouse.delta, Vector2.right);
            guard.Poll(1.17f, false);
            Assert.IsFalse(guard.IsWrongModeSuspected);
            Set(mouse.delta, Vector2.right);
            guard.Poll(1.19f, false);
            Assert.IsTrue(guard.IsWrongModeSuspected);
        }

        [Test]
        public void WrongModeExpiresAndControllerInputClearsItImmediately()
        {
            using var guard = new WrongModeGuard();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            Press(keyboard.escapeKey);
            guard.Poll(1, false);
            Assert.IsTrue(guard.IsWrongModeSuspected);
            Release(keyboard.escapeKey);
            guard.Poll(3.99f, false);
            Assert.IsTrue(guard.IsWrongModeSuspected);
            guard.Poll(4, false);
            Assert.IsFalse(guard.IsWrongModeSuspected);
            var mouse = InputSystem.AddDevice<Mouse>();
            Press(mouse.backButton);
            guard.Poll(5, false);
            Assert.IsTrue(guard.IsWrongModeSuspected);
            guard.Poll(5.1f, true);
            Assert.IsFalse(guard.IsWrongModeSuspected);
        }
    }
}
