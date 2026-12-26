using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace VRControls
{
    public sealed class VRParkDeviceAdapter : IDisposable
    {
        private readonly List<ButtonControl> _buttons = new List<ButtonControl>();
        private readonly List<DpadControl> _pads = new List<DpadControl>();
        private readonly List<StickControl> _sticks = new List<StickControl>();
        private string _summary;
        public bool IsControllerConnected { get; private set; }
        public bool HasDpad => _pads.Count > 0;
        public bool HasStick => _sticks.Count > 0;

        public VRParkDeviceAdapter()
        {
            Refresh();
            InputSystem.onDeviceChange += DeviceChanged;
        }

        public void Dispose()
        {
            InputSystem.onDeviceChange -= DeviceChanged;
        }

        internal static bool IsController(InputDevice device)
        {
            if (device is Mouse || device is Keyboard || device is Touchscreen || device is Sensor ||
                device is Pen || device is TrackedDevice) return false;
            if (device is Gamepad || device is Joystick) return true;
            string product = device.description.product ?? "";
            return device.description.interfaceName == "HID" || device.layout.StartsWith("HID::", StringComparison.Ordinal) ||
                   product.IndexOf("VR-PARK", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   product.IndexOf("5AC-22C", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void DeviceChanged(InputDevice device, InputDeviceChange change)
        {
            if (IsController(device)) Refresh();
        }

        private void Refresh()
        {
            _buttons.Clear();
            _pads.Clear();
            _sticks.Clear();
            var names = new List<string>();
            foreach (var device in InputSystem.devices)
            {
                if (!IsController(device) || !device.added || !device.enabled) continue;
                string product = device.description.product;
                names.Add(string.IsNullOrEmpty(product) ? device.displayName : product);
                foreach (var control in device.allControls)
                {
                    if (control is DpadControl pad && (pad.name == "dpad" || pad.name == "hat"))
                        _pads.Add(pad);
                    else if (control is StickControl stick && (stick.name == "leftStick" || stick.name == "stick"))
                        _sticks.Add(stick);
                    else if (control is ButtonControl button && !(button.parent is DpadControl) &&
                             !(button.parent is StickControl) && !button.synthetic)
                    {
                        // Opt into Input System's per-update tracking before a zero-length pulse arrives.
                        _ = button.wasPressedThisFrame;
                        _buttons.Add(button);
                    }
                }
            }
            IsControllerConnected = names.Count > 0;
            _summary = IsControllerConnected ? string.Join(", ", names) : "Chưa kết nối tay cầm";
        }

        public string GetActiveDeviceSummary() => _summary;

        public void ReadButtonState(string controlName, out bool downThisFrame, out bool heldThisFrame)
        {
            downThisFrame = false;
            heldThisFrame = false;
            foreach (var button in _buttons)
            {
                if (!string.Equals(button.name, controlName, StringComparison.OrdinalIgnoreCase)) continue;
                downThisFrame |= button.wasPressedThisFrame;
                heldThisFrame |= button.isPressed;
            }
        }

        public bool AreAllControllerButtonsReleased()
        {
            foreach (var button in _buttons)
                if (button.wasPressedThisFrame || button.isPressed) return false;
            return true;
        }

        public bool TryCapturePressedButton(out string controlName, out string displaySource)
        {
            foreach (var button in _buttons)
            {
                if (!button.wasPressedThisFrame) continue;
                controlName = button.name;
                displaySource = button.device.displayName;
                return true;
            }
            controlName = "";
            displaySource = "";
            return false;
        }

        public Vector2 ReadRotation()
        {
            ReadTravel(out var pad, out var stick);
            // Preserve partial Android hat values and apply only the profile's deadzone downstream.
            return Vector2.ClampMagnitude(pad != Vector2.zero ? pad : stick, 1f);
        }

        // DpadControl.ReadValue() turns directions into buttons and normalizes diagonals.
        // Inspect the four channels separately so a digital diagonal never looks like 71% travel.
        public void ReadTravel(out Vector2 padAxis, out Vector2 stickAxis)
        {
            padAxis = stickAxis = Vector2.zero;
            foreach (var pad in _pads)
            {
                var value = new Vector2(pad.right.ReadUnprocessedValue() - pad.left.ReadUnprocessedValue(),
                    pad.up.ReadUnprocessedValue() - pad.down.ReadUnprocessedValue());
                if (value.sqrMagnitude > padAxis.sqrMagnitude) padAxis = value;
            }
            foreach (var stick in _sticks)
            {
                var value = stick.ReadUnprocessedValue();
                if (value.sqrMagnitude > stickAxis.sqrMagnitude) stickAxis = value;
            }
        }
    }
}
