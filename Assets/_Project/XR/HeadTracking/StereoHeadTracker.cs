using System;
using SliceVR.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SliceVR.XR
{
    /// <summary>
    /// Stereo tự dựng (phương án S1-02): hai camera con chia đôi màn hình, lệch nhau một khoảng IPD;
    /// mặc định dùng AttitudeSensor (3DoF). Các bản Room đọc cả vị trí và góc từ một anchor.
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
        private bool _recentered;
        private float _enabledTime;
        private Vector2 _mouseAngles;
        private ViewFade _fade;
        internal AttitudeSensor Source { get; private set; }
        internal event Action<string> Centered;

        public static int TargetForRefresh(float hz, int fixedFps = 0)
        {
            if (fixedFps == 60 || fixedFps == 90) return fixedFps;
            if (!float.IsFinite(hz) || hz < 59f) return 60;
            int rate = Mathf.RoundToInt(hz);
            // Pick the lowest integral divisor yielding at least 60 FPS.
            return Mathf.CeilToInt(hz / Math.Max(1, rate / 60) - .02f);
        }

        public bool IsRecentering => _fade && _fade.IsActiveFor(this);
        public event Action RoomCentered;
        public bool RoomBlocked { get; private set; }
        public bool RoomEnabled { get; private set; }
        public bool RoomLive { get; private set; }
        public RoomSession.Signal RoomQuality { get; private set; }
        public bool RoomRecording { get; private set; }
        public void RecordRoomPlacement(int cm)
        {
#if UNITY_ANDROID
            if (_room) _room.RecordPlacement(cm);
#endif
        }

        public void RecordRoomSides(RoomPoseSpace.Sides viewed)
        {
#if UNITY_ANDROID
            if (_room) _room.RecordSides(viewed);
#endif
        }
#if UNITY_ANDROID
        private RoomTracking _room;
#endif
        internal bool HasCustomCalibration { get; private set; }
        private bool UseNeutralPose => HasCustomCalibration || Application.platform == RuntimePlatform.Android;
        public bool WaitingForNeutral => UseNeutralPose && !_recentered &&
            Source != null && Source.added && Source.enabled;

        // Sandbox có bộ nhận chạm và quy trình hiệu chỉnh riêng.
        public void EnableNeutralPose()
        {
            HasCustomCalibration = true;
#if SLICEVR_ROOM && UNITY_ANDROID && !UNITY_EDITOR
            EnableRoomTracking();
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR && (SLICEVR_ROOM || SLICEVR_MAIN_ROOM)
        private void EnableRoomTracking()
        {
            if (_room) return;
            _room = gameObject.AddComponent<RoomTracking>();
            RoomEnabled = RoomBlocked = true;
        }
#endif

        private void Awake()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // Cả Main và sandbox dùng cùng phép đổi trục SensorToUnity.
            Screen.orientation = ScreenOrientation.LandscapeLeft;
#endif
            _fade = ViewFade.ForRig(gameObject);
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            DisplayPacing.Start();
            SetupEye(_leftEye, new Rect(0f, 0f, 0.5f, 1f), -_ipd / 2f);
            SetupEye(_rightEye, new Rect(0.5f, 0f, 0.5f, 1f), _ipd / 2f);
#if SLICEVR_MAIN_ROOM && UNITY_ANDROID && !UNITY_EDITOR
            // Main giữ cơ chế chạm đúp và căn hướng của VRParkShortcutBridge.
            EnableRoomTracking();
#endif
        }

        private void OnEnable()
        {
            _enabledTime = Time.time;
            _recentered = false;
            _mount = Quaternion.identity;
            _sensorPose = default;
            _candidate = default;
            Source = AttitudeSensor.current;
            var sensor = Source;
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
            var sensor = Source;
            if (sensor != null && sensor.added)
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
            DisplayPacing.Poll();
            var sensor = Source;
#if UNITY_ANDROID
            if (RoomEnabled)
            {
                Quaternion q = sensor != null && sensor.added && sensor.enabled
                    ? sensor.attitude.ReadValue() : default;
                _room.Poll(SensorToUnity * new Quaternion(q.x, q.y, -q.z, -q.w));
                RoomRecording = _room.Recording;
                RoomQuality = _room.Quality;
                RoomBlocked = _room.Blocked;
                if (_room.Transition && !IsRecentering) _fade.TryBegin(this, EnterRoom);
                RoomLive = _room.Live;
                if (RoomLive) WriteRoomPose();
                return;
            }
#endif
            if (sensor != null && sensor.added && sensor.enabled)
            {
                UpdateFromSensor(sensor.attitude.ReadValue());
            }
            else
            {
                UpdateFromMouse();
            }
        }

#if UNITY_ANDROID
        private void WriteRoomPose()
        {
            var pose = _room.Rig;
            transform.SetLocalPositionAndRotation(pose.position, pose.rotation);
        }

        private void EnterRoom()
        {
            if (!_room.Commit(out bool reset)) return;
            RoomEnabled = !_room.UsingImu;
            RoomLive = _room.Live;
            RoomBlocked = _room.Blocked;
            _recentered = RoomEnabled;
            if (RoomEnabled) WriteRoomPose();
            else transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (reset) RoomCentered?.Invoke();
        }

        private bool CenterRoom(Action onCentered = null)
        {
            if (!_room.CanCenter) return false;
            return _fade.TryBegin(this, () =>
            {
                if (!_room.Center()) return;
                WriteRoomPose();
                RoomCentered?.Invoke();
                Centered?.Invoke("room");
                onCentered?.Invoke();
            });
        }
#endif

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
                if (UseNeutralPose)
                {
                    // Không lưu tư thế cầm dọc khi đang đưa điện thoại vào kính.
                    if (!HasCustomCalibration && !IsLandscapePose(_sensorPose))
                    {
                        _candidate = default;
                        return;
                    }
                    if (Quaternion.Dot(_candidate, _candidate) < .5f ||
                        Mathf.Abs((_sensorPose * Vector3.forward).y) > .8f ||
                        Quaternion.Angle(_candidate, _sensorPose) > 3f)
                    {
                        _candidate = _sensorPose;
                        _candidateSince = Time.unscaledTime;
                        return;
                    }
                    if (Time.unscaledTime - _candidateSince < _recenterDelay) return;
                }
                else if (Time.time - _enabledTime < _recenterDelay) return;
                _recentered = UseNeutralPose
                    ? TryGetNeutralPose(_sensorPose, out _recenter, out _mount)
                    : TryGetYawCorrection(_sensorPose, out _recenter);
                if (!_recentered) return;
            }
            transform.localRotation = _recenter * _sensorPose * _mount;
        }

        // IMU chưa bù hướng màn hình. Khi cầm ngang, cạnh ngắn (trục X gốc)
        // gần phương thẳng đứng hơn cạnh dài, dù xoay máy sang trái hay phải.
        public static bool IsLandscapePose(Quaternion pose) =>
            Mathf.Abs((pose * Vector3.right).y) > Mathf.Abs((pose * Vector3.up).y);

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
            if (!_fade || !isActiveAndEnabled || IsRecentering) return false;
#if UNITY_ANDROID
            if (RoomEnabled) return CenterRoom();
#endif
            var sensor = Source;
            bool tracking = sensor != null && sensor.added && sensor.enabled;
            if (tracking && !TryGetNeutralPose(_sensorPose, out _, out _)) return false;
            return _fade.TryBegin(this, () =>
            {
                if (tracking)
                {
                    if (!TryGetNeutralPose(_sensorPose, out var heading, out var mount)) return;
                    _recenter = heading;
                    _mount = mount;
                    _recentered = true;
                }
                _mouseAngles = Vector2.zero;
                transform.localRotation = Quaternion.identity;
                Centered?.Invoke("neutral");
                Debug.Log("[XR] Đã căn cả hướng và độ nghiêng theo tư thế máy.", this);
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
#if UNITY_ANDROID
            if (RoomEnabled) return CenterRoom(onCentered);
#endif
            var sensor = Source;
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
                Centered?.Invoke("yaw");
                Debug.Log("[XR] Đã căn lại hướng nhìn.", this);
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
