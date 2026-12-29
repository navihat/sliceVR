using System;
using SliceVR.Core;
using UnityEngine;

namespace SliceVR.XR
{
    public static class StereoOptics
    {
        // Bộ kính G10 + Pixel 4 XL đã được thử với vùng ảnh 144 mm và tâm kính 64,5 mm.
        // Máy khác giữ phép chiếu gốc như bản thử khi chưa hiệu chuẩn.
        public static OpticalProfile DefaultFor(string model) =>
            model != null && model.EndsWith("Pixel 4 XL", StringComparison.OrdinalIgnoreCase)
                ? new OpticalProfile(144f, true, 64.5f, 0f, 0f)
                : default;

        // Đổi mm sang tọa độ toàn cửa sổ, giả sử pixel vuông.
        public static Vector2 Center(OpticalProfile profile, bool right, Vector2 screen, Rect viewport)
        {
            if (!profile.Enabled || !profile.Valid || screen.x <= 0 || screen.y <= 0) return viewport.center;
            float x = profile.X + (right ? .5f : -.5f) * profile.Lens;
            return new Vector2(.5f + x / profile.Width, .5f + profile.Y * screen.x / (screen.y * profile.Width));
        }

        public static Matrix4x4 Project(Matrix4x4 original, Rect viewport, Vector2 center)
        {
            if (viewport.width <= 0 || viewport.height <= 0 || !float.IsFinite(center.x) ||
                !float.IsFinite(center.y) || !viewport.Contains(center)) return original;
            // Camera Unity nhìn về -Z trong view space, nên m02, m12 mang dấu ngược độ dịch ảnh.
            var delta = center - viewport.center;
            original.m02 -= 2f * delta.x / viewport.width;
            original.m12 -= 2f * delta.y / viewport.height;
            return original;
        }
    }
}
