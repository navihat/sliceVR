using System;
using UnityEngine;

namespace SliceVR.XR
{
    // Hệ toạ độ của anchor không thay đổi khi căn lại. Chỉ thay gốc và hướng của Rig.
    public sealed class RoomPoseSpace
    {
        public const int DefaultBoxCm = 190;
        public static int ClampBoxCm(int cm) => Math.Clamp(cm, 80, DefaultBoxCm);

        [Flags]
        public enum Sides { None = 0, Front = 1, Right = 2, Back = 4, Left = 8 }

        // Góc tích lũy trên mặt phẳng sàn. Không lấy yaw của máy hay góc xoay đồ thị.
        public sealed class Orbit
        {
            private bool _started;
            private float _lastBearing;
            public float Degrees { get; private set; }
            public Sides Viewed { get; private set; }

            // Chỉ ngắt cung hiện tại. Các mặt đã xem thuộc cả phiên khám phá.
            public void Reset()
            {
                _started = false;
                Degrees = 0;
            }

            public void Observe(Vector3 fromCenter, Vector3 forward)
            {
                Sample(fromCenter);
                if (!_started || Vector3.Dot(forward, -fromCenter.normalized) <= .8f) return;
                Viewed |= Mathf.Abs(fromCenter.x) > Mathf.Abs(fromCenter.z)
                    ? (fromCenter.x > 0 ? Sides.Right : Sides.Left)
                    : (fromCenter.z > 0 ? Sides.Back : Sides.Front);
            }

            public void Sample(Vector3 fromCenter)
            {
                float radiusSquared = fromCenter.x * fromCenter.x + fromCenter.z * fromCenter.z;
                if (!float.IsFinite(radiusSquared) || radiusSquared < .25f)
                {
                    Reset();
                    return;
                }
                float bearing = Mathf.Atan2(fromCenter.x, -fromCenter.z) * Mathf.Rad2Deg;
                float delta = Mathf.DeltaAngle(_lastBearing, bearing);
                if (_started && Mathf.Abs(delta) < 45f) Degrees += delta;
                else Degrees = 0;
                _lastBearing = bearing;
                _started = true;
            }
        }

        [Serializable]
        public sealed class Profile
        {
            public int version;
            public string mount;
            public Vector3 eyeToCameraMm;
            public float lensSpacingMm;
            public float uncertaintyMm;

            public bool Valid => version == 1 && mount == "Shinecon-LandscapeLeft" &&
                eyeToCameraMm.sqrMagnitude < 90000 && eyeToCameraMm.z > 0 &&
                lensSpacingMm >= 40 && lensSpacingMm <= 90 &&
                uncertaintyMm > 0 && uncertaintyMm <= 50;
        }

        private readonly Vector3 _offset;
        private Quaternion _heading = Quaternion.identity;
        private Quaternion _mount = Quaternion.identity;
        private Vector3 _eyeOrigin;
        private Vector3 _cameraOrigin;

        public RoomPoseSpace(Profile profile = null)
        {
            _offset = profile?.Valid == true ? .001f * profile.eyeToCameraMm : Vector3.zero;
        }

        public static bool TryConvert(float[] sample, out Pose pose)
        {
            pose = Pose.identity;
            if (sample == null || sample.Length != 7) return false;
            foreach (float value in sample)
                if (!float.IsFinite(value)) return false;
            var rotation = new Quaternion(-sample[3], -sample[4], sample[5], sample[6]);
            if (Mathf.Abs(Quaternion.Dot(rotation, rotation) - 1) > .05f) return false;
            pose = new Pose(new Vector3(sample[0], sample[1], -sample[2]), rotation.normalized);
            return true;
        }

        public Vector3 Eye(Pose camera) => camera.position - camera.rotation * _offset;
        public Vector3 Uncorrected(Pose camera) => _heading * (camera.position - _cameraOrigin);

        public bool Center(Pose camera)
        {
            if (!StereoHeadTracker.TryGetNeutralPose(camera.rotation, out var heading, out var mount))
                return false;
            _heading = heading;
            _mount = mount;
            _eyeOrigin = Eye(camera);
            _cameraOrigin = camera.position;
            return true;
        }

        public Pose ToRig(Pose camera) => new Pose(_heading * (Eye(camera) - _eyeOrigin),
            _heading * camera.rotation * _mount);
    }
}
