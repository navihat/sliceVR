using System;
using SliceVR.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace SliceVR.UI
{
    /// <summary>
    /// Nút điều khiển world-space hỗ trợ tương tác nhìn giữ (gaze dwell).
    /// Cần gắn kèm BoxCollider trên cùng GameObject để tia nhìn từ GazePointer bắn trúng.
    /// </summary>
    public class GazeButton : MonoBehaviour, IGazeSelectable, IGazeTarget
    {
        private static readonly Color DefaultNormal = new Color(0.10f, 0.21f, 0.35f, 0.80f);
        private static readonly Color DefaultHover = new Color(0.16f, 0.46f, 0.74f, 0.94f);
        private static readonly Color DefaultActive = new Color(0.06f, 0.58f, 0.84f, 0.96f);
        private static readonly Color DefaultProgress = new Color(1.00f, 0.84f, 0.26f, 1.00f);
        private static readonly Color DefaultDisabled = new Color(0.10f, 0.14f, 0.21f, 0.38f);
        private static readonly Color LabelNormalColor = new Color(0.94f, 0.97f, 1.00f, 1.00f);
        private static readonly Color LabelHighlightColor = Color.white;
        private static readonly Color LabelDisabledColor = new Color(0.62f, 0.70f, 0.80f, 0.55f);

        [SerializeField] private UIConfig _config;
        [SerializeField] private UnityEngine.UI.Image _background;
        [SerializeField] private UnityEngine.UI.Image _progressFill;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private string _tooltipDescription;
        [SerializeField] private bool _interactable = true;
        [Tooltip("Cho phép bấm nút này ngay cả khi đang mở pop-up 3D (chỉ bật cho nút Đóng pop-up)")]
        [SerializeField] private bool _allowWhileModalOpen;
        [Tooltip("Tự lặp lại kích hoạt nếu người dùng tiếp tục giữ mắt trên nút (dùng cho c-, c+, Giảm/Tăng p)")]
        [SerializeField] private bool _repeatWhileHeld;
        [SerializeField, Min(0.15f)] private float _repeatIntervalSeconds = 0.65f;
        [Header("Hiệu ứng hover mượt")]
        [SerializeField, Range(1f, 1.12f)] private float _hoverScale = 1.035f;
        [SerializeField, Range(4f, 30f)] private float _visualLerpSpeed = 14f;
        [SerializeField] private UnityEvent _onClicked;

        private bool _isHovered;
        private bool _hasControllerFocus;
        private bool _isActiveHighlight;
        private bool _isRepeating;
        private float _repeatElapsed;
        private Color _targetColor = DefaultNormal;
        private Vector3 _baseScale = Vector3.one;
        private bool _hasBaseScale;
        private Collider _hitArea;
        private IGazePointer _pointer;

        public event Action Clicked;
        public event Action<GazeButton> HoverEntered;
        public event Action<GazeButton> HoverExited;

        public bool IsInteractable => _interactable && isActiveAndEnabled && !UIPanelMover.IsAnyPanelMoving && (_allowWhileModalOpen || !ClassroomNoticeInteractable.IsAnyPopupOpen);
        public bool IsHovered => _isHovered;
        public bool IsActiveHighlight => _isActiveHighlight;
        public string TooltipDescription => _tooltipDescription;
        public int TabOrder { get; private set; }
        public GazeMode Mode => GazeMode.Select;
        public bool IsAvailable => this && IsInteractable && _hitArea && _hitArea.enabled;

        public void BindGaze(IGazePointer pointer, int tabOrder)
        {
            _pointer?.Unregister(this);
            _hitArea = GetComponent<Collider>();
            _pointer = pointer;
            TabOrder = tabOrder;
            if (isActiveAndEnabled) _pointer?.Register(this);
        }

        public bool TryHit(Ray ray, float maxDistance, out float distance)
        {
            distance = 0f;
            if (!IsAvailable || !_hitArea.Raycast(ray, out var hit, maxDistance)) return false;
            distance = hit.distance;
            return true;
        }

        public void OnTabFocus(bool focused)
        {
            _hasControllerFocus = focused;
            if (focused) OnGazeEnter();
            else OnGazeExit();
        }

        // Các nút của bảng chỉ chọn một lần, không chạy liên tục.
        void IGazeTarget.OnGazeStay(float seconds) { }

        private void OnEnable() => _pointer?.Register(this);

        private void Awake()
        {
            _baseScale = transform.localScale;
            _hasBaseScale = true;

            if (_progressFill != null)
            {
                _progressFill.fillAmount = 0f;
                _progressFill.color = _config != null ? _config.DwellProgressColor : DefaultProgress;
                _progressFill.raycastTarget = false;
            }

            if (_label != null)
            {
                _label.raycastTarget = false;
            }

            RefreshVisual(immediate: true);
        }

        private void OnDisable()
        {
            _pointer?.Unregister(this);
            _isRepeating = false;
            _repeatElapsed = 0f;
            if (_isHovered)
            {
                _isHovered = false;
                HoverExited?.Invoke(this);
            }

            SetProgressVisual(0f);
        }

        private void Update()
        {
            UpdateHoverAnimation();

            if (!_isRepeating || !_isHovered || !IsInteractable)
            {
                return;
            }

            var interval = Mathf.Max(0.15f, _repeatIntervalSeconds);
            _repeatElapsed += Time.deltaTime;
            SetProgressVisual(Mathf.Clamp01(_repeatElapsed / interval));

            if (_repeatElapsed >= interval)
            {
                _repeatElapsed = 0f;
                SetProgressVisual(0f);
                ClassroomAudioController.PlayButtonClick();
                Clicked?.Invoke();
                _onClicked?.Invoke();
            }
        }

        private void UpdateHoverAnimation()
        {
            var lerpFactor = 1f - Mathf.Exp(-_visualLerpSpeed * Time.deltaTime);

            if (_background != null)
            {
                var current = _background.color;
                if (Mathf.Abs(current.r - _targetColor.r) > 0.002f
                    || Mathf.Abs(current.g - _targetColor.g) > 0.002f
                    || Mathf.Abs(current.b - _targetColor.b) > 0.002f
                    || Mathf.Abs(current.a - _targetColor.a) > 0.002f)
                {
                    _background.color = Color.Lerp(current, _targetColor, lerpFactor);
                }
            }

            if (_hasBaseScale)
            {
                var desiredScale = _isHovered && IsInteractable ? _baseScale * _hoverScale : _baseScale;
                if ((transform.localScale - desiredScale).sqrMagnitude > 1e-6f)
                {
                    transform.localScale = Vector3.Lerp(transform.localScale, desiredScale, lerpFactor);
                }
            }
        }

        public void SetBehaviorOptions(bool allowWhileModalOpen, bool repeatWhileHeld, float repeatIntervalSeconds = 0.65f)
        {
            _allowWhileModalOpen = allowWhileModalOpen;
            _repeatWhileHeld = repeatWhileHeld;
            _repeatIntervalSeconds = Mathf.Max(0.15f, repeatIntervalSeconds);
        }

        public void Configure(
            UIConfig config,
            UnityEngine.UI.Image background,
            UnityEngine.UI.Image progressFill,
            TMP_Text label)
        {
            _config = config;
            _background = background;
            _progressFill = progressFill;
            _label = label;

            if (_progressFill != null)
            {
                _progressFill.fillAmount = 0f;
                _progressFill.color = _config != null ? _config.DwellProgressColor : DefaultProgress;
                _progressFill.raycastTarget = false;
            }

            RefreshVisual(immediate: true);
        }

        public void SetLabel(string text)
        {
            if (_label != null)
            {
                _label.text = text;
            }
        }

        public void SetTooltipDescription(string description)
        {
            _tooltipDescription = description;
        }

        public void SetInteractable(bool interactable)
        {
            _interactable = interactable;
            if (!_interactable)
            {
                _isHovered = false;
                _isRepeating = false;
                _repeatElapsed = 0f;
                SetProgressVisual(0f);
            }

            RefreshVisual();
        }

        public void SetActiveHighlight(bool isActive)
        {
            _isActiveHighlight = isActive;
            RefreshVisual();
        }

        public void OnGazeEnter()
        {
            if (!IsInteractable)
            {
                return;
            }

            _isHovered = true;
            SetProgressVisual(0f);
            RefreshVisual();
            HoverEntered?.Invoke(this);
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
            Clicked?.Invoke();
            _onClicked?.Invoke();

            if (_repeatWhileHeld && _isHovered)
            {
                _isRepeating = true;
                _repeatElapsed = 0f;
            }

            RefreshVisual();
        }

        public void OnGazeExit()
        {
            var wasHovered = _isHovered;
            _isHovered = false;
            _isRepeating = false;
            _repeatElapsed = 0f;
            SetProgressVisual(0f);
            RefreshVisual();
            if (wasHovered)
            {
                HoverExited?.Invoke(this);
            }
        }

        private void SetProgressVisual(float value)
        {
            if (_progressFill != null)
            {
                _progressFill.fillAmount = value;
            }
        }

        private void RefreshVisual(bool immediate = false)
        {
            if (!_interactable)
            {
                _targetColor = _config != null ? _config.DisabledColor : DefaultDisabled;
                if (_label != null) _label.color = LabelDisabledColor;
            }
            else if (_hasControllerFocus)
            {
                _targetColor = new Color32(150, 78, 8, 255);
                if (_label != null) _label.color = LabelHighlightColor;
            }
            else if (_isHovered)
            {
                _targetColor = _config != null ? _config.HoverColor : DefaultHover;
                if (_label != null) _label.color = LabelHighlightColor;
            }
            else if (_isActiveHighlight)
            {
                _targetColor = _config != null ? _config.ActiveColor : DefaultActive;
                if (_label != null) _label.color = LabelHighlightColor;
            }
            else
            {
                _targetColor = _config != null ? _config.NormalColor : DefaultNormal;
                if (_label != null) _label.color = LabelNormalColor;
            }

            if (immediate || !Application.isPlaying)
            {
                if (_background != null)
                {
                    _background.color = _targetColor;
                }

                if (_hasBaseScale)
                {
                    transform.localScale = _isHovered && IsInteractable ? _baseScale * _hoverScale : _baseScale;
                }
            }
        }
    }
}
