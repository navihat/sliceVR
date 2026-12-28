using UnityEngine;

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

        private CompiledFunction _function;
        private Mesh _mesh;

        public float Range => _range;
        public float ZLimit => _zLimit;
        public bool HasFunction => _function != null;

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

        internal Mesh SurfaceMesh => _mesh;

        /// <summary>Biên dịch và vẽ lại mặt. Trả về thông báo lỗi tiếng Việt, hoặc null nếu thành công.</summary>
        public string Draw(string expression) => Draw(expression, _range, _zLimit);

        public string Draw(string expression, float range, float zLimit)
        {
            if (!(range > 0 && zLimit > 0)) return "Miền vẽ và giới hạn độ cao phải dương.";
            if (!CompiledFunction.TryCompile(expression, out var function, out var error, SecondVariable))
            {
                return error;
            }

            _expression = expression;
            _range = range;
            _zLimit = zLimit;
            _function = function;
            Rebuild();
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

        private void Rebuild()
        {
            var n = _resolution;
            var side = n + 1;
            var vertices = new Vector3[side * side];
            var valid = new bool[vertices.Length];

            for (var j = 0; j < side; j++)
            {
                var y = -_range + 2f * _range * j / n;
                for (var i = 0; i < side; i++)
                {
                    var x = -_range + 2f * _range * i / n;
                    var z = Height(x, y);
                    var index = j * side + i;
                    valid[index] = !float.IsNaN(z);
                    vertices[index] = new Vector3(x, valid[index] ? z : 0f, y);
                }
            }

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

            _mesh.Clear();
            _mesh.vertices = vertices;
            _mesh.SetTriangles(triangles, 0);
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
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
