using System.Collections.Generic;
using UnityEngine;

namespace SliceVR.Core
{
    /// <summary>
    /// Mặt z = f(x, y) đang vẽ và giao của nó với một mặt phẳng tọa độ, theo trục toán học.
    /// </summary>
    public interface IGraphSection
    {
        /// <summary>
        /// Vẽ hàm mới trên x, y ∈ [-range, range], bỏ phần |z| &gt; zLimit.
        /// Trả về lỗi tiếng Việt, hoặc null nếu thành công. Khi lỗi, mặt cũ giữ nguyên.
        /// </summary>
        string Draw(string expression, float range, float zLimit);

        /// <summary>
        /// Đặt mặt phẳng cắt axis = value, vẽ giao tuyến trên mô hình và ghi các đoạn 2D vào segments
        /// (xoá nội dung cũ). Tọa độ 2D: cắt X → (y, z), cắt Y → (x, z), cắt Z → (x, y).
        /// </summary>
        void Cut(SectionAxis axis, float value, List<Vector2[]> segments);

        /// <summary>Tô màu mặt theo độ cao z.</summary>
        void SetHeightColoring(bool enabled);

        /// <summary>Ẩn nửa mặt ở một phía lát cắt, theo trục đang cắt.</summary>
        void SetHiddenHalf(HiddenHalf hidden);
    }

    public enum SectionAxis { X, Y, Z }

    /// <summary>Phía bị ẩn: Above là tọa độ &gt; c, Below là tọa độ &lt; c.</summary>
    public enum HiddenHalf { None, Above, Below }
}
