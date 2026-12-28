using System;
using UnityEngine;

namespace SliceVR.Graphing
{
    /// <summary>
    /// Đọc phương trình mặt phẳng như "x + z = 1" hoặc "2x - y = 3z + 4" thành a·x + b·y + c·z = d.
    /// Dùng lại parser của CompiledFunction cho từng vế, rồi lấy hệ số từ giá trị của hiệu hai vế tại vài điểm.
    /// </summary>
    public static class PlaneEquation
    {
        private const double Tolerance = 1e-6;

        // Điểm kiểm tra tính bậc nhất, có cả tọa độ âm và lẻ để loại x², xy, |x|, sin x.
        private static readonly double[][] CheckPoints =
        {
            new[] { 2d, 3d, 5d }, new[] { -1.5, 2.5, -3.5 }, new[] { 0.3, -0.7, 1.1 }, new[] { -2.2, -1.3, 0.6 }
        };

        /// <summary>Trả về lỗi tiếng Việt, hoặc null nếu thành công.</summary>
        public static string Parse(string text, out Vector3 normal, out float value)
        {
            normal = default;
            value = 0f;
            var sides = (text ?? string.Empty).Split('=');
            if (sides.Length != 2) return "Phương trình cần đúng một dấu '=', ví dụ x + z = 1.";
            if (!CompiledFunction.TryCompile(sides[0], out var left, out var error, "y", "z")) return error;
            if (!CompiledFunction.TryCompile(sides[1], out var right, out error, "y", "z")) return error;

            double At(double x, double y, double z)
            {
                left.SetParameter("y", y);
                left.SetParameter("z", z);
                right.SetParameter("y", y);
                right.SetParameter("z", z);
                return left.Evaluate(x) - right.Evaluate(x);
            }

            var constant = At(0, 0, 0);
            var a = At(1, 0, 0) - constant;
            var b = At(0, 1, 0) - constant;
            var c = At(0, 0, 1) - constant;
            foreach (var p in CheckPoints)
            {
                var expected = a * p[0] + b * p[1] + c * p[2] + constant;
                // Viết dạng phủ định để NaN (ngoài tập xác định) cũng bị loại.
                if (!(Math.Abs(At(p[0], p[1], p[2]) - expected) <= Tolerance * (1 + Math.Abs(expected))))
                {
                    return "Phương trình mặt phẳng phải là bậc nhất theo x, y, z, ví dụ x + z = 1.";
                }
            }

            if (Math.Max(Math.Abs(a), Math.Max(Math.Abs(b), Math.Abs(c))) < 1e-3)
            {
                return "Phương trình cần có ít nhất một trong ba biến x, y, z.";
            }

            normal = new Vector3((float)a, (float)b, (float)c);
            value = (float)(0d - constant);
            return null;
        }
    }
}
