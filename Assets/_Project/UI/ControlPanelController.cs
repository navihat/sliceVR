using System.Globalization;
using SliceVR.Core;
using TMPro;
using UnityEngine;

namespace SliceVR.UI
{
    /// <summary>
    /// Điều phối bảng điều khiển world-space (S3-12):
    /// chọn hàm mẫu, chọn trục x/y/z, đổi c bằng ◀ ▶, xoay mô hình 45°,
    /// đặt lại hướng nhìn, ẩn/hiện nửa mặt cong, tô màu độ cao, đổi p và bật/tắt stereo.
    /// </summary>
    public class ControlPanelController : MonoBehaviour
    {
        [Header("Cấu hình và dữ liệu")]
        [SerializeField] private UIConfig _config;
        [SerializeField] private FunctionCatalog _catalog;
        [SerializeField] private SlicePlot2DPanel _slicePlotPanel;
        [SerializeField] private UIViewFollower _viewFollower;
        [SerializeField] private TooltipBoxController _tooltipBox;
        [Tooltip("Ưu tiên ILabBackend gán sẵn. Main có thể lấy IGraphSection từ mô hình.")]
        [SerializeField] private MonoBehaviour _backendBehaviour;
        [Tooltip("Dùng dữ liệu mẫu khi thử riêng UI. Tắt trên Main.")]
        [SerializeField] private bool _allowMockBackend = true;
        [Tooltip("Component IModelYaw để thử xoay khi chưa nối dữ liệu thiết diện.")]
        [SerializeField] private MonoBehaviour _previewModel;

        [Header("Nút chọn hàm (4–5 hàm mẫu)")]
        [SerializeField] private GazeButton[] _functionButtons;

        [Header("Nút trục cắt và đổi c")]
        [SerializeField] private GazeButton _axisXButton;
        [SerializeField] private GazeButton _axisYButton;
        [SerializeField] private GazeButton _axisZButton;
        [SerializeField] private GazeButton _sliceDecreaseButton;
        [SerializeField] private GazeButton _sliceIncreaseButton;

        [Header("Nút mô hình và góc nhìn")]
        [SerializeField] private GazeButton _rotateLeftButton;
        [SerializeField] private GazeButton _rotateRightButton;
        [SerializeField] private GazeButton _recenterButton;
        [SerializeField] private GazeButton _hideHalfButton;
        [SerializeField] private GazeButton _heightColorButton;

        [Header("Nút mở rộng (tùy chọn S3-05, S3-11)")]
        [SerializeField] private GazeButton _paramPDecreaseButton;
        [SerializeField] private GazeButton _paramPIncreaseButton;
        [SerializeField] private GazeButton _stereoToggleButton;
        [SerializeField] private GazeButton _soundToggleButton;
        [SerializeField] private GazeButton _challengeToggleButton;
        [SerializeField] private DiscoveryChallengePanel _challengePanel;

        [Header("Bảng Cài đặt ẩn (Icon bánh răng)")]
        [SerializeField] private GameObject _mainControlsView;
        [SerializeField] private GameObject _settingsPanelRoot;
        [SerializeField] private GazeButton _settingsToggleButton;
        [SerializeField] private GazeButton _settingsCloseButton;
        [SerializeField] private Transform _displaySectionBody;
        [SerializeField] private Transform _inputModeSectionBody;
        [SerializeField] private GameObject _inputModeFallbackNote;

        [Header("Di chuyển bảng trong phòng (S3-32)")]
        [SerializeField] private UIPanelMover _panelMover;
        [SerializeField] private GazeButton _movePanelButton;
        [SerializeField] private GazeButton _moveCloserButton;
        [SerializeField] private GazeButton _moveFartherButton;
        [SerializeField] private GazeButton _resetPanelPosButton;
        [SerializeField] private TMP_Text _panelDistanceText;

        [Header("Nhãn hiển thị tiếng Việt")]
        [SerializeField] private TMP_Text _functionTitleText;
        [SerializeField] private TMP_Text _sliceValueText;
        [SerializeField] private TMP_Text _rotationText;
        [SerializeField] private TMP_Text _parameterPText;
        [SerializeField] private TMP_Text _statusMessageText;

        private ControlPanelState _state;
        private DiscoveryChallengeTracker _challengeTracker;
        private bool _challengeVisible = true;
        private ILabBackend _backend;
        private SandboxGazeTester _sandboxGazeTester;
        private IGazePointer _pointer;
        private IViewRecenter _view;
        private IStereoControl _stereo;
        private IInputModes _modes;
        private GazeButton _combined, _controller, _gaze, _layout;
        private GazeButton _customFunctionButton, _customPlaneButton;
        private ExpressionKeypad _keypad, _planeKeypad;
        private int _nextTabOrder;
        private GazeButton _hoveredButton;
        private bool _started;
        private bool _settingsOpen;
        private int _lastMovePercent = -1;

        public ControlPanelState State => _state;
        public bool IsSettingsOpen => _settingsOpen;
        public System.Action RecenterRequest { private get; set; }

        public void ToggleSettingsPanel() => SetSettingsOpen(!_settingsOpen);

        public void SetSettingsOpen(bool open)
        {
            _settingsOpen = open;
            if (_mainControlsView != null) _mainControlsView.SetActive(true);
            if (_settingsPanelRoot != null) _settingsPanelRoot.SetActive(open);
            if (_settingsToggleButton != null) _settingsToggleButton.SetActiveHighlight(open);
            if (_started)
            {
                ShowStatus(open
                    ? "Đã mở bảng Cài đặt ở góc phải phía trên biểu tượng bánh răng."
                    : "Đã đóng bảng Cài đặt.");
            }
        }

        public void SetRecenterAvailable(bool available)
        {
            if (_recenterButton) _recenterButton.SetInteractable(available);
        }

        public void SetSurfaceOptionsAvailable(bool available)
        {
            if (_hideHalfButton) _hideHalfButton.SetInteractable(available);
            if (_heightColorButton) _heightColorButton.SetInteractable(available);
        }

        private void Awake()
        {
            var presets = _catalog != null && _catalog.Presets.Count > 0
                ? _catalog.Presets
                : FunctionCatalog.CreateDefaultPresets();
            _state = new ControlPanelState(presets);
            _challengeTracker = new DiscoveryChallengeTracker();

            var mainCam = Camera.main;
            if (mainCam != null)
            {
                // MainCamera là mắt trái. Luôn lấy tia và mốc hướng từ Rig ở giữa hai mắt.
                _pointer = mainCam.GetComponentInParent<IGazePointer>();
                _view = mainCam.GetComponentInParent<IViewRecenter>();
                _stereo = mainCam.GetComponentInParent<IStereoControl>();
                mainCam.TryGetComponent(out _sandboxGazeTester);
                if (_pointer != null && _sandboxGazeTester)
                    _sandboxGazeTester.enabled = false;
            }

            if (_backendBehaviour is ILabBackend assignedBackend)
            {
                _backend = assignedBackend;
            }
            else if (_allowMockBackend)
            {
                _backend = new MockLabBackend();
            }
            else if (_previewModel is IModelYaw model &&
                     _previewModel.GetComponentInChildren<IGraphSection>() is IGraphSection graph)
            {
                _backend = new MainLabBackend(graph, model, _stereo, _view);
            }

            if (_panelMover == null) TryGetComponent(out _panelMover);
            WireButtons();
            SetSettingsOpen(false);
        }

        private void OnEnable()
        {
            if (_modes != null) _modes.SourcesChanged += RefreshModes;
            if (_backend != null)
            {
                _backend.SlicePlotUpdated += HandleSlicePlotUpdated;
            }
            if (_panelMover != null)
            {
                _panelMover.MoveStateChanged += HandleMoveStateChanged;
                _panelMover.SettleProgressChanged += HandleMoveProgressChanged;
                _panelMover.DistanceChanged += HandlePanelDistanceChanged;
            }
        }

        private void Start()
        {
            _started = true;
            _challengePanel?.SetVisible(_challengeVisible && _backend != null);
            if (_backend is MainLabBackend)
            {
                SetGraphControls(true);
                SetupMainControls();
            }
            else if (_backend is MockLabBackend)
            {
                SetupCustomFunction();
                SetupCustomPlane(null);
            }
            if (_backend == null)
            {
                SetGraphControls(false);
                Debug.LogWarning("Đang thử XR. Cần nối ILabBackend trước khi nghiệm thu.", this);
            }
            SyncAllToBackend();
            RefreshView();
        }

        private void SetGraphControls(bool available)
        {
            if (_functionButtons != null)
            {
                for (int i = 0; i < _functionButtons.Length; i++)
                {
                    if (_functionButtons[i]) _functionButtons[i].SetInteractable(available && i < _state.Presets.Count);
                }
            }
            if (_axisXButton) _axisXButton.SetInteractable(available);
            if (_axisYButton) _axisYButton.SetInteractable(available);
            if (_axisZButton) _axisZButton.SetInteractable(available);
            if (_sliceDecreaseButton) _sliceDecreaseButton.SetInteractable(available);
            if (_sliceIncreaseButton) _sliceIncreaseButton.SetInteractable(available);
            SetSurfaceOptionsAvailable(available);
            if (_slicePlotPanel) _slicePlotPanel.gameObject.SetActive(available);
            bool canRotate = available || _previewModel is IModelYaw;
            if (_rotateLeftButton) _rotateLeftButton.SetInteractable(canRotate);
            if (_rotateRightButton) _rotateRightButton.SetInteractable(canRotate);
            if (_stereoToggleButton) _stereoToggleButton.SetInteractable(available || _stereo != null);
            if (!available)
            {
                if (_paramPDecreaseButton) _paramPDecreaseButton.SetInteractable(false);
                if (_paramPIncreaseButton) _paramPIncreaseButton.SetInteractable(false);
                if (_hideHalfButton) _hideHalfButton.SetLabel("Ẩn nửa mặt");
                if (_heightColorButton) _heightColorButton.SetLabel("Tô màu cao độ");
                if (_functionTitleText) _functionTitleText.text = "Thử XR · Chưa kết nối dữ liệu thiết diện";
                if (_sliceValueText) _sliceValueText.text = string.Empty;
                if (_parameterPText) _parameterPText.text = string.Empty;
            }
        }

        private void OnDisable()
        {
            if (_modes != null) _modes.SourcesChanged -= RefreshModes;
            if (_backend != null)
            {
                _backend.SlicePlotUpdated -= HandleSlicePlotUpdated;
            }
            if (_panelMover != null)
            {
                _panelMover.MoveStateChanged -= HandleMoveStateChanged;
                _panelMover.SettleProgressChanged -= HandleMoveProgressChanged;
                _panelMover.DistanceChanged -= HandlePanelDistanceChanged;
            }
        }

        private void SetupMainControls()
        {
            _modes = _pointer as IInputModes;
            if (_modes != null)
            {
                var modeParent = _inputModeSectionBody != null
                    ? _inputModeSectionBody
                    : (_rotateLeftButton != null ? _rotateLeftButton.transform.parent : transform);
                if (_inputModeFallbackNote != null) _inputModeFallbackNote.SetActive(false);

                var modeTemplate = _recenterButton != null ? _recenterButton : _rotateLeftButton;
                _combined = AddButton("Kết hợp", -162f, -16f, 154f, () => ChangeMode(true, true),
                    "Nhìn giữ hoặc dùng tay cầm để chọn.", modeTemplate, modeParent);
                Place(_combined, -162f, -16f, 154f, 52f);
                _gaze = AddButton("Nhìn giữ", 0f, -16f, 154f, () => ChangeMode(true, false),
                    "Nhìn giữ 1,5 giây để chọn. Tay cầm tạm ngừng điều khiển.", modeTemplate, modeParent);
                Place(_gaze, 0f, -16f, 154f, 52f);
                _controller = AddButton("Tay cầm", 162f, -16f, 154f, () => ChangeMode(false, true),
                    "Tab để chọn nút, gạt cần để di chuyển, bấm Chọn để xác nhận.", modeTemplate, modeParent);
                Place(_controller, 162f, -16f, 154f, 52f);
                _modes.SourcesChanged += RefreshModes;
                RefreshModes();
            }

            if (_stereo is IDisplayLayout)
            {
                var displayParent = _displaySectionBody != null
                    ? _displaySectionBody
                    : (_recenterButton != null ? _recenterButton.transform.parent : transform);
                if (_recenterButton != null)
                {
                    Place(_recenterButton, -124f, 12f, 236f, 46f);
                    _recenterButton.SetLabel("Căn hướng");
                }
                if (_stereoToggleButton != null)
                {
                    Place(_stereoToggleButton, 124f, 12f, 236f, 46f);
                }
                var layoutTemplate = _stereoToggleButton != null ? _stereoToggleButton : _rotateLeftButton;
                _layout = AddButton("1 màn hình", 0f, -42f, 484f, ToggleLayout,
                    "Xem toàn màn hình khi cầm điện thoại. Chọn Hai mắt để dùng kính.", layoutTemplate, displayParent);
                Place(_layout, 0f, -42f, 484f, 46f);
            }

            SetupCustomFunction();
            SetupCustomPlane((MainLabBackend)_backend);
        }

        // Hàng 1: thu ba nút trục lại để thêm nút nhập mặt phẳng, giữ nguyên hai nút c.
        private void SetupCustomPlane(MainLabBackend backend)
        {
            if (!_axisXButton || !_axisYButton || !_axisZButton || _keypad == null) return;
            var y = ((RectTransform)_axisXButton.transform).anchoredPosition.y;
            Place(_axisXButton, -344f, y, 132f, 56f);
            Place(_axisYButton, -204f, y, 132f, 56f);
            Place(_axisZButton, -64f, y, 132f, 56f);
            _planeKeypad = new ExpressionKeypad(_functionButtons[0].transform.parent, _rotateLeftButton, _functionTitleText,
                AddButton, ExpressionKeypad.PlaneKeys, string.Empty, "Cắt", "Cắt mặt cong bằng mặt phẳng vừa nhập.",
                equation => OnPlaneSubmitted(backend, equation));
            _customPlaneButton = AddButton("Nhập\nmặt phẳng", 76f, y, 132f, () =>
                {
                    _planeKeypad.Open();
                    ShowStatus("Nhìn sang bảng bên trái để nhập phương trình, ví dụ x + z = 1.");
                },
                "Nhập phương trình mặt phẳng cắt bất kỳ, ví dụ x + z = 1. Bàn phím hiện ở bảng bên trái.", _axisXButton);
            Place(_customPlaneButton, 76f, y, 132f, 56f);
        }

        private string OnPlaneSubmitted(MainLabBackend backend, string equation)
        {
            if (backend == null) return "Chế độ thử UI: nút chỉ để xem giao diện, chưa gắn tính năng cắt thật.";
            var error = backend.ParsePlane(equation, out var normal, out var value);
            if (error != null) return error;
            if (!_state.SelectPlane(normal, value)) return "Mặt phẳng này không đi qua miền đang vẽ.";
            backend.SetSlicePlane(normal, value);
            ShowStatus("Đang cắt bằng mặt phẳng " + SlicePlotData.BuildPlaneText(normal, value) + ".");
            RefreshView();
            return null;
        }

        // Dồn các nút hàm mẫu để thêm nút nhập hàm ở cuối danh sách.
        private void SetupCustomFunction()
        {
            if (_functionButtons == null || _functionButtons.Length == 0 || !_functionTitleText) return;
            const float firstY = 186f, step = 62f, width = 428f;
            for (var i = 0; i < _functionButtons.Length; i++)
            {
                Place(_functionButtons[i], 0f, firstY - i * step, width);
            }
            _customFunctionButton = AddButton("Nhập hàm khác", 0f, firstY - _functionButtons.Length * step, width,
                () => _keypad.Open(), "Mở bàn phím để tự nhập hàm z = f(x, y).", _functionButtons[0]);
            _keypad = new ExpressionKeypad(_functionButtons[0].transform.parent, _rotateLeftButton, _functionTitleText,
                AddButton, ExpressionKeypad.FunctionKeys, "z = ", "Vẽ", "Vẽ mặt cong của biểu thức vừa nhập.",
                OnCustomFunctionSubmitted);
        }

        private string OnCustomFunctionSubmitted(string expression)
        {
            if (_backend is not MainLabBackend) return "Chế độ thử UI: nút chỉ để xem giao diện, chưa gắn tính năng vẽ thật.";
            var function = new FunctionPreset("Hàm tự nhập", "z = " + expression, expression, string.Empty);
            var error = _backend.SetFunction(function, function.PDefault);
            if (error != null) return error;
            _state.SelectCustomFunction(function);
            _backend.SetSliceValue(_state.SliceValue);
            RefreshView();
            if (_backend is MainLabBackend main)
            {
                ShowStatus(string.Format(CultureInfo.InvariantCulture, "Tính {0} điểm: {1:0.0} ms · Tổng thời gian đổi hàm: {2:0.0} ms",
                    main.LastDraw.PointCount, main.LastDraw.EvaluateMs, main.LastFunctionMs));
            }
            return null;
        }

        private GazeButton AddButton(string label, float x, float y, float width, System.Action click, string hint,
            GazeButton template = null, Transform parent = null)
        {
            if (!template) template = _rotateLeftButton;
            var button = Instantiate(template, parent ? parent : template.transform.parent);
            button.name = label.Replace('\n', ' ');
            button.SetLabel(label);
            Place(button, x, y, width);
            BindButton(button, click, hint);
            return button;
        }

        private static void Place(GazeButton button, float x, float y, float width, float height = 54f)
        {
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            button.GetComponent<BoxCollider>().size = new Vector3(width, height, 4);
        }

        private void ChangeMode(bool gaze, bool controller)
        {
            if (!_modes.TrySetSources(gaze, controller))
            {
                ShowStatus("Chưa có tay cầm");
                return;
            }
            RefreshModes();
        }

        private void RefreshModes()
        {
            _combined.SetActiveHighlight(_modes.GazeEnabled && _modes.ControllerEnabled);
            _gaze.SetActiveHighlight(!_modes.ControllerEnabled);
            _controller.SetActiveHighlight(!_modes.GazeEnabled);
            ShowStatus(!_modes.GazeEnabled ? "Chỉ tay cầm" : !_modes.ControllerEnabled ? "Chỉ nhìn giữ" : "Kết hợp");
        }

        private void ToggleLayout()
        {
            var display = (IDisplayLayout)_stereo;
            bool single = !display.SingleScreen;
            if (!display.TrySetSingleScreen(single)) return;
            _layout.SetLabel(single ? "Hai mắt" : "1 màn hình");
            _layout.SetActiveHighlight(single);
            _stereoToggleButton.SetInteractable(!single);
            ShowStatus(single ? "Xem điện thoại" : "Xem bằng kính");
            RefreshView();
        }

        /// <summary>
        /// Gắn backend thật (Core adapter) lúc chạy mà không cần sửa prefab.
        /// </summary>
        public void BindBackend(ILabBackend backend)
        {
            if (backend == null)
            {
                return;
            }

            if (_backend != null)
            {
                _backend.SlicePlotUpdated -= HandleSlicePlotUpdated;
            }

            if (_started && _backend == null)
            {
                SetGraphControls(true);
                _challengePanel?.SetVisible(_challengeVisible);
            }
            _backend = backend;
            if (isActiveAndEnabled)
            {
                _backend.SlicePlotUpdated += HandleSlicePlotUpdated;
            }
            if (!_started) return;
            SyncAllToBackend();
            RefreshView();
        }

        private void WireButtons()
        {
            // Font TMP đi kèm chưa có bộ ký tự mũi tên của prefab.
            if (_rotateLeftButton) _rotateLeftButton.SetLabel("Trái 45°");
            if (_rotateRightButton) _rotateRightButton.SetLabel("Phải 45°");
            if (_paramPDecreaseButton) _paramPDecreaseButton.SetLabel("Giảm p");
            if (_paramPIncreaseButton) _paramPIncreaseButton.SetLabel("Tăng p");
            if (_sliceDecreaseButton) _sliceDecreaseButton.SetLabel("c −");
            if (_sliceIncreaseButton) _sliceIncreaseButton.SetLabel("c +");
            if (_functionButtons != null)
            {
                for (var i = 0; i < _functionButtons.Length; i++)
                {
                    var button = _functionButtons[i];
                    if (button == null)
                    {
                        continue;
                    }

                    var capturedIndex = i;
                    if (capturedIndex < _state.Presets.Count)
                    {
                        var preset = _state.Presets[capturedIndex];
                        button.SetLabel(preset.DisplayName + "\n" + preset.DisplayFormula);
                        button.SetTooltipDescription("Chọn mặt " + preset.DisplayName + " (" + preset.DisplayFormula + "): " + preset.LearningNote);
                        button.SetInteractable(true);
                        button.Clicked += () => OnFunctionSelected(capturedIndex);
                        BindTooltip(button);
                    }
                    else
                    {
                        button.SetInteractable(false);
                    }
                }
            }

            BindButton(_axisXButton, () => OnAxisSelected(SliceAxisType.X),
                "Cắt mặt cong bằng mặt phẳng đứng x = c để xem đường thiết diện trên mặt phẳng (y, z).");
            BindButton(_axisYButton, () => OnAxisSelected(SliceAxisType.Y),
                "Cắt mặt cong bằng mặt phẳng đứng y = c để xem đường thiết diện trên mặt phẳng (x, z).");
            BindButton(_axisZButton, () => OnAxisSelected(SliceAxisType.Z),
                "Cắt mặt cong bằng mặt phẳng ngang z = c để quan sát đường đồng mức trên (x, y).");
            BindButton(_sliceDecreaseButton, () => OnSliceStepped(-1),
                "Giảm giá trị hằng số c đi 0,25 đơn vị để dịch mặt phẳng cắt sang phía âm.");
            BindButton(_sliceIncreaseButton, () => OnSliceStepped(1),
                "Tăng giá trị hằng số c thêm 0,25 đơn vị để dịch mặt phẳng cắt sang phía dương.");
            BindButton(_rotateLeftButton, () => OnRotateStepped(-1),
                "Xoay mô hình mặt cong sang trái một nấc 45° để quan sát mặt cắt từ góc khác.");
            BindButton(_rotateRightButton, () => OnRotateStepped(1),
                "Xoay mô hình mặt cong sang phải một nấc 45° để quan sát mặt cắt từ góc khác.");
            BindButton(_recenterButton, OnRecenterClicked,
                "Đưa góc nhìn và toàn bộ cụm bảng điều khiển về đúng vị trí ban đầu khi vào phòng.");
            BindButton(_hideHalfButton, OnHiddenHalfCycled,
                "Chọn lần lượt: ẩn phía lớn hơn c, ẩn phía nhỏ hơn c, hiện cả mặt, để nhìn rõ thiết diện.");
            BindButton(_heightColorButton, OnHeightColorToggled,
                "Bật hoặc tắt tô màu mặt cong theo độ cao z để phân biệt nhanh vùng cao và vùng thấp.");
            BindButton(_paramPDecreaseButton, () => OnParameterPStepped(-1),
                "Giảm tham số p đi 0,5 để quan sát mặt cong biến dạng (chỉ dùng cho họ hàm có p).");
            BindButton(_paramPIncreaseButton, () => OnParameterPStepped(1),
                "Tăng tham số p thêm 0,5 để quan sát mặt cong biến dạng (chỉ dùng cho họ hàm có p).");
            BindButton(_stereoToggleButton, OnStereoToggled,
                "Bật hoặc tắt chế độ nhìn lập thể Stereo (IPD = 0) để so sánh cảm nhận chiều sâu 3D.");
            BindButton(_soundToggleButton, OnSoundToggled,
                "Bật hoặc tắt âm nền phòng học và lời đọc 5 điều Bác Hồ dạy.");
            BindButton(_challengeToggleButton, OnChallengeToggled,
                "Bật hoặc tắt thẻ thử thách thao tác khám phá mặt cong.");
            BindButton(_settingsToggleButton, ToggleSettingsPanel,
                "Mở bảng Cài đặt hệ thống (góc nhìn, Stereo, phương thức điều khiển, âm thanh, thử thách).");
            BindButton(_settingsCloseButton, () => SetSettingsOpen(false),
                "Đóng bảng Cài đặt và quay lại thanh điều khiển đồ thị.");
            BindButton(_movePanelButton, OnMovePanelClicked,
                "Nhìn giữ để cầm bảng đi theo hướng nhìn; giữ yên đầu 1,5 giây hoặc bấm Chọn để đặt xuống.");
            BindButton(_moveCloserButton, () => OnPanelDistanceStepped(-1),
                "Kéo cụm bảng lại gần hơn 0,3 m (tối thiểu 1,2 m).");
            BindButton(_moveFartherButton, () => OnPanelDistanceStepped(1),
                "Đẩy cụm bảng ra xa hơn 0,3 m (tối đa 3,5 m trong tầm nhìn giữ 4 m).");
            BindButton(_resetPanelPosButton, OnResetPanelPositionClicked,
                "Trả cụm bảng về đúng vị trí và khoảng cách 2,0 m ban đầu.");

            if (_challengePanel != null)
            {
                BindButton(_challengePanel.PrevButton, OnChallengePrevClicked,
                    "Chuyển về thử thách khám phá trước đó.");
                BindButton(_challengePanel.NextButton, OnChallengeNextClicked,
                    "Chuyển sang thử thách khám phá tiếp theo.");
            }
        }

        private void BindButton(GazeButton button, System.Action handler, string tooltip)
        {
            if (button == null)
            {
                return;
            }

            button.SetTooltipDescription(tooltip);
            button.Clicked += handler;
            BindTooltip(button);
        }

        private void BindTooltip(GazeButton button)
        {
            if (button == null)
            {
                return;
            }

            button.HoverEntered += HandleButtonHoverEntered;
            button.HoverExited += HandleButtonHoverExited;
            if (_pointer != null) button.BindGaze(_pointer, _nextTabOrder++);
        }

        private void HandleButtonHoverEntered(GazeButton button)
        {
            if (ReferenceEquals(_hoveredButton, button))
            {
                return;
            }

            _hoveredButton = button;
            if (_tooltipBox != null)
            {
                _tooltipBox.ShowTyping(button.TooltipDescription);
            }
        }

        private void HandleButtonHoverExited(GazeButton button)
        {
            // Giữ nguyên box thuyết minh để người dùng ngước lên đọc được;
            // chỉ xóa và thay bằng nội dung mới khi di sang nút khác.
        }

        private void SyncAllToBackend()
        {
            if (_backend == null)
            {
                return;
            }

            var error = _backend.SetFunction(_state.CurrentPreset, _state.ParameterP);
            ShowStatus(error ?? _state.CurrentPreset.LearningNote);

            _backend.SetSliceAxis(_state.SliceAxis);
            _backend.SetSliceValue(_state.SliceValue);
            _backend.SetModelRotationYaw(_state.ModelYawDegrees);
            _backend.SetHiddenHalf(_state.HiddenHalf);
            _backend.SetHeightColoring(_state.HeightColoringEnabled);
            _backend.SetStereoEnabled(_state.StereoEnabled);

            HandleSlicePlotUpdated(_backend.GetCurrentSlicePlot());
        }

        private void OnFunctionSelected(int index)
        {
            if (!_state.SelectFunction(index))
            {
                return;
            }

            var error = _backend?.SetFunction(_state.CurrentPreset, _state.ParameterP);
            _backend?.SetSliceValue(_state.SliceValue);
            ShowStatus(error ?? _state.CurrentPreset.LearningNote);
            RefreshView();
        }

        private void OnAxisSelected(SliceAxisType axis)
        {
            if (_backend == null) return;
            _state.SelectAxis(axis);
            _backend?.SetSliceAxis(axis);
            _backend?.SetSliceValue(_state.SliceValue);
            RefreshView();
        }

        public void OnSliceStepped(int direction)
        {
            if (_backend == null) return;
            var step = _config != null ? _config.SliceStep : 0.25f;
            var newValue = _state.StepSliceValue(direction, step);
            _backend?.SetSliceValue(newValue);
            RefreshView();
        }

        public void OnRotateStepped(int direction)
        {
            var preview = _previewModel as IModelYaw;
            if (_backend == null && preview == null) return;
            var stepDegrees = _config != null ? _config.RotationStepDegrees : 45f;
            var yaw = _state.RotateModel(direction, stepDegrees);
            if (_backend != null) _backend.SetModelRotationYaw(yaw);
            else preview.SetModelRotationYaw(yaw);
            RefreshView();
        }

        public void SyncModelYaw(float degrees)
        {
            _state.SyncModelYaw(degrees);
            if (_rotationText) _rotationText.SetText("Góc xoay: {0}°", degrees);
        }

        public void CycleAxis() => OnAxisSelected((SliceAxisType)(((int)_state.SliceAxis + 1) % 3));

        public void OnRecenterClicked()
        {
            if (RecenterRequest != null)
            {
                RecenterRequest();
                return;
            }
            if (_view != null)
            {
                if (!_view.TryRecenter(OnViewCentered))
                    ShowStatus("Chưa thể đặt lại hướng. Hãy nhìn ngang và thử lại.");
                return;
            }

            // HungTest không có cảm biến và vẫn dùng camera giả lập.
            _sandboxGazeTester?.ResetViewToInitial();
            _backend?.RecenterView();
            OnViewCentered();
        }

        private void OnViewCentered()
        {
            if (!this) return;
            _panelMover?.ResetToInitialPose();
            if (_viewFollower) _viewFollower.ResetToInitialPose();
            ShowStatus("Đã đặt lại góc nhìn và bảng về vị trí ban đầu.");
            RefreshPanelPositionControls();
        }

        public void OnMovePanelClicked()
        {
            if (_panelMover == null) return;
            _lastMovePercent = -1;
            _panelMover.BeginMove();
        }

        public void OnPanelDistanceStepped(int direction)
        {
            if (_panelMover == null) return;
            if (_panelMover.StepDistance(direction))
            {
                ShowStatus("Khoảng cách bảng: " + FormatDistance(_panelMover.CurrentDistance));
            }
            else
            {
                ShowStatus(direction < 0
                    ? "Bảng đã ở khoảng cách gần nhất (1,2 m)."
                    : "Bảng đã ở khoảng cách xa nhất (3,5 m).");
            }

            RefreshPanelPositionControls();
        }

        public void OnResetPanelPositionClicked()
        {
            _panelMover?.ResetToInitialPose();
            _viewFollower?.ResetToInitialPose();
            ShowStatus("Đã đưa bảng về vị trí ban đầu (2,0 m).");
            RefreshPanelPositionControls();
        }

        private void HandleMoveStateChanged(bool moving)
        {
            _lastMovePercent = -1;
            if (moving)
            {
                ShowStatus("Đang kéo bảng — quay đầu chọn vị trí, giữ yên 1,5 giây hoặc bấm Chọn để đặt xuống.");
            }
            else if (_panelMover != null)
            {
                ShowStatus("Đã đặt bảng tại vị trí mới (" + FormatDistance(_panelMover.CurrentDistance) + ").");
            }

            RefreshPanelPositionControls();
        }

        private void HandleMoveProgressChanged(float progress)
        {
            if (progress < 0.15f) return;
            var pct = Mathf.RoundToInt(progress * 10f) * 10;
            if (pct == _lastMovePercent) return;
            _lastMovePercent = pct;
            ShowStatus("Giữ yên đầu để đặt bảng... " + pct + "% (hoặc bấm Chọn)");
        }

        private void HandlePanelDistanceChanged(float distance)
        {
            RefreshPanelPositionControls();
        }

        private void RefreshPanelPositionControls()
        {
            if (_panelMover == null) return;
            if (_panelDistanceText != null)
            {
                _panelDistanceText.text = FormatDistance(_panelMover.CurrentDistance);
            }
            if (_movePanelButton != null)
            {
                _movePanelButton.SetActiveHighlight(_panelMover.IsMoving);
            }
            if (_moveCloserButton != null)
            {
                _moveCloserButton.SetInteractable(_panelMover.CanMoveCloser);
            }
            if (_moveFartherButton != null)
            {
                _moveFartherButton.SetInteractable(_panelMover.CanMoveFarther);
            }
        }

        private static string FormatDistance(float meters) =>
            meters.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " m";

        private void OnHiddenHalfCycled()
        {
            var hidden = _state.CycleHiddenHalf();
            _backend?.SetHiddenHalf(hidden);
            ShowStatus(hidden == HiddenHalf.None
                ? "Đang hiện toàn bộ mặt cong."
                : "Đang ẩn phần mặt cong có " + HiddenSideText() + ".");
            RefreshView();
        }

        private string HiddenSideText()
        {
            if (_state.IsCustomPlane) return _state.HiddenHalf == HiddenHalf.Above ? "vế trái > c" : "vế trái < c";
            var axisName = _state.SliceAxis == SliceAxisType.X ? "x"
                : _state.SliceAxis == SliceAxisType.Y ? "y" : "z";
            return axisName + (_state.HiddenHalf == HiddenHalf.Above ? " > c" : " < c");
        }

        private void OnHeightColorToggled()
        {
            var enabled = _state.ToggleHeightColoring();
            _backend?.SetHeightColoring(enabled);
            RefreshView();
        }

        private void OnParameterPStepped(int direction)
        {
            var step = _config != null ? _config.ParameterPStep : 0.5f;
            var p = _state.StepParameterP(direction, step);
            _backend?.SetParameterP(p);
            RefreshView();
        }

        public void OnStereoToggled()
        {
            if ((_backend == null && _stereo == null) || _stereo?.IsSwitching == true ||
                _view?.IsRecentering == true || _stereo is IDisplayLayout { SingleScreen: true })
                return;
            var enabled = _state.ToggleStereo();
            if (_backend != null) _backend.SetStereoEnabled(enabled);
            else _stereo.SetStereo(enabled);
            ShowStatus(enabled ? "Chế độ Stereo: BẬT" : "Chế độ Stereo: TẮT (IPD = 0)");
            RefreshView();
        }

        public void OnSoundToggled()
        {
            var enabled = ClassroomAudioController.ToggleSound();
            ShowStatus(enabled ? "Âm thanh: BẬT" : "Âm thanh: TẮT");
            RefreshView();
        }

        public void OnChallengeToggled()
        {
            _challengeVisible = !_challengeVisible;
            _challengePanel?.SetVisible(_challengeVisible);
            ShowStatus(_challengeVisible ? "Thử thách khám phá: BẬT" : "Thử thách khám phá: TẮT");
            RefreshView();
        }

        public void OnChallengePrevClicked()
        {
            _challengeTracker?.Previous();
            RefreshView();
        }

        public void OnChallengeNextClicked()
        {
            _challengeTracker?.Next();
            RefreshView();
        }

        private void HandleSlicePlotUpdated(SlicePlotData data)
        {
            if (_slicePlotPanel != null && data != null)
            {
                _slicePlotPanel.Render(data);
            }
        }

        private void ShowStatus(string message)
        {
            if (_statusMessageText != null)
            {
                _statusMessageText.text = message ?? string.Empty;
            }
        }

        private void RefreshView()
        {
            RefreshPanelPositionControls();
            if (_rotationText) _rotationText.SetText("Góc xoay: {0}°", _state.ModelYawDegrees);
            if (_stereoToggleButton != null)
            {
                bool single = _layout && _layout.IsActiveHighlight;
                _stereoToggleButton.SetActiveHighlight(!single && _state.StereoEnabled);
                _stereoToggleButton.SetLabel(single ? "Một mắt" :
                    _layout && _stereo is IDisplayLayout display
                        ? (_state.StereoEnabled ? $"Stereo {display.SpacingMm:0} mm" : "Stereo 0 mm")
                        : _state.StereoEnabled ? "Stereo: BẬT" : "Stereo: TẮT");
            }
            if (_soundToggleButton != null)
            {
                var soundOn = ClassroomAudioController.IsSoundEnabled;
                _soundToggleButton.SetActiveHighlight(soundOn);
                _soundToggleButton.SetLabel(soundOn ? "Âm thanh: BẬT" : "Âm thanh: TẮT");
            }
            if (_challengeToggleButton != null)
            {
                _challengeToggleButton.SetActiveHighlight(_challengeVisible);
                _challengeToggleButton.SetLabel(_challengeVisible ? "Thử thách: BẬT" : "Thử thách: TẮT");
            }
            if (_backend == null) return;
            var preset = _state.CurrentPreset;

            if (_functionButtons != null)
            {
                for (var i = 0; i < _functionButtons.Length; i++)
                {
                    if (_functionButtons[i] != null)
                    {
                        _functionButtons[i].SetActiveHighlight(i == _state.FunctionIndex && !_state.IsCustomFunction);
                    }
                }
            }

            if (_customFunctionButton)
            {
                _customFunctionButton.SetActiveHighlight(_state.IsCustomFunction);
                _customFunctionButton.SetLabel(_state.IsCustomFunction
                    ? "Nhập hàm khác\n" + preset.DisplayFormula : "Nhập hàm khác");
            }

            if (_axisXButton != null) _axisXButton.SetActiveHighlight(!_state.IsCustomPlane && _state.SliceAxis == SliceAxisType.X);
            if (_axisYButton != null) _axisYButton.SetActiveHighlight(!_state.IsCustomPlane && _state.SliceAxis == SliceAxisType.Y);
            if (_axisZButton != null) _axisZButton.SetActiveHighlight(!_state.IsCustomPlane && _state.SliceAxis == SliceAxisType.Z);
            if (_customPlaneButton) _customPlaneButton.SetActiveHighlight(_state.IsCustomPlane);

            if (_hideHalfButton != null)
            {
                _hideHalfButton.SetActiveHighlight(_state.HiddenHalf != HiddenHalf.None);
                _hideHalfButton.SetLabel(_state.HiddenHalf == HiddenHalf.None ? "Hiện\ncả mặt" : "Đang ẩn\n" + HiddenSideText());
            }

            if (_heightColorButton != null)
            {
                _heightColorButton.SetActiveHighlight(_state.HeightColoringEnabled);
                _heightColorButton.SetLabel("Tô màu\nđộ cao");
            }

            if (_challengeVisible && _challengePanel != null && _challengeTracker != null)
            {
                if (_challengeTracker.Evaluate(_state))
                {
                    ClassroomAudioController.PlayChallengeSuccess();
                    ShowStatus("Hoàn thành thử thách: " + _challengeTracker.CurrentChallenge.Title);
                }

                _challengePanel.Render(_challengeTracker);
            }

            var hasP = preset != null && preset.HasParameterP;
            if (_paramPDecreaseButton != null) _paramPDecreaseButton.SetInteractable(hasP);
            if (_paramPIncreaseButton != null) _paramPIncreaseButton.SetInteractable(hasP);

            if (_functionTitleText != null && preset != null)
            {
                _functionTitleText.text = preset.DisplayName + " — " + preset.DisplayFormula;
            }

            if (_sliceValueText != null)
            {
                var axisName = _state.SliceAxis == SliceAxisType.X ? "x"
                    : _state.SliceAxis == SliceAxisType.Y ? "y" : "z";
                _sliceValueText.text = (_state.IsCustomPlane ? "c" : axisName) + " = " + _state.SliceValue.ToString("0.00", CultureInfo.InvariantCulture);
            }

            if (_parameterPText != null)
            {
                _parameterPText.text = hasP
                    ? "p = " + _state.ParameterP.ToString("0.00", CultureInfo.InvariantCulture)
                    : "Hàm không có tham số p";
            }
        }
    }
}
