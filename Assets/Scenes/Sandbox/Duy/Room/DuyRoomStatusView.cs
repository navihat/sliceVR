using SliceVR.XR;
using UnityEngine;
using UnityEngine.UI;

namespace SliceVR.Sandbox
{
    internal sealed class DuyRoomStatusView
    {
        private readonly Transform _rig;
        private readonly Transform _graph;
        private readonly Camera _roomLeft, _roomRight;
        private readonly Text[] _roomStatus;
        private float _nextStatus;
        private bool _moved, _visitedBack;
        private int _directions;
        private string _viewProgress = "Đã xem 0/4";

        public DuyRoomStatusView(Transform rig, Transform graph, Camera left, Camera right)
        {
            _rig = rig;
            _graph = graph;
            _roomLeft = left;
            _roomRight = right;
            var overlay = new GameObject("Room mode", typeof(RectTransform), typeof(Canvas));
            overlay.transform.SetParent(rig, false);
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31980;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _roomStatus = new Text[2];
            for (int i = 0; i < 2; i++)
            {
                var text = _roomStatus[i] = new GameObject("Tracking", typeof(RectTransform)).AddComponent<Text>();
                text.rectTransform.SetParent(overlay.transform, false);
                text.rectTransform.anchorMin = new Vector2(.5f * i + .05f, .865f);
                text.rectTransform.anchorMax = new Vector2(.5f * i + .45f, .98f);
                text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
                text.font = font;
                text.fontStyle = FontStyle.Bold;
                text.alignment = TextAnchor.MiddleCenter;
                text.resizeTextForBestFit = true;
                text.resizeTextMaxSize = 38;
                text.raycastTarget = false;
                text.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
            }
        }

        public void Refresh() => _nextStatus = 0;

        public void Reset()
        {
            _moved = _visitedBack = false;
            _directions = 0;
            Refresh();
        }

        public void SetViewed(RoomPoseSpace.Sides viewed) => _viewProgress = FormatProgress(viewed);

        internal static string FormatProgress(RoomPoseSpace.Sides viewed)
        {
            int count = 0;
            string names = "";
            void Include(RoomPoseSpace.Sides flag, string label)
            {
                if ((viewed & flag) == 0) return;
                count++;
                names += " · " + label;
            }
            Include(RoomPoseSpace.Sides.Front, "Trước");
            Include(RoomPoseSpace.Sides.Right, "Phải");
            Include(RoomPoseSpace.Sides.Back, "Sau");
            Include(RoomPoseSpace.Sides.Left, "Trái");
            return $"Đã xem {count}/4{names}";
        }

        // Dùng vị trí thật của Rig và hộp sau khi cập nhật, không dùng số đo thô từ camera.
        public void Show(StereoHeadTracker tracker, bool single, DuyRoomBox box)
        {
            if (Time.unscaledTime < _nextStatus) return;
            _nextStatus = Time.unscaledTime + .2f;
            _roomStatus[0].rectTransform.anchorMax = new Vector2(single ? .95f : .45f, .98f);
            _roomStatus[1].enabled = !single;
            bool live = tracker.RoomEnabled && !tracker.RoomBlocked;
            string quality = tracker.RoomQuality switch
            {
                RoomSession.Signal.FewPoints => "Ít chi tiết",
                RoomSession.Signal.SlowFrames => "Ảnh chậm",
                RoomSession.Signal.FastTurn => "Quay chậm lại",
                _ => "Ổn định"
            };
            var offset = _rig.position - _graph.position;
            Vector3 cm = _rig.localPosition * 100f;
            int angle = Mathf.RoundToInt(Mathf.Abs(box.Degrees));
            string logging = tracker.RoomRecording ? "Đang ghi" : "Không ghi";
            bool rear = offset.z > 0 && Mathf.Abs(offset.x) < Mathf.Abs(offset.z);
            string side = Mathf.Abs(offset.x) > Mathf.Abs(offset.z)
                ? (offset.x > 0 ? "Phải" : "Trái") : (offset.z > 0 ? "Sau" : "Trước");
            string message = !tracker.RoomEnabled ? "3DoF   ·   Chỉ xoay, không theo dõi vị trí"
                : !live ? "6DoF   ·   Nhả nút và đưa cần về giữa"
                : $"6DoF · {quality} · {offset.magnitude:F2} m · {side} · Vòng {angle}°\n{_viewProgress}\n{logging} · Ngang {cm.x:+0;-0;0} · Cao {cm.y:+0;-0;0} · Tiến {cm.z:+0;-0;0} cm";
            foreach (var text in _roomStatus)
            {
                text.color = live && tracker.RoomQuality == RoomSession.Signal.Stable
                    ? new Color32(102, 255, 205, 255) : new Color32(255, 195, 90, 255);
                text.text = message;
            }
            if (!live) return;
            // Ghi một lần mỗi chiều để phân biệt tịnh tiến với quay máy về tâm.
            // Không ghi chuỗi vị trí, chỉ kiểm tra khi vượt ngưỡng.
            for (int axis = 0; axis < 3; axis++)
            {
                int bit = 1 << (2 * axis + (cm[axis] < 0 ? 1 : 0));
                if (Mathf.Abs(cm[axis]) < 15 || (_directions & bit) != 0) continue;
                _directions |= bit;
                var left = _roomLeft.WorldToViewportPoint(_graph.position);
                var right = single ? left : _roomRight.WorldToViewportPoint(_graph.position);
                var center = (left + right) * .5f;
                float yaw = Vector3.SignedAngle(Vector3.forward,
                    Vector3.ProjectOnPlane(_rig.forward, Vector3.up), Vector3.up);
                bool fixedBox = Vector3.Distance(_graph.position, box.Origin) < .001f;
                char direction = "XYZ"[axis];
                Debug.Log($"[Room] {direction}{(cm[axis] > 0 ? "+" : "-")}15 cm · yaw={yaw:F0}° · tâm ảnh=({center.x:F2}, {center.y:F2}) · sâu={center.z:F2} m · hộp cố định={fixedBox}");
            }
            if (!_moved && _rig.localPosition.magnitude > .15f)
            {
                _moved = true;
                Debug.Log("[Room] Rig đã dịch chuyển trên 15 cm.");
            }
            if (!_visitedBack && rear && Vector3.Dot(_rig.forward, -offset.normalized) > .8f)
            {
                _visitedBack = true;
                Debug.Log("[Room] Đã nhìn về hộp từ phía sau.");
            }
        }
    }
}
