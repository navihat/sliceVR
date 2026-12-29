using SliceVR.Core;
using UnityEngine;

namespace SliceVR.UI
{
    /// <summary>
    /// Cho phép tương tác nhìn giữ (1,5s) lên bảng đỏ "5 ĐIỀU BÁC HỒ DẠY" trên tường lớp học
    /// để mở pop-up mô hình 3D thu nhỏ hiển thị đầy đủ nội dung ngay trước tầm nhìn người dùng.
    /// Hoạt động với cả SandboxGazeTester (IGazeSelectable) lẫn GazePointer thật trong VR (IGazeTarget).
    /// </summary>
    public class ClassroomNoticeInteractable : MonoBehaviour, IGazeSelectable, IGazeTarget
    {
        private static readonly Color NormalBorderColor = new Color(1.00f, 0.84f, 0.28f, 0.00f);
        private static readonly Color HoverBorderColor = new Color(1.00f, 0.88f, 0.36f, 0.90f);

        [SerializeField] private BoxCollider _hitCollider;
        [SerializeField] private UnityEngine.UI.Image _progressFill;
        [SerializeField] private UnityEngine.UI.Image _highlightBorder;
        [SerializeField] private GameObject _popupRoot;
        [SerializeField] private GazeButton _closeButton;
        [Header("Âm thanh đọc 5 điều Bác Hồ dạy")]
        [SerializeField] private AudioSource _voiceSource;
        [SerializeField] private AudioClip _voiceClip;
        [SerializeField, Range(0f, 1f)] private float _voiceVolume = 1.0f;
        [Tooltip("Khoảng cách đặt pop-up 3D thu nhỏ trước mắt người dùng (m) — gần hơn ControlBar (1.45m) để không cắt xuyên")]
        [SerializeField] private float _popupDistance = 1.26f;
        [SerializeField] private float _popupHeightOffset = 0.16f;
        [SerializeField] private float _openScale = 0.78f;
        [SerializeField] private float _openAnimationSeconds = 0.22f;
        [Tooltip("Tầm bắn tia tối thiểu để người dùng ở giữa phòng vẫn nhìn trúng bảng trên tường")]
        [SerializeField] private float _minRaycastDistance = 10.5f;
        [SerializeField] private int _tabOrder = 900;

        private static ClassroomNoticeInteractable _activePopup;

        private IGazePointer _pointer;
        private bool _isHovered;
        private bool _isOpening;
        private bool _wasVoicePlaying;
        private float _openElapsed;

        public static bool IsAnyPopupOpen => _activePopup != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticPopupState()
        {
            _activePopup = null;
        }

        public bool IsInteractable => isActiveAndEnabled && _hitCollider != null && _hitCollider.enabled;
        public bool IsAvailable => this && IsInteractable;
        public int TabOrder => _tabOrder;
        public GazeMode Mode => GazeMode.Select;
        public bool IsPopupOpen => _popupRoot != null && _popupRoot.activeSelf;

        public void Configure(
            BoxCollider hitCollider,
            UnityEngine.UI.Image progressFill,
            UnityEngine.UI.Image highlightBorder,
            GameObject popupRoot,
            GazeButton closeButton,
            AudioSource voiceSource = null,
            AudioClip voiceClip = null,
            int tabOrder = 900,
            float openScale = -1f)
        {
            _hitCollider = hitCollider;
            _progressFill = progressFill;
            _highlightBorder = highlightBorder;
            _popupRoot = popupRoot;
            _closeButton = closeButton;
            _voiceSource = voiceSource;
            _voiceClip = voiceClip;
            _tabOrder = tabOrder;
            if (openScale > 0f)
            {
                _openScale = openScale;
            }
        }

        private void Awake()
        {
            if (_hitCollider == null)
            {
                _hitCollider = GetComponent<BoxCollider>();
            }

            if (_voiceSource == null)
            {
                _voiceSource = GetComponent<AudioSource>();
            }

            if (_voiceSource != null)
            {
                _voiceSource.playOnAwake = false;
                _voiceSource.loop = false;
                _voiceSource.spatialBlend = 0f;
                if (_voiceClip != null)
                {
                    _voiceSource.clip = _voiceClip;
                }
            }

            SetProgressVisual(0f);
            SetHighlightVisual(false);

            if (_popupRoot != null)
            {
                _popupRoot.SetActive(false);
            }

            if (_closeButton != null)
            {
                _closeButton.Clicked += ClosePopup;
            }
        }

        private void Start()
        {
            var mainCam = Camera.main;
            if (mainCam != null)
            {
                _pointer = mainCam.GetComponentInParent<IGazePointer>();
            }

            if (_pointer != null)
            {
                _pointer.Register(this);
                if (_closeButton != null)
                {
                    _closeButton.BindGaze(_pointer, _tabOrder + 1);
                }
            }
        }

        private void OnEnable()
        {
            _pointer?.Register(this);
            ClassroomAudioController.SoundEnabledChanged += HandleSoundEnabledChanged;
        }

        private void OnDisable()
        {
            _pointer?.Unregister(this);
            ClassroomAudioController.SoundEnabledChanged -= HandleSoundEnabledChanged;
            if (IsPopupOpen)
            {
                ClosePopup();
            }
            else
            {
                StopPopupVoice();
            }

            _isHovered = false;
            SetProgressVisual(0f);
            SetHighlightVisual(false);
        }

        private void OnDestroy()
        {
            _pointer?.Unregister(this);
            if (_closeButton != null)
            {
                _closeButton.Clicked -= ClosePopup;
            }

            if (ReferenceEquals(_activePopup, this))
            {
                _activePopup = null;
            }
        }

        private void Update()
        {
            if (_wasVoicePlaying && (_voiceSource == null || !_voiceSource.isPlaying))
            {
                _wasVoicePlaying = false;
                ClassroomAudioController.SetPopupVoiceActive(false);
            }

            if (!_isOpening || _popupRoot == null)
            {
                return;
            }

            _openElapsed += Time.deltaTime;
            var t = _openAnimationSeconds > 1e-4f
                ? Mathf.Clamp01(_openElapsed / _openAnimationSeconds)
                : 1f;
            var eased = Mathf.SmoothStep(0.15f, _openScale, t);
            _popupRoot.transform.localScale = Vector3.one * eased;

            if (t >= 1f)
            {
                _popupRoot.transform.localScale = Vector3.one * _openScale;
                _isOpening = false;
            }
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

            // Kẹp khoảng cách trong maxDistance để GazeSession mặc định (4m) vẫn nhận bảng ở tường xa (~5.7m)
            // nhưng vẫn nhường ưu tiên cho mọi nút UI gần hơn (~2m).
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
            TogglePopup();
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

        public void TogglePopup()
        {
            if (IsPopupOpen)
            {
                ClosePopup();
            }
            else
            {
                OpenPopup();
            }
        }

        public void OpenPopup()
        {
            if (_popupRoot == null)
            {
                return;
            }

            var mainCam = Camera.main;
            if (mainCam != null)
            {
                var head = mainCam.transform;
                var flatForward = new Vector3(head.forward.x, 0f, head.forward.z);
                if (flatForward.sqrMagnitude < 1e-4f)
                {
                    flatForward = Vector3.forward;
                }
                else
                {
                    flatForward.Normalize();
                }

                // Đặt đứng yên trong world-space ngay trước hướng nhìn ngang hiện tại (không bám camera).
                // Mặt chữ của popup quay về -Z local nên LookRotation(flatForward) sẽ hướng thẳng về mắt.
                _popupRoot.transform.position = head.position + flatForward * _popupDistance + Vector3.up * _popupHeightOffset;
                _popupRoot.transform.rotation = Quaternion.LookRotation(flatForward, Vector3.up);
            }

            if (_activePopup != null && !ReferenceEquals(_activePopup, this))
            {
                _activePopup.ClosePopup();
            }

            _activePopup = this;
            _popupRoot.SetActive(true);
            _openElapsed = 0f;
            _isOpening = true;
            _popupRoot.transform.localScale = Vector3.one * 0.15f;

            PlayPopupVoiceIfAllowed();
        }

        public void ClosePopup()
        {
            _isOpening = false;
            if (ReferenceEquals(_activePopup, this))
            {
                _activePopup = null;
            }
            if (_popupRoot != null)
            {
                _popupRoot.transform.localScale = Vector3.one * _openScale;
                _popupRoot.SetActive(false);
            }

            if (_voiceClip != null || _wasVoicePlaying)
            {
                StopPopupVoice();
            }
        }

        private void HandleSoundEnabledChanged(bool enabled)
        {
            if (!IsPopupOpen)
            {
                return;
            }

            if (enabled)
            {
                PlayPopupVoiceIfAllowed();
            }
            else
            {
                _wasVoicePlaying = false;
                if (_voiceSource != null)
                {
                    _voiceSource.Stop();
                }
            }
        }

        private void PlayPopupVoiceIfAllowed()
        {
            if (!ClassroomAudioController.IsSoundEnabled || _voiceSource == null || _voiceClip == null)
            {
                return;
            }

            ClassroomAudioController.SetPopupVoiceActive(true);
            _voiceSource.clip = _voiceClip;
            _voiceSource.loop = false;
            _voiceSource.spatialBlend = 0f;
            _voiceSource.volume = _voiceVolume;
            _voiceSource.Stop();
            _voiceSource.Play();
            _wasVoicePlaying = true;
        }

        private void StopPopupVoice()
        {
            _wasVoicePlaying = false;
            if (_voiceSource != null && _voiceSource.isPlaying)
            {
                _voiceSource.Stop();
            }

            ClassroomAudioController.SetPopupVoiceActive(false);
        }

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
