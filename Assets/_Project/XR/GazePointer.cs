using System;
using SliceVR.Core;
using UnityEngine;

namespace SliceVR.XR
{
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public sealed class GazePointer : MonoBehaviour, IGazePointer, IInputModes
    {
        [SerializeField, Min(0.05f)] private float _dwellSeconds = GazeSession.DefaultDwellSeconds;
        [SerializeField, Min(0.1f)] private float _maxDistance = 4f;
        [Tooltip("Dung sai khi tia vừa ra ngoài nút. Giữ 0 đến khi đã đo độ rung trên kính.")]
        [SerializeField, Range(0, 5)] private float _toleranceDegrees;
        [SerializeField] private bool _smoothingEnabled;
        [SerializeField, Min(0.01f)] private float _minCutoff = 1.5f;
        [SerializeField, Min(0f)] private float _beta = 4f;

        private readonly DirectionFilter _filter = new DirectionFilter();
        private GazeSession _session;
        private IStereoControl _stereo;
        private IViewRecenter _view;
        private IVRControlsSource _input;
        private bool _controllerConnected;
        private IGazeTarget _interruptedTarget;
        private GazeSession Session => _session ??= new GazeSession(_dwellSeconds);

        public Ray CurrentRay { get; private set; }
        public float HitDistance { get; private set; }
        public Vector3 FilteredDirection { get; private set; }
        public float DwellSeconds => Session.DwellSeconds;
        public float Progress => Session.Progress;
        public IGazeTarget Focus => Session.Focus;
        public IGazeTarget TabTarget => Session.TabTarget;
        public bool StickReservedForUi { get; private set; }
        internal bool MeasuringJitter { get; set; }
        public InteractionMode Mode
        {
            get => Session.Mode;
            set
            {
                if (value == Session.Mode) return;
                Session.SetMode(value);
                SourcesChanged?.Invoke();
            }
        }
        public bool GazeEnabled => Mode != InteractionMode.ControllerOnly;
        public bool ControllerEnabled => Mode != InteractionMode.GazeOnly;
        public event Action SourcesChanged;

        public bool TrySetSources(bool gaze, bool controller)
        {
            if (!gaze && (!controller || !_controllerConnected)) return false;
            Mode = !gaze ? InteractionMode.ControllerOnly :
                controller ? InteractionMode.Combined : InteractionMode.GazeOnly;
            return true;
        }
        public bool SmoothingEnabled { get => _smoothingEnabled; set => _smoothingEnabled = value; }
        // The calibration screen owns a preview of the unsaved bindings while gameplay is locked.
        public Func<VRControlFrame> CalibrationInput { private get; set; }
        public event Action<IGazeTarget> Selected
        {
            add => Session.Selected += value;
            remove => Session.Selected -= value;
        }

        public void Register(IGazeTarget target) => Session.Register(target);
        public void Unregister(IGazeTarget target) => Session.Unregister(target);

        // Có thể dùng nguồn nhập riêng. Khi không có router, nhìn giữ vẫn hoạt động.
        public void BindInput(IVRControlsSource input) => _input = input;

        private void Start()
        {
            _stereo = GetComponent<IStereoControl>();
            _view = GetComponent<IViewRecenter>();
        }

        private void OnDisable()
        {
            _interruptedTarget = null;
            _session?.Clear();
            HitDistance = 0;
            _filter.Reset();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) OnDisable();
        }

        private void LateUpdate()
        {
            StickReservedForUi = true;
            if (_view is StereoHeadTracker tracker && tracker.RoomBlocked)
            {
                _interruptedTarget ??= Session.Focus;
                Session.Clear();
                _filter.Reset();
                CurrentRay = default;
                HitDistance = 0;
                return;
            }
            var router = _input ?? VRControlsRouter.Instance;
            if (Time.timeScale == 0f ||
                (router?.SettingsModalOpen == true && CalibrationInput == null))
            {
                Session.Clear();
                CurrentRay = default;
                HitDistance = 0;
                return;
            }

            if (_view?.IsRecentering == true || _stereo?.IsSwitching == true)
            {
                // Giữ chốt một lần cho nút vừa chọn, ngừng đếm và bỏ hướng lọc cũ.
                _session?.CancelDwell();
                _filter.Reset();
                CurrentRay = default;
                HitDistance = 0;
                return;
            }
            float dt = Time.unscaledDeltaTime;
            var raw = transform.forward;
            FilteredDirection = _filter.Sample(raw, dt, _minCutoff, _beta);
            if (MeasuringJitter)
            {
                // Vẫn lấy hướng đã lọc nhưng không cho các nút hay con trỏ che mốc đo.
                Session.Clear();
                CurrentRay = default;
                HitDistance = 0;
                return;
            }
            CurrentRay = Mode == InteractionMode.ControllerOnly ? default :
                new Ray(transform.position, _smoothingEnabled ? FilteredDirection : raw);
            Session.ToleranceDegrees = _toleranceDegrees;
            float distance = 0;
            var hit = Mode == InteractionMode.ControllerOnly ? null : Session.HitTest(CurrentRay, _maxDistance, out distance);
            // Sau khi tìm lại mốc, phải rời nút cũ trước khi có thể nhìn giữ lại.
            if (_interruptedTarget != null)
            {
                if (ReferenceEquals(hit, _interruptedTarget)) hit = null;
                else _interruptedTarget = null;
            }
            HitDistance = distance;
            var input = CalibrationInput != null ? CalibrationInput() : router?.Current ?? default;
            if (_controllerConnected && !input.IsControllerConnected) Session.Clear();
            _controllerConnected = input.IsControllerConnected;
            if (!_controllerConnected && Mode == InteractionMode.ControllerOnly)
                Mode = InteractionMode.Combined;
            StickReservedForUi = Session.StepInput(hit, Time.deltaTime, input, CalibrationInput != null);
        }
    }
}
