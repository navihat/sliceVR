using SliceVR.UI;
using SliceVR.XR;
using UnityEngine;
using UnityEngine.UI;

namespace SliceVR.Sandbox
{
    // Thanh chế độ giữ nguyên hướng khi người dùng quay đầu.
    public sealed class ExhibitControls : MonoBehaviour
    {
        private static readonly Color Normal = new Color32(16, 34, 57, 255);
        private static readonly Color Active = new Color32(0, 126, 98, 255);
        private static readonly Color Focus = new Color32(12, 102, 145, 255);
        private static readonly Color Tab = new Color32(148, 79, 8, 255);
        private readonly GazeTarget[] _targets = new GazeTarget[10];
        private readonly Image[] _images = new Image[10];
        private static readonly int[] PlacementValues = { -10, 80, 120, 190, 10 };
        private RectTransform _placement;
        private int _boxCm;
        private string _roomHint;
        private float _tooCloseUntil;
        private GazePointer _pointer;
        private VRControlsRouter _router;
        private GraphGazePanel _tools;
        private ControlPanelController _lab;
        private GazeCursor _cursor;
        private Text _hint;
        private float _tabStart = -1;
        private float _warningUntil;
        private Quaternion _showDirection;
        private bool _lookedAway;
        public bool Hidden { get; private set; }
        private bool _roomView;
        public bool RoomView
        {
            get => _roomView;
            set
            {
                _roomView = value;
                if (_placement) _placement.gameObject.SetActive(value && !Hidden);
            }
        }
        private StereoHeadTracker _tracker;

        public void Build(GazePointer pointer, VRControlsRouter router, GraphGazePanel tools, ControlPanelController lab)
        {
            _pointer = pointer;
            _tracker = pointer.GetComponent<StereoHeadTracker>();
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

        public void BuildPlacement(int cm, System.Func<int, bool> place)
        {
            if (_placement) return;
            _placement = new GameObject("Khoảng cách hộp", typeof(RectTransform)).GetComponent<RectTransform>();
            _placement.SetParent(transform, false);
            _placement.anchoredPosition = new Vector2(0, -156);
            string[] labels = { "−10 cm", "0,8 m", "1,2 m", "1,9 m", "+10 cm" };
            for (int i = 0; i < PlacementValues.Length; i++)
            {
                int slot = 5 + i;
                int value = PlacementValues[i];
                var image = _images[slot] = new GameObject(labels[i], typeof(RectTransform)).AddComponent<Image>();
                image.rectTransform.SetParent(_placement, false);
                image.rectTransform.sizeDelta = new Vector2(248, 124);
                image.rectTransform.anchoredPosition = new Vector2((i - 2) * 270, 0);
                image.raycastTarget = false;
                var label = Label(image.transform, _hint.font, 42);
                label.rectTransform.sizeDelta = image.rectTransform.sizeDelta;
                label.text = labels[i];
                var target = _targets[slot] = image.gameObject.AddComponent<GazeTarget>();
                target.Bind(_pointer, 1000 + slot);
                target.Select.AddListener(() =>
                {
                    int next = RoomPoseSpace.ClampBoxCm(Mathf.Abs(value) == 10 ? _boxCm + value : value);
                    if (next == _boxCm) return;
                    if (place(next)) ShowPlacement(next);
                    else _tooCloseUntil = Time.unscaledTime + 2f;
                });
            }
            ShowPlacement(cm);
            _placement.gameObject.SetActive(RoomView && !Hidden);
        }

        private void ShowPlacement(int cm)
        {
            _boxCm = cm;
            _tooCloseUntil = 0;
            _roomHint = $"Hộp cách gốc {cm / 100f:F1} m · Nhìn giữ hoặc Tab, cần gạt và Chọn";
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
            if (RoomView && !hide && StereoHeadTracker.TryGetYawCorrection(_pointer.transform.rotation, out var yaw))
            {
                transform.parent.rotation = Quaternion.Inverse(yaw);
                Physics.SyncTransforms();
            }
            Hidden = hide;
            _lookedAway = false;
            _tabStart = -1;
            _tools.gameObject.SetActive(!hide);
            if (_lab) _lab.gameObject.SetActive(!hide);
            for (int i = 0; i < 4; i++) _targets[i].gameObject.SetActive(!hide);
            if (_placement) _placement.gameObject.SetActive(RoomView && !hide);
            _hint.gameObject.SetActive(!hide);
            _cursor.enabled = !hide;
            _targets[4].gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!_pointer || !_pointer.enabled || !_router) return;
            if (_tracker && (_tracker.RoomBlocked || _tracker.IsRecentering))
            {
                _tabStart = -1;
                return;
            }
            if (_pointer.Mode == InteractionMode.ControllerOnly && !HasController)
                SelectMode(InteractionMode.Combined);
            var frame = _router.Current;
            if (_pointer.Mode == InteractionMode.GazeOnly || !frame.TabHeld) _tabStart = -1;
            else if (frame.TabDown) _tabStart = Time.unscaledTime;
            else if (_tabStart >= 0 && Time.unscaledTime - _tabStart >= 1f) SetHidden(!Hidden);

            bool behind = RoomView && Vector3.Dot(_pointer.transform.forward, transform.parent.forward) < .2f;
            if (Hidden || behind)
            {
                var head = _pointer.transform;
                var show = _targets[4].gameObject;
                if (behind || head.forward.y < .20f) _lookedAway = true;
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
                _cursor.enabled = visible || !Hidden;
            }
            else
            {
                if (_targets[4].gameObject.activeSelf) _targets[4].gameObject.SetActive(false);
                _hint.text = Time.unscaledTime < _warningUntil ? "Kết nối tay cầm trước khi chuyển chế độ" :
                    RoomView && Time.unscaledTime < _tooCloseUntil ? "Về gần gốc và đợi 6DoF ổn định để đặt hộp" :
                    RoomView ? _roomHint :
                    _pointer.Mode == InteractionMode.ControllerOnly ? "Tab chọn mục · Gạt cần để di chuyển · Bấm Chọn · Giữ Tab 1 s để ẩn/hiện" :
                    _pointer.Mode == InteractionMode.GazeOnly ? "Nhìn giữ để chọn · Ngẩng lên để hiện lại bảng" :
                    "Nhìn giữ hoặc Tab, gạt cần rồi bấm Chọn · Giữ Tab 1 s để ẩn/hiện";
            }
            for (int i = 0; i < (_placement ? _targets.Length : 5); i++)
                _images[i].color = ReferenceEquals(_pointer.TabTarget, _targets[i]) ? Tab :
                    ReferenceEquals(_pointer.Focus, _targets[i]) ? Focus :
                    i == (int)_pointer.Mode || (i >= 5 && PlacementValues[i - 5] == _boxCm) ? Active : Normal;
        }
    }
}
