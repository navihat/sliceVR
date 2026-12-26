using SliceVR.Core;
using SliceVR.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SliceVR.Sandbox
{
    /// <summary>Bảng cố định trong không gian. Tia nhìn đi từ tâm Rig, không lệch theo mắt trái.</summary>
    public sealed class GraphGazePanel : MonoBehaviour
    {
        private static readonly Color Normal = new Color32(16, 34, 57, 255);
        private static readonly Color Highlight = new Color32(12, 102, 145, 255);
        private static readonly Color Active = new Color32(0, 126, 98, 255);
        private static readonly Color Selected = new Color32(148, 79, 8, 255);
        private const int CalibrationIndex = 12;
        private readonly Image[] _buttons = new Image[CalibrationIndex + 1];
        private readonly GazeTarget[] _targets = new GazeTarget[CalibrationIndex + 1];
        private readonly Text[] _tools = new Text[6];
        public GazeTarget Calibration => _targets[CalibrationIndex];
        public GazeTarget Rescue { get; private set; }
        private Image _rescueButton;
        private Text _centerHint;
        private Quaternion _rescueAnchor;
        private Text _status;
        private Image _tabMarker;


        public void Build(Vector3 origin, IGazePointer pointer, bool withLab = false)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var root = (RectTransform)transform;
            root.sizeDelta = new Vector2(1000, 170);
            root.position = origin + new Vector3(0, 0.96f, 1.8f);
            root.localScale = Vector3.one * 0.001f;
            if (withLab)
            {
                root.position = origin + new Vector3(0, -1.28f, 1.65f);
                root.rotation = Quaternion.Euler(38, 0, 0);
            }

            var hint = Add<Text>("Controls", root, new Vector2(1420, 68));
            hint.rectTransform.anchoredPosition = new Vector2(0, withLab ? -200 : 335);
            hint.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hint.fontSize = 40;
            hint.alignment = TextAnchor.MiddleCenter;
            hint.text = $"Tab chuyển mục    ·    Chọn xác nhận    ·    Nhìn giữ {pointer.DwellSeconds:0.##} s";
            _status = Add<Text>("Status", root, new Vector2(1420, 70));
            _status.rectTransform.anchoredPosition = new Vector2(0, withLab ? -130 : 274);
            _status.font = hint.font;
            _status.fontSize = 44;
            _status.fontStyle = FontStyle.Bold;
            _status.color = new Color32(132, 247, 226, 255);
            _status.alignment = TextAnchor.MiddleCenter;

            for (int i = 0; i < 5; i++)
            {
                var target = (GraphRotation.Target)(i + 1);
                var button = Add<Image>(target.ToString(), root, new Vector2(176, 156));
                button.rectTransform.anchoredPosition = new Vector2((i - 2) * 198, 0);
                button.color = Normal;
                _buttons[i] = button;
                if (target == GraphRotation.Target.Reset)
                {
                    var label = Add<Text>("Reset", button.rectTransform, button.rectTransform.sizeDelta);
                    label.font = hint.font;
                    label.fontSize = 50;
                    label.fontStyle = FontStyle.Bold;
                    label.alignment = TextAnchor.MiddleCenter;
                    label.text = "Gốc";
                }
                else
                {
                    float angle = target switch
                    {
                        GraphRotation.Target.Up => 90,
                        GraphRotation.Target.Left => 180,
                        GraphRotation.Target.Down => -90,
                        _ => 0
                    };
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        var bar = Add<Image>("Arrow", button.rectTransform, new Vector2(58, 14));
                        bar.rectTransform.anchoredPosition = Quaternion.Euler(0, 0, angle) * new Vector3(0, 17 * sign);
                        bar.rectTransform.localRotation = Quaternion.Euler(0, 0, angle - 45 * sign);
                    }
                }
            }
            string[] names = { "Trial", "Record", "Stereo", "Filter", "Recenter", "Calibration" };
            for (int i = 0; i < names.Length; i++)
            {
                var button = Add<Image>(names[i], root, new Vector2(276, 132));
                button.rectTransform.anchoredPosition = new Vector2((i - 2.5f) * 296, 165);
                button.color = Normal;
                // Giữ nguyên thứ tự Tab của hai nút thu phóng (10 và 11).
                _buttons[i == 5 ? CalibrationIndex : 5 + i] = button;
                var label = Add<Text>("Label", button.rectTransform, button.rectTransform.sizeDelta);
                label.font = hint.font;
                label.fontSize = 43;
                label.fontStyle = FontStyle.Bold;
                label.alignment = TextAnchor.MiddleCenter;
                _tools[i] = label;
            }
            _tools[4].text = "Căn IMU";
            _tools[5].text = "Hiệu chỉnh";
            for (int i = 0; i < 2; i++)
            {
                var button = Add<Image>(i == 0 ? "Zoom out" : "Zoom in", root, new Vector2(176, 156));
                button.rectTransform.anchoredPosition = new Vector2(i == 0 ? -594 : 594, 0);
                button.color = Normal;
                var label = Add<Text>("Label", button.rectTransform, button.rectTransform.sizeDelta);
                label.font = hint.font;
                label.fontSize = 72;
                label.alignment = TextAnchor.MiddleCenter;
                label.text = i == 0 ? "−" : "+";
                _buttons[10 + i] = button;
            }
            for (int i = 0; i < _buttons.Length; i++)
            {
                _targets[i] = _buttons[i].gameObject.AddComponent<GazeTarget>();
                // Các nút của bảng lab bắt đầu tại 0. Giữ thứ tự phím tắt cũ của Duy.
                _targets[i].Bind(pointer, withLab ? i - _buttons.Length : i);
            }
            _tabMarker = Add<Image>("Tab", root, new Vector2(176, 12));
            _tabMarker.color = new Color32(255, 199, 80, 255);
            _tabMarker.enabled = false;

            _rescueButton = Add<Image>("Recenter away from graph", root, new Vector2(520, 135));
            _rescueButton.color = Normal;
            _centerHint = Add<Text>("Label", _rescueButton.rectTransform, _rescueButton.rectTransform.sizeDelta);
            _centerHint.font = hint.font;
            _centerHint.fontSize = 36;
            _centerHint.alignment = TextAnchor.MiddleCenter;
            Rescue = _rescueButton.gameObject.AddComponent<GazeTarget>();
            Rescue.Bind(pointer, -100);
            _rescueButton.gameObject.SetActive(false);
        }

        public void ShowCenterHint(Transform head, bool available, string message, IGazePointer pointer)
        {
            bool counting = message != null;
            bool visible = counting || (available && head.forward.z < .57f);
            var button = _rescueButton.gameObject;
            if (!visible)
            {
                if (button.activeSelf) button.SetActive(false);
                return;
            }
            // Lúc lạc hướng, đặt nút cách tâm 11 độ rồi để yên cho người dùng nhìn tới.
            if (!button.activeSelf || Quaternion.Angle(_rescueAnchor, head.rotation) > 24f)
                _rescueAnchor = head.rotation;
            var facing = counting ? head.rotation : _rescueAnchor * Quaternion.Euler(11f, 0, 0);
            button.transform.SetPositionAndRotation(head.position + facing * Vector3.forward * 1.55f, facing);
            Rescue.enabled = !counting;
            if (!button.activeSelf) button.SetActive(true);
            _rescueButton.color = counting || ReferenceEquals(pointer.Focus, Rescue) ? Highlight : Normal;
            _centerHint.text = message ?? "Nhìn giữ để căn IMU";
        }

        private static T Add<T>(string name, RectTransform parent, Vector2 size) where T : Graphic
        {
            var item = new GameObject(name, typeof(RectTransform)).AddComponent<T>();
            item.rectTransform.SetParent(parent, false);
            item.rectTransform.sizeDelta = size;
            item.raycastTarget = false;
            return item;
        }

        public GazeTarget TargetAt(int index) => _targets[index];

        public void SetRotationMode(bool smooth)
        {
            for (int i = 0; i < 5; i++)
                _targets[i].Mode = smooth && i != 2 ? GazeMode.Run : GazeMode.Select;
        }

        public void ShowTools(string trial, string record, string stereo, string filter, string status)
        {
            _tools[0].text = trial;
            _tools[1].text = record;
            _tools[2].text = stereo;
            _tools[3].text = filter;
            _status.text = status;
        }

        public void ShowFocus(IGazePointer pointer, bool selecting)
        {
            bool tabVisible = false;
            for (int i = 0; i < _buttons.Length; i++)
            {
                var button = _buttons[i];
                IGazeTarget target = _targets[i];
                if (!target.IsAvailable)
                    button.color = new Color32(45, 50, 62, 255);
                else if (pointer.TabTarget == target)
                {
                    var rect = button.rectTransform;
                    tabVisible = true;
                    _tabMarker.rectTransform.sizeDelta = new Vector2(rect.sizeDelta.x, 12);
                    _tabMarker.rectTransform.anchoredPosition = rect.anchoredPosition +
                        Vector2.down * (rect.sizeDelta.y / 2f - 6);
                    button.color = selecting ? Active : Selected;
                }
                else
                    button.color = pointer.Focus != target ? Normal : pointer.Progress >= 1f ? Active : Highlight;
            }
            _tabMarker.enabled = tabVisible;
        }
    }
}
