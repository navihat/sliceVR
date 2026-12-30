#if UNITY_ANDROID || UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;

namespace SliceVR.XR
{
    internal sealed class RoomPreviewView
    {
        private readonly GameObject _cover;
        private readonly RawImage[] _views = new RawImage[2];
        private readonly Text[] _eyes = new Text[2];
        private bool _single;
        private Vector2 _lastLeftCenter, _lastRightCenter;
        private Vector2Int _previewScreen;
        private float _gridUntil;
        private GameObject _grid;
        private Vector2 _imageSize;

        public bool Visible => _cover.activeSelf;

        public RoomPreviewView(Transform parent)
        {
            _cover = new GameObject("Room tracking status", typeof(RectTransform), typeof(Canvas));
            _cover.transform.SetParent(parent, false);
            var canvas = _cover.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31990;
            var background = _cover.AddComponent<Image>();
            background.color = new Color32(10, 23, 38, 255);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            for (int i = 0; i < 2; i++)
            {
                var view = _views[i] = new GameObject("Room camera", typeof(RectTransform)).AddComponent<RawImage>();
                view.rectTransform.SetParent(_cover.transform, false);
                view.rectTransform.anchorMin = view.rectTransform.anchorMax = new Vector2(.25f + i * .5f, .60f);
                view.uvRect = new Rect(0, 1, 1, -1);
                view.raycastTarget = false;
                view.enabled = false;
                var label = _eyes[i] = new GameObject("Status", typeof(RectTransform)).AddComponent<Text>();
                var rect = label.rectTransform;
                rect.SetParent(_cover.transform, false);
                rect.anchorMin = new Vector2(i * .5f + .035f, .025f);
                rect.anchorMax = new Vector2(i * .5f + .465f, .19f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                label.font = font;
                label.alignment = TextAnchor.MiddleCenter;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 16;
                label.resizeTextMaxSize = 48;
            }
        }

        public void Hide() => _cover.SetActive(false);

        public void SetImageVisible(bool visible) => _views[0].enabled = _views[1].enabled = visible;

        public void BindTexture(Texture2D texture)
        {
            foreach (var view in _views) view.texture = texture;
            _imageSize = new Vector2(texture.width, texture.height);
            _previewScreen = new Vector2Int(-1, -1);
        }

        public void Show(string message, bool lost = false)
        {
            if (!_cover.activeSelf) _cover.SetActive(true);
            if (_eyes[0].text == message) return;
            _eyes[0].color = _eyes[1].color = lost
                ? new Color32(255, 145, 130, 255) : new Color32(255, 216, 126, 255);
            _eyes[0].text = _eyes[1].text = message;
        }

        public void ShowGrid(float started)
        {
            _gridUntil = started + 12f;
            _grid = new GameObject("Lưới kiểm tra", typeof(RectTransform));
            _grid.transform.SetParent(_cover.transform, false);
            float step = Mathf.Min(Screen.width / 20f, Screen.height / 10f);
            for (int eye = -1; eye <= 1; eye += 2)
                for (int i = -5; i <= 5; i++)
                    for (int axis = 0; axis < 2; axis++)
                    {
                        var line = new GameObject("Grid", typeof(RectTransform)).AddComponent<Image>();
                        line.rectTransform.SetParent(_grid.transform, false);
                        line.rectTransform.sizeDelta = axis == 0 ? new Vector2(step * 10, 2) : new Vector2(2, step * 10);
                        line.rectTransform.anchoredPosition = Vector2.right * (eye * Screen.width * .25f)
                            + (axis == 0 ? Vector2.up : Vector2.right) * (i * step);
                        line.color = i == 0 ? Color.cyan : Color.white;
                    }
        }

        public bool GridActive(float now)
        {
            if (!_grid) return false;
            if (now < _gridUntil) return true;
            Object.Destroy(_grid);
            _grid = null;
            return false;
        }

        // Canvas phủ màn hình không đi qua ma trận của hai camera. Giữ cả ảnh và nhãn
        // trong phần màn hình tương ứng, cùng tỉ lệ cho hai mắt khi bù lệch khay.
        public void Layout(bool single, Vector2 left, Vector2 right)
        {
            var screen = new Vector2Int(Screen.width, Screen.height);
            if (single == _single && left == _lastLeftCenter && right == _lastRightCenter &&
                _previewScreen == screen) return;
            if (single != _single)
            {
                _single = single;
                _views[1].gameObject.SetActive(!single);
                _eyes[1].gameObject.SetActive(!single);
            }
            _lastLeftCenter = left;
            _lastRightCenter = right;
            _previewScreen = screen;
            float halfWidth = _single ? .49f : Mathf.Min(.245f,
                Mathf.Min(Mathf.Min(left.x, .5f - left.x), Mathf.Min(right.x - .5f, 1f - right.x)));
            float scale = Mathf.Min(halfWidth * 4f, 1f - 2f * Mathf.Abs(left.y - .5f));
            for (int i = 0; i < (_single ? 1 : 2); i++)
            {
                Vector2 center = i == 0 ? left : right;
                var view = _views[i].rectTransform;
                view.anchorMin = view.anchorMax = center + Vector2.up * (.1f * scale);
                var label = _eyes[i].rectTransform;
                float halfText = _single ? .46f : .215f * scale;
                label.anchorMin = center + new Vector2(-halfText, -.475f * scale);
                label.anchorMax = center + new Vector2(halfText, -.31f * scale);
                if (_imageSize.x <= 0) continue;
                var size = _imageSize;
                view.sizeDelta = size * (scale * Mathf.Min(Screen.width * .49f / size.x, Screen.height * .78f / size.y));
            }
        }
    }
}
#endif
