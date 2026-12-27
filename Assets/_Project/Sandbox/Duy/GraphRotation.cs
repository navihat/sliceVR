using UnityEngine;
using VRControls;

namespace SliceVR.Sandbox
{
    /// <summary>Chỉ xoay mô hình. Bộ đếm và điều hướng nút thuộc con trỏ dùng chung.</summary>
    public sealed class GraphRotation
    {
        public enum Target { None, Left, Up, Reset, Down, Right }
        private const float PitchLimit = 80f;
        private const float ButtonStep = 15f;
        private float _yaw;
        private float _pitch;
        public Quaternion Offset => Quaternion.Euler(_pitch, _yaw, 0);

        public void Stick(VRControlFrame input, VRControlsProfile profile, float dt)
        {
            if (profile.rotationMode == RotationMode.SnapTurn) Rotate(Vector2.right, input.SnapTurnDeltaDegrees);
            else Rotate(input.RotateSmooth, profile.rotationSpeed * dt);
        }

        public void Select(Target target, VRControlsProfile profile) =>
            Activate(target, profile.rotationMode == RotationMode.SnapTurn ? profile.snapAngleDegrees : ButtonStep);

        public void Run(Target target, VRControlsProfile profile, float seconds) =>
            Activate(target, Mathf.Min(profile.rotationSpeed, 45f) * seconds);

        private void Activate(Target target, float degrees)
        {
            if (target == Target.Reset)
            {
                _yaw = _pitch = 0;
                return;
            }
            Vector2 direction = target switch
            {
                Target.Left => Vector2.left,
                Target.Right => Vector2.right,
                Target.Up => Vector2.up,
                Target.Down => Vector2.down,
                _ => Vector2.zero
            };
            Rotate(direction, degrees);
        }

        private void Rotate(Vector2 direction, float degrees)
        {
            _yaw = Mathf.Repeat(_yaw + direction.x * degrees, 360f);
            _pitch = Mathf.Clamp(_pitch - direction.y * degrees, -PitchLimit, PitchLimit);
        }
    }
}
