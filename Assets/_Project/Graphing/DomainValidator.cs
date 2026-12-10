// Lấy từ 3d_grapher: Assets/_Project/Graphing/DomainValidator.cs
using System;
using System.Globalization;

namespace SliceVR.Graphing
{
    /// <summary>
    /// Kiểm tra y = f(x) trước khi vẽ: f xác định và liên tục trên [a, b]; khi dựng khối tròn xoay còn cần f(x) ≥ 0.
    /// Kiểm tra bằng lấy mẫu đều, nên chỗ hỏng chỉ nằm trong một khoảng hẹp giữa hai mẫu có thể bị bỏ sót.
    /// </summary>
    public static class DomainValidator
    {
        private const int SampleCount = 401;

        // Sai số làm tròn, ví dụ -sin(π) = -1,2e-16, không tính là giá trị âm.
        private const double NegativeTolerance = 1e-9;

        // Chỉ kiểm tra trung điểm khi hai mẫu liền nhau chênh nhau hơn mức này (đơn vị đồ thị).
        private const double JumpThreshold = 1d;

        /// <summary>
        /// Trả về null nếu hợp lệ, hoặc thông báo lỗi tiếng Việt chỉ ra điểm hỏng đầu tiên tính từ a.
        /// requireNonNegative = true khi cần dựng khối tròn xoay; false khi chỉ tô miền (f được đổi dấu).
        /// </summary>
        public static string Validate(CompiledFunction function, double a, double b, bool requireNonNegative)
        {
            if (!(a < b))
            {
                return "Cận dưới a phải nhỏ hơn cận trên b.";
            }

            var last = SampleCount - 1;
            var previousX = a;
            var previousY = 0d;
            for (var i = 0; i <= last; i++)
            {
                var x = a + (b - a) * i / last;
                var y = function.Evaluate(x);

                if (double.IsNaN(y) || double.IsInfinity(y))
                {
                    return $"Hàm số không xác định tại x = {Format(x)} thuộc đoạn [{Format(a)}; {Format(b)}].";
                }
                if (i > 0 && HasJump(function, previousX, previousY, x, y))
                {
                    return $"Hàm số không liên tục gần x = {Format((previousX + x) / 2)} thuộc đoạn " +
                           $"[{Format(a)}; {Format(b)}] (có tiệm cận đứng hoặc bước nhảy).";
                }
                previousX = x;
                previousY = y;
                if (requireNonNegative && y < -NegativeTolerance)
                {
                    return $"Hàm số nhận giá trị âm tại x = {Format(x)} thuộc đoạn [{Format(a)}; {Format(b)}]. " +
                           "Khối tròn xoay cần f(x) ≥ 0 trên cả đoạn.";
                }
            }
            return null;
        }

        /// <summary>
        /// Kiểm tra miền giữa đồ thị trên y = f(x) và đồ thị dưới y = g(x) trước khi vẽ khối có lõi rỗng:
        /// cả hai xác định và liên tục trên [a, b], và 0 ≤ g(x) ≤ f(x). Trả về null nếu hợp lệ,
        /// hoặc thông báo lỗi tiếng Việt chỉ ra điểm hỏng đầu tiên tính từ a.
        /// </summary>
        public static string ValidateBetween(CompiledFunction upper, CompiledFunction lower, double a, double b)
        {
            var error = Validate(upper, a, b, requireNonNegative: false);
            if (error != null)
            {
                return "Đồ thị trên: " + error;
            }
            error = Validate(lower, a, b, requireNonNegative: false);
            if (error != null)
            {
                return "Đồ thị dưới: " + error;
            }

            var last = SampleCount - 1;
            for (var i = 0; i <= last; i++)
            {
                var x = a + (b - a) * i / last;
                var g = lower.Evaluate(x);
                if (g < -NegativeTolerance)
                {
                    return $"Đồ thị dưới nhận giá trị âm tại x = {Format(x)} thuộc đoạn [{Format(a)}; {Format(b)}]. " +
                           "Khối có lõi rỗng cần 0 ≤ g(x) ≤ f(x) trên cả đoạn.";
                }
                if (upper.Evaluate(x) < g - NegativeTolerance)
                {
                    return $"Đồ thị dưới nằm cao hơn đồ thị trên tại x = {Format(x)} thuộc đoạn [{Format(a)}; {Format(b)}]. " +
                           "Khối có lõi rỗng cần 0 ≤ g(x) ≤ f(x) trên cả đoạn.";
                }
            }
            return null;
        }

        // Tiệm cận đứng nằm giữa hai mẫu (ví dụ tan x quanh π/2) không cho NaN/∞ tại mẫu nào, nhưng tạo bước nhảy.
        // Giống CurveGeometry: khi |Δy| lớn, hàm liên tục trên khoảng nhỏ cho f(trung điểm) nằm giữa hai giá trị;
        // qua tiệm cận hoặc bước nhảy thì f(trung điểm) vọt ra ngoài hoặc không xác định.
        private static bool HasJump(CompiledFunction function, double x0, double y0, double x1, double y1)
        {
            if (Math.Abs(y1 - y0) <= JumpThreshold)
            {
                return false;
            }

            var middle = function.Evaluate((x0 + x1) / 2);
            return double.IsNaN(middle) || double.IsInfinity(middle)
                   || middle < Math.Min(y0, y1) || middle > Math.Max(y0, y1);
        }

        // Dấu phẩy thập phân kiểu Việt Nam. Không dùng CultureInfo("vi-VN") vì có thể thiếu trên Android IL2CPP.
        private static string Format(double value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',');
        }
    }
}
