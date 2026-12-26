using SliceVR.XR.Draft;
using UnityEngine;

namespace SliceVR.UI
{
    [DefaultExecutionOrder(200)]
    [DisallowMultipleComponent]
    public sealed class GazeCursor : MonoBehaviour
    {
        private IGazePointer _pointer;
        private GazeRing _ring;
        private RectTransform _canvas;

        private void Start()
        {
            _pointer = GetComponent<IGazePointer>();
            if (_pointer == null)
            {
                Debug.LogError("Gắn GazePointer cùng đối tượng với GazeCursor.", this);
                enabled = false;
                return;
            }
            var root = new GameObject("Gaze cursor", typeof(RectTransform), typeof(Canvas));
            _canvas = (RectTransform)root.transform;
            _canvas.SetParent(transform, false);
            _canvas.sizeDelta = new Vector2(140, 140);
            root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            _ring = new GameObject("Gaze", typeof(RectTransform)).AddComponent<GazeRing>();
            _ring.rectTransform.SetParent(_canvas, false);
            _ring.rectTransform.sizeDelta = _canvas.sizeDelta;
            _ring.raycastTarget = false;
        }

        private void LateUpdate()
        {
            bool visible = _pointer is Behaviour source && source && source.isActiveAndEnabled &&
                _pointer.CurrentRay.direction != Vector3.zero;
            _ring.enabled = visible;
            if (!visible) return;
            float distance = _pointer.HitDistance > 0f ? Mathf.Max(0.06f, _pointer.HitDistance - 0.01f) : 1.5f;
            _canvas.position = _pointer.CurrentRay.GetPoint(distance);
            _canvas.localScale = Vector3.one * (distance / 2000f);
            _ring.SetProgress(_pointer.Progress);
        }

        private void OnDisable()
        {
            if (_ring) _ring.enabled = false;
        }

        private void OnDestroy()
        {
            if (_canvas) Destroy(_canvas.gameObject);
        }
    }
}
