using SliceVR.Core;
using UnityEngine;

namespace SliceVR.XR
{
    /// <summary>Stereo thay đổi IPD. Chế độ xem điện thoại dùng một camera ở giữa.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-10)]
    public sealed class StereoControl : MonoBehaviour, IStereoControl, IDisplayLayout
    {
        [SerializeField] private Camera _leftEye;
        [SerializeField] private Camera _rightEye;
        [Tooltip("Bật khi đã đo kính. Khi tắt, dùng cấu hình có sẵn trên Rig.")]
        [SerializeField] private bool _useMeasuredProfile;
        [SerializeField, Range(45, 80)] private float _lensSpacingMm = 64f;
        [SerializeField, Range(45, 120)] private float _verticalFov = 80f;
        private ViewFade _fade;
        private Vector3 _leftStart;
        private Vector3 _rightStart;
        private float _leftFov;
        private float _rightFov;
        private bool _ready;

        public bool StereoEnabled { get; private set; } = true;
        public bool SingleScreen { get; private set; }
        public bool IsSwitching => _fade && _fade.IsActiveFor(this);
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
            _fade = ViewFade.ForRig(gameObject);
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
            float dx = EyeOffset(SpacingMm, stereo && !SingleScreen);
            _leftEye.transform.localPosition = new Vector3(-dx, _leftStart.y, _leftStart.z);
            _rightEye.transform.localPosition = new Vector3(dx, _rightStart.y, _rightStart.z);
            StereoEnabled = stereo;
            Debug.Log($"[Display] eyes={(SingleScreen ? 1 : 2)} IPD={dx * 2000f:F1} mm", this);
        }

        public bool TrySetSingleScreen(bool single)
        {
            if (!_ready || !isActiveAndEnabled || SingleScreen == single) return false;
            return _fade.TryBegin(this, () =>
            {
                SingleScreen = single;
                _leftEye.rect = new Rect(0, 0, single ? 1f : .5f, 1);
                _rightEye.enabled = !single;
                Apply(StereoEnabled);
            });
        }

        public void SetStereo(bool stereo)
        {
            if (!_ready || !isActiveAndEnabled || IsSwitching || StereoEnabled == stereo) return;
            _fade.TryBegin(this, () => Apply(stereo));
        }

        private void OnDisable()
        {
            if (_fade) _fade.Cancel(this);
            if (!_ready || !_leftEye || !_rightEye) return;
            SingleScreen = false;
            _leftEye.rect = new Rect(0, 0, .5f, 1);
            _rightEye.enabled = true;
            _leftEye.transform.localPosition = _leftStart;
            _rightEye.transform.localPosition = _rightStart;
            _leftEye.fieldOfView = _leftFov;
            _rightEye.fieldOfView = _rightFov;
        }
    }
}
