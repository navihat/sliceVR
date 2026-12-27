using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SliceVR.XR
{
    /// <summary>Mốc cố định trong phòng. Không gắn mốc vào đầu hoặc di chuyển mốc theo tia nhìn.</summary>
    [DisallowMultipleComponent]
    public sealed class JitterTarget : MonoBehaviour
    {
        private GameObject _canvas;
        private Text _label;
        private GazePointer _pointer;
        private VRParkShortcutBridge _shortcuts;
        private bool _restoreShortcuts;
        public bool Ready { get; private set; }

        public IEnumerator Prepare(GazePointer pointer, StereoHeadTracker tracker, bool stationary)
        {
            if (!pointer) yield break;
            _pointer = pointer;
            _shortcuts = GetComponent<VRParkShortcutBridge>();
            _canvas = new GameObject("Jitter reference", typeof(RectTransform), typeof(Canvas));
            var root = (RectTransform)_canvas.transform;
            root.position = transform.position + Vector3.forward * 1.45f;
            root.localScale = Vector3.one * .001f;
            root.sizeDelta = new Vector2(640, 360);
            _canvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

            var panel = Tile(root, "Status", 560, 72, 240, new Color(.025f, .09f, .16f));
            _label = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            _label.rectTransform.SetParent(panel, false);
            _label.rectTransform.sizeDelta = panel.sizeDelta;
            _label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _label.fontSize = 26;
            _label.alignment = TextAnchor.MiddleCenter;
            _label.raycastTarget = false;

            if (!stationary)
            {
                // Mục bắt đầu nằm cao hơn điểm đo để tránh bắt đầu ngay lúc lắp máy.
                Show("Nhìn giữ vào đây để bắt đầu");
                float held = 0;
                var hit = new Plane(root.forward, root.position);
                while (held < pointer.DwellSeconds)
                {
                    yield return null;
                    var ray = pointer.CurrentRay;
                    bool inside = !tracker.IsRecentering && hit.Raycast(ray, out float distance) &&
                        panel.rect.Contains(panel.InverseTransformPoint(ray.GetPoint(distance)));
                    held = inside ? held + Time.unscaledDeltaTime : 0;
                }
            }

            _restoreShortcuts = _shortcuts && _shortcuts.enabled;
            if (_restoreShortcuts) _shortcuts.enabled = false;
            _pointer.MeasuringJitter = true;
            panel.anchoredPosition = new Vector2(0, 95);
            Tile(root, "Contrast", 58, 58, 0, new Color(.025f, .09f, .16f));
            Tile(root, "Horizontal", 42, 6, 0, Color.yellow);
            Tile(root, "Vertical", 6, 42, 0, Color.yellow);
            Ready = true;
        }

        private static RectTransform Tile(Transform root, string title, float width, float height, float y, Color color)
        {
            var image = new GameObject(title, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(root, false);
            image.rectTransform.sizeDelta = new Vector2(width, height);
            image.rectTransform.anchoredPosition = new Vector2(0, y);
            image.color = color;
            image.raycastTarget = false;
            return image.rectTransform;
        }

        public void Show(string message) => _label.text = message;

        public void Finish(bool success)
        {
            Show(success ? "Đã lưu đủ ba lượt đo" : "Đo bị gián đoạn, hãy thử lại");
            RestoreInput();
            Destroy(this, 4f);
        }

        private void RestoreInput()
        {
            if (_pointer) _pointer.MeasuringJitter = false;
            if (_restoreShortcuts && _shortcuts) _shortcuts.enabled = true;
            _restoreShortcuts = false;
        }

        private void OnDestroy()
        {
            RestoreInput();
            if (_canvas) Destroy(_canvas);
        }
    }
}
