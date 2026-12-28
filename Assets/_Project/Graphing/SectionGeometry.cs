using UnityEngine;

namespace SliceVR.Graphing
{
    /// <summary>Giao tuyến trên chính lưới tam giác đã cắt theo miền xác định của mặt.</summary>
    public static class SectionGeometry
    {
        public static bool Intersect(Vector3 a, Vector3 b, Vector3 c, int component, float value,
            out Vector3 start, out Vector3 end)
        {
            start = end = default;
            float da = a[component] - value, db = b[component] - value, dc = c[component] - value;
            if ((da > 0 && db > 0 && dc > 0) || (da < 0 && db < 0 && dc < 0) ||
                (da == 0 && db == 0 && dc == 0)) return false;
            // Xếp đỉnh theo khoảng cách có dấu. Đỉnh giữa quyết định cạnh thứ hai.
            if (da > db) { (a, b) = (b, a); (da, db) = (db, da); }
            if (db > dc) { (b, c) = (c, b); (db, dc) = (dc, db); }
            if (da > db) { (a, b) = (b, a); (da, db) = (db, da); }
            start = Vector3.Lerp(a, c, -da / (dc - da));
            end = db == 0 ? b : db < 0 ? Vector3.Lerp(b, c, -db / (dc - db))
                                        : Vector3.Lerp(a, b, -da / (db - da));
            return (end - start).sqrMagnitude > 1e-12f;
        }
    }
}
