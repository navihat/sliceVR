using System.Collections.Generic;
using UnityEngine;

namespace SliceVR.Graphing
{
    /// <summary>Giao của lưới tam giác (đã cắt theo miền xác định) với mặt phẳng normal · p = value.</summary>
    public static class SectionGeometry
    {
        public static bool Intersect(Vector3 a, Vector3 b, Vector3 c, Vector3 normal, float value,
            out Vector3 start, out Vector3 end)
        {
            start = end = default;
            float da = Vector3.Dot(normal, a) - value, db = Vector3.Dot(normal, b) - value,
                dc = Vector3.Dot(normal, c) - value;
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

        /// <summary>
        /// Ghi vào result phần lưới ở một phía mặt phẳng: normal · p ≤ value nếu keepBelow, ngược lại ≥ value.
        /// Tam giác bị cắt được chia lại; đỉnh mới thêm vào cuối vertices, normals, uv.
        /// </summary>
        public static void Clip(List<int> triangles, List<Vector3> vertices, List<Vector3> normals, List<Vector2> uv,
            Vector3 normal, float value, bool keepBelow, List<int> result)
        {
            result.Clear();
            for (int i = 0; i < triangles.Count; i += 3)
            {
                // Đi A→B→C→A để giữ chiều tam giác. Phần giữ lại có tối đa 4 đỉnh, chia quạt từ đỉnh đầu.
                int first = -1, last = -1;
                for (int k = 0; k < 3; k++)
                {
                    int a = triangles[i + k], b = triangles[i + (k + 1) % 3];
                    float da = Vector3.Dot(normal, vertices[a]) - value, db = Vector3.Dot(normal, vertices[b]) - value;
                    if (keepBelow ? da <= 0 : da >= 0) Add(a);
                    if ((da < 0 && db > 0) || (da > 0 && db < 0))
                    {
                        // Nội suy từ phía thấp lên cao như Intersect để mép cắt trùng giao tuyến.
                        if (da > db) { (a, b) = (b, a); (da, db) = (db, da); }
                        float t = -da / (db - da);
                        vertices.Add(Vector3.Lerp(vertices[a], vertices[b], t));
                        normals.Add(Vector3.Lerp(normals[a], normals[b], t).normalized);
                        uv.Add(Vector2.Lerp(uv[a], uv[b], t));
                        Add(vertices.Count - 1);
                    }
                }

                void Add(int index)
                {
                    if (first < 0) { first = index; return; }
                    if (last >= 0) { result.Add(first); result.Add(last); result.Add(index); }
                    last = index;
                }
            }
        }
    }
}
