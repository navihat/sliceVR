#if UNITY_EDITOR
// Công cụ thử quang học cũ, chỉ dùng trong Editor. Bản Main không tạo bảng căn kính.
using System;
using System.Collections.Generic;
using SliceVR.Core;
using TMPro;
using UnityEngine;

namespace SliceVR.UI
{
    // Dùng lại nền và nút của bảng Cài đặt, không gắn các nút vào camera.
    internal sealed class OpticalCalibrationPanel
    {
        private readonly Transform _background;
        private readonly IStereoCalibration _optics;
        private readonly GameObject _page;
        private readonly List<GameObject> _hidden = new List<GameObject>();
        private readonly TMP_Text[] _values = new TMP_Text[4];
        private readonly TMP_Text _hint;
        private readonly GazeButton _toggle;
        private readonly GazeButton _pattern;
        private readonly OpticalTargets _targets;
        private OpticalProfile _saved;
        private OpticalProfile _preview;

        public OpticalCalibrationPanel(Transform background, IStereoCalibration optics, GazeButton template,
            TMP_Text textTemplate, ExpressionKeypad.ButtonFactory create, Transform rig, Transform lab)
        {
            _background = background;
            _optics = optics;
            _page = new GameObject("G10Calibration", typeof(RectTransform));
            _page.SetActive(false);
            _page.transform.SetParent(background, false);
            _targets = new OpticalTargets(rig, lab, optics);

            TMP_Text Label(float y, float width, float size, string value)
            {
                var label = UnityEngine.Object.Instantiate(textTemplate, _page.transform);
                label.rectTransform.anchoredPosition = new Vector2(0, y);
                label.rectTransform.sizeDelta = new Vector2(width, 44);
                label.alignment = TextAlignmentOptions.Center;
                label.enableAutoSizing = true;
                label.fontSizeMax = size;
                label.fontSizeMin = 15;
                label.text = value;
                return label;
            }

            GazeButton Button(string title, float x, float y, float width, Action action, string hint)
            {
                var button = create(title, x, y, width, action, hint, template, _page.transform);
                button.SetBehaviorOptions(false, false);
                var label = button.GetComponentInChildren<TMP_Text>(true);
                label.rectTransform.sizeDelta = new Vector2(width - 46, 40);
                label.enableAutoSizing = true;
                label.fontSizeMin = 16;
                label.fontSizeMax = width < 100 ? 30 : 23;
                return button;
            }

            Label(267, 490, 28, "CĂN KÍNH  ·  SHINECON G10");
            _hint = Label(223, 506, 19, "");
            string[] hints = {
                "Khoảng cách giữa tâm hai thấu kính, bước 0,5 mm.",
                "Dịch cả hai ảnh sang trái hoặc phải, bước 0,5 mm.",
                "Dịch cả hai ảnh xuống hoặc lên, bước 0,5 mm.",
                "Chiều rộng vùng sáng của màn hình đặt ngang. Đo bằng thước, bước 0,5 mm."
            };
            for (int i = 0; i < hints.Length; i++)
            {
                int row = i;
                float y = 164 - 63 * i;
                _values[i] = Label(y, 302, 23, "");
                Button("−", -204, y, 86, () => Step(row, -.5f), hints[i]).name = $"G10Minus{i}";
                Button("+", 204, y, 86, () => Step(row, .5f), hints[i]).name = $"G10Plus{i}";
            }
            _toggle = Button("Bù tâm", -124, -94, 236, Toggle, "So sánh với ảnh gốc khi chưa bù.");
            _pattern = Button("Mẫu thử", 124, -94, 236, CyclePattern, "Đổi dấu tâm, lưới gần, lưới xa hoặc tắt mẫu.");
            Button("Mặc định", -124, -160, 236, () => Preview(_optics.DefaultProfile),
                "Trở về thông số ban đầu của máy. Chọn Lưu để giữ thay đổi.");
            Button("Hủy", 124, -160, 236, Cancel, "Bỏ mọi chỉnh sửa chưa lưu.");
            Button("Lưu và đóng", 0, -235, 484, Save, "Lưu cấu hình cho màn hình này.");
        }

        public void Open()
        {
            if (_page.activeSelf) return;
            _saved = _preview = _optics.CurrentProfile;
            foreach (Transform child in _background)
                if (child.gameObject.activeSelf) _hidden.Add(child.gameObject);
            foreach (var child in _hidden) child.SetActive(false);
            _page.SetActive(true);
            _targets.Reset();
            Refresh();
        }

        public void UpdateCenters()
        {
            if (_page.activeSelf) _targets.UpdateCenters();
        }

        private void CyclePattern()
        {
            _targets.Next();
            Refresh();
        }

        private void Refresh()
        {
            _values[0].text = $"Tâm kính   {_preview.Lens:0.0} mm";
            _values[1].text = $"Ngang   {_preview.X:+0.0;-0.0;0.0} mm";
            _values[2].text = $"Dọc   {_preview.Y:+0.0;-0.0;0.0} mm";
            _values[3].text = $"Rộng ảnh   {_preview.Width:0.0} mm";
            _toggle.SetLabel(_preview.Enabled ? "Bù tâm: BẬT" : "Bù tâm: TẮT");
            _toggle.SetActiveHighlight(_preview.Enabled);
            _pattern.SetLabel(_targets.Title);
            _hint.text = !_preview.Enabled ? "Ảnh gốc · Bật bù tâm để thử thông số." : _targets.Hint;
        }

        private void Step(int row, float delta)
        {
            var p = _preview;
            Preview(new OpticalProfile(row == 3 ? p.Width + delta : p.Width, true,
                row == 0 ? p.Lens + delta : p.Lens, row == 1 ? p.X + delta : p.X, row == 2 ? p.Y + delta : p.Y));
        }

        private void Toggle() => Preview(new OpticalProfile(_preview.Width, !_preview.Enabled,
            _preview.Lens, _preview.X, _preview.Y));

        private void Preview(OpticalProfile next)
        {
            if (!next.Valid) { _hint.text = "Đã tới giới hạn điều chỉnh."; return; }
            if (!_optics.TryPreview(next)) return;
            _preview = next;
            Refresh();
        }

        private void Save()
        {
            _optics.SaveProfile();
            Close();
        }

        public void Cancel()
        {
            if (!_page.activeSelf) return;
            if (!_preview.Equals(_saved)) _optics.TryPreview(_saved);
            Close();
        }

        private void Close()
        {
            _targets.Hide();
            _page.SetActive(false);
            foreach (var child in _hidden) child.SetActive(true);
            _hidden.Clear();
        }
    }
}
#endif
