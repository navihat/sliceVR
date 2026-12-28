using UnityEngine;

namespace SliceVR.Graphing
{
    /// <summary>
    /// Hệ trục Oxyz cho mặt cong: ba LineRenderer và nhãn x, y, z, dựng lúc Awake dưới GameObject này,
    /// đổi độ dài theo miền vẽ mỗi khi mặt được vẽ lại.
    /// Gắn trên cùng GameObject với SurfaceRenderer để dùng chung hệ toạ độ local (toán (x, y, z) → Unity (x, z, y)).
    /// Line Material phải dùng shader có màu đỉnh (ví dụ Sprites/Default) để mỗi trục một màu.
    /// </summary>
    public class AxesRenderer : MonoBehaviour
    {
        [SerializeField] private SurfaceRenderer _surface;
        [SerializeField] private Material _lineMaterial;
        [Tooltip("Độ rộng nét, đơn vị world")]
        [SerializeField] private float _width = 0.005f;
        [Tooltip("Cỡ chữ nhãn, đơn vị world")]
        [SerializeField] private float _labelSize = 0.05f;

        private LineRenderer _x;
        private LineRenderer _y;
        private LineRenderer _z;

        private void Awake()
        {
            _x = CreateAxis("x", Color.red);
            _y = CreateAxis("y", Color.green);
            _z = CreateAxis("z", Color.blue);
            UpdateLengths();
            _surface.Redrawn += UpdateLengths;
        }

        private void OnDestroy()
        {
            if (_surface != null)
            {
                _surface.Redrawn -= UpdateLengths;
            }
        }

        private void UpdateLengths()
        {
            var length = _surface.Range * 1.25f;
            SetEnd(_x, Vector3.right * length);
            SetEnd(_y, Vector3.forward * length);
            SetEnd(_z, Vector3.up * (_surface.ZLimit * 1.1f));
        }

        // Nhãn là con duy nhất của trục.
        private static void SetEnd(LineRenderer axis, Vector3 end)
        {
            axis.SetPosition(0, -end);
            axis.SetPosition(1, end);
            axis.transform.GetChild(0).localPosition = end * 1.05f;
        }

        private LineRenderer CreateAxis(string label, Color color)
        {
            var axis = new GameObject("Axis " + label);
            axis.transform.SetParent(transform, false);

            var line = axis.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.sharedMaterial = _lineMaterial;
            line.widthMultiplier = _width;
            line.startColor = color;
            line.endColor = color;
            line.positionCount = 2;

            var text = new GameObject("Label " + label);
            text.transform.SetParent(axis.transform, false);
            // Giữ cỡ chữ cố định trong world dù mặt cong bị scale.
            var lossy = transform.lossyScale.x;
            text.transform.localScale = Vector3.one * (lossy > 0f ? _labelSize / lossy : _labelSize);

            var mesh = text.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mesh.font = font;
            text.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            mesh.text = label;
            mesh.color = color;
            mesh.characterSize = 10f / 64f; // chữ cao khoảng 1 đơn vị local trước khi scale
            mesh.fontSize = 64;
            mesh.anchor = TextAnchor.MiddleCenter;
            return line;
        }
    }
}
