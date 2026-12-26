using System;
using SliceVR.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SliceVR.XR
{
    /// <summary>
    /// Stereo tự dựng (phương án S1-02): hai camera con chia đôi màn hình, lệch nhau một khoảng IPD;
    /// hướng của GameObject này lấy từ AttitudeSensor (chỉ 3DoF, không dịch chuyển vị trí).
    /// Chưa chỉnh méo thấu kính. Màn hình phải đặt Landscape Left.
    /// Trong Editor (không có cảm biến): giữ chuột phải và kéo để nhìn quanh.
    /// </summary>
    public class StereoHeadTracker : MonoBehaviour, IViewRecenter
    {
        [SerializeField] private Camera _leftEye;
        [SerializeField] private Camera _rightEye;
        [Tooltip("Khoảng cách hai mắt (m)")]
        [SerializeField] private float _ipd = 0.064f;
        [Tooltip("Chờ cảm biến ổn định rồi xoay hướng nhìn ban đầu về phía trước (+Z)")]
        [SerializeField] private float _recenterDelay = 0.5f;
        [SerializeField] private float _mouseSensitivity = 0.2f;

        // Đổi hệ toạ độ của cảm biến Android (Z hướng ra khỏi màn hình, tay phải) sang camera Unity (tay trái),
        // với điện thoại nằm ngang Landscape Left.
        private static readonly Quaternion SensorToUnity = Quaternion.Euler(90f, 0f, 0f);

        private Quaternion _recenter = Quaternion.identity;
        private Quaternion _mount = Quaternion.identity;
        private Quaternion _sensorPose;
        private Quaternion _candidate;
        private float _candidateSince;
        private bool _useNeutralPose;
        private bool _recentered;
        private float _enabledTime;
        private Vector2 _mouseAngles;
        private ViewFade _fade;
#if SLICEVR_ROOM && UNITY_ANDROID && !UNITY_EDITOR
        private RoomTracking _room;
        private Vector3 _roomOrigin;
        private Vector3 _roomSample;
#endif
        public bool RoomBlocked { get; private set; }

        public bool IsRecentering => _fade && _fade.IsActiveFor(this);
        public bool WaitingForNeutral => _useNeutralPose && !_recentered &&
            (RoomBlocked || (AttitudeSensor.current != null && AttitudeSensor.current.enabled));

        // Chỉ bật cho bản thử Duy. Main vẫn dùng hợp đồng căn hướng ngang.
        public void EnableNeutralPose()
        {
            _useNeutralPose = true;
#if UNITY_ANDROID && !UNITY_EDITOR
            Screen.orientation = ScreenOrientation.LandscapeLeft;
#if SLICEVR_ROOM
            _room = gameObject.AddComponent<RoomTracking>();
            RoomBlocked = true;
#endif
#endif
        }

        private void Awake()
        {
            _fade = ViewFade.ForRig(gameObject);
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Application.targetFrameRate = 60;
            SetupEye(_leftEye, new Rect(0f, 0f, 0.5f, 1f), -_ipd / 2f);
            SetupEye(_rightEye, new Rect(0.5f, 0f, 0.5f, 1f), _ipd / 2f);
        }

        private void OnEnable()
        {
            _enabledTime = Time.time;
            _recentered = false;
            _sensorPose = default;
            _candidate = default;
            var sensor = AttitudeSensor.current;
            if (sensor != null)
            {
                // Công thức SensorToUnity dùng hệ trục gốc của cảm biến, không bù theo hướng màn hình.
                InputSystem.settings.compensateForScreenOrientation = false;
                InputSystem.EnableDevice(sensor);
            }
        }

        private void OnDisable()
        {
            if (_fade) _fade.Cancel(this);
            var sensor = AttitudeSensor.current;
            if (sensor != null)
            {
                InputSystem.DisableDevice(sensor);
            }
        }

        private static void SetupEye(Camera eye, Rect viewport, float offsetX)
        {
            eye.rect = viewport;
            eye.transform.localPosition = new Vector3(offsetX, 0f, 0f);
            eye.transform.localRotation = Quaternion.identity;
        }

        private void Update()
        {
#if SLICEVR_ROOM && UNITY_ANDROID && !UNITY_EDITOR
            if (_room)
            {
                // ARCore đã kết hợp ảnh và IMU. Không cộng góc con quay lần thứ hai.
                if (!_room.TryRead(out var sample))
                {
                    RoomBlocked = true;
                    _candidate = default;
                    return;
                }
                _roomSample = sample.position;
                bool first = !_recentered;
                ApplyPose(sample.rotation);
                RoomBlocked = !_recentered;
                if (RoomBlocked) return;
                if (first) _roomOrigin = _roomSample;
                transform.localPosition = RoomTracking.ToRoomPosition(_roomSample, _roomOrigin, _recenter);
                return;
            }
#endif
            var sensor = AttitudeSensor.current;
            if (sensor != null && sensor.enabled)
            {
                UpdateFromSensor(sensor.attitude.ReadValue());
            }
            else
            {
                UpdateFromMouse();
            }
        }

        private void UpdateFromSensor(Quaternion q)
        {
            // Cảm biến chưa có dữ liệu thì trả về quaternion 0.
            if (!(Quaternion.Dot(q, q) > .5f))
            {
                _sensorPose = _candidate = default;
                return;
            }

            ApplyPose(SensorToUnity * new Quaternion(q.x, q.y, -q.z, -q.w).normalized);
        }

        private void ApplyPose(Quaternion rotation)
        {
            _sensorPose = rotation;
            if (!_recentered)
            {
                // Đừng hiển thị hướng la bàn thô khi cảm biến vừa bật hoặc máy còn nằm trên bàn.
                if (_useNeutralPose)
                {
                    // Khi nhấc máy khỏi bàn, chờ người dùng giữ yên ở tư thế nhìn thẳng.
                    if (Mathf.Abs((_sensorPose * Vector3.forward).y) > .8f ||
                        Quaternion.Angle(_candidate, _sensorPose) > 3f)
                    {
                        _candidate = _sensorPose;
                        _candidateSince = Time.unscaledTime;
                        return;
                    }
                    if (Time.unscaledTime - _candidateSince < _recenterDelay) return;
                }
                else if (Time.time - _enabledTime < _recenterDelay) return;
                _recentered = _useNeutralPose
                    ? TryGetNeutralPose(_sensorPose, out _recenter, out _mount)
                    : TryGetYawCorrection(_sensorPose, out _recenter);
                if (!_recentered) return;
            }
            transform.localRotation = _recenter * _sensorPose * _mount;
        }

        // Bù hướng ngang trong hệ thế giới, bù tư thế lắp điện thoại trong hệ máy.
        // Quay đầu quanh phương thẳng đứng sau đó vẫn là yaw, kể cả khi máy đặt ngang.
        public static bool TryGetNeutralPose(Quaternion pose, out Quaternion heading, out Quaternion mount)
        {
            heading = mount = Quaternion.identity;
            if (!(Quaternion.Dot(pose, pose) > .5f)) return false;
            pose = pose.normalized;
            if (Mathf.Abs((pose * Vector3.forward).y) > .95f ||
                !TryGetYawCorrection(pose, out heading)) return false;
            mount = Quaternion.Inverse(heading * pose);
            return true;
        }

        public bool TryCenterNeutralPose()
        {
            if (!_useNeutralPose || !_fade || !isActiveAndEnabled || IsRecentering || RoomBlocked) return false;
            var sensor = AttitudeSensor.current;
            bool tracking = sensor != null && sensor.enabled;
#if SLICEVR_ROOM && UNITY_ANDROID && !UNITY_EDITOR
            tracking |= _room != null;
#endif
            if (tracking && !TryGetNeutralPose(_sensorPose, out _, out _)) return false;
            return _fade.TryBegin(this, () =>
            {
                if (tracking)
                {
                    if (RoomBlocked || !TryGetNeutralPose(_sensorPose, out var heading, out var mount)) return;
                    _recenter = heading;
                    _mount = mount;
                    _recentered = true;
#if SLICEVR_ROOM && UNITY_ANDROID && !UNITY_EDITOR
                    if (_room)
                    {
                        _roomOrigin = _roomSample;
                        transform.localPosition = Vector3.zero;
                    }
#endif
                }
                _mouseAngles = Vector2.zero;
                transform.localRotation = Quaternion.identity;
            });
        }

        /// <summary>Hướng thẳng đứng không xác định được yaw. Chờ mẫu hợp lệ tiếp theo.</summary>
        public static bool TryGetYawCorrection(Quaternion head, out Quaternion correction)
        {
            var forward = head * Vector3.forward;
            forward.y = 0f;
            correction = Quaternion.identity;
            if (forward.sqrMagnitude <= 1e-4f) return false;
            correction = Quaternion.Inverse(Quaternion.LookRotation(forward, Vector3.up));
            return true;
        }

        // Điểm gọi từ UnityEvent nếu không dùng ControlPanelController.
        public void Recenter() => TryRecenter();

        public bool TryRecenter(Action onCentered = null)
        {
            var sensor = AttitudeSensor.current;
            if (!_fade || !isActiveAndEnabled || IsRecentering ||
                (sensor != null && sensor.enabled && !_recentered) ||
                !TryGetYawCorrection(transform.localRotation, out var initialCorrection)) return false;

            return _fade.TryBegin(this, () =>
            {
                // Lấy hướng mới nhất khi màn hình tối. Giữ mốc lúc chọn nếu vừa nhìn thẳng đứng.
                var current = transform.localRotation;
                if (!TryGetYawCorrection(current, out var correction)) correction = initialCorrection;
                _recenter = correction * _recenter;
                transform.localRotation = correction * current;
                _mouseAngles.y = 0f;
                onCentered?.Invoke();
            });
        }

        private void UpdateFromMouse()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.rightButton.isPressed)
            {
                return;
            }

            var delta = mouse.delta.ReadValue() * _mouseSensitivity;
            _mouseAngles.x = Mathf.Clamp(_mouseAngles.x - delta.y, -89f, 89f);
            _mouseAngles.y += delta.x;
            transform.localRotation = Quaternion.Euler(_mouseAngles.x, _mouseAngles.y, 0f);
        }
    }
}
