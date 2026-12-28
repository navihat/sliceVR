using UnityEngine;

namespace SliceVR.UI
{
    /// <summary>
    /// Tương tác thụ động (attention-aware UI fade):
    /// tự làm dịu độ mờ của cụm bảng UI khi người dùng quay đầu ngắm cửa sổ/cuối lớp
    /// hoặc khi mở pop-up 3D "5 điều Bác Hồ dạy", rồi sáng rõ lại khi quay về phía trước.
    /// Không cấp phát bộ nhớ trong Update().
    /// </summary>
    public class UIAttentionFader : MonoBehaviour
    {
        [SerializeField] private CanvasGroup[] _canvasGroups;
        [Tooltip("Góc quay đầu ngang (độ) vẫn giữ UI sáng rõ 100% — đủ bao trọn 2 cánh ±48°")]
        [SerializeField, Range(30f, 90f)] private float _fullVisibleAngle = 62f;
        [Tooltip("Góc quay đầu ngang (độ) để UI mờ dịu xuống mức tối thiểu")]
        [SerializeField, Range(60f, 150f)] private float _fullDimAngle = 92f;
        [Tooltip("Độ mờ (alpha) khi người dùng đang ngắm phòng hoặc mở pop-up 3D")]
        [SerializeField, Range(0.05f, 1f)] private float _dimmedAlpha = 0.25f;
        [SerializeField, Range(0.5f, 10f)] private float _fadeSpeed = 3.2f;
        [SerializeField] private bool _dimWhileNoticePopupOpen = true;

        private Transform _headTransform;
        private float _currentAlpha = 1f;

        public float CurrentAlpha => _currentAlpha;

        public void Configure(CanvasGroup[] canvasGroups)
        {
            _canvasGroups = canvasGroups;
        }

        public static float ComputeTargetAlpha(
            float yawAngleDegrees,
            float fullVisibleAngle,
            float fullDimAngle,
            float dimmedAlpha)
        {
            if (yawAngleDegrees <= fullVisibleAngle)
            {
                return 1f;
            }

            if (yawAngleDegrees >= fullDimAngle || fullDimAngle <= fullVisibleAngle + 1e-4f)
            {
                return Mathf.Clamp01(dimmedAlpha);
            }

            var t = (yawAngleDegrees - fullVisibleAngle) / (fullDimAngle - fullVisibleAngle);
            return Mathf.SmoothStep(1f, Mathf.Clamp01(dimmedAlpha), t);
        }

        public void ApplyAlphaImmediate(float alpha)
        {
            _currentAlpha = Mathf.Clamp01(alpha);
            if (_canvasGroups == null)
            {
                return;
            }

            for (var i = 0; i < _canvasGroups.Length; i++)
            {
                var group = _canvasGroups[i];
                if (group != null)
                {
                    group.alpha = _currentAlpha;
                }
            }
        }

        private void Awake()
        {
            if (_canvasGroups == null || _canvasGroups.Length == 0)
            {
                _canvasGroups = GetComponentsInChildren<CanvasGroup>(true);
            }

            ApplyAlphaImmediate(1f);
        }

        private void Update()
        {
            var targetAlpha = 1f;

            if (_dimWhileNoticePopupOpen && ClassroomNoticeInteractable.IsAnyPopupOpen)
            {
                targetAlpha = Mathf.Clamp01(_dimmedAlpha);
            }
            else
            {
                if (_headTransform == null)
                {
                    var mainCam = Camera.main;
                    if (mainCam != null)
                    {
                        _headTransform = mainCam.transform;
                    }
                }

                if (_headTransform != null)
                {
                    var rigForward = transform.forward;
                    var rigFlat = new Vector3(rigForward.x, 0f, rigForward.z);
                    var headForward = _headTransform.forward;
                    var headFlat = new Vector3(headForward.x, 0f, headForward.z);

                    if (rigFlat.sqrMagnitude > 1e-4f && headFlat.sqrMagnitude > 1e-4f)
                    {
                        var yawAngle = Vector3.Angle(rigFlat, headFlat);
                        targetAlpha = ComputeTargetAlpha(yawAngle, _fullVisibleAngle, _fullDimAngle, _dimmedAlpha);
                    }
                }
            }

            if (Mathf.Approximately(_currentAlpha, targetAlpha))
            {
                return;
            }

            var nextAlpha = Mathf.MoveTowards(_currentAlpha, targetAlpha, _fadeSpeed * Time.deltaTime);
            ApplyAlphaImmediate(nextAlpha);
        }
    }
}
