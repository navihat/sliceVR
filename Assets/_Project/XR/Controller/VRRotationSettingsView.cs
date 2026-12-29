using UnityEngine;
using static SliceVR.XR.VRControlsGui;

namespace SliceVR.XR
{
    internal static class VRRotationSettingsView
    {
        public static void Draw(VRControlsGui gui, VRControlsSettingsUI settings)
        {
            Box(new Rect(48, 285, 632, 1), Line, 0);
            gui.Label(new Rect(48, 297, 207, 43), "TRỤC XOAY", 19, Accent, true);
            bool detecting = settings.Setup.DetectingAxes;
            if (gui.Button(new Rect(246, 296, 434, 43), detecting ? "HỦY DÒ HƯỚNG" :
                    "DÒ NHANH HƯỚNG LÊN & PHẢI (2 BƯỚC)", Selected, Ink, 17))
            {
                settings.ToggleAxes();
            }

            var p = settings.Draft;
            p.swapXY = gui.Check(new Rect(48, 350, 212, 43), "Hoán đổi X/Y", p.swapXY);
            p.invertH = gui.Check(new Rect(270, 350, 199, 43), "Đảo ngang", p.invertH);
            p.invertV = gui.Check(new Rect(479, 350, 201, 43), "Đảo dọc", p.invertV);
            bool smooth = p.rotationMode == RotationMode.Smooth;
            if (gui.Button(new Rect(48, 404, 309, 44), "Xoay mượt (Smooth)",
                    smooth ? Accent : Surface, smooth ? Background : Subtle))
                p.rotationMode = RotationMode.Smooth;
            if (gui.Button(new Rect(366, 404, 314, 44), "Xoay theo nấc (Snap Turn)",
                    smooth ? Surface : Accent, smooth ? Subtle : Background))
                p.rotationMode = RotationMode.SnapTurn;

            p.rotationSpeed = gui.Slider(455, "Tốc độ xoay", p.rotationSpeed, 20, 240, "F0", "°/s");
            if (p.rotationMode == RotationMode.Smooth)
            {
                float milliseconds = 1000f / p.smoothAcceleration;
                float value = gui.Slider(506, "Tăng từ 0–100%", milliseconds, 50, 500, "F0", " ms");
                if (value != milliseconds) p.smoothAcceleration = 1000f / value;
            }
            else
            {
                gui.Label(new Rect(48, 506, 150, 46), "Góc nấc", 19, Ink);
                for (int i = 1; i <= 3; i++)
                {
                    int angle = 15 * i;
                    bool chosen = angle == p.snapAngleDegrees;
                    if (gui.Button(new Rect(212 + 158 * (i - 1), 508, 150, 42), $"{angle}°",
                        chosen ? Selected : Surface, chosen ? Accent : Ink))
                        p.snapAngleDegrees = angle;
                }
            }
            p.deadzone = gui.Slider(557, "Deadzone", p.deadzone, 0.05f, 0.40f, "F2");
        }
    }
}
