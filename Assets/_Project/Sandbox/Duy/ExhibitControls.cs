using SliceVR.UI;
using SliceVR.XR;
using UnityEngine;
using UnityEngine.UI;
using VRControls;

namespace SliceVR.Sandbox
{
    // Thanh chế độ giữ nguyên hướng khi người dùng quay đầu.
    public sealed class ExhibitControls : MonoBehaviour
    {
        private static readonly Color Normal = new Color32(16, 34, 57, 255);
        private static readonly Color Active = new Color32(0, 126, 98, 255);
        private static readonly Color Focus = new Color32(12, 102, 145, 255);
        private static readonly Color Tab = new Color32(148, 79, 8, 255);
        private readonly GazeTarget[] _targets = new GazeTarget[5];
        private readonly Image[] _images = new Image[5];
        private GazePointer _pointer;
        private VRControlsRouter _router;
        private GraphGazePanel _tools;
        private ControlPanelController _lab;
        private GazeCursor _cursor;
        private Text _hint;
        private Text _distance;
        private Transform _box;
        private StereoHeadTracker _tracker;
        private float _nextReading;
        private int _lastCm = -1;
        private float _tabStart = -1;
        private float _warningUntil;
        private Quaternion _showDirection;
        private bool _lookedAway;
        public bool Hidden { get; private set; }

        public void Build(GazePointer pointer, VRControlsRouter router, GraphGazePanel tools, ControlPanelController lab)
        {
            _pointer = pointer;
            _router = router;
            _tools = tools;
            _lab = lab;
            _cursor = pointer.GetComponent<GazeCursor>();
            var root = (RectTransform)transform;
            gameObject.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            root.sizeDelta = new Vector2(1380, 220);
            root.localScale = Vector3.one * .001f;
            root.rotation = Quaternion.Euler(lab ? -32 : 25, 0, 0);
            root.position = pointer.transform.position + root.forward * 1.95f;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            string[] labels = { "Kết hợp", "Tay cầm", "Ánh nhìn", "Ẩn bảng", "Hiện bảng" };
            for (int i = 0; i < labels.Length; i++)
            {
                var image = new GameObject(labels[i], typeof(RectTransform)).AddComponent<Image>();
                _images[i] = image;
                image.rectTransform.SetParent(root, false);
                image.rectTransform.sizeDelta = new Vector2(320, 124);
                image.rectTransform.anchoredPosition = new Vector2((i - 1.5f) * 340, 0);
                image.raycastTarget = false;
                var text = Label(image.transform, font, 43);
                text.text = labels[i];
                var target = _targets[i] = image.gameObject.AddComponent<GazeTarget>();
                target.Bind(pointer, 1000 + i);
                int slot = i;
                if (slot < 3) target.Select.AddListener(() => SelectMode((InteractionMode)slot));
                else target.Select.AddListener(() => SetHidden(slot == 3));
            }
            _hint = Label(root, font, 32);
            _hint.rectTransform.sizeDelta = new Vector2(1460, 60);
            _hint.rectTransform.anchoredPosition = new Vector2(0, 103);
            _targets[4].gameObject.SetActive(false);
        }

        private static Text Label(Transform parent, Font font, int size)
        {
            var text = new GameObject("Label", typeof(RectTransform)).AddComponent<Text>();
            text.rectTransform.SetParent(parent, false);
            text.rectTransform.sizeDelta = new Vector2(310, 120);
            text.font = font;
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }

        public bool HasController => _router.Adapter.IsControllerConnected || Application.isEditor;

        public void ShowBoxDistance(Transform box)
        {
            _box = box;
            _tracker = _pointer.GetComponent<StereoHeadTracker>();
            _distance = Label(_hint.transform, _hint.font, 38);
            _distance.rectTransform.sizeDelta = new Vector2(900, 54);
            _distance.rectTransform.anchoredPosition = new Vector2(0, 63);
            _distance.color = new Color32(132, 247, 226, 255);
        }

        private void UpdateDistance()
        {
            if (!_box || _tracker.RoomBlocked || Time.unscaledTime < _nextReading) return;
            _nextReading = Time.unscaledTime + .25f;
            int cm = Mathf.RoundToInt(100 * Vector3.Distance(_pointer.transform.position, _box.position));
            if (cm == _lastCm) return;
            _lastCm = cm;
            _distance.text = $"Cách tâm hộp {cm} cm";
#if SLICEVR_ROOM
            Debug.Log($"[Room] Box distance {cm} cm");
#endif
        }

        public void SelectMode(InteractionMode mode)
        {
            if (mode == InteractionMode.ControllerOnly && !HasController)
            {
                _warningUntil = Time.unscaledTime + 3f;
                return;
            }
            _tabStart = -1;
            _warningUntil = 0;
            _pointer.Mode = mode;
        }

        public void SetHidden(bool hide)
        {
            Hidden = hide;
            _lookedAway = false;
            _tabStart = -1;
            _tools.gameObject.SetActive(!hide);
            if (_lab) _lab.gameObject.SetActive(!hide);
            for (int i = 0; i < 4; i++) _targets[i].gameObject.SetActive(!hide);
            _hint.gameObject.SetActive(!hide);
            _cursor.enabled = !hide;
            _targets[4].gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!_pointer || !_pointer.enabled || !_router) return;
            UpdateDistance();
            if (_pointer.Mode == InteractionMode.ControllerOnly && !HasController)
                SelectMode(InteractionMode.Combined);
            var frame = _router.Current;
            if (_pointer.Mode == InteractionMode.GazeOnly || !frame.TabHeld) _tabStart = -1;
            else if (frame.TabDown) _tabStart = Time.unscaledTime;
            else if (_tabStart >= 0 && Time.unscaledTime - _tabStart >= 1f) SetHidden(!Hidden);

            if (Hidden)
            {
                var head = _pointer.transform;
                var show = _targets[4].gameObject;
                if (head.forward.y < .20f) _lookedAway = true;
                bool visible = (_lookedAway && head.forward.y > .28f) ||
                    (_pointer.Mode != InteractionMode.GazeOnly && (frame.TabDown || _pointer.TabTarget != null));
                if (visible)
                {
                    var yaw = Quaternion.Euler(0, head.eulerAngles.y, 0);
                    if (!show.activeSelf || Quaternion.Angle(_showDirection, yaw) > 18f) _showDirection = yaw;
                    var rotation = _showDirection * Quaternion.Euler(-29, 0, 0);
                    show.transform.SetPositionAndRotation(head.position + rotation * Vector3.forward * 1.8f, rotation);
                }
                if (show.activeSelf != visible) show.SetActive(visible);
                _cursor.enabled = visible;
            }
            else
            {
                _hint.text = Time.unscaledTime < _warningUntil ? "Kết nối tay cầm trước khi chuyển chế độ" :
                    _pointer.Mode == InteractionMode.ControllerOnly ? "Tab chuyển mục · Chọn xác nhận · Giữ Tab 1 s để ẩn hoặc hiện bảng" :
                    _pointer.Mode == InteractionMode.GazeOnly ? "Nhìn giữ để chọn · Ngẩng lên để hiện lại bảng" :
                    "Nhìn giữ hoặc Tab và Chọn · Ngẩng lên hoặc giữ Tab 1 s để hiện lại bảng";
            }
            for (int i = 0; i < _targets.Length; i++)
                _images[i].color = ReferenceEquals(_pointer.TabTarget, _targets[i]) ? Tab :
                    ReferenceEquals(_pointer.Focus, _targets[i]) ? Focus :
                    i == (int)_pointer.Mode ? Active : Normal;
        }
    }
}
