using System;
using System.Collections.Generic;
using UnityEngine;

namespace SliceVR.VRInputProbe
{
    internal struct ProbePointer
    {
        public Vector2 position;
        public Vector2 mouse;
        public bool touch;
        public bool down;
        public bool pressed;
        public bool up;
        public float scroll;
    }

    internal sealed class LegacyInputReader
    {
        public static readonly string[] AxisNames =
        {
            "Horizontal", "Vertical", "VRProbe_Axis3", "VRProbe_Axis4",
            "VRProbe_Axis5", "VRProbe_Axis6", "VRProbe_Axis7", "VRProbe_Axis8"
        };

        public readonly float[] Values = new float[8];
        public readonly List<string> Holding = new List<string>();
        public string LastDown { get; private set; } = "—";
        public bool ArrowHeld { get; private set; }
        private float _lastTouchTime = float.NegativeInfinity;
        private Vector2 _prevMousePos;
        private bool _hasPosition;
        private bool _uiPress;

#if ENABLE_LEGACY_INPUT_MANAGER
        private static readonly KeyCode[] Keys = BuildKeys();
        private static readonly string[] Names = Array.ConvertAll(Keys, key => key.ToString());
        private readonly bool[] _enabledAxes = new bool[8];
        private readonly float[] _peaks = new float[8];
        private readonly bool[] _held = new bool[Keys.Length];
        private readonly float[] _since = new float[Keys.Length];
        private bool _previousBackSetting;

        private static KeyCode[] BuildKeys()
        {
            var keys = new List<KeyCode>
            {
                KeyCode.Return, KeyCode.Escape, KeyCode.Space, KeyCode.Tab, KeyCode.Menu
            };
            for (var key = KeyCode.UpArrow; key <= KeyCode.RightArrow; key++) keys.Add(key);
            for (var key = KeyCode.A; key <= KeyCode.Z; key++) keys.Add(key);
            for (var key = KeyCode.Alpha0; key <= KeyCode.Alpha9; key++) keys.Add(key);
            for (var key = KeyCode.Mouse0; key <= KeyCode.Mouse2; key++) keys.Add(key);
            for (var key = KeyCode.JoystickButton0; key <= KeyCode.Joystick8Button19; key++) keys.Add(key);
            return keys.ToArray();
        }
#endif

        public void Initialize()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            _previousBackSetting = Input.backButtonLeavesApp;
            Input.backButtonLeavesApp = false;
            for (int i = 0; i < AxisNames.Length; i++)
            {
                try
                {
                    Input.GetAxisRaw(AxisNames[i]);
                    _enabledAxes[i] = true;
                }
                catch (ArgumentException)
                {
                    _enabledAxes[i] = false;
                }
            }
#endif
        }

        public void Shutdown()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            Input.backButtonLeavesApp = _previousBackSetting;
            Array.Clear(_held, 0, _held.Length);
#endif
        }

        public static string[] Joysticks()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetJoystickNames();
#else
            return Array.Empty<string>();
#endif
        }

        public static ProbePointer ReadPointer()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            var pointer = new ProbePointer { mouse = Input.mousePosition };
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                pointer.position = touch.position;
                pointer.touch = true;
                pointer.down = touch.phase == TouchPhase.Began;
                pointer.up = touch.phase == TouchPhase.Ended;
                pointer.pressed = !pointer.up && touch.phase != TouchPhase.Canceled;
            }
#if ENABLE_INPUT_SYSTEM && HAS_UNITY_INPUT_SYSTEM
            else if (NewInputSystemReader.HasPointer)
            {
                return NewInputSystemReader.ReadPointer();
            }
#endif
            else if (!Application.isMobilePlatform)
            {
                pointer.position = pointer.mouse;
                pointer.down = Input.GetMouseButtonDown(0);
                pointer.pressed = Input.GetMouseButton(0);
                pointer.up = Input.GetMouseButtonUp(0);
                pointer.scroll = Input.mouseScrollDelta.y;
            }
            return pointer;
#else
            return NewInputSystemReader.ReadPointer();
#endif
        }

        public bool Poll(InputProbeRecorder recorder, ProbePointer pointer, float now)
        {
            if (pointer.touch) _lastTouchTime = now;
            bool overUI = !Application.isMobilePlatform && !VRInputProbeScreen.InMouseTestArea(pointer.mouse);
            if (pointer.down) _uiPress = overUI;
            float sinceTouch = now - _lastTouchTime;
            bool ignoreMouse = ProbeClassifiers.SuppressMouse(sinceTouch, overUI, _uiPress, GUIUtility.hotControl);
            if (!pointer.pressed) _uiPress = false;
            if (_hasPosition && !ignoreMouse &&
                ProbeClassifiers.IsMouseMoveNoTouch(sinceTouch, Vector2.Distance(pointer.mouse, _prevMousePos)))
                recorder.MouseMoved(pointer.mouse);
            _prevMousePos = pointer.mouse;
            _hasPosition = true;

#if ENABLE_LEGACY_INPUT_MANAGER
            Holding.Clear();
            ArrowHeld = false;
            for (int i = 0; i < Keys.Length; i++)
            {
                KeyCode key = Keys[i];
                bool mouse = key >= KeyCode.Mouse0 && key <= KeyCode.Mouse2;
                bool suppressed = mouse && ignoreMouse;
                bool down = !suppressed && Input.GetKeyDown(key);
                if (!_held[i] && !down) continue;

                if (down)
                {
                    _held[i] = true;
                    _since[i] = now;
                    LastDown = Names[i];
                    recorder.Draft?.LegacyDown(key, now);
                    string detail = $"Raw={Names[i]} | Norm={ProbeClassifiers.NormalizeJoystickKeyCode(key)}";
                    recorder.Log("Legacy", mouse ? Names[i] + "_NoTouch" : "KeyDown", detail);
                }
                recorder.Hold(_since[i], now);
                if (suppressed || Input.GetKeyUp(key) || !Input.GetKey(key))
                {
                    _held[i] = false;
                    recorder.Log("Legacy", "KeyUp", $"{Names[i]} · {(now - _since[i]) * 1000:F0} ms");
                    continue;
                }
                Holding.Add(Names[i]);
                ArrowHeld |= ProbeClassifiers.IsArrow(key);
            }

            for (int i = 0; i < Values.Length; i++)
            {
                if (!_enabledAxes[i]) continue;
                float value = Input.GetAxisRaw(AxisNames[i]);
                Values[i] = value;
                if (_peaks[i] != 0 && (Math.Abs(value) <= 0.05f || value * _peaks[i] < 0))
                {
                    recorder.Log("Legacy", "AxisPeak", $"{AxisNames[i]} = {_peaks[i]:F2}");
                    _peaks[i] = 0;
                }
                if (Math.Abs(value) <= 0.05f) continue;
                recorder.Draft?.Axis(i, value);
                if (Math.Abs(value) > Math.Abs(_peaks[i])) _peaks[i] = value;
            }
#endif
            return ignoreMouse;
        }
    }
}
