using UnityEngine;

namespace SliceVR.UI
{
    /// <summary>
    /// Cấu hình dùng chung cho toàn bộ giao diện VR (thời gian nhìn giữ, bước nhảy, bảng màu).
    /// Đặt trong ScriptableObject để chỉnh một chỗ thay vì viết cứng ở từng nút.
    /// </summary>
    [CreateAssetMenu(fileName = "UIConfig", menuName = "SliceVR/UI Config")]
    public class UIConfig : ScriptableObject
    {
        [Header("Tương tác nhìn giữ")]
        [Tooltip("Thời gian nhìn giữ để kích hoạt một nút (giây)")]
        [SerializeField] private float _dwellTimeSeconds = 1.5f;

        [Header("Bước điều chỉnh")]
        [Tooltip("Bước tăng/giảm giá trị mặt phẳng cắt c")]
        [SerializeField] private float _sliceStep = 0.25f;

        [Tooltip("Bước tăng/giảm tham số p (dùng cho hàm có tham số)")]
        [SerializeField] private float _parameterPStep = 0.5f;

        [Tooltip("Góc xoay mô hình mỗi lần bấm (độ)")]
        [SerializeField] private float _rotationStepDegrees = 45f;

        [Header("Bố cục World-Space VR")]
        [Tooltip("Khoảng cách từ mắt đến bảng điều khiển (m), khuyến nghị 1.5 - 3.0")]
        [SerializeField] private float _panelDistanceMeters = 2.0f;

        [Header("Bảng màu nút (Liquid Glass xanh biển, trong mờ có viền sáng)")]
        [SerializeField] private Color _normalColor = new Color(0.08f, 0.34f, 0.58f, 0.64f);
        [SerializeField] private Color _hoverColor = new Color(0.18f, 0.58f, 0.88f, 0.80f);
        [SerializeField] private Color _activeColor = new Color(0.06f, 0.68f, 0.94f, 0.88f);
        [SerializeField] private Color _dwellProgressColor = new Color(1.00f, 0.82f, 0.28f, 1.00f);
        [SerializeField] private Color _disabledColor = new Color(0.16f, 0.26f, 0.38f, 0.34f);

        public float DwellTimeSeconds => Mathf.Max(0.1f, _dwellTimeSeconds);
        public float SliceStep => Mathf.Max(0.01f, _sliceStep);
        public float ParameterPStep => Mathf.Max(0.05f, _parameterPStep);
        public float RotationStepDegrees => _rotationStepDegrees > 0f ? _rotationStepDegrees : 45f;
        public float PanelDistanceMeters => Mathf.Clamp(_panelDistanceMeters, 1.2f, 3.5f);

        public Color NormalColor => _normalColor;
        public Color HoverColor => _hoverColor;
        public Color ActiveColor => _activeColor;
        public Color DwellProgressColor => _dwellProgressColor;
        public Color DisabledColor => _disabledColor;
    }
}
