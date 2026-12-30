using UnityEngine;
using static SliceVR.XR.VRControlsGui;

namespace SliceVR.XR
{
    internal sealed class VRControlsDiagnosticsView
    {
        private readonly VRControlsGui _gui;
        private bool _showTravel;

        public VRControlsDiagnosticsView(VRControlsGui gui) => _gui = gui;

        public void Reset() => _showTravel = false;

        public void Draw(VRControlsSettingsUI settings, VRControlsRouter router,
            string lastButton, bool lastHeld, float angle)
        {
            Box(new Rect(722, 130, 534, 486), Panel, 14);
            if (_gui.Button(new Rect(1025, 139, 207, 38), _showTravel ? "Về kiểm tra nút" : "Đo hành trình",
                    Selected, Ink)) _showTravel = !_showTravel;
            if (_showTravel)
            {
                DrawTravel(settings, router.Adapter);
                return;
            }
            _gui.Label(new Rect(746, 139, 275, 34), "KIỂM TRA TRỰC TIẾP", 19, Accent, true);
            _gui.Label(new Rect(746, 176, 240, 30), "Trục đang dùng", 18, Subtle);
            _gui.Label(new Rect(984, 176, 248, 30), router.RawAxis.ToString("F2"), 19, Ink, true, TextAnchor.MiddleRight);
            _gui.Label(new Rect(746, 208, 163, 30), "Nút gần nhất", 18, Subtle);
            string last = lastButton.Length == 0 ? "—" : lastButton + (lastHeld ? "  ·  Đang giữ" : "  ·  Nhả");
            _gui.Label(new Rect(906, 208, 326, 30), last, 18, Ink, true, TextAnchor.MiddleRight);
            DrawAxisPlot(settings.Preview, settings.Draft.rotationMode, angle);
            DrawLamp(746, "TAB", settings.Preview.TabHeld, settings.TabTaps);
            DrawLamp(911, "CHỌN", settings.Preview.SelectHeld, settings.SelectTaps);
            DrawLamp(1076, "CĂN IMU", settings.Preview.RecenterHeld, settings.RecenterTaps);
        }

        private void DrawTravel(VRControlsSettingsUI settings, VRParkDeviceAdapter adapter)
        {
            _gui.Label(new Rect(746, 139, 275, 34), "TÍN HIỆU GỐC", 19, Accent, true);
            _gui.Label(new Rect(746, 185, 488, 32), "Đẩy chậm theo một trục, giữ nửa cần rồi thả.", 18, Ink);
            DrawSamples(746, "D-pad / Hat", settings.PadTravel, adapter.HasDpad);
            DrawSamples(1000, "Stick", settings.StickTravel, adapter.HasStick);
            _gui.Label(new Rect(746, 542, 355, 28), "Chấm trắng là vị trí hiện tại.", 17, Ink);
            _gui.Label(new Rect(746, 569, 355, 28), "Vệt xanh giữ các mẫu theo mức 5%.", 17, Accent);
            if (_gui.Button(new Rect(1100, 547, 132, 46), "Đo lại", Surface, Ink)) settings.ClearTravel();
        }

        private void DrawSamples(float x, string name, JoystickTravel travel, bool available)
        {
            _gui.Label(new Rect(x, 222, 232, 30), name, 19, Ink, true, TextAnchor.MiddleCenter);
            Box(new Rect(x, 256, 232, 232), Background);
            var center = new Vector2(x + 116, 372);
            var scale = new Vector2(104, -104);
            for (int i = -2; i <= 2; i++)
            {
                Color color = i == 0 ? Line : Panel;
                Box(new Rect(center.x + i * 52, 268, 1, 209), color, 0);
                Box(new Rect(x + 12, center.y + i * 52, 209, 1), color, 0);
            }
            if (available)
            {
                for (int i = 0; i < travel.Positions.Count; i++)
                    Dot(center + Vector2.Scale(travel.Positions[i], scale), 3, Accent);
                Dot(center + Vector2.Scale(travel.Current, scale), 6, Ink);
            }
            string result = travel.IntermediateLevels > 0 ? $"{travel.IntermediateLevels} mức trung gian" :
                travel.ReachedEdge ? "Chỉ thấy mức tối đa" : "Chưa thấy chuyển động";
            _gui.Label(new Rect(x, 488, 232, 28), available ? travel.Current.ToString("F3") : "Không có trục",
                18, Ink, false, TextAnchor.MiddleCenter);
            _gui.Label(new Rect(x, 515, 232, 26), available ? result : "", 17,
                travel.IntermediateLevels > 0 ? Green : Subtle, true, TextAnchor.MiddleCenter);
        }

        private void DrawAxisPlot(VRControlFrame frame, RotationMode mode, float angle)
        {
            var center = new Vector2(875, 378);
            Box(new Rect(746, 249, 258, 258), Background, 10);
            for (int i = -2; i <= 2; i++)
            {
                var color = i == 0 ? Line : Panel;
                Box(new Rect(center.x + i * 56, 266, 2, 225), color, 0);
                Box(new Rect(763, center.y + i * 56, 225, 2), color, 0);
            }
            var raw = Vector2.Scale(frame.RotateRaw, new Vector2(112, -112));
            var smooth = Vector2.Scale(frame.RotateSmooth, new Vector2(112, -112));
            Dot(center + smooth, 15, new Color(0.3f, 0.9f, 0.7f, 0.22f));
            Dot(center + smooth, 10, Green);
            Dot(center + raw, 5, new Color(0.82f, 0.9f, 1, 0.8f));
            Dot(new Vector2(1030, 282), 5, Subtle);
            _gui.Label(new Rect(1048, 265, 187, 34), "Đã hiệu chuẩn", 18, Subtle);
            _gui.Label(new Rect(1023, 299, 210, 36), frame.RotateRaw.ToString("F2"), 20, Ink, true);
            Dot(new Vector2(1030, 370), 8, Green);
            _gui.Label(new Rect(1048, 353, 187, 34), "Đã làm mượt", 18, Subtle);
            _gui.Label(new Rect(1023, 387, 210, 36), frame.RotateSmooth.ToString("F2"), 20, Green, true);
            if (mode == RotationMode.SnapTurn)
                _gui.Label(new Rect(1023, 449, 210, 40), $"Góc  {angle:+0;-0;0}°", 22, Accent, true);
        }

        private void DrawLamp(float x, string label, bool held, int taps)
        {
            Box(new Rect(x, 521, 156, 76), held ? Green : Surface);
            Dot(new Vector2(x + 19, 559), 7, held ? Background : Subtle);
            _gui.Label(new Rect(x + 35, 526, 118, 32), label, 19, held ? Background : Ink, true);
            _gui.Label(new Rect(x + 35, 558, 118, 29), $"{taps} lần bấm", 17, held ? Background : Subtle);
        }
    }
}
