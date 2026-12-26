using SliceVR.XR.Draft;
using UnityEngine;
using UnityEngine.UI;

namespace SliceVR.XR
{
    /// <summary>Giữ nguyên hai viewport. Chỉ đổi khoảng cách mắt giữa lúc màn hình tối.</summary>
    [DisallowMultipleComponent]
    public sealed class StereoControl : MonoBehaviour, IStereoControl
    {
        [SerializeField] private Camera _leftEye;
        [SerializeField] private Camera _rightEye;
        [Tooltip("Bật khi đã đo kính. Khi tắt, dùng cấu hình có sẵn trên Rig.")]
        [SerializeField] private bool _useMeasuredProfile;
        [SerializeField, Range(45, 80)] private float _lensSpacingMm = 64f;
        [SerializeField, Range(45, 120)] private float _verticalFov = 80f;
        private const float Duration = 0.3f;
        private Image _blackout;
        private float _elapsed;
        private bool _desired;
        private Vector3 _leftStart;
        private Vector3 _rightStart;
        private float _leftFov;
        private float _rightFov;
        private bool _ready;

        public bool StereoEnabled { get; private set; } = true;
        public bool IsSwitching { get; private set; }
        public float SpacingMm { get; private set; }
        public float VerticalFov => _leftEye ? _leftEye.fieldOfView : 0f;
        public static float EyeOffset(float ipdMm, bool stereo) => stereo ? ipdMm / 2000f : 0f;

        private void Start()
        {
            if (!_leftEye || !_rightEye)
            {
                Debug.LogError("Thiếu Left Eye hoặc Right Eye trên Stereo Control.", this);
                enabled = false;
                return;
            }

            _leftStart = _leftEye.transform.localPosition;
            _rightStart = _rightEye.transform.localPosition;
            _leftFov = _leftEye.fieldOfView;
            _rightFov = _rightEye.fieldOfView;
            SpacingMm = _useMeasuredProfile ? _lensSpacingMm : Mathf.Abs(_rightStart.x - _leftStart.x) * 1000f;
            _ready = true;
            ApplyProfile();
        }

        public void Bind(Camera left, Camera right)
        {
            _leftEye = left;
            _rightEye = right;
        }

        private void OnEnable()
        {
            if (_ready) ApplyProfile();
        }

        private void ApplyProfile()
        {
            if (_useMeasuredProfile) _leftEye.fieldOfView = _rightEye.fieldOfView = _verticalFov;
            Apply(true);
        }

        private void Apply(bool stereo)
        {
            float dx = EyeOffset(SpacingMm, stereo);
            _leftEye.transform.localPosition = new Vector3(-dx, _leftStart.y, _leftStart.z);
            _rightEye.transform.localPosition = new Vector3(dx, _rightStart.y, _rightStart.z);
            StereoEnabled = stereo;
        }

        public void SetStereo(bool stereo)
        {
            if (!_ready || !isActiveAndEnabled || IsSwitching || StereoEnabled == stereo) return;
            if (!_blackout)
            {
                var overlay = new GameObject("Stereo fade", typeof(RectTransform), typeof(Canvas));
                overlay.transform.SetParent(transform, false);
                var canvas = overlay.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 32000;
                _blackout = new GameObject("Blackout", typeof(RectTransform)).AddComponent<Image>();
                var rect = _blackout.rectTransform;
                rect.SetParent(overlay.transform, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                _blackout.raycastTarget = false;
            }
            _blackout.color = Color.clear;
            _blackout.enabled = true;
            _desired = stereo;
            _elapsed = 0;
            IsSwitching = true;
        }

        private void Update()
        {
            if (!IsSwitching) return;
            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed >= Duration / 2f && _desired != StereoEnabled)
            {
                // Draw at least one fully dark frame even when the frame rate drops.
                _elapsed = Duration / 2f;
                Apply(_desired);
            }
            float alpha = 1f - Mathf.Abs(2f * Mathf.Clamp01(_elapsed / Duration) - 1f);
            _blackout.color = new Color(0, 0, 0, alpha);
            if (_elapsed < Duration) return;
            IsSwitching = false;
            _blackout.enabled = false;
        }

        private void OnDisable()
        {
            IsSwitching = false;
            if (_blackout) _blackout.enabled = false;
            if (!_ready || !_leftEye || !_rightEye) return;
            _leftEye.transform.localPosition = _leftStart;
            _rightEye.transform.localPosition = _rightStart;
            _leftEye.fieldOfView = _leftFov;
            _rightEye.fieldOfView = _rightFov;
        }

        private void OnDestroy()
        {
            if (_blackout) Destroy(_blackout.transform.parent.gameObject);
        }
    }
}
