using UnityEngine;

namespace SliceVR.Core
{
    /// <summary>
    /// Hướng của mặt phẳng cắt và hai trục U, V của bảng 2D nằm trên nó.
    /// Ba vector đơn vị vuông góc nhau, viết theo trục toán học (x, y, z).
    /// V hướng lên theo z nhiều nhất có thể, U nằm ngang. Mặt phẳng ngang z = c dùng U = x, V = y.
    /// </summary>
    public readonly struct SectionFrame
    {
        public Vector3 Normal { get; }
        public Vector3 U { get; }
        public Vector3 V { get; }

        /// <param name="normal">Pháp tuyến khác 0, không cần có độ dài 1.</param>
        public SectionFrame(Vector3 normal)
        {
            Normal = normal.normalized;
            var up = new Vector3(0f, 0f, 1f) - Normal * Normal.z;
            V = up.sqrMagnitude > 1e-6f ? up.normalized : new Vector3(0f, 1f, 0f);
            var u = Vector3.Cross(V, Normal);
            // Chọn chiều để x (hoặc y nếu mặt phẳng vuông góc với Ox) tăng sang phải.
            U = u.x < -1e-6f || (Mathf.Abs(u.x) <= 1e-6f && u.y < 0f) ? -u : u;
        }

        public static Vector3 AxisNormal(SectionAxis axis) =>
            axis == SectionAxis.X ? new Vector3(1f, 0f, 0f)
            : axis == SectionAxis.Y ? new Vector3(0f, 1f, 0f) : new Vector3(0f, 0f, 1f);

        /// <summary>Giá trị lớn nhất của direction · (x, y, z) trong hộp |x|, |y| ≤ range, |z| ≤ zLimit.</summary>
        public static float Extent(Vector3 direction, float range, float zLimit) =>
            (Mathf.Abs(direction.x) + Mathf.Abs(direction.y)) * range + Mathf.Abs(direction.z) * zLimit;
    }
}
