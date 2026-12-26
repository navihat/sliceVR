using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace VRControls
{
    // The settings preview and gameplay use identical processing with independent histories.
    internal sealed class VRControlSampler
    {
        private readonly ButtonPulseFilter _tab = new ButtonPulseFilter();
        private readonly ButtonPulseFilter _select = new ButtonPulseFilter();
        private readonly ButtonPulseFilter _recenter = new ButtonPulseFilter();
        private readonly RotationAxisProcessor _rotation = new RotationAxisProcessor();
        private bool _connected;

        public void Reset()
        {
            _tab.Reset();
            _select.Reset();
            _recenter.Reset();
            _rotation.Reset();
        }

        public VRControlFrame Sample(VRParkDeviceAdapter adapter, VRControlsProfile profile,
            Vector2 raw, float now, float deltaTime, bool keyboardFallback)
        {
            if (_connected != adapter.IsControllerConnected) Reset();
            _connected = adapter.IsControllerConnected;
            var frame = new VRControlFrame { IsControllerConnected = _connected };
            adapter.ReadButtonState(profile.tabControlName, out bool tabDown, out bool tabHeld);
            adapter.ReadButtonState(profile.selectControlName, out bool selectDown, out bool selectHeld);
            adapter.ReadButtonState(profile.GetBinding(VRControlActionId.Recenter), out bool recenterDown, out bool recenterHeld);
#if UNITY_EDITOR
            var keyboard = Keyboard.current;
            if (keyboardFallback && keyboard != null)
            {
                tabDown |= keyboard.tabKey.wasPressedThisFrame;
                tabHeld |= keyboard.tabKey.isPressed;
                selectDown |= keyboard.spaceKey.wasPressedThisFrame;
                selectHeld |= keyboard.spaceKey.isPressed;
                if (RotationAxisProcessor.TransformAxes(raw, profile) == Vector2.zero)
                {
                    // WASD already describes screen directions, unlike the rotated Y1 hat.
                    float h = keyboard.dKey.ReadValue() - keyboard.aKey.ReadValue();
                    float v = keyboard.wKey.ReadValue() - keyboard.sKey.ReadValue();
                    if (profile.invertH) h = -h;
                    if (profile.invertV) v = -v;
                    raw = profile.swapXY ? new Vector2(v, h) : new Vector2(h, v);
                }
            }
#endif
            _tab.PulseBridgeSeconds = _select.PulseBridgeSeconds = _recenter.PulseBridgeSeconds = profile.pulseBridgeSeconds;
            _tab.Update(tabDown, tabHeld, now, out frame.TabDown, out frame.TabHeld, out frame.TabUp);
            _select.Update(selectDown, selectHeld, now, out frame.SelectDown, out frame.SelectHeld, out frame.SelectUp);
            _recenter.Update(recenterDown, recenterHeld, now, out frame.RecenterDown, out frame.RecenterHeld, out _);
            // Không lấy mốc nếu nút còn đang giữ khi thoát màn gán nút.
            frame.RecenterDown &= recenterDown;
            _rotation.Update(raw, profile, deltaTime, out frame.RotateRaw, out frame.RotateSmooth,
                out frame.SnapTurnDeltaDegrees);
            return frame;
        }
    }
}
