using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using static SliceVR.XR.VRControlsGui;

namespace SliceVR.XR
{
    [MovedFrom(true, "VRControls", "VRControls.Runtime", "VRControlsSettingsUI")]
    public sealed class VRControlsSettingsUI : MonoBehaviour
    {
        public const string DefaultHint = "Chọn một dòng để gán nút. Thử tay cầm ở bảng bên phải trước khi lưu.";
        [FormerlySerializedAs("openOnStart")]
        [SerializeField] private bool _openOnStart = true;
#if UNITY_EDITOR && ENABLE_LEGACY_INPUT_MANAGER
        [FormerlySerializedAs("editorToggleKey")]
        [SerializeField] private KeyCode _editorToggleKey = KeyCode.F8;
#endif
        [FormerlySerializedAs("nextSceneName")]
        [SerializeField] private string _nextSceneName = "";
        [FormerlySerializedAs("targetRouter")]
        [SerializeField] private VRControlsRouter _targetRouter;

        public bool IsOpen { get; private set; }
        // Both views edit one draft. Only Save writes it to PlayerPrefs.
        public bool VrAvailable { get; set; }
        public bool InVr { get; private set; }
        public VRControlsProfile Draft => _draftProfile;
        public VRControlsCalibration Setup => _setup;
        public VRControlFrame Preview => _frame;
        public JoystickTravel PadTravel => _padTravel;
        public JoystickTravel StickTravel => _stickTravel;
        public int TabTaps => _tabTaps;
        public int SelectTaps => _selectTaps;
        public int RecenterTaps { get; private set; }
        public void ShowVr(bool enabled) => InVr = enabled && VrAvailable && IsOpen;
        private VRControlsProfile _draftProfile;
        private readonly VRControlsGui _gui = new VRControlsGui();
        private int _phoneFrame = -1;
        private readonly VRControlsCalibration _setup = new VRControlsCalibration();
        private readonly VRControlSampler _preview = new VRControlSampler();
        private readonly JoystickTravel _padTravel = new JoystickTravel();
        private readonly JoystickTravel _stickTravel = new JoystickTravel();
        private VRControlsDiagnosticsView _diagnostics;
        private VRControlFrame _frame;
        private int _tabTaps;
        private int _selectTaps;
        private float _angle;
        private string _lastButton = "";
        private bool _lastHeld;
        private bool _restoreDefaults;

        private void Start()
        {
            if (_openOnStart) Open();
        }

        public void Open()
        {
            if (IsOpen) return;
            if (!_targetRouter || !_targetRouter.isActiveAndEnabled) _targetRouter = VRControlsRouter.Instance;
            if (!_targetRouter)
            {
                Debug.LogError("Cần thêm VRControlsRouter để mở cài đặt điều khiển.");
                return;
            }

            _targetRouter.SetSettingsModalOpen(true);
            _draftProfile = _targetRouter.ActiveProfile.Copy();
            IsOpen = true;
            _restoreDefaults = false;
            _lastButton = "";
            (_diagnostics ??= new VRControlsDiagnosticsView(_gui)).Reset();
            ClearTravel();
            InputState.onChange += RecordControllerEvent;
            _setup.Cancel(DefaultHint);
            ResetPreview();
        }

        private void ResetPreview()
        {
            _preview.Reset();
            _frame = default;
            _tabTaps = _selectTaps = RecenterTaps = 0;
            _angle = 0;
        }

        public void Close()
        {
            if (!IsOpen) return;
            InVr = false;
            InputState.onChange -= RecordControllerEvent;
            IsOpen = false;
            _draftProfile = null;
            if (_targetRouter) _targetRouter.SetSettingsModalOpen(false);
        }

        private void OnDisable() => Close();

        public void RestoreDefaults()
        {
            _draftProfile = VRControlsProfile.CreatePlatformDefault();
            _restoreDefaults = true;
            _setup.Cancel("Đã thử cấu hình mặc định. Bấm Lưu để xóa cấu hình cũ hoặc Đóng để hủy.");
            ResetPreview();
        }

        public void Save()
        {
            bool enterVR = !string.IsNullOrWhiteSpace(_nextSceneName);
            if (enterVR && !Application.CanStreamedLevelBeLoaded(_nextSceneName))
            {
                _setup.Cancel("Chưa tìm thấy scene VR trong danh sách scene của bản build.");
                return;
            }

            try
            {
                // Reset is also a draft: closing without saving must preserve the old profile.
                if (_restoreDefaults && JsonUtility.ToJson(_draftProfile) ==
                    JsonUtility.ToJson(VRControlsProfile.CreatePlatformDefault()))
                {
                    VRControlsPersistence.Clear();
                    _targetRouter.ReloadSavedProfile();
                }
                else _targetRouter.ApplyProfile(_draftProfile, true);
            }
            catch (PlayerPrefsException)
            {
                _setup.Cancel("Không lưu được cài đặt. Kiểm tra dung lượng trống rồi thử lại.");
                return;
            }

            Close();
            if (enterVR) SceneManager.LoadScene(_nextSceneName);
        }

        private void Update()
        {
            if (!InVr)
            {
                _gui.ReadPointer();
                _phoneFrame = Time.frameCount;
            }
#if UNITY_EDITOR && ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(_editorToggleKey))
            {
                if (IsOpen) Close();
                else Open();
            }
#endif
            if (!IsOpen || !_targetRouter) return;
            var adapter = _targetRouter.Adapter;
            SampleTravel();
            if (adapter.TryCapturePressedButton(out string pressed, out _)) _lastButton = pressed;
            adapter.ReadButtonState(_lastButton, out _, out _lastHeld);
            float now = Time.unscaledTime;
            if (_setup.Update(_draftProfile, now, adapter.AreAllControllerButtonsReleased(), pressed, _targetRouter.RawAxis))
                ResetPreview();

            _frame = _preview.Sample(adapter, _draftProfile, _targetRouter.RawAxis, now, Time.unscaledDeltaTime, false);
            if (_frame.TabDown) _tabTaps++;
            if (_frame.SelectDown) _selectTaps++;
            if (_frame.RecenterDown) RecenterTaps++;
            _angle += _frame.SnapTurnDeltaDegrees;
        }

        private void OnGUI()
        {
            // Returning via gaze happens after Update. Wait for a fresh safe area and pointer.
            if (InVr || _phoneFrame != Time.frameCount || Event.current.type != EventType.Repaint) return;
            Matrix4x4 previous = GUI.matrix;
            try
            {
                if (IsOpen && _targetRouter) Box(new Rect(0, 0, Screen.width, Screen.height), Background, 0);
                GUI.matrix = _gui.Matrix;
                if (!IsOpen || !_targetRouter)
                {
                    if (_openOnStart &&
                        _gui.Button(new Rect(480, 330, 320, 60), "MỞ CÀI ĐẶT ĐIỀU KHIỂN", Accent, Background))
                        Open();
                    return;
                }

                DrawHeader();
                DrawBindings();
                VRRotationSettingsView.Draw(_gui, this);
                _diagnostics.Draw(this, _targetRouter, _lastButton, _lastHeld, _angle);
                DrawFooter();
            }
            finally { GUI.matrix = previous; }
        }

        private void DrawHeader()
        {
            _gui.Label(new Rect(26, 11, 750, 48), "CÀI ĐẶT ĐIỀU KHIỂN — VR PARK Y1 (@ + C)", 28, Ink, true);
            var adapter = _targetRouter.Adapter;
            Dot(new Vector2(805, 35), 6, adapter.IsControllerConnected ? Green : Subtle);
            _gui.Label(new Rect(822, 13, 292, 44), adapter.GetActiveDeviceSummary(), 18, Ink);
            _gui.Label(new Rect(1115, 13, 139, 44), _targetRouter.IsCalibrated ? "Đã lưu" : "Mặc định",
                18, Subtle, false, TextAnchor.MiddleRight);

            bool warning = _targetRouter.ModeGuard.IsWrongModeSuspected;
            Box(new Rect(24, 68, 1232, 48), warning ? Warning : Panel);
            _gui.Label(new Rect(42, 68, 975, 48), warning ? WrongModeGuard.Warning :
                "Chế độ chuẩn · Gạt công tắc sang Android và nhấn giữ @ + C",
                19, warning ? Ink : Accent, warning);
            if (VrAvailable && _gui.Button(new Rect(1020, 70, 233, 44), "MỞ HIỆU CHỈNH VR", Accent, Background))
                ShowVr(true);
        }

        private void DrawBindings()
        {
            Box(new Rect(24, 130, 682, 486), Panel, 14);
            _gui.Label(new Rect(48, 139, 210, 34), "GÁN NÚT", 19, Accent, true);
            var actions = VRControlsProfile.Actions;
            for (int i = 0; i < actions.Length; i++)
            {
                var action = actions[i];
                float y = 172 + i * 40;
                var row = new Rect(48, y, 632, 38);
                bool listening = _setup.Binding && _setup.Target == action;
                _gui.Label(new Rect(48, y, 147, 38), $"{i + 1}. {VRControlsProfile.Label(action)}", 20, Ink, true);
                string hint = action == VRControlActionId.Tab ? "Chuyển mục / Đổi chế độ" :
                    action == VRControlActionId.Select ? "Xác nhận / Tương tác" : "Lấy hướng hiện tại làm tâm";
                _gui.Label(new Rect(195, y, 250, 38), hint, 17, Subtle);
                string name = listening ? $"Đang chờ  {_setup.SecondsLeft(Time.unscaledTime):F1} s" :
                    _draftProfile.GetBinding(action);
                Box(new Rect(451, y, 229, 38), listening ? Accent : Surface);
                _gui.Label(new Rect(455, y, 221, 38), string.IsNullOrEmpty(name) ? "Chưa gán" : name,
                    19, listening ? Background : Ink, true, TextAnchor.MiddleCenter);
                if (!_gui.Hit(row)) continue;
                ToggleBinding(action);
            }
        }

        public void ToggleBinding(VRControlActionId action)
        {
            if (_setup.Binding && _setup.Target == action) _setup.Cancel("Đã hủy gán nút.");
            else _setup.BeginBinding(action, Time.unscaledTime);
        }

        public void ToggleAxes()
        {
            if (_setup.DetectingAxes) _setup.Cancel("Đã hủy dò hướng.");
            else _setup.BeginAxes();
        }

        // Several reports can arrive between two rendered frames, including push and release.
        private void RecordControllerEvent(InputDevice device, InputEventPtr eventPtr)
        {
            if (_targetRouter && _targetRouter.isActiveAndEnabled && VRParkDeviceAdapter.IsController(device))
                SampleTravel();
        }

        private void SampleTravel()
        {
            _targetRouter.Adapter.ReadTravel(out var pad, out var stick);
            _padTravel.Record(pad);
            _stickTravel.Record(stick);
        }

        public void ClearTravel()
        {
            _padTravel.Clear();
            _stickTravel.Clear();
        }

        private void DrawFooter()
        {
            _gui.Label(new Rect(28, 618, 1224, 38), _setup.Message, 19,
                _setup.Step == VRControlsCalibration.Stage.Idle ? Subtle : Accent);
            string title = string.IsNullOrWhiteSpace(_nextSceneName) ? "LƯU CÀI ĐẶT" : "LƯU & VÀO VR";
            if (_gui.Button(new Rect(24, 659, 488, 50), title, Green, Background, 20)) Save();
            if (_gui.Button(new Rect(524, 659, 354, 50), "Mặc định (@+C)", Surface, Ink, 20)) RestoreDefaults();
            if (_gui.Button(new Rect(890, 659, 366, 50), "Đóng (Không lưu)", Surface, Ink, 20)) Close();
        }
    }
}
