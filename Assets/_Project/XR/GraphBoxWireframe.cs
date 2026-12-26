using UnityEngine;
using UnityEngine.Rendering;

namespace SliceVR.XR
{
    /// <summary>12 thanh mảnh trong một mesh, không tạo mặt kính hoặc collider.</summary>
    [DisallowMultipleComponent]
    public sealed class GraphBoxWireframe : MonoBehaviour
    {
        [SerializeField] private Vector3 _boxSize = new Vector3(.70f, 1f, .70f);
        [SerializeField, Min(.0001f)] private float _width = .0022f;
        [SerializeField] private Material _material;
        [SerializeField] private Color _normal = new Color(.22f, .80f, .91f, .52f);
        [SerializeField] private Color _active = new Color(1f, .72f, .23f, .92f);
        private static readonly int Tint = Shader.PropertyToID("_Color");
        private MaterialPropertyBlock _properties;
        private MeshRenderer _renderer;
        private Mesh _mesh;
        private Material _owned;
        public Vector3 BoxSize => _boxSize;

        private void Awake()
        {
            _properties = new MaterialPropertyBlock();
            var child = new GameObject("Graph box edges", typeof(MeshFilter), typeof(MeshRenderer));
            child.layer = LayerMask.NameToLayer("Ignore Raycast");
            child.transform.SetParent(transform, false);
            _renderer = child.GetComponent<MeshRenderer>();
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            if (!_material)
            {
                var shader = Shader.Find("Sprites/Default");
                if (!shader)
                {
                    Debug.LogError("Cần gán vật liệu nét vẽ cho khung đồ thị.", this);
                    enabled = false;
                    return;
                }
                _owned = new Material(shader);
                _material = _owned;
            }
            _renderer.sharedMaterial = _material;
            _mesh = new Mesh { name = "Graph box · 12 edges" };
            child.GetComponent<MeshFilter>().sharedMesh = _mesh;
            Build();
            SetHighlightState(false);
        }

        public void SetBoxSize(Vector3 size)
        {
            if (size == _boxSize || size.x <= 0 || size.y <= 0 || size.z <= 0) return;
            _boxSize = size;
            if (_mesh) Build();
        }

        private void Build()
        {
            var vertices = new Vector3[12 * 8];
            var indices = new int[12 * 36];
            // Tám đỉnh đánh số theo ba bit x,y,z. Mỗi mặt có hai tam giác.
            int[] faces = { 0,2,3,0,3,1, 4,5,7,4,7,6, 0,4,6,0,6,2,
                            1,3,7,1,7,5, 0,1,5,0,5,4, 2,6,7,2,7,3 };
            var half = _boxSize * .5f;
            float w = Mathf.Min(_width * .5f, half.x, half.y, half.z);
            for (int edge = 0; edge < 12; edge++)
            {
                int axis = edge / 4, b = (axis + 1) % 3, c = (axis + 2) % 3;
                var center = Vector3.zero;
                center[b] = ((edge & 1) == 0 ? -1 : 1) * (half[b] - w);
                center[c] = ((edge & 2) == 0 ? -1 : 1) * (half[c] - w);
                var extent = Vector3.one * w;
                extent[axis] = half[axis];
                for (int i = 0; i < 8; i++)
                    vertices[edge * 8 + i] = center + new Vector3(
                        (i & 1) == 0 ? -extent.x : extent.x, (i & 2) == 0 ? -extent.y : extent.y,
                        (i & 4) == 0 ? -extent.z : extent.z);
                for (int i = 0; i < faces.Length; i++)
                    indices[edge * faces.Length + i] = edge * 8 + faces[i];
            }
            _mesh.vertices = vertices;
            _mesh.triangles = indices;
        }

        public void SetHighlightState(bool isManipulating)
        {
            if (!_renderer) return;
            _properties.SetColor(Tint, isManipulating ? _active : _normal);
            _renderer.SetPropertyBlock(_properties);
        }

        private void OnEnable() { if (_renderer) _renderer.enabled = true; }
        private void OnDisable() { if (_renderer) _renderer.enabled = false; }

        private void OnDestroy()
        {
            if (_renderer) Destroy(_renderer.gameObject);
            if (_mesh) Destroy(_mesh);
            if (_owned) Destroy(_owned);
        }
    }
}
