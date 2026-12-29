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
        [Tooltip("Góc quay đầu ngang (độ) vẫn giữ UI sáng rõ 100% — đủ bao trọn 2 cánh ±58°")]
        [SerializeField, Range(30f, 90f)] private float _fullVisibleAngle = 74f;
        [Tooltip("Góc quay đầu ngang (độ) để UI mờ dịu xuống mức tối thiểu")]
        [SerializeField, Range(60f, 150f)] private float _fullDimAngle = 104f;
        [Tooltip("Độ mờ (alpha) khi người dùng đang ngắm phòng hoặc mở pop-up 3D")]
        [SerializeField, Range(0.05f, 1f)] private float _dimmedAlpha = 0.25f;
        [SerializeField, Range(0.5f, 10f)] private float _fadeSpeed = 3.2f;
        [SerializeField] private bool _dimWhileNoticePopupOpen = true;
        [Tooltip("Khoảng cách Z cục bộ tới tâm cụm bảng để tính hướng nhìn theo vị trí bảng thực tế sau khi kéo")]
        [SerializeField] private float _panelAnchorLocalZ = 1.85f;

        private Transform _headTransform;
        private float _currentAlpha = 1f;

        public float CurrentAlpha => _currentAlpha;

        public void Configure(CanvasGroup[] canvasGroups)
        {
            _canvasGroups = canvasGroups;
        }

        public static Vector3 ComputePanelDirectionFlat(Vector3 headPosition, Vector3 panelWorldCenter, Vector3 fallbackForward)
        {
            var delta = panelWorldCenter - headPosition;
            delta.y = 0f;
            if (delta.sqrMagnitude > 0.04f)
            {
                return delta.normalized;
            }

            var fallback = new Vector3(fallbackForward.x, 0f, fallbackForward.z);
            return fallback.sqrMagnitude > 1e-4f ? fallback.normalized : Vector3.forward;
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

            if (UIPanelMover.IsAnyPanelMoving)
            {
                targetAlpha = 1f;
            }
            else if (_dimWhileNoticePopupOpen && ClassroomNoticeInteractable.IsAnyPopupOpen)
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
                    var panelCenter = transform.TransformPoint(new Vector3(0f, 0f, _panelAnchorLocalZ));
                    var panelDirFlat = ComputePanelDirectionFlat(_headTransform.position, panelCenter, transform.forward);
                    var headForward = _headTransform.forward;
                    var headFlat = new Vector3(headForward.x, 0f, headForward.z);

                    if (headFlat.sqrMagnitude > 1e-4f)
                    {
                        var yawAngle = Vector3.Angle(panelDirFlat, headFlat);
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
