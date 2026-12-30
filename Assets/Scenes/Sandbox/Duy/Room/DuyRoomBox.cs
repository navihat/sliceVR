using SliceVR.XR;
using UnityEngine;

namespace SliceVR.Sandbox
{
    internal sealed class DuyRoomBox
    {
        private readonly GraphBoxManipulator _box;
        private readonly Transform _graph;
        private readonly RoomPoseSpace.Orbit _orbit = new RoomPoseSpace.Orbit();

        public Vector3 Origin { get; private set; }
        public float Degrees => _orbit.Degrees;
        public RoomPoseSpace.Sides Viewed => _orbit.Viewed;

        public DuyRoomBox(GraphBoxManipulator box, Transform graph)
        {
            _box = box;
            _graph = graph;
            Origin = box.transform.position;
            // Hai vạch cùng X ở hai độ sâu khác nhau. Khi dịch ngang sẽ thấy thị sai
            // kể cả lúc người xem quay điện thoại để giữ tâm hộp trong tầm nhìn.
            var half = box.GetComponent<GraphBoxWireframe>().BoxSize * .5f;
            var axis = _graph.GetComponentInChildren<LineRenderer>();
            if (axis && axis.sharedMaterial)
            {
                AddDepthMark("Front mark", new Vector3(0, half.y, -half.z), new Color32(255, 174, 56, 255), axis.sharedMaterial);
                AddDepthMark("Back mark", new Vector3(0, half.y, half.z), new Color32(100, 240, 255, 255), axis.sharedMaterial);
            }
        }

        private Vector3 Position(int cm) => new Vector3(Origin.x, Origin.y, cm / 100f);

        // Không đặt hộp ngay tại mắt khi người xem đã rời điểm bắt đầu.
        internal static bool ClearOfEyes(Vector3 target, Vector3 left, Vector3 right) =>
            Vector3.Distance(left, target) >= .7f && Vector3.Distance(right, target) >= .7f;

        public bool CanPlace(int cm, Camera left, Camera right) =>
            ClearOfEyes(Position(cm), left.transform.position, right.transform.position);

        public void Place(int cm)
        {
            Origin = Position(cm);
            _box.transform.position = Origin;
            Refresh();
        }

        public void Refresh()
        {
            _box.RefreshPlacement();
            _orbit.Reset();
        }

        public bool Observe(Transform rig, bool live)
        {
            if (!live || !_box.gameObject.activeInHierarchy)
            {
                _orbit.Reset();
                return false;
            }
            var previous = Viewed;
            _orbit.Observe(rig.position - _graph.position, rig.forward);
            return Viewed != previous;
        }

        private void AddDepthMark(string label, Vector3 position, Color color, Material material)
        {
            var mark = new GameObject(label).AddComponent<LineRenderer>();
            mark.transform.SetParent(_box.transform, false);
            mark.transform.localPosition = position;
            mark.sharedMaterial = material;
            mark.useWorldSpace = false;
            mark.startColor = mark.endColor = color;
            mark.startWidth = mark.endWidth = .014f;
            mark.positionCount = 2;
            mark.SetPosition(0, Vector3.down * .025f);
            mark.SetPosition(1, Vector3.up * .025f);
        }
    }
}
