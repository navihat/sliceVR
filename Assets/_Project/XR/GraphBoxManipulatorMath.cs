using System;

namespace SliceVR.XR
{
    public static class GraphBoxManipulatorMath
    {
        public const float Clearance = 0.5f;
        public const float PitchLimit = 75f;

        public static float Yaw(float degrees) => (degrees % 360f + 360f) % 360f;
        public static float Pitch(float degrees) => Math.Clamp(degrees, -PitchLimit, PitchLimit);

        // Bán kính tính ở tỉ lệ ban đầu. Khoảng cách mắt được ưu tiên nếu cận dưới không an toàn.
        public static float SafeScale(float desired, float min, float max, float radius, float distance)
        {
            if (radius <= 0f || distance <= Clearance) return 0f;
            float limit = (distance - Clearance) / radius;
            return Math.Min(Math.Clamp(desired, min, max), limit);
        }
    }
}
