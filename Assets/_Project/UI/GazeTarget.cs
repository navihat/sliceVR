using SliceVR.XR.Draft;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SliceVR.UI
{
    /// <summary>Gắn vào nút trên Canvas world-space hoặc vật có Collider. Không cần EventSystem.</summary>
    [DisallowMultipleComponent]
    public sealed class GazeTarget : MonoBehaviour, IGazeTarget
    {
        [SerializeField] private MonoBehaviour _pointer;
        [SerializeField] private GazeMode _mode;
        [SerializeField] private int _tabOrder;
        [SerializeField] private UnityEvent _onEnter = new UnityEvent();
        [SerializeField] private UnityEvent _onExit = new UnityEvent();
        [SerializeField] private UnityEvent<float> _onProgress = new UnityEvent<float>();
        [SerializeField] private UnityEvent<bool> _onTab = new UnityEvent<bool>();
        [SerializeField] private UnityEvent _onSelect = new UnityEvent();
        [SerializeField] private UnityEvent<float> _onRun = new UnityEvent<float>();

        private RectTransform _rect;
        private Collider _collider;
        private Button _button;
        private IGazePointer _bound;

        public bool IsAvailable => this && isActiveAndEnabled &&
            (!_button || (_button.isActiveAndEnabled && _button.IsInteractable())) &&
            (_rect || (_collider && _collider.enabled));
        public GazeMode Mode { get => _mode; set => _mode = value; }
        public int TabOrder => _tabOrder;
        public UnityEvent Select => _onSelect;
        public UnityEvent<float> Run => _onRun;

        private void Awake()
        {
            _rect = transform as RectTransform;
            _collider = GetComponent<Collider>();
            _button = GetComponent<Button>();
        }

        public void Bind(IGazePointer pointer, int tabOrder)
        {
            Unbind();
            _pointer = pointer as MonoBehaviour;
            _tabOrder = tabOrder;
            if (isActiveAndEnabled) Connect();
        }

        private void OnEnable() => Connect();
        private void OnDisable() => Unbind();

        private void Connect()
        {
            if (!_pointer) return;
            if (_pointer is not IGazePointer pointer)
            {
                Debug.LogError("Cần gán GazePointer trên Rig vào ô Pointer.", this);
                return;
            }
            _bound = pointer;
            pointer.Register(this);
        }

        private void Unbind()
        {
            if (_pointer) _bound?.Unregister(this);
            _bound = null;
        }

        public bool TryHit(Ray ray, float maxDistance, out float distance)
        {
            distance = 0f;
            if (_rect)
            {
                var plane = new Plane(_rect.forward, _rect.position);
                if (!plane.Raycast(ray, out distance) || distance > maxDistance) return false;
                return _rect.rect.Contains(_rect.InverseTransformPoint(ray.GetPoint(distance)));
            }
            if (!_collider || !_collider.Raycast(ray, out var hit, maxDistance)) return false;
            distance = hit.distance;
            return true;
        }

        public void OnGazeEnter() => _onEnter.Invoke();
        public void OnGazeExit() => _onExit.Invoke();
        public void OnGazeProgress(float progress) => _onProgress.Invoke(progress);
        public void OnGazeStay(float seconds) => _onRun.Invoke(seconds);
        public void OnTabFocus(bool focused) => _onTab.Invoke(focused);
        public void OnGazeSelect()
        {
            if (_button) _button.onClick.Invoke();
            _onSelect.Invoke();
        }
    }
}
