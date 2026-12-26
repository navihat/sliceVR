using UnityEngine;

namespace VRControls
{
    public sealed class RotationAxisProcessor
    {
        private Vector2 _currentSmooth;
        private float _snapCooldown;

        public static Vector2 TransformAxes(Vector2 raw, VRControlsProfile profile)
        {
            float h = profile.swapXY ? raw.y : raw.x;
            float v = profile.swapXY ? raw.x : raw.y;
            if (profile.invertH) h = -h;
            if (profile.invertV) v = -v;
            return new Vector2(ApplyDeadzone(h, profile.deadzone), ApplyDeadzone(v, profile.deadzone));
        }

        private static float ApplyDeadzone(float value, float deadzone)
        {
            return Mathf.Abs(value) < deadzone ? 0 : Mathf.Clamp(value, -1, 1);
        }

        public void Update(Vector2 rawInput, VRControlsProfile profile, float deltaTime,
            out Vector2 calibratedRaw, out Vector2 smoothed, out float snapTurnDelta)
        {
            calibratedRaw = TransformAxes(rawInput, profile);
            _currentSmooth = Vector2.MoveTowards(_currentSmooth, calibratedRaw, profile.smoothAcceleration * deltaTime);
            smoothed = _currentSmooth;
            snapTurnDelta = 0;
            if (profile.rotationMode != RotationMode.SnapTurn || Mathf.Abs(calibratedRaw.x) < 0.25f)
            {
                _snapCooldown = 0;
                return;
            }

            _snapCooldown -= deltaTime;
            if (_snapCooldown <= 0 && Mathf.Abs(calibratedRaw.x) >= 0.65f)
            {
                snapTurnDelta = Mathf.Sign(calibratedRaw.x) * profile.snapAngleDegrees;
                _snapCooldown = profile.snapRepeatSeconds;
            }
        }

        public void Reset()
        {
            _currentSmooth = Vector2.zero;
            _snapCooldown = 0;
        }
    }
}
