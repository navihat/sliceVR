using UnityEngine;

namespace SliceVR.Graphing
{
    /// <summary>
    /// Hệ trục Oxyz cho mặt cong: ba LineRenderer và nhãn x, y, z, dựng lúc Awake dưới GameObject này.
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

        private void Awake()
        {
            var length = _surface.Range * 1.25f;
            var height = _surface.ZLimit * 1.1f;
            CreateAxis("x", Vector3.right * length, Color.red);
            CreateAxis("y", Vector3.forward * length, Color.green);
            CreateAxis("z", Vector3.up * height, Color.blue);
        }

        private void CreateAxis(string label, Vector3 end, Color color)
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
            line.SetPosition(0, -end);
            line.SetPosition(1, end);

            var text = new GameObject("Label " + label);
            text.transform.SetParent(axis.transform, false);
            text.transform.localPosition = end * 1.05f;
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
        }
    }
}
