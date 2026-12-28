using System;
using SliceVR.Core;
using TMPro;
using UnityEngine;

namespace SliceVR.UI
{
    /// <summary>
    /// Công tắc tường 3D hỗ trợ tương tác nhìn giữ (gaze dwell) trong phòng học VR.
    /// Hoạt động với cả SandboxGazeTester (IGazeSelectable) lẫn GazePointer thật trong VR (IGazeTarget).
    /// </summary>
    public class ClassroomWallSwitch : MonoBehaviour, IGazeSelectable, IGazeTarget
    {
        private static readonly Color NormalBorderColor = new Color(1.00f, 0.84f, 0.28f, 0.00f);
        private static readonly Color HoverBorderColor = new Color(1.00f, 0.88f, 0.36f, 0.92f);

        private const float RockerOnAngle = -16f;
        private const float RockerOffAngle = 16f;
        private const float RockerRotateSpeed = 180f;

        [SerializeField] private BoxCollider _hitCollider;
        [SerializeField] private UnityEngine.UI.Image _progressFill;
        [SerializeField] private UnityEngine.UI.Image _highlightBorder;
        [SerializeField] private UnityEngine.UI.Image _ledIndicator;
        [SerializeField] private TMP_Text _stateLabel;
        [SerializeField] private Transform _rockerPivot;
        [SerializeField] private int _tabOrder = 910;
        [Tooltip("Tầm bắn tia tối thiểu để người dùng ở giữa phòng vẫn nhìn trúng công tắc gắn tường")]
        [SerializeField] private float _minRaycastDistance = 10.5f;

        private IGazePointer _pointer;
        private bool _isHovered;
        private float _currentRockerAngle;
        private float _targetRockerAngle;
        private bool _hasInitialAngle;

        public event Action Activated;

        public bool IsInteractable =>
            isActiveAndEnabled &&
            _hitCollider != null &&
            _hitCollider.enabled &&
            !ClassroomNoticeInteractable.IsAnyPopupOpen;

        public bool IsAvailable => this && IsInteractable;
        public int TabOrder => _tabOrder;
        public GazeMode Mode => GazeMode.Select;

        public void Configure(
            BoxCollider hitCollider,
            UnityEngine.UI.Image progressFill,
            UnityEngine.UI.Image highlightBorder,
            UnityEngine.UI.Image ledIndicator,
            TMP_Text stateLabel,
            Transform rockerPivot,
            int tabOrder)
        {
            _hitCollider = hitCollider;
            _progressFill = progressFill;
            _highlightBorder = highlightBorder;
            _ledIndicator = ledIndicator;
            _stateLabel = stateLabel;
            _rockerPivot = rockerPivot;
            _tabOrder = tabOrder;
        }

        public void SetVisualState(string stateText, Color ledColor, bool rockerOn, bool immediate = false)
        {
            if (_stateLabel != null)
            {
                _stateLabel.text = stateText;
            }

            if (_ledIndicator != null)
            {
                _ledIndicator.color = ledColor;
            }

            _targetRockerAngle = rockerOn ? RockerOnAngle : RockerOffAngle;
            if (immediate || !_hasInitialAngle || !Application.isPlaying)
            {
                _currentRockerAngle = _targetRockerAngle;
                _hasInitialAngle = true;
                if (_rockerPivot != null)
                {
                    _rockerPivot.localRotation = Quaternion.Euler(_currentRockerAngle, 0f, 0f);
                }
            }
        }

        private void Awake()
        {
            if (_hitCollider == null)
            {
                _hitCollider = GetComponent<BoxCollider>();
            }

            SetProgressVisual(0f);
            SetHighlightVisual(false);
        }

        private void Start()
        {
            var mainCam = Camera.main;
            if (mainCam != null)
            {
                _pointer = mainCam.GetComponentInParent<IGazePointer>();
            }

            _pointer?.Register(this);
        }

        private void OnEnable()
        {
            _pointer?.Register(this);
        }

        private void OnDisable()
        {
            _pointer?.Unregister(this);
            _isHovered = false;
            SetProgressVisual(0f);
            SetHighlightVisual(false);
        }

        private void OnDestroy()
        {
            _pointer?.Unregister(this);
        }

        private void Update()
        {
            if (_rockerPivot == null || Mathf.Approximately(_currentRockerAngle, _targetRockerAngle))
            {
                return;
            }

            _currentRockerAngle = Mathf.MoveTowards(
                _currentRockerAngle,
                _targetRockerAngle,
                RockerRotateSpeed * Time.deltaTime);
            _rockerPivot.localRotation = Quaternion.Euler(_currentRockerAngle, 0f, 0f);
        }

        public bool TryHit(Ray ray, float maxDistance, out float distance)
        {
            distance = 0f;
            if (!IsAvailable)
            {
                return false;
            }

            var reach = Mathf.Max(maxDistance, _minRaycastDistance);
            if (!_hitCollider.Raycast(ray, out var hit, reach))
            {
                return false;
            }

            // Kẹp khoảng cách trong maxDistance để GazeSession mặc định (4m) vẫn nhận công tắc tường xa
            // nhưng vẫn nhường ưu tiên cho mọi nút UI gần hơn.
            distance = Mathf.Min(hit.distance, Mathf.Max(0.05f, maxDistance - 0.01f));
            return true;
        }

        public void OnGazeEnter()
        {
            if (!IsInteractable)
            {
                return;
            }

            _isHovered = true;
            SetProgressVisual(0f);
            SetHighlightVisual(true);
        }

        public void OnGazeProgress(float normalizedProgress)
        {
            if (!IsInteractable)
            {
                return;
            }

            SetProgressVisual(Mathf.Clamp01(normalizedProgress));
        }

        public void OnGazeSelect()
        {
            if (!IsInteractable)
            {
                return;
            }

            SetProgressVisual(0f);
            ClassroomAudioController.PlayButtonClick();
            Activated?.Invoke();
        }

        public void OnGazeExit()
        {
            _isHovered = false;
            SetProgressVisual(0f);
            SetHighlightVisual(false);
        }

        public void OnTabFocus(bool focused)
        {
            if (focused)
            {
                OnGazeEnter();
            }
            else
            {
                OnGazeExit();
            }
        }

        void IGazeTarget.OnGazeStay(float seconds) { }

        private void SetProgressVisual(float fill)
        {
            if (_progressFill != null)
            {
                _progressFill.fillAmount = fill;
            }
        }

        private void SetHighlightVisual(bool highlighted)
        {
            if (_highlightBorder != null)
            {
                _highlightBorder.color = highlighted && _isHovered ? HoverBorderColor : NormalBorderColor;
            }
        }
    }
}
