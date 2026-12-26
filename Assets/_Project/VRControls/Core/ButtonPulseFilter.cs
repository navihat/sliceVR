using System;

namespace VRControls
{
    public sealed class ButtonPulseFilter
    {
        private float _lastActiveTime;
        private bool _isVirtuallyHeld;
        private float _bridge;

        public float PulseBridgeSeconds
        {
            get => _bridge;
            set => _bridge = Math.Clamp(value, 0.25f, 0.60f);
        }

        public ButtonPulseFilter(float pulseBridgeSeconds = 0.34f)
        {
            PulseBridgeSeconds = pulseBridgeSeconds;
        }

        public void Update(bool rawDownThisFrame, bool rawHeldThisFrame, float nowSeconds,
            out bool cleanDown, out bool cleanHeld, out bool cleanUp)
        {
            cleanDown = false;
            cleanUp = false;
            if (rawDownThisFrame || rawHeldThisFrame)
            {
                _lastActiveTime = nowSeconds;
                cleanDown = !_isVirtuallyHeld;
                _isVirtuallyHeld = true;
            }
            else if (_isVirtuallyHeld && nowSeconds >= _lastActiveTime + _bridge)
            {
                _isVirtuallyHeld = false;
                cleanUp = true;
            }
            cleanHeld = _isVirtuallyHeld;
        }

        public void Reset()
        {
            _isVirtuallyHeld = false;
            _lastActiveTime = 0;
        }
    }
}
