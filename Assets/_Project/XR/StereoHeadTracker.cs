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
    public class StereoHeadTracker : MonoBehaviour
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

        private void Awake()
        {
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
                Recenter(head);
            }
            transform.localRotation = _recenter * head;
        }

        /// <summary>Xoay quanh trục đứng để hướng nhìn hiện tại thành hướng +Z. Gọi một lần lúc bắt đầu.</summary>
        private void Recenter(Quaternion head)
        {
            var forward = head * Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude > 1e-4f)
            {
                _recenter = Quaternion.Inverse(Quaternion.LookRotation(forward, Vector3.up));
            }
            _recentered = true;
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
