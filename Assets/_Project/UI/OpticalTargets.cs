#if UNITY_EDITOR
// Công cụ thử quang học cũ, chỉ dùng trong Editor. Bản Main không tạo bảng căn kính.
using SliceVR.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SliceVR.UI
{
    // Dấu tâm là tọa độ vật lý trên màn hình. Lưới là vật thật trong cảnh có thị sai.
    internal sealed class OpticalTargets
    {
        private readonly IStereoCalibration _optics;
        private readonly Transform _rig, _lab;
        private readonly GameObject _marks, _grid;
        private readonly RectTransform[] _centers = new RectTransform[2];
        private int _mode;

        public string Title => _mode switch
        {
            0 => "Dấu tâm", 1 => "Lưới 2,55 m", 2 => "Lưới 5,5 m", _ => "Mẫu thử: TẮT"
        };
        public string Hint => _mode switch
        {
            0 => "Đo hai dấu tâm trên màn hình khi tháo máy.",
            1 or 2 => "Nhìn lưới phía trên đồ thị rồi đổi cự ly để so.",
            _ => "Kiểm tra mô hình và bảng đen qua kính."
        };

        public OpticalTargets(Transform rig, Transform lab, IStereoCalibration optics)
        {
            _rig = rig;
            _lab = lab;
            _optics = optics;
            _marks = MakeCanvas("G10 optical centers", lab, RenderMode.ScreenSpaceOverlay);
            _marks.GetComponent<Canvas>().sortingOrder = 31000;
            for (int i = 0; i < 2; i++)
            {
                var center = _centers[i] = new GameObject("Center", typeof(RectTransform)).GetComponent<RectTransform>();
                center.SetParent(_marks.transform, false);
                for (int s = -1; s <= 1; s += 2)
                {
                    Bar(center, s * 28, 0, 24, 8, Color.black);
                    Bar(center, 0, s * 28, 8, 24, Color.black);
                    Bar(center, s * 28, 0, 20, 4, Color.white);
                    Bar(center, 0, s * 28, 4, 20, Color.white);
                }
            }

            _grid = MakeCanvas("G10 depth grid", lab, RenderMode.WorldSpace);
            var plane = (RectTransform)_grid.transform;
            plane.sizeDelta = new Vector2(312, 150);
            Bar(plane, 0, 0, 312, 150, new Color32(5, 20, 35, 255));
            var cyan = new Color32(94, 199, 229, 255);
            for (int i = -6; i <= 6; i++) Bar(plane, i * 24, 0, 2, 144, cyan);
            for (int i = -3; i <= 3; i++) Bar(plane, 0, i * 24, 288, 2, cyan);
            Bar(plane, 0, 0, 66, 5, Color.white);
            Bar(plane, 0, 0, 5, 66, Color.white);
        }

        private static GameObject MakeCanvas(string name, Transform parent, RenderMode mode)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            go.GetComponent<Canvas>().renderMode = mode;
            return go;
        }

        private static void Bar(Transform parent, int x, int y, int w, int h, Color color)
        {
            var img = new GameObject("Mark", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.rectTransform.SetParent(parent, false);
            img.rectTransform.sizeDelta = new Vector2(w, h);
            img.rectTransform.anchoredPosition = new Vector2(x, y);
            img.raycastTarget = false;
            img.color = color;
        }

        public void UpdateCenters()
        {
            if (!_marks.activeSelf) return;
            for (int i = 0; i < 2; i++)
            {
                var anchor = _optics.OpticalCenter(i == 1);
                var rect = _centers[i];
                if (rect.anchorMin != anchor)
                    rect.anchorMin = rect.anchorMax = anchor;
            }
        }

        public void Reset()
        {
            _mode = 3;
            Next();
        }

        public void Next()
        {
            _mode = (_mode + 1) % 4;
            _marks.SetActive(_mode == 0);
            _grid.SetActive(_mode == 1 || _mode == 2);
            if (!_grid.activeSelf) return;
            float distance = _mode == 1 ? 2.55f : 5.5f;
            // Giữ lưới cố định phía trên mô hình trong lúc người dùng quay đầu.
            var heading = Quaternion.Euler(-18, _lab.eulerAngles.y, 0);
            _grid.transform.SetPositionAndRotation(_rig.position + heading * Vector3.forward * distance, heading);
            _grid.transform.localScale = Vector3.one * (distance * .001f);
        }

        public void Hide()
        {
            _grid.SetActive(false);
            _marks.SetActive(false);
        }
    }
}
#endif
