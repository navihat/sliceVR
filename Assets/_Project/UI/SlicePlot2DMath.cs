using UnityEngine;

namespace SliceVR.UI
{
    /// <summary>
    /// Hàm toán ánh xạ tọa độ (u, v) của lát cắt 2D sang tọa độ pixel trên Rect của bảng 2D.
    /// Tách riêng thành lớp thuần C# để kiểm thử EditMode.
    /// </summary>
    public static class SlicePlot2DMath
    {
        public static bool IsFinite(Vector2 point)
        {
            return !float.IsNaN(point.x) && !float.IsInfinity(point.x)
                && !float.IsNaN(point.y) && !float.IsInfinity(point.y);
        }

        public static Vector2 MapToRect(
            Vector2 mathPoint,
            float minU,
            float maxU,
            float minV,
            float maxV,
            Rect rect,
            float padding = 0f)
        {
            var innerWidth = Mathf.Max(1f, rect.width - 2f * padding);
            var innerHeight = Mathf.Max(1f, rect.height - 2f * padding);

            var spanU = Mathf.Abs(maxU - minU) > 1e-5f ? (maxU - minU) : 1f;
            var spanV = Mathf.Abs(maxV - minV) > 1e-5f ? (maxV - minV) : 1f;

            var tx = (mathPoint.x - minU) / spanU;
            var ty = (mathPoint.y - minV) / spanV;

            return new Vector2(
                rect.xMin + padding + tx * innerWidth,
                rect.yMin + padding + ty * innerHeight);
        }
    }
}
