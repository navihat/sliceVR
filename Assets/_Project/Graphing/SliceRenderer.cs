using System.Collections.Generic;
using SliceVR.Core;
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
    public class SliceRenderer : MonoBehaviour, IGraphSection
    {
        public enum SliceAxis
        {
            X,
            Y
        }

        private const int SampleCount = 128;
        private const float SectionRadius = .045f;

        // Gần đen để nổi trên cả mặt màu cam lẫn bản đồ nhiệt.
        private static readonly Color32 SectionColor = new Color32(15, 15, 20, 255);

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
        private Mesh _section;
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<int> _triangles = new List<int>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Vector2> _uv = new List<Vector2>();
        private readonly List<int> _keptTriangles = new List<int>();
        private Mesh _halfSurface;
        private int _surfaceVertexCount;
        private HiddenHalf _hiddenHalf;
        private Vector3 _cutNormal;
        private float _cutValue;
        private readonly List<Vector3> _ribbon = new List<Vector3>();
        private readonly List<int> _indices = new List<int>();
        private readonly List<Color32> _colors = new List<Color32>();

        private void Awake()
        {
            _line = GetComponent<LineRenderer>();
            _line.useWorldSpace = false;
            _positions = new Vector3[SampleCount];
        }

        private void Update()
        {
            if (_section || !_surface.HasFunction)
            {
                return;
            }

            // Chạm đổi trục chỉ dành cho demo tự chạy. Main dùng chạm đúp để căn hướng.
            if (_animate && TapPressedThisFrame())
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

        public string Draw(string expression, float range, float zLimit)
        {
            var error = _surface.Draw(expression, range, zLimit);
            if (error != null) return error;
            _surface.SurfaceMesh.GetVertices(_vertices);
            _surface.SurfaceMesh.GetTriangles(_triangles, 0);
            _surface.SurfaceMesh.GetNormals(_normals);
            _surface.SurfaceMesh.GetUVs(0, _uv);
            _surfaceVertexCount = _vertices.Count;
            if (!_section)
            {
                _line.enabled = false;
                var curve = new GameObject("Section", typeof(MeshFilter), typeof(MeshRenderer));
                curve.transform.SetParent(_surface.transform, false);
                _section = new Mesh { name = "Section" };
                _section.MarkDynamic();
                curve.GetComponent<MeshFilter>().sharedMesh = _section;
                curve.GetComponent<MeshRenderer>().sharedMaterial = _line.sharedMaterial;
            }
            return null;
        }

        public DrawTiming LastDraw => _surface.LastDraw;

        public string ParsePlane(string equation, out Vector3 normal, out float value) =>
            PlaneEquation.Parse(equation, out normal, out value);

        public void Cut(SectionAxis axis, float value, List<Vector2[]> segments) =>
            Cut(SectionFrame.AxisNormal(axis), value, segments);

        public void Cut(Vector3 planeNormal, float value, List<Vector2[]> segments)
        {
            // Đổi sang pháp tuyến đơn vị; value thành khoảng cách có dấu tới gốc O.
            value /= planeNormal.magnitude;
            var frame = new SectionFrame(planeNormal);
            Vector3 normal = ToLocal(frame.Normal), u = ToLocal(frame.U), v = ToLocal(frame.V);
            _plane.localPosition = normal * value;
            _plane.localRotation = Quaternion.LookRotation(normal, v);
            _plane.localScale = new Vector3(
                2 * SectionFrame.Extent(frame.U, _surface.Range, _surface.ZLimit),
                2 * SectionFrame.Extent(frame.V, _surface.Range, _surface.ZLimit), 1);
            segments.Clear();
            _ribbon.Clear();
            _indices.Clear();
            _colors.Clear();
            for (int i = 0; i < _triangles.Count; i += 3)
            {
                if (!SectionGeometry.Intersect(_vertices[_triangles[i]], _vertices[_triangles[i + 1]],
                    _vertices[_triangles[i + 2]], normal, value, out var a, out var b)) continue;
                segments.Add(new[] { Project(a), Project(b) });
                // Ống tiết diện hình thoi: luôn nổi khỏi mặt cong, không bị mặt che khi nhìn thẳng.
                Vector3 side = normal * SectionRadius;
                Vector3 up = Vector3.Cross(normal, b - a).normalized * SectionRadius;
                AddRibbon(a, b, side, up);
                AddRibbon(a, b, up, -side);
                AddRibbon(a, b, -side, -up);
                AddRibbon(a, b, -up, side);
            }
            _section.Clear();
            _section.SetVertices(_ribbon);
            _section.SetColors(_colors);
            _section.SetTriangles(_indices, 0);
            _cutNormal = normal;
            _cutValue = value;
            UpdateHalfSurface();

            Vector2 Project(Vector3 point) => new Vector2(Vector3.Dot(u, point), Vector3.Dot(v, point));
        }

        // Tọa độ toán (x, y, z) tương ứng Unity (x, z, y).
        private static Vector3 ToLocal(Vector3 math) => new Vector3(math.x, math.z, math.y);

        public void SetHeightColoring(bool enabled) => _surface.SetHeightColoring(enabled);

        public void SetHiddenHalf(HiddenHalf hidden)
        {
            if (_hiddenHalf == hidden) return;
            _hiddenHalf = hidden;
            if (_section) UpdateHalfSurface();
        }

        // Luôn cắt từ lưới gốc. SurfaceMesh không bị sửa nên tắt đi là hiện lại đủ mặt.
        private void UpdateHalfSurface()
        {
            var filter = _surface.GetComponent<MeshFilter>();
            if (_hiddenHalf == HiddenHalf.None)
            {
                filter.sharedMesh = _surface.SurfaceMesh;
                return;
            }

            if (!_halfSurface)
            {
                _halfSurface = new Mesh { name = "HalfSurface" };
                _halfSurface.MarkDynamic();
            }
            // Bỏ các đỉnh mà lần cắt trước đã thêm vào cuối.
            int added = _vertices.Count - _surfaceVertexCount;
            _vertices.RemoveRange(_surfaceVertexCount, added);
            _normals.RemoveRange(_surfaceVertexCount, added);
            _uv.RemoveRange(_surfaceVertexCount, added);

            SectionGeometry.Clip(_triangles, _vertices, _normals, _uv, _cutNormal, _cutValue,
                _hiddenHalf == HiddenHalf.Above, _keptTriangles);
            _halfSurface.Clear();
            _halfSurface.SetVertices(_vertices);
            _halfSurface.SetNormals(_normals);
            _halfSurface.SetUVs(0, _uv);
            _halfSurface.SetTriangles(_keptTriangles, 0);
            filter.sharedMesh = _halfSurface;
        }

        private void AddRibbon(Vector3 a, Vector3 b, Vector3 from, Vector3 to)
        {
            int i = _ribbon.Count;
            _ribbon.Add(a + from); _ribbon.Add(a + to);
            _ribbon.Add(b + from); _ribbon.Add(b + to);
            for (int k = 0; k < 4; k++) _colors.Add(SectionColor);
            _indices.Add(i); _indices.Add(i + 1); _indices.Add(i + 2);
            _indices.Add(i + 1); _indices.Add(i + 3); _indices.Add(i + 2);
        }

        private void OnDestroy()
        {
            if (_section) Destroy(_section);
            if (_halfSurface) Destroy(_halfSurface);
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
