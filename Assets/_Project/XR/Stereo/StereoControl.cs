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
        private bool _customProjection;
        private Vector2Int _size;
        private Rect _leftRect, _rightRect;
        private Vector2 _fov;
        private OpticalProfile _profile;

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
            // Dùng đúng cấu hình đã thử. Bỏ qua PlayerPrefs từ các APK hiệu chuẩn.
            _profile = StereoOptics.DefaultFor(SystemInfo.deviceModel);
            Debug.Log($"[G10] {SystemInfo.deviceModel} L={_profile.Lens} W={_profile.Width} " +
                $"X={_profile.X} Y={_profile.Y} enabled={_profile.Enabled}", this);
            _ready = true;
            ApplyProfile();
        }

        public Vector2 OpticalCenter(bool rightEye)
        {
            if (SingleScreen) return new Vector2(.5f, .5f);
            return StereoOptics.Center(_profile, rightEye, _size,
                rightEye ? _rightEye.rect : _leftEye.rect);
        }

        private void LateUpdate()
        {
            if (!_ready) return;
            if (_size.x != Screen.width || _size.y != Screen.height ||
                _leftRect != _leftEye.rect || _rightRect != _rightEye.rect ||
                _fov.x != _leftEye.fieldOfView || _fov.y != _rightEye.fieldOfView)
                RefreshProjection();
        }

        private void ResetProjection()
        {
            if (!_customProjection) return;
            _leftEye.ResetProjectionMatrix();
            _rightEye.ResetProjectionMatrix();
            _customProjection = false;
        }

        private void RefreshProjection()
        {
            ResetProjection();
            _size = new Vector2Int(Screen.width, Screen.height);
            _leftRect = _leftEye.rect;
            _rightRect = _rightEye.rect;
            _fov = new Vector2(_leftEye.fieldOfView, _rightEye.fieldOfView);
            if (SingleScreen || !_profile.Enabled || _size.x <= _size.y) return;
            // Hai ảnh mono vẫn đi qua hai thấu kính, chỉ bỏ bù khi xem một màn hình.
            _leftEye.projectionMatrix = StereoOptics.Project(_leftEye.projectionMatrix, _leftRect, OpticalCenter(false));
            _rightEye.projectionMatrix = StereoOptics.Project(_rightEye.projectionMatrix, _rightRect, OpticalCenter(true));
            _customProjection = true;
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
            RefreshProjection();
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
            ResetProjection();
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
