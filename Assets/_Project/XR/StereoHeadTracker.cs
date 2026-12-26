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
        private bool _recentered;
        private float _enabledTime;
        private Vector2 _mouseAngles;
        private ViewFade _fade;

        public bool IsRecentering => _fade && _fade.IsActiveFor(this);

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
            if (q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w < 0.5f)
            {
                return;
            }

            var head = SensorToUnity * new Quaternion(q.x, q.y, -q.z, -q.w);
            if (!_recentered && Time.time - _enabledTime >= _recenterDelay)
            {
                _recentered = TryGetYawCorrection(head, out _recenter);
            }
            transform.localRotation = _recenter * head;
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
