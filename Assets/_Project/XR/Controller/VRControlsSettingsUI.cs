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
        private bool _showTravel;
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
            _showTravel = false;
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
                DrawRotationSettings();
                DrawLiveCheck();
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

        private void DrawRotationSettings()
        {
            Box(new Rect(48, 285, 632, 1), Line, 0);
            _gui.Label(new Rect(48, 297, 207, 43), "TRỤC XOAY", 19, Accent, true);
            bool detecting = _setup.DetectingAxes;
            if (_gui.Button(new Rect(246, 296, 434, 43), detecting ? "HỦY DÒ HƯỚNG" :
                    "DÒ NHANH HƯỚNG LÊN & PHẢI (2 BƯỚC)", Selected, Ink, 17))
            {
                ToggleAxes();
            }

            var p = _draftProfile;
            p.swapXY = _gui.Check(new Rect(48, 350, 212, 43), "Hoán đổi X/Y", p.swapXY);
            p.invertH = _gui.Check(new Rect(270, 350, 199, 43), "Đảo ngang", p.invertH);
            p.invertV = _gui.Check(new Rect(479, 350, 201, 43), "Đảo dọc", p.invertV);
            bool smooth = p.rotationMode == RotationMode.Smooth;
            if (_gui.Button(new Rect(48, 404, 309, 44), "Xoay mượt (Smooth)",
                    smooth ? Accent : Surface, smooth ? Background : Subtle))
                p.rotationMode = RotationMode.Smooth;
            if (_gui.Button(new Rect(366, 404, 314, 44), "Xoay theo nấc (Snap Turn)",
                    smooth ? Surface : Accent, smooth ? Subtle : Background))
                p.rotationMode = RotationMode.SnapTurn;

            p.rotationSpeed = _gui.Slider(455, "Tốc độ xoay", p.rotationSpeed, 20, 240, "F0", "°/s");
            if (p.rotationMode == RotationMode.Smooth)
            {
                float milliseconds = 1000f / p.smoothAcceleration;
                float value = _gui.Slider(506, "Tăng từ 0–100%", milliseconds, 50, 500, "F0", " ms");
                if (value != milliseconds) p.smoothAcceleration = 1000f / value;
            }
            else
            {
                _gui.Label(new Rect(48, 506, 150, 46), "Góc nấc", 19, Ink);
                for (int i = 1; i <= 3; i++)
                {
                    int angle = 15 * i;
                    bool chosen = angle == p.snapAngleDegrees;
                    if (_gui.Button(new Rect(212 + 158 * (i - 1), 508, 150, 42), $"{angle}°",
                        chosen ? Selected : Surface, chosen ? Accent : Ink))
                        p.snapAngleDegrees = angle;
                }
            }
            p.deadzone = _gui.Slider(557, "Deadzone", p.deadzone, 0.05f, 0.40f, "F2");
        }

        private void DrawLiveCheck()
        {
            Box(new Rect(722, 130, 534, 486), Panel, 14);
            if (_gui.Button(new Rect(1025, 139, 207, 38), _showTravel ? "Về kiểm tra nút" : "Đo hành trình",
                    Selected, Ink)) _showTravel = !_showTravel;
            if (_showTravel)
            {
                DrawTravel();
                return;
            }
            _gui.Label(new Rect(746, 139, 275, 34), "KIỂM TRA TRỰC TIẾP", 19, Accent, true);
            _gui.Label(new Rect(746, 176, 240, 30), "Trục đang dùng", 18, Subtle);
            _gui.Label(new Rect(984, 176, 248, 30), _targetRouter.RawAxis.ToString("F2"), 19, Ink, true, TextAnchor.MiddleRight);
            _gui.Label(new Rect(746, 208, 163, 30), "Nút gần nhất", 18, Subtle);
            string last = _lastButton.Length == 0 ? "—" : _lastButton + (_lastHeld ? "  ·  Đang giữ" : "  ·  Nhả");
            _gui.Label(new Rect(906, 208, 326, 30), last, 18, Ink, true, TextAnchor.MiddleRight);
            DrawAxisPlot();
            DrawLamp(746, "TAB", _frame.TabHeld, _tabTaps);
            DrawLamp(911, "CHỌN", _frame.SelectHeld, _selectTaps);
            DrawLamp(1076, "CĂN IMU", _frame.RecenterHeld, RecenterTaps);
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

        private void DrawTravel()
        {
            _gui.Label(new Rect(746, 139, 275, 34), "TÍN HIỆU GỐC", 19, Accent, true);
            _gui.Label(new Rect(746, 185, 488, 32), "Đẩy chậm theo một trục, giữ nửa cần rồi thả.", 18, Ink);
            var adapter = _targetRouter.Adapter;
            DrawSamples(746, "D-pad / Hat", _padTravel, adapter.HasDpad);
            DrawSamples(1000, "Stick", _stickTravel, adapter.HasStick);
            _gui.Label(new Rect(746, 542, 355, 28), "Chấm trắng là vị trí hiện tại.", 17, Ink);
            _gui.Label(new Rect(746, 569, 355, 28), "Vệt xanh giữ các mẫu theo mức 5%.", 17, Accent);
            if (_gui.Button(new Rect(1100, 547, 132, 46), "Đo lại", Surface, Ink)) ClearTravel();
        }

        private void DrawSamples(float x, string name, JoystickTravel travel, bool available)
        {
            _gui.Label(new Rect(x, 222, 232, 30), name, 19, Ink, true, TextAnchor.MiddleCenter);
            Box(new Rect(x, 256, 232, 232), Background);
            var center = new Vector2(x + 116, 372);
            var scale = new Vector2(104, -104);
            for (int i = -2; i <= 2; i++)
            {
                Color color = i == 0 ? Line : Panel;
                Box(new Rect(center.x + i * 52, 268, 1, 209), color, 0);
                Box(new Rect(x + 12, center.y + i * 52, 209, 1), color, 0);
            }
            if (available)
            {
                for (int i = 0; i < travel.Positions.Count; i++)
                    Dot(center + Vector2.Scale(travel.Positions[i], scale), 3, Accent);
                Dot(center + Vector2.Scale(travel.Current, scale), 6, Ink);
            }
            string result = travel.IntermediateLevels > 0 ? $"{travel.IntermediateLevels} mức trung gian" :
                travel.ReachedEdge ? "Chỉ thấy mức tối đa" : "Chưa thấy chuyển động";
            _gui.Label(new Rect(x, 488, 232, 28), available ? travel.Current.ToString("F3") : "Không có trục",
                18, Ink, false, TextAnchor.MiddleCenter);
            _gui.Label(new Rect(x, 515, 232, 26), available ? result : "", 17,
                travel.IntermediateLevels > 0 ? Green : Subtle, true, TextAnchor.MiddleCenter);
        }

        private void DrawAxisPlot()
        {
            var center = new Vector2(875, 378);
            Box(new Rect(746, 249, 258, 258), Background, 10);
            for (int i = -2; i <= 2; i++)
            {
                var color = i == 0 ? Line : Panel;
                Box(new Rect(center.x + i * 56, 266, 2, 225), color, 0);
                Box(new Rect(763, center.y + i * 56, 225, 2), color, 0);
            }
            var raw = Vector2.Scale(_frame.RotateRaw, new Vector2(112, -112));
            var smooth = Vector2.Scale(_frame.RotateSmooth, new Vector2(112, -112));
            Dot(center + smooth, 15, new Color(0.3f, 0.9f, 0.7f, 0.22f));
            Dot(center + smooth, 10, Green);
            Dot(center + raw, 5, new Color(0.82f, 0.9f, 1, 0.8f));
            Dot(new Vector2(1030, 282), 5, Subtle);
            _gui.Label(new Rect(1048, 265, 187, 34), "Đã hiệu chuẩn", 18, Subtle);
            _gui.Label(new Rect(1023, 299, 210, 36), _frame.RotateRaw.ToString("F2"), 20, Ink, true);
            Dot(new Vector2(1030, 370), 8, Green);
            _gui.Label(new Rect(1048, 353, 187, 34), "Đã làm mượt", 18, Subtle);
            _gui.Label(new Rect(1023, 387, 210, 36), _frame.RotateSmooth.ToString("F2"), 20, Green, true);
            if (_draftProfile.rotationMode == RotationMode.SnapTurn)
                _gui.Label(new Rect(1023, 449, 210, 40), $"Góc  {_angle:+0;-0;0}°", 22, Accent, true);
        }

        private void DrawLamp(float x, string label, bool held, int taps)
        {
            Box(new Rect(x, 521, 156, 76), held ? Green : Surface);
            Dot(new Vector2(x + 19, 559), 7, held ? Background : Subtle);
            _gui.Label(new Rect(x + 35, 526, 118, 32), label, 19, held ? Background : Ink, true);
            _gui.Label(new Rect(x + 35, 558, 118, 29), $"{taps} lần bấm", 17, held ? Background : Subtle);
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
