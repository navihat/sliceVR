using UnityEngine;
using UnityEngine.UI;

namespace SliceVR.UI
{
    /// <summary>
    /// Vẽ lưới, hệ trục 2D và đường thiết diện trực tiếp bằng mesh uGUI (MaskableGraphic).
    /// Sắc nét ở mọi khoảng cách VR, hỗ trợ nhiều đoạn rời nhau và không cấp phát bộ nhớ trong Update.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class SlicePlot2DGraphic : MaskableGraphic
    {
        [Header("Bố cục vẽ")]
        [SerializeField] private float _padding = 24f;
        [SerializeField] private float _gridThickness = 1.5f;
        [SerializeField] private float _axisThickness = 3.0f;
        [SerializeField] private float _curveThickness = 6.0f;
        [SerializeField] private int _gridDivisions = 4;

        [Header("Màu sắc")]
        [SerializeField] private Color _gridColor = new Color(0.32f, 0.38f, 0.48f, 0.45f);
        [SerializeField] private Color _axisColor = new Color(0.86f, 0.90f, 0.96f, 0.90f);
        [SerializeField] private Color _curveColor = new Color(0.95f, 0.36f, 0.22f, 1.00f);

        private SlicePlotData _data;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
        }

        public void SetData(SlicePlotData data)
        {
            _data = data;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            var rect = GetPixelAdjustedRect();
            if (rect.width <= 2f || rect.height <= 2f)
            {
                return;
            }

            var minU = _data != null ? _data.MinHorizontal : -2f;
            var maxU = _data != null ? _data.MaxHorizontal : 2f;
            var minV = _data != null ? _data.MinVertical : -4f;
            var maxV = _data != null ? _data.MaxVertical : 4f;

            DrawGrid(vh, rect, minU, maxU, minV, maxV);
            DrawAxes(vh, rect, minU, maxU, minV, maxV);

            if (_data == null || _data.Segments == null || _data.Segments.Count == 0)
            {
                return;
            }

            for (var s = 0; s < _data.Segments.Count; s++)
            {
                var segment = _data.Segments[s];
                if (segment == null || segment.Length < 2)
                {
                    continue;
                }

                for (var i = 0; i < segment.Length - 1; i++)
                {
                    var a = segment[i];
                    var b = segment[i + 1];
                    if (!SlicePlot2DMath.IsFinite(a) || !SlicePlot2DMath.IsFinite(b))
                    {
                        continue;
                    }

                    var p0 = SlicePlot2DMath.MapToRect(a, minU, maxU, minV, maxV, rect, _padding);
                    var p1 = SlicePlot2DMath.MapToRect(b, minU, maxU, minV, maxV, rect, _padding);
                    AddLineQuad(vh, p0, p1, _curveThickness, _curveColor);
                }
            }
        }

        private void DrawGrid(VertexHelper vh, Rect rect, float minU, float maxU, float minV, float maxV)
        {
            var divisions = Mathf.Max(2, _gridDivisions);
            for (var i = 0; i <= divisions; i++)
            {
                var t = (float)i / divisions;
                var u = Mathf.Lerp(minU, maxU, t);
                var v = Mathf.Lerp(minV, maxV, t);

                var vStart = SlicePlot2DMath.MapToRect(new Vector2(u, minV), minU, maxU, minV, maxV, rect, _padding);
                var vEnd = SlicePlot2DMath.MapToRect(new Vector2(u, maxV), minU, maxU, minV, maxV, rect, _padding);
                AddLineQuad(vh, vStart, vEnd, _gridThickness, _gridColor);

                var hStart = SlicePlot2DMath.MapToRect(new Vector2(minU, v), minU, maxU, minV, maxV, rect, _padding);
                var hEnd = SlicePlot2DMath.MapToRect(new Vector2(maxU, v), minU, maxU, minV, maxV, rect, _padding);
                AddLineQuad(vh, hStart, hEnd, _gridThickness, _gridColor);
            }
        }

        private void DrawAxes(VertexHelper vh, Rect rect, float minU, float maxU, float minV, float maxV)
        {
            if (minV <= 0f && maxV >= 0f)
            {
                var left = SlicePlot2DMath.MapToRect(new Vector2(minU, 0f), minU, maxU, minV, maxV, rect, _padding);
                var right = SlicePlot2DMath.MapToRect(new Vector2(maxU, 0f), minU, maxU, minV, maxV, rect, _padding);
                AddLineQuad(vh, left, right, _axisThickness, _axisColor);
            }

            if (minU <= 0f && maxU >= 0f)
            {
                var bottom = SlicePlot2DMath.MapToRect(new Vector2(0f, minV), minU, maxU, minV, maxV, rect, _padding);
                var top = SlicePlot2DMath.MapToRect(new Vector2(0f, maxV), minU, maxU, minV, maxV, rect, _padding);
                AddLineQuad(vh, bottom, top, _axisThickness, _axisColor);
            }
        }

        private static void AddLineQuad(VertexHelper vh, Vector2 start, Vector2 end, float thickness, Color color)
        {
            var direction = end - start;
            var sqrLen = direction.sqrMagnitude;
            if (sqrLen < 1e-6f)
            {
                return;
            }

            var invLen = 1f / Mathf.Sqrt(sqrLen);
            var normal = new Vector2(-direction.y * invLen, direction.x * invLen) * (thickness * 0.5f);

            var startIndex = vh.currentVertCount;
            var vert = UIVertex.simpleVert;
            vert.color = color;

            vert.position = start - normal;
            vh.AddVert(vert);

            vert.position = start + normal;
            vh.AddVert(vert);

            vert.position = end + normal;
            vh.AddVert(vert);

            vert.position = end - normal;
            vh.AddVert(vert);

            vh.AddTriangle(startIndex, startIndex + 1, startIndex + 2);
            vh.AddTriangle(startIndex, startIndex + 2, startIndex + 3);
        }
    }
}
