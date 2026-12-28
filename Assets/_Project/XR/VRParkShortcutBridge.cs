using SliceVR.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SliceVR.XR
{
    /// <summary>Tab và Select vẫn do GazePointer nhận. Không phát lại hai phím ở đây.</summary>
    [DefaultExecutionOrder(150)] // Sau GazePointer (100), khi đã biết cần đang điều khiển bảng hay đồ thị.
    public sealed class VRParkShortcutBridge : MonoBehaviour
    {
        [SerializeField] private GraphBoxManipulator _box;
        [SerializeField] private bool _boxMode;
        [SerializeField, Min(.1f)] private float _repeatSeconds = .4f;
        [SerializeField] private UnityEvent<int> _onSliceStep = new UnityEvent<int>();
        [SerializeField] private UnityEvent<int> _onModelRotateStep = new UnityEvent<int>();
        [SerializeField] private UnityEvent _onC = new UnityEvent();
        [SerializeField] private UnityEvent _onD = new UnityEvent();
#if UNITY_ANDROID && !UNITY_EDITOR
        [SerializeField] private string _buttonC = "buttonWest";
#else
        [SerializeField] private string _buttonC = "button4";
#endif
        private readonly ButtonPulseFilter _c = new ButtonPulseFilter();
        private IViewRecenter _view;
        private IStereoControl _stereo;
        private GazePointer _pointer;
        private float _nextStep;
        private Vector2Int _previous;
        private const double MaxTapSeconds = .3;
        private const double MaxTapGapSeconds = .4;
        private double _lastTap = double.NegativeInfinity;

        public UnityEvent<int> OnSliceStep => _onSliceStep;
        public UnityEvent<int> OnModelRotateStep => _onModelRotateStep;
        public UnityEvent OnC => _onC;
        public UnityEvent OnD => _onD;
        public bool BoxMode { get => _boxMode; set => _boxMode = value; }

        private void Awake()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // Main lưu mặc định của Editor trong scene, ghi đè giá trị khởi tạo trên Android.
            if (_buttonC == "button4") _buttonC = "buttonWest";
#endif
            _view = GetComponent<IViewRecenter>();
            _stereo = GetComponent<IStereoControl>();
            _pointer = GetComponent<GazePointer>();
        }

        public void Bind(GraphBoxManipulator box) => _box = box;

        private void OnDisable() => _lastTap = double.NegativeInfinity;

        private void OnApplicationPause(bool paused)
        {
            if (paused) _lastTap = double.NegativeInfinity;
        }

        // Chỉ nhận khi nhả ngón. Dùng thời điểm bắt đầu do Input System ghi lại
        // để vẫn bắt được chạm nhanh nằm gọn trong một khung hình.
        public bool ReadDoubleTap()
        {
            var touch = Touchscreen.current?.primaryTouch;
            if (touch == null || !touch.press.wasReleasedThisFrame) return false;
            double now = InputState.currentTime;
            double start = touch.startTime.ReadValue();
            float radius = InputSystem.settings.tapRadius;
            if (touch.phase.ReadValue() != UnityEngine.InputSystem.TouchPhase.Ended ||
                now - start > MaxTapSeconds ||
                (touch.position.ReadValue() - touch.startPosition.ReadValue()).sqrMagnitude > radius * radius)
            {
                _lastTap = double.NegativeInfinity;
                return false;
            }
            bool paired = start - _lastTap <= MaxTapGapSeconds;
            _lastTap = paired ? double.NegativeInfinity : now;
            return paired;
        }

        private void LateUpdate()
        {
            var router = VRControlsRouter.Instance;
            if (!router || !router.isActiveAndEnabled || router.InputLocked || Time.timeScale == 0f ||
                (_pointer && _pointer.Mode == InteractionMode.GazeOnly) ||
                (_view is StereoHeadTracker head && head.RoomBlocked) ||
                _view?.IsRecentering == true || _stereo?.IsSwitching == true)
            {
                _previous = default;
                _lastTap = double.NegativeInfinity;
                return;
            }

            var frame = router.Current;
            bool c = frame.IsControllerConnected && Pressed(router, _buttonC, _c);
            // Chạm đúp đặt lại cả tư thế lắp máy. Nút D và gaze vẫn căn ngang theo IViewRecenter.
            var tracker = _view as StereoHeadTracker;
            bool allowTouch = tracker && !tracker.HasCustomCalibration &&
                              (!_pointer || _pointer.Mode == InteractionMode.Combined);
            if (!allowTouch || frame.TabDown || frame.SelectDown) _lastTap = double.NegativeInfinity;
            if (frame.TabDown || frame.SelectDown) return;
            if (allowTouch && ReadDoubleTap())
            {
                if (!tracker.TryCenterNeutralPose())
                    Debug.LogWarning("[XR] Hãy dựng máy trước mặt và chạm đúp lại.", this);
                return;
            }
            if (frame.RecenterDown)
            {
                _lastTap = double.NegativeInfinity;
                _onD.Invoke();
                return;
            }
            if (c) { _onC.Invoke(); return; }
            if (_pointer && _pointer.StickReservedForUi)
            {
                _previous = default;
                return;
            }
            var axis = frame.RotateRaw;
            var profile = router.ActiveProfile;
            if (_boxMode && _box && profile.rotationMode == RotationMode.Smooth)
            {
                if (axis != Vector2.zero)
                {
                    var delta = frame.RotateSmooth * (profile.rotationSpeed * Time.deltaTime);
                    _box.RotateContinuous(delta.x, -delta.y);
                }
                return;
            }
            var step = ReadStep(axis, Time.unscaledTime);
            if (step == Vector2Int.zero) return;
            if (_boxMode && _box) _box.RotateStep(step.x, -step.y);
            else if (step.x != 0) _onSliceStep.Invoke(step.x);
            else _onModelRotateStep.Invoke(step.y);
        }

        // Trục đã qua swap, invert và deadzone của VRControlsRouter.
        public Vector2Int ReadStep(Vector2 axis, float now)
        {
            if (axis == Vector2.zero) return _previous = Vector2Int.zero;
            var step = Mathf.Abs(axis.x) >= Mathf.Abs(axis.y)
                ? new Vector2Int(axis.x > 0 ? 1 : -1, 0)
                : new Vector2Int(0, axis.y > 0 ? 1 : -1);
            if (step == _previous && now < _nextStep) return Vector2Int.zero;
            _previous = step;
            _nextStep = now + _repeatSeconds;
            return step;
        }

        private static bool Pressed(VRControlsRouter router, string name, ButtonPulseFilter filter)
        {
            var profile = router.ActiveProfile;
            if (string.IsNullOrEmpty(name) ||
                string.Equals(name, profile.tabControlName, System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, profile.selectControlName, System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, profile.GetBinding(VRControlActionId.Recenter), System.StringComparison.OrdinalIgnoreCase))
                return false;
            router.Adapter.ReadButtonState(name, out var down, out var held);
            filter.PulseBridgeSeconds = profile.pulseBridgeSeconds;
            filter.Update(down, held, Time.unscaledTime, out var pressed, out _, out _);
            return pressed;
        }
    }
}
