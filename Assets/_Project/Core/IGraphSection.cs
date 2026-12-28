using System.Collections.Generic;
using UnityEngine;

namespace SliceVR.Core
{
    /// <summary>
    /// Mặt z = f(x, y) đang vẽ và giao của nó với một mặt phẳng cắt, theo trục toán học.
    /// </summary>
    public interface IGraphSection
    {
        /// <summary>
        /// Vẽ hàm mới trên x, y ∈ [-range, range], bỏ phần |z| &gt; zLimit.
        /// Trả về lỗi tiếng Việt, hoặc null nếu thành công. Khi lỗi (sai cú pháp, không có phần nào
        /// nằm trong miền vẽ), mặt cũ giữ nguyên.
        /// </summary>
        string Draw(string expression, float range, float zLimit);

        /// <summary>Thời gian của lần Draw thành công gần nhất.</summary>
        DrawTiming LastDraw { get; }

        /// <summary>
        /// Đặt mặt phẳng cắt axis = value, vẽ giao tuyến trên mô hình và ghi các đoạn 2D vào segments
        /// (xoá nội dung cũ). Tọa độ 2D: cắt X → (y, z), cắt Y → (x, z), cắt Z → (x, y).
        /// </summary>
        void Cut(SectionAxis axis, float value, List<Vector2[]> segments);

        /// <summary>
        /// Cắt bằng mặt phẳng normal · (x, y, z) = value, normal khác 0 và không cần dài 1.
        /// Tọa độ 2D là (U, V) của <see cref="SectionFrame"/>.
        /// </summary>
        void Cut(Vector3 normal, float value, List<Vector2[]> segments);

        /// <summary>
        /// Đọc phương trình mặt phẳng, ví dụ "x + z = 1", thành normal · (x, y, z) = value.
        /// Trả về lỗi tiếng Việt, hoặc null nếu thành công.
        /// </summary>
        string ParsePlane(string equation, out Vector3 normal, out float value);

        /// <summary>Tô màu mặt theo độ cao z.</summary>
        void SetHeightColoring(bool enabled);

        /// <summary>Ẩn nửa mặt ở một phía lát cắt, theo trục đang cắt.</summary>
        void SetHiddenHalf(HiddenHalf hidden);
    }

    public enum SectionAxis { X, Y, Z }

    /// <summary>Phía bị ẩn theo pháp tuyến mặt cắt: Above là tọa độ &gt; c, Below là tọa độ &lt; c.</summary>
    public enum HiddenHalf { None, Above, Below }
}
