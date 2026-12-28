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
        [Tooltip("Component cài ILabBackend (để trống khi thử độc lập với MockLabBackend)")]
        [SerializeField] private MonoBehaviour _backendBehaviour;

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
        private int _nextTabOrder;
        private GazeButton _hoveredButton;
        private bool _started;

        public ControlPanelState State => _state;
        public System.Action RecenterRequest { private get; set; }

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
                mainCam.TryGetComponent(out _sandboxGazeTester);
                if (_pointer != null && _sandboxGazeTester)
                    _sandboxGazeTester.enabled = false;
            }

            if (_backendBehaviour is ILabBackend assignedBackend)
            {
                _backend = assignedBackend;
            }
            else
            {
                _backend = new MockLabBackend();
            }

            WireButtons();
        }

        private void OnEnable()
        {
            if (_backend != null)
            {
                _backend.SlicePlotUpdated += HandleSlicePlotUpdated;
            }
        }

        private void Start()
        {
            _started = true;
            _challengePanel?.SetVisible(_challengeVisible);
            SyncAllToBackend();
            RefreshView();
        }

        private void OnDisable()
        {
            if (_backend != null)
            {
                _backend.SlicePlotUpdated -= HandleSlicePlotUpdated;
            }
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

            _backend = backend;
            if (isActiveAndEnabled)
            {
                _backend.SlicePlotUpdated += HandleSlicePlotUpdated;
                if (!_started) return;
                SyncAllToBackend();
                RefreshView();
            }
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
            BindButton(_hideHalfButton, OnHideHalfToggled,
                "Ẩn hoặc hiện nửa mặt cong ở một phía mặt phẳng cắt để nhìn rõ thiết diện bên trong.");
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
            _backend.SetHideHalfSurface(_state.HideHalfSurface);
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
            _state.SelectAxis(axis);
            _backend?.SetSliceAxis(axis);
            _backend?.SetSliceValue(_state.SliceValue);
            RefreshView();
        }

        public void OnSliceStepped(int direction)
        {
            var step = _config != null ? _config.SliceStep : 0.25f;
            var newValue = _state.StepSliceValue(direction, step);
            _backend?.SetSliceValue(newValue);
            RefreshView();
        }

        public void OnRotateStepped(int direction)
        {
            var stepDegrees = _config != null ? _config.RotationStepDegrees : 45f;
            var yaw = _state.RotateModel(direction, stepDegrees);
            _backend?.SetModelRotationYaw(yaw);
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
            if (_viewFollower) _viewFollower.ResetToInitialPose();
            ShowStatus("Đã đặt lại góc nhìn và bảng về vị trí ban đầu.");
        }

        private void OnHideHalfToggled()
        {
            var hide = _state.ToggleHideHalfSurface();
            _backend?.SetHideHalfSurface(hide);
            ShowStatus(hide ? "Đang ẩn nửa mặt cong ở một phía lát cắt." : "Đang hiện toàn bộ mặt cong.");
            RefreshView();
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
            var enabled = _state.ToggleStereo();
            _backend?.SetStereoEnabled(enabled);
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
            var preset = _state.CurrentPreset;

            if (_functionButtons != null)
            {
                for (var i = 0; i < _functionButtons.Length; i++)
                {
                    if (_functionButtons[i] != null)
                    {
                        _functionButtons[i].SetActiveHighlight(i == _state.FunctionIndex);
                    }
                }
            }

            if (_axisXButton != null) _axisXButton.SetActiveHighlight(_state.SliceAxis == SliceAxisType.X);
            if (_axisYButton != null) _axisYButton.SetActiveHighlight(_state.SliceAxis == SliceAxisType.Y);
            if (_axisZButton != null) _axisZButton.SetActiveHighlight(_state.SliceAxis == SliceAxisType.Z);

            if (_hideHalfButton != null)
            {
                _hideHalfButton.SetActiveHighlight(_state.HideHalfSurface);
                _hideHalfButton.SetLabel(_state.HideHalfSurface ? "Ẩn nửa mặt: BẬT" : "Ẩn nửa mặt: TẮT");
            }

            if (_heightColorButton != null)
            {
                _heightColorButton.SetActiveHighlight(_state.HeightColoringEnabled);
                _heightColorButton.SetLabel(_state.HeightColoringEnabled ? "Tô màu cao độ: BẬT" : "Tô màu cao độ: TẮT");
            }

            if (_stereoToggleButton != null)
            {
                _stereoToggleButton.SetActiveHighlight(_state.StereoEnabled);
                _stereoToggleButton.SetLabel(_state.StereoEnabled ? "Stereo: BẬT" : "Stereo: TẮT");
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
                _sliceValueText.text = axisName + " = " + _state.SliceValue.ToString("0.00", CultureInfo.InvariantCulture);
            }

            if (_rotationText != null)
            {
                _rotationText.text = "Góc xoay: " + _state.ModelYawDegrees.ToString("0", CultureInfo.InvariantCulture) + "°";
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
