using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SliceVR.XR.Tests
{
    public class VRControlsHardwareTests : InputTestFixture
    {
        [TestCase(.15, .08, 0f, true)]
        [TestCase(.5, .08, 0f, false)]
        [TestCase(.15, .35, 0f, false)]
        [TestCase(.15, .08, 300f, false)]
        public void DoubleTapRequiresTwoShortTaps(double gap, double hold, float drag, bool expected)
        {
            InputSystem.AddDevice<Touchscreen>();
            var root = new GameObject("Recenter");
            try
            {
                var bridge = root.AddComponent<VRParkShortcutBridge>();
                var point = new Vector2(100, 100);
                currentTime = 1;
                BeginTouch(1, point);
                Assert.IsFalse(bridge.ReadDoubleTap());
                currentTime = 1.08;
                EndTouch(1, point);
                Assert.IsFalse(bridge.ReadDoubleTap());
                currentTime = 1.08 + gap;
                BeginTouch(2, point);
                Assert.IsFalse(bridge.ReadDoubleTap());
                currentTime = 1.08 + gap + hold;
                EndTouch(2, point + Vector2.right * drag);
                Assert.AreEqual(expected, bridge.ReadDoubleTap());
                if (!expected) return;
                currentTime += .1;
                BeginTouch(3, point);
                currentTime += .05;
                EndTouch(3, point);
                Assert.IsFalse(bridge.ReadDoubleTap(), "Không căn hai lần khi chạm ba lần.");
            }
            finally { Object.DestroyImmediate(root); }
        }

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
