using System.Diagnostics;
using System.Globalization;
using SliceVR.Core;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace SliceVR.Graphing
{
    /// <summary>
    /// Vẽ mặt z = f(x, y) trên hình vuông [-range, range]² bằng một lưới đều.
    /// Quy ước toạ độ (Unity dùng Y hướng lên): điểm toán (x, y, z) nằm ở toạ độ local (x, z, y).
    /// Đặt scale của GameObject để đổi kích thước mặt trong cảnh.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SurfaceRenderer : MonoBehaviour
    {
        /// <summary>Tên biến thứ hai; CompiledFunction chỉ có biến x nên y được khai báo là hệ số.</summary>
        public const string SecondVariable = "y";

        [SerializeField] private string _expression = "x^2 - y^2";
        [Tooltip("Nửa cạnh miền vẽ: x, y chạy trong [-Range, Range]")]
        [SerializeField] private float _range = 2f;
        [Tooltip("Bỏ phần mặt có |z| lớn hơn giá trị này")]
        [SerializeField] private float _zLimit = 4f;
        [Range(8, 128)]
        [SerializeField] private int _resolution = 64;

        // Bản đồ nhiệt đậm: xanh dương = thấp nhất, vàng = giữa, đỏ = cao nhất. Không có đoạn nhạt để
        // không bị bệt dưới đèn; xanh và đỏ vẫn khác nhau với người mù màu.
        private static readonly Color32[] HeightRamp =
        {
            new Color32(35, 60, 190, 255), new Color32(15, 95, 220, 255), new Color32(0, 135, 235, 255),
            new Color32(0, 175, 225, 255), new Color32(45, 205, 175, 255), new Color32(200, 225, 50, 255),
            new Color32(255, 195, 0, 255), new Color32(255, 145, 0, 255), new Color32(240, 95, 15, 255),
            new Color32(215, 40, 30, 255), new Color32(165, 0, 40, 255)
        };

        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private CompiledFunction _function;
        private Mesh _mesh;
        private Texture2D _rampTexture;

        public float Range => _range;
        public float ZLimit => _zLimit;
        public bool HasFunction => _function != null;

        /// <summary>Thời gian của lần vẽ thành công gần nhất.</summary>
        public DrawTiming LastDraw { get; private set; }

        /// <summary>Mặt vừa được vẽ lại; Range và ZLimit có thể đã đổi.</summary>
        internal event System.Action Redrawn;

        private void Awake()
        {
            _mesh = new Mesh { name = "Surface" };
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        private void Start()
        {
            if (HasFunction) return;
            var error = Draw(_expression);
            if (error != null)
            {
                Debug.LogError("Không vẽ được '" + _expression + "': " + error);
            }
        }

        private void OnDestroy()
        {
            if (_rampTexture) Destroy(_rampTexture);
        }

        internal Mesh SurfaceMesh => _mesh;

        /// <summary>
        /// Tô màu mặt theo z từ điểm thấp nhất đến cao nhất của mặt đang vẽ; tắt thì trả lại màu của material.
        /// </summary>
        public void SetHeightColoring(bool enabled)
        {
            var surface = GetComponent<MeshRenderer>();
            if (!enabled)
            {
                surface.SetPropertyBlock(null);
                return;
            }

            if (!_rampTexture)
            {
                _rampTexture = new Texture2D(HeightRamp.Length, 1, TextureFormat.RGBA32, false)
                {
                    name = "HeightRamp",
                    wrapMode = TextureWrapMode.Clamp
                };
                _rampTexture.SetPixels32(HeightRamp);
                _rampTexture.Apply();
            }

            var block = new MaterialPropertyBlock();
            block.SetTexture(BaseMapId, _rampTexture);
            block.SetColor(BaseColorId, Color.white);
            surface.SetPropertyBlock(block);
        }

        // Đầu mút của z rơi vào tâm texel đầu và cuối để ra đúng màu đầu mút.
        // Mặt phẳng ngang (chênh lệch chỉ do sai số số thực) lấy màu giữa.
        private float RampCoordinate(float z, float min, float max)
        {
            var t = max - min > 1e-4f * _zLimit ? Mathf.InverseLerp(min, max, z) : 0.5f;
            return (t * (HeightRamp.Length - 1) + 0.5f) / HeightRamp.Length;
        }

        /// <summary>Biên dịch và vẽ lại mặt. Trả về thông báo lỗi tiếng Việt, hoặc null nếu thành công.</summary>
        public string Draw(string expression) => Draw(expression, _range, _zLimit);

        public string Draw(string expression, float range, float zLimit)
        {
            if (!(range > 0 && zLimit > 0)) return "Miền vẽ và giới hạn độ cao phải dương.";
            var clock = Stopwatch.StartNew();
            if (!CompiledFunction.TryCompile(expression, out var function, out var error, SecondVariable))
            {
                return error;
            }

            var compileMs = clock.Elapsed.TotalMilliseconds;

            var old = (_range, _zLimit, _function);
            (_range, _zLimit, _function) = (range, zLimit, function);
            if (!Rebuild(compileMs))
            {
                (_range, _zLimit, _function) = old;
                return "Hàm số không có phần nào nằm trong miền vẽ: x, y từ " + Format(-range) + " đến " +
                       Format(range) + ", z từ " + Format(-zLimit) + " đến " + Format(zLimit) + ".";
            }
            _expression = expression;
            Redrawn?.Invoke();
            return null;
        }

        /// <summary>
        /// Giá trị f(x, y); trả về NaN nếu ngoài tập xác định hoặc |z| &gt; ZLimit.
        /// </summary>
        public float Height(float x, float y)
        {
            _function.SetParameter(SecondVariable, y);
            var z = (float)_function.Evaluate(x);
            return float.IsNaN(z) || float.IsInfinity(z) || Mathf.Abs(z) > _zLimit ? float.NaN : z;
        }

        private static string Format(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        // Trả về false và giữ nguyên mesh cũ nếu không có tam giác nào trong miền vẽ.
        private bool Rebuild(double compileMs)
        {
            var clock = Stopwatch.StartNew();
            var n = _resolution;
            var side = n + 1;
            var vertices = new Vector3[side * side];
            var uv = new Vector2[vertices.Length];
            var valid = new bool[vertices.Length];
            float min = float.PositiveInfinity, max = float.NegativeInfinity;

            for (var j = 0; j < side; j++)
            {
                var y = -_range + 2f * _range * j / n;
                for (var i = 0; i < side; i++)
                {
                    var x = -_range + 2f * _range * i / n;
                    var z = Height(x, y);
                    var index = j * side + i;
                    valid[index] = !float.IsNaN(z);
                    if (valid[index])
                    {
                        min = Mathf.Min(min, z);
                        max = Mathf.Max(max, z);
                    }
                    else
                    {
                        z = 0f;
                    }
                    vertices[index] = new Vector3(x, z, y);
                }
            }

            var evaluateMs = clock.Elapsed.TotalMilliseconds;

            // Mỗi ô hai tam giác; bỏ tam giác có đỉnh ngoài tập xác định.
            var triangles = new System.Collections.Generic.List<int>(n * n * 6);
            for (var j = 0; j < n; j++)
            {
                for (var i = 0; i < n; i++)
                {
                    var a = j * side + i;
                    var b = a + 1;
                    var c = a + side;
                    var d = c + 1;
                    AddTriangle(triangles, valid, a, c, b);
                    AddTriangle(triangles, valid, b, c, d);
                }
            }

            if (triangles.Count == 0) return false;

            for (var i = 0; i < vertices.Length; i++)
            {
                uv[i] = new Vector2(RampCoordinate(vertices[i].y, min, max), 0.5f);
            }

            _mesh.Clear();
            _mesh.vertices = vertices;
            _mesh.uv = uv;
            _mesh.SetTriangles(triangles, 0);
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            LastDraw = new DrawTiming(vertices.Length, compileMs, evaluateMs,
                clock.Elapsed.TotalMilliseconds - evaluateMs);
            return true;
        }

        private static void AddTriangle(System.Collections.Generic.List<int> triangles, bool[] valid,
            int a, int b, int c)
        {
            if (valid[a] && valid[b] && valid[c])
            {
                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(c);
            }
        }
    }
}
