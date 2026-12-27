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
        private static readonly Color DefaultNormal = new Color(0.08f, 0.34f, 0.58f, 0.64f);
        private static readonly Color DefaultHover = new Color(0.18f, 0.58f, 0.88f, 0.80f);
        private static readonly Color DefaultActive = new Color(0.06f, 0.68f, 0.94f, 0.88f);
        private static readonly Color DefaultProgress = new Color(1.00f, 0.82f, 0.28f, 1.00f);
        private static readonly Color DefaultDisabled = new Color(0.16f, 0.26f, 0.38f, 0.34f);

        [SerializeField] private UIConfig _config;
        [SerializeField] private UnityEngine.UI.Image _background;
        [SerializeField] private UnityEngine.UI.Image _progressFill;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private string _tooltipDescription;
        [SerializeField] private bool _interactable = true;
        [SerializeField] private UnityEvent _onClicked;

        private bool _isHovered;
        private bool _hasControllerFocus;
        private bool _isActiveHighlight;
        private Collider _hitArea;
        private IGazePointer _pointer;

        public event Action Clicked;
        public event Action<GazeButton> HoverEntered;
        public event Action<GazeButton> HoverExited;

        public bool IsInteractable => _interactable && isActiveAndEnabled;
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

            RefreshVisual();
        }

        private void OnDisable()
        {
            _pointer?.Unregister(this);
            if (_isHovered)
            {
                _isHovered = false;
                HoverExited?.Invoke(this);
            }

            SetProgressVisual(0f);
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

            RefreshVisual();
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
            Clicked?.Invoke();
            _onClicked?.Invoke();
            RefreshVisual();
        }

        public void OnGazeExit()
        {
            var wasHovered = _isHovered;
            _isHovered = false;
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

        private void RefreshVisual()
        {
            if (_background == null)
            {
                return;
            }

            if (!_interactable)
            {
                _background.color = _config != null ? _config.DisabledColor : DefaultDisabled;
                return;
            }

            if (_hasControllerFocus)
            {
                _background.color = new Color32(150, 78, 8, 255);
                return;
            }

            if (_isHovered)
            {
                _background.color = _config != null ? _config.HoverColor : DefaultHover;
                return;
            }

            if (_isActiveHighlight)
            {
                _background.color = _config != null ? _config.ActiveColor : DefaultActive;
                return;
            }

            _background.color = _config != null ? _config.NormalColor : DefaultNormal;
        }
    }
}
