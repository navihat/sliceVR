using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && HAS_UNITY_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace SliceVR.VRInputProbe
{
    internal sealed class NewInputSystemReader
    {
        public readonly List<string> Active = new List<string>();
        public string[] Devices { get; private set; } = Array.Empty<string>();

#if ENABLE_INPUT_SYSTEM && HAS_UNITY_INPUT_SYSTEM
        public bool IsAvailable => true;
        public static bool HasPointer => Mouse.current != null || Touchscreen.current != null;
        private InputProbeRecorder _recorder;
        private readonly List<Channel> _channels = new List<Channel>();
        private bool _refresh;

        private sealed class Channel
        {
            public AxisControl Control;
            public string Path;
            public string Display;
            public float DisplayValue;
            public KeyCode Key;
            public float Since;
            public float Peak;
            public bool Held;
            public int StickAxis = -1;
        }

        public void Initialize(InputProbeRecorder recorder)
        {
            _recorder = recorder;
            InputSystem.onDeviceChange += OnDeviceChange;
            RefreshDevices();
        }

        public void Shutdown()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
            _channels.Clear();
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            string type;
            switch (change)
            {
                case InputDeviceChange.Added: type = "DeviceAdded"; break;
                case InputDeviceChange.Removed: type = "DeviceRemoved"; break;
                case InputDeviceChange.Disconnected: type = "Disconnected"; break;
                case InputDeviceChange.Reconnected: type = "Reconnected"; break;
                case InputDeviceChange.Enabled:
                case InputDeviceChange.Disabled:
                case InputDeviceChange.ConfigurationChanged:
                    type = change.ToString();
                    break;
                default: return;
            }
            _recorder.Log("New", type, $"{device.displayName} #{device.deviceId}");
            _refresh = true;
        }

        private void RefreshDevices()
        {
            _refresh = false;
            var devices = InputSystem.devices;
            Devices = new string[devices.Count];
            int controllerIndex = 0;
            int otherIndex = devices.Count;
            var old = new Dictionary<AxisControl, Channel>();
            foreach (Channel channel in _channels) old[channel.Control] = channel;
            _channels.Clear();
            for (int i = 0; i < devices.Count; i++)
            {
                InputDevice device = devices[i];
                // Keep physical controllers visible before long lists of built-in devices.
                bool controller = device is Gamepad || device is Joystick || device.description.interfaceName == "HID";
                int index = controller ? controllerIndex++ : --otherIndex;
                string product = device.description.product;
                if (string.IsNullOrEmpty(product)) product = device.displayName;
                Devices[index] = product == device.layout ? product : $"{product} ({device.layout})";
                if (device is Touchscreen || device is Sensor || !device.enabled) continue;
                foreach (InputControl control in device.allControls)
                {
                    if (!(control is AxisControl axis) || control.synthetic || control.noisy) continue;
                    if (device is Mouse && !(axis is ButtonControl)) continue;
                    if (axis.parent is StickControl && axis is ButtonControl) continue;
                    if (!old.TryGetValue(axis, out Channel channel))
                    {
                        channel = new Channel { Control = axis, Path = axis.path };
                        if (axis is KeyControl key)
                            Enum.TryParse(key.keyCode.ToString(), out channel.Key);
                        if (axis.parent is StickControl || axis.parent is DpadControl)
                        {
                            if (axis.name == "x") channel.StickAxis = 0;
                            if (axis.name == "y") channel.StickAxis = 1;
                        }
                    }
                    _channels.Add(channel);
                }
            }
        }

        public static ProbePointer ReadPointer()
        {
            var pointer = new ProbePointer();
            Mouse mouse = Mouse.current;
            if (mouse != null) pointer.mouse = mouse.position.ReadValue();
            TouchControl touch = Touchscreen.current?.primaryTouch;
            if (touch != null && (touch.press.isPressed || touch.press.wasReleasedThisFrame))
            {
                pointer.touch = true;
                pointer.position = touch.position.ReadValue();
                pointer.down = touch.press.wasPressedThisFrame;
                pointer.pressed = touch.press.isPressed;
                pointer.up = touch.press.wasReleasedThisFrame;
            }
            else if (!Application.isMobilePlatform && mouse != null)
            {
                pointer.position = pointer.mouse;
                pointer.down = mouse.leftButton.wasPressedThisFrame;
                pointer.up = mouse.leftButton.wasReleasedThisFrame;
                pointer.pressed = mouse.leftButton.isPressed;
                pointer.scroll = Math.Sign(mouse.scroll.y.ReadValue());
            }
            return pointer;
        }

        public void Poll(float now, bool ignoreMouse)
        {
            if (_refresh) RefreshDevices();
            Active.Clear();
            foreach (Channel channel in _channels)
            {
                AxisControl control = channel.Control;
                bool suppressed = ignoreMouse && control.device is Mouse;
                float value = suppressed ? 0 : control.ReadValue();
                if (control is ButtonControl button)
                {
                    if (!suppressed && button.wasPressedThisFrame)
                    {
                        channel.Since = now;
                        channel.Held = true;
                        float press = button.isPressed ? value : 1f;
                        _recorder.Draft?.NewButtonDown(channel.Path, press, channel.Key, now);
                        string kind = control == Mouse.current?.leftButton ? "Mouse0_NoTouch" : "KeyDown";
                        _recorder.Log("New", kind, $"{channel.Path} ({press:F2})");
                    }
                    if (channel.Held)
                    {
                        _recorder.Hold(channel.Since, now);
                        if (!button.isPressed || suppressed)
                        {
                            channel.Held = false;
                            _recorder.Log("New", "KeyUp", $"{channel.Path} · {(now - channel.Since) * 1000:F0} ms");
                        }
                    }
                    if (!channel.Held && (control.device is Mouse || Math.Abs(value) < 0.25f)) continue;
                }
                else
                {
                    if (channel.StickAxis >= 0) _recorder.Draft?.Axis(channel.StickAxis, value);
                    if (channel.Peak != 0 && (Math.Abs(value) < 0.25f || channel.Peak * value < 0))
                    {
                        _recorder.Log("New", "AxisPeak", $"{channel.Path} ({channel.Peak:F2})");
                        channel.Peak = 0;
                    }
                    if (Math.Abs(value) < 0.25f) continue;
                    if (channel.Peak == 0) _recorder.Log("New", "Axis", $"{channel.Path} ({value:F2})");
                    if (Math.Abs(value) > Math.Abs(channel.Peak)) channel.Peak = value;
                }

                if (channel.Display == null || channel.DisplayValue != value)
                {
                    channel.DisplayValue = value;
                    channel.Display = FormattableString.Invariant($"{channel.Path} ({value:F2})");
                }
                Active.Add(channel.Display);
                _recorder.Draft?.NewControl(channel.Path, value);
            }
        }
#else
        public bool IsAvailable => false;
        public static ProbePointer ReadPointer() => default;
        public void Initialize(InputProbeRecorder recorder) { }
        public void Shutdown() { }
        public void Poll(float now, bool ignoreMouse) { }
#endif
    }
}
