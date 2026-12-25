using System.Collections.Generic;
using UnityEngine;

namespace SliceVR.UI
{
    /// <summary>
    /// Dữ liệu đường thiết diện 2D để hiển thị trên bảng 2D (S3-13).
    /// Hỗ trợ nhiều đoạn rời nhau (Segments) cho hàm có khoảng không xác định và đường đồng mức z = c.
    /// </summary>
    public sealed class SlicePlotData
    {
        public SliceAxisType Axis { get; set; }
        public float SliceValue { get; set; }
        public string HorizontalAxisLabel { get; set; } = "y";
        public string VerticalAxisLabel { get; set; } = "z";
        public float MinHorizontal { get; set; } = -2f;
        public float MaxHorizontal { get; set; } = 2f;
        public float MinVertical { get; set; } = -4f;
        public float MaxVertical { get; set; } = 4f;
        public string FormulaText { get; set; } = string.Empty;

        /// <summary>
        /// Danh sách các đường gấp khúc 2D (mỗi phần tử là một đoạn liên tục).
        /// </summary>
        public List<Vector2[]> Segments { get; } = new List<Vector2[]>();
    }
}
