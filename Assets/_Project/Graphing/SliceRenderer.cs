using UnityEngine;
using UnityEngine.InputSystem;

namespace SliceVR.Graphing
{
    /// <summary>
    /// Mặt phẳng cắt x = c hoặc y = c và đường thiết diện của nó với mặt cong.
    /// Gắn trên GameObject con của mặt cong (cùng hệ toạ độ local), có LineRenderer với Use World Space = tắt.
    /// Bản demo: c tự chạy qua lại; chạm màn hình (hoặc nút từ của kính) để đổi trục cắt.
    /// TODO: thay chạm màn hình bằng nhìn giữ (quy tắc 8) khi có module UI.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class SliceRenderer : MonoBehaviour
    {
        public enum SliceAxis
        {
            X,
            Y
        }

        private const int SampleCount = 128;

        [SerializeField] private SurfaceRenderer _surface;
        [Tooltip("Quad bán trong suốt thể hiện mặt phẳng cắt")]
        [SerializeField] private Transform _plane;
        [SerializeField] private SliceAxis _axis = SliceAxis.X;
        [SerializeField] private float _c;
        [Tooltip("c tự chạy qua lại trong [-Range, Range]")]
        [SerializeField] private bool _animate = true;
        [Tooltip("Đơn vị toạ độ mỗi giây")]
        [SerializeField] private float _speed = 0.4f;

        private LineRenderer _line;
        private Vector3[] _positions;

        private void Awake()
        {
            _line = GetComponent<LineRenderer>();
            _line.useWorldSpace = false;
            _positions = new Vector3[SampleCount];
        }

        private void Update()
        {
            if (!_surface.HasFunction)
            {
                return;
            }

            if (TapPressedThisFrame())
            {
                _axis = _axis == SliceAxis.X ? SliceAxis.Y : SliceAxis.X;
            }

            var range = _surface.Range;
            if (_animate)
            {
                _c = Mathf.PingPong(Time.time * _speed, 2f * range) - range;
            }

            UpdatePlane(range);
            UpdateCurve(range);
        }

        private static bool TapPressedThisFrame()
        {
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
            {
                return true;
            }
            var mouse = Mouse.current;
            return mouse != null && mouse.leftButton.wasPressedThisFrame;
        }

        private void UpdatePlane(float range)
        {
            if (_plane == null)
            {
                return;
            }

            // Quad mặc định nằm trong mặt XY của Unity. x = c ứng với mặt YZ của Unity; y = c ứng với mặt XY.
            _plane.localScale = new Vector3(2f * range, 2f * _surface.ZLimit, 1f);
            if (_axis == SliceAxis.X)
            {
                _plane.localPosition = new Vector3(_c, 0f, 0f);
                _plane.localRotation = Quaternion.Euler(0f, 90f, 0f);
            }
            else
            {
                _plane.localPosition = new Vector3(0f, 0f, _c);
                _plane.localRotation = Quaternion.identity;
            }
        }

        // Lấy mẫu z = f(c, t) hoặc z = f(t, c) với t ∈ [-range, range]. Bỏ điểm ngoài tập xác định
        // (bản demo nối thẳng qua chỗ trống; dùng nhiều đoạn như CurveGeometry khi cần chính xác).
        private void UpdateCurve(float range)
        {
            var count = 0;
            for (var k = 0; k < SampleCount; k++)
            {
                var t = -range + 2f * range * k / (SampleCount - 1);
                var x = _axis == SliceAxis.X ? _c : t;
                var y = _axis == SliceAxis.X ? t : _c;
                var z = _surface.Height(x, y);
                if (!float.IsNaN(z))
                {
                    _positions[count++] = new Vector3(x, z, y);
                }
            }

            _line.positionCount = count;
            for (var k = 0; k < count; k++)
            {
                _line.SetPosition(k, _positions[k]);
            }
        }
    }
}
