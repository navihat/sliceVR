using System;
using System.Globalization;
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

        public static string BuildFormulaText(FunctionPreset preset, SliceAxisType axis, float c, float p)
        {
            var cStr = c.ToString("0.00", CultureInfo.InvariantCulture);
            var expr = preset != null ? preset.Expression : "x^2 - y^2";

            if (axis == SliceAxisType.Z)
            {
                var rhs = preset != null ? preset.DisplayFormula.Replace("z = ", string.Empty) : expr;
                if (preset != null && preset.HasParameterP)
                {
                    rhs = rhs.Replace("p", "(" + p.ToString("0.##", CultureInfo.InvariantCulture) + ")");
                }

                return "z = " + cStr + "  →  " + rhs + " = " + cStr;
            }

            var fixedAxis = axis == SliceAxisType.X ? "x" : "y";
            var cSqStr = (c * c).ToString("0.00", CultureInfo.InvariantCulture);

            if (string.Equals(expr, "x^2 - y^2", StringComparison.OrdinalIgnoreCase))
            {
                return axis == SliceAxisType.X
                    ? "x = " + cStr + "  →  z = " + cSqStr + " − y²"
                    : "y = " + cStr + "  →  z = x² − " + cSqStr;
            }

            if (string.Equals(expr, "x^2 + y^2", StringComparison.OrdinalIgnoreCase))
            {
                return axis == SliceAxisType.X
                    ? "x = " + cStr + "  →  z = " + cSqStr + " + y²"
                    : "y = " + cStr + "  →  z = x² + " + cSqStr;
            }

            if (string.Equals(expr, "sin(x)*cos(y)", StringComparison.OrdinalIgnoreCase))
            {
                return axis == SliceAxisType.X
                    ? "x = " + cStr + "  →  z = sin(" + cStr + ")·cos(y)"
                    : "y = " + cStr + "  →  z = sin(x)·cos(" + cStr + ")";
            }

            if (string.Equals(expr, "sqrt(x^2 + y^2)", StringComparison.OrdinalIgnoreCase))
            {
                return axis == SliceAxisType.X
                    ? "x = " + cStr + "  →  z = √(" + cSqStr + " + y²)"
                    : "y = " + cStr + "  →  z = √(x² + " + cSqStr + ")";
            }

            if (string.Equals(expr, "x^2 + p*y^2", StringComparison.OrdinalIgnoreCase))
            {
                var pStr = p.ToString("0.##", CultureInfo.InvariantCulture);
                return axis == SliceAxisType.X
                    ? "x = " + cStr + "  →  z = " + cSqStr + " + (" + pStr + ")·y²"
                    : "y = " + cStr + "  →  z = x² + (" + pStr + ")·" + cSqStr;
            }

            return fixedAxis + " = " + cStr + "  →  " + (preset != null ? preset.DisplayFormula : expr);
        }
    }
}
