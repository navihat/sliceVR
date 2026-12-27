using System.Collections.Generic;
using SliceVR.UI;
using SliceVR.XR;
using SliceVR.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SliceVR.Sandbox
{
    [DefaultExecutionOrder(210)]
    public sealed class CalibrationPanel : MonoBehaviour
    {
        private static readonly Color Ink = new Color32(240, 248, 255, 255);
        private static readonly Color Muted = new Color32(178, 206, 228, 255);
        private static readonly Color Surface = new Color32(35, 58, 85, 255);
        private static readonly Color Chosen = new Color32(11, 94, 137, 255);
        private static readonly Color Mint = new Color32(93, 241, 198, 255);
        private static readonly Color Gold = new Color32(255, 210, 99, 255);
        private readonly struct PanelButton
        {
            public readonly Text Label;
            public readonly Image Background;
            public readonly GazeTarget Target;

            public PanelButton(Text label, Image background, GazeTarget target)
            {
                Label = label;
                Background = background;
                Target = target;
            }

            public void Highlight(bool active)
            {
                Background.color = active ? Chosen : Surface;
                Label.color = active ? Mint : Ink;
            }
        }

        private readonly List<(GazeTarget target, Image marker)> _targets = new();
        private readonly RectTransform[] _pages = new RectTransform[3];
        private readonly PanelButton[] _tabs = new PanelButton[3];
        private readonly PanelButton[] _flags = new PanelButton[3];
        private readonly Text[] _values = new Text[3];
        private readonly CalibrationPlot[] _plots = new CalibrationPlot[2];
        private readonly Text[] _reports = new Text[2];
        private VRControlsSettingsUI _ui;
        private GazePointer _pointer;
        private VRControlsProfile Profile => _ui.Draft;
        private Font _font;
        private int _page;
        private Text _message, _device, _tab, _select, _recenter, _axes, _counts;
        private PanelButton _smooth, _snap;
        private CalibrationPlot _live;
        private float _refresh;

        public void Build(VRControlsSettingsUI ui, GazePointer pointer)
        {
            _ui = ui;
            _pointer = pointer;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = (RectTransform)transform;
            gameObject.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            root.SetPositionAndRotation(new Vector3(0, 0, 1.65f), Quaternion.identity);
            root.localScale = Vector3.one * .0015f;
            root.sizeDelta = new Vector2(1240, 1020);
            Add<Image>(root, "Background", 0, 0, 1240, 1020).color = new Color32(17, 32, 52, 255);
            Label(root, "HIỆU CHỈNH VR", -350, 443, 480, 68, 46, Ink);
            _device = Label(root, "", 231, 443, 704, 68, 32, Mint);
            string[] names = { "Gán nút", "Xoay", "Đo cần" };
            for (int i = 0; i < names.Length; i++)
            {
                int page = i;
                _tabs[i] = Button(root, names[i], (i - 1) * 392, 339, 374, 92, () => SetPage(page));
                _pages[i] = new GameObject("Page " + i, typeof(RectTransform)).GetComponent<RectTransform>();
                _pages[i].SetParent(root, false);
            }
            _message = Label(root, "", 0, 225, 1160, 110, 32, Muted);
            BuildBindings(_pages[0]);
            BuildRotation(_pages[1]);
            BuildTravel(_pages[2]);
            Button(root, "Mặc định", -412, -360, 330, 103, _ui.RestoreDefaults);
            Button(root, "LƯU & VÀO VR", 0, -360, 450, 103, _ui.Save, new Color32(7, 117, 92, 255));
            Button(root, "Về 2D", 412, -360, 330, 103, () => _ui.ShowVr(false), Chosen);
            Label(root, $"Nhìn giữ {_pointer.DwellSeconds:0.##} s hoặc gạt cần rồi bấm Chọn    ·    Chạm để về 2D",
                0, -458, 1150, 66, 31, Muted);
            ShowBindings();
        }

        public void ShowBindings() => SetPage(0);

        private static T Add<T>(Transform parent, string name, float x, float y, float w, float h) where T : Graphic
        {
            var item = new GameObject(name, typeof(RectTransform)).AddComponent<T>();
            item.rectTransform.SetParent(parent, false);
            item.rectTransform.sizeDelta = new Vector2(w, h);
            item.rectTransform.anchoredPosition = new Vector2(x, y);
            item.raycastTarget = false;
            return item;
        }

        private Text Label(Transform parent, string title, float x, float y, float w, float h, int size, Color color)
        {
            var label = Add<Text>(parent, "Label", x, y, w, h);
            label.text = title;
            label.color = color;
            label.font = _font;
            label.fontStyle = FontStyle.Bold;
            label.fontSize = size;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 22;
            label.resizeTextMaxSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            return label;
        }

        private PanelButton Button(Transform parent, string title, float x, float y, float w, float h,
            UnityAction click, Color? background = null)
        {
            var button = Add<Image>(parent, title, x, y, w, h);
            button.color = background ?? Surface;
            var label = Label(button.transform, title, 0, 0, w - 16, h - 6, 37, Ink);
            var marker = Add<Image>(button.transform, "Focus", 0, 5 - h / 2, w, 10);
            marker.enabled = false;
            var target = button.gameObject.AddComponent<GazeTarget>();
            target.Select.AddListener(click);
            target.Bind(_pointer, _targets.Count);
            _targets.Add((target, marker));
            return new PanelButton(label, button, target);
        }

        private void SetPage(int page)
        {
            _page = page;
            _refresh = 0;
            for (int i = 0; i < _pages.Length; i++)
            {
                _pages[i].gameObject.SetActive(i == page);
                _tabs[i].Highlight(i == page);
            }
        }

        private void BuildBindings(Transform page)
        {
            _tab = Button(page, "Tab", -304, 115, 544, 90, () => _ui.ToggleBinding(VRControlActionId.Tab)).Label;
            _select = Button(page, "Chọn", -304, 5, 544, 90, () => _ui.ToggleBinding(VRControlActionId.Select)).Label;
            _recenter = Button(page, "Căn IMU", -304, -105, 544, 90, () => _ui.ToggleBinding(VRControlActionId.Recenter)).Label;
            _axes = Button(page, "Dò hướng", -304, -215, 544, 90, _ui.ToggleAxes).Label;
            _live = Add<CalibrationPlot>(page, "Axis", 177, -18, 282, 282);
            _counts = Label(page, "", 455, -18, 250, 289, 34, Ink);
            Label(page, "Trắng · Gốc      Xanh · Mượt", 304, -201, 548, 75, 30, Mint);
        }

        private void BuildRotation(Transform page)
        {
            _flags[0] = Button(page, "Đổi X/Y", -392, 123, 374, 76, () => Profile.swapXY = !Profile.swapXY);
            _flags[1] = Button(page, "Đảo ngang", 0, 123, 374, 76, () => Profile.invertH = !Profile.invertH);
            _flags[2] = Button(page, "Đảo dọc", 392, 123, 374, 76, () => Profile.invertV = !Profile.invertV);
            _smooth = Button(page, "Xoay mượt", -304, 32, 548, 76, () => Profile.rotationMode = RotationMode.Smooth);
            _snap = Button(page, "Theo nấc", 304, 32, 548, 76, () => Profile.rotationMode = RotationMode.SnapTurn);
            for (int i = 0; i < _values.Length; i++)
            {
                int row = i;
                int y = -60 - 91 * i;
                _values[i] = Label(page, "", 0, y, 696, 76, 34, Ink);
                Stepper(page, "−", -456, y, () => Adjust(row, -1));
                Stepper(page, "+", 456, y, () => Adjust(row, 1));
            }
        }

        private void Stepper(Transform page, string title, float x, float y, UnityAction step)
        {
            var target = Button(page, title, x, y, 236, 76, step).Target;
            target.Mode = GazeMode.Run;
            float next = 0;
            target.Run.AddListener(dt =>
            {
                if (Time.unscaledTime < next) return;
                step();
                next = Time.unscaledTime + .3f;
            });
        }

        private void Adjust(int row, int sign)
        {
            var p = Profile;
            if (row == 0) p.rotationSpeed = Mathf.Clamp(p.rotationSpeed + sign * 10, 20, 240);
            else if (row == 2) p.deadzone = Mathf.Clamp(p.deadzone + sign * .01f, .05f, .4f);
            else if (p.rotationMode == RotationMode.Smooth)
                p.smoothAcceleration = 1000f / Mathf.Clamp(1000f / p.smoothAcceleration + sign * 25, 50, 500);
            else p.snapAngleDegrees = Mathf.Clamp(p.snapAngleDegrees + sign * 15, 15, 45);
        }

        private void BuildTravel(Transform page)
        {
            for (int i = 0; i < 2; i++)
            {
                int x = i == 0 ? -316 : 316;
                Label(page, i == 0 ? "D-pad / Hat" : "Stick", x, 132, 450, 56, 35, Ink);
                _plots[i] = Add<CalibrationPlot>(page, "Travel", x, -35, 250, 250);
                _reports[i] = Label(page, "", x, -226, 405, 107, 31, Mint);
            }
            Button(page, "Đo lại", 0, -100, 288, 96, _ui.ClearTravel);
        }

        private void LateUpdate()
        {
            if (!_ui || !_ui.InVr || Profile == null) return;
            foreach (var (target, marker) in _targets)
            {
                if (!target.isActiveAndEnabled) continue;
                bool tab = ReferenceEquals(_pointer.TabTarget, target);
                marker.enabled = tab || ReferenceEquals(_pointer.Focus, target);
                if (marker.enabled) marker.color = tab ? Gold : Mint;
            }
            var frame = _ui.Preview;
            if (_page == 0) _live.Show(frame.RotateRaw, frame.RotateSmooth);
            if (_page == 2)
            {
                _plots[0].Show(_ui.PadTravel.Current, default, _ui.PadTravel);
                _plots[1].Show(_ui.StickTravel.Current, default, _ui.StickTravel);
            }
            if (Time.unscaledTime < _refresh) return;
            _refresh = Time.unscaledTime + .075f;
            var router = VRControlsRouter.Instance;
            var adapter = router.Adapter;
            _device.text = router.ModeGuard.IsWrongModeSuspected ? "Sai chế độ · Giữ @ + C" :
                adapter.IsControllerConnected ? "VR PARK Y1   ·   Đã kết nối" : "Chưa có tay cầm   ·   @ + C";
            var setup = _ui.Setup;
            _message.text = setup.Step != VRControlsCalibration.Stage.Idle ? setup.Message :
                _page == 2 ? "Đẩy chậm rồi thả. Chấm trắng là vị trí, vệt xanh là các mức đã qua." :
                _page == 1 ? "Nút xanh đang bật. Giữ ánh nhìn vào − hoặc + để chỉnh liên tục." :
                setup.Message == VRControlsSettingsUI.DefaultHint ? "Nhìn giữ Tab, Chọn hoặc Căn IMU rồi bấm nút muốn gán trên tay cầm." : setup.Message;
            if (_page == 0)
            {
                _tab.text = Binding(VRControlActionId.Tab);
                _select.text = Binding(VRControlActionId.Select);
                _recenter.text = Binding(VRControlActionId.Recenter);
                _recenter.color = frame.RecenterHeld ? Mint : Ink;
                _axes.text = setup.DetectingAxes ? "Hủy dò hướng" : "Dò hướng lên và phải";
                _counts.text = $"Tab  ·  {_ui.TabTaps}\nChọn  ·  {_ui.SelectTaps}\nCăn IMU  ·  {_ui.RecenterTaps}\n\n{frame.RotateRaw.x:F2}   {frame.RotateRaw.y:F2}";
            }
            else if (_page == 1)
            {
                var p = Profile;
                bool smooth = p.rotationMode == RotationMode.Smooth;
                _flags[0].Highlight(p.swapXY);
                _flags[1].Highlight(p.invertH);
                _flags[2].Highlight(p.invertV);
                _smooth.Highlight(smooth);
                _snap.Highlight(!smooth);
                _values[0].text = $"Tốc độ xoay     {p.rotationSpeed:F0}°/s";
                _values[1].text = smooth ? $"Thời gian tăng tốc     {1000f / p.smoothAcceleration:F0} ms" :
                    $"Góc mỗi nấc     {p.snapAngleDegrees:F0}°";
                _values[2].text = $"Vùng chết     {p.deadzone:F2}";
            }
            else
            {
                _reports[0].text = Report(_ui.PadTravel, adapter.HasDpad);
                _reports[1].text = Report(_ui.StickTravel, adapter.HasStick);
            }
        }

        private string Binding(VRControlActionId action)
        {
            var setup = _ui.Setup;
            string value = setup.Binding && setup.Target == action ?
                $"Chờ {setup.SecondsLeft(Time.unscaledTime):F1} s" : Profile.GetBinding(action);
            return $"{VRControlsProfile.Label(action)}   ·   {(string.IsNullOrEmpty(value) ? "Chưa gán" : value)}";
        }

        private static string Report(JoystickTravel travel, bool available)
        {
            if (!available) return "Không có trục";
            string result = travel.IntermediateLevels > 0 ? $"{travel.IntermediateLevels} mức giữa" :
                travel.ReachedEdge ? "Chỉ thấy tối đa" : "Chưa di chuyển";
            return $"{travel.Current:F2}\n{result}";
        }
    }
}
