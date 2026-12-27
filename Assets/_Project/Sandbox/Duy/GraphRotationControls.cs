using SliceVR.Core;
using UnityEngine;
using VRControls;

namespace SliceVR.Sandbox
{
    [DefaultExecutionOrder(220)]
    [DisallowMultipleComponent]
    public sealed class GraphRotationControls : MonoBehaviour
    {
        private readonly GraphRotation _rotation = new GraphRotation();
        private Quaternion _initial;
        private GraphGazePanel _panel;
        private IVRControlsSource _router;
        private IGazePointer _pointer;

        public void Bind(GraphGazePanel panel, IGazePointer pointer, IVRControlsSource router)
        {
            _initial = transform.localRotation;
            _panel = panel;
            _pointer = pointer;
            _router = router;
            for (int i = 0; i < 5; i++)
            {
                var direction = (GraphRotation.Target)(i + 1);
                var target = _panel.TargetAt(i);
                target.Select.AddListener(() => _rotation.Select(direction, _router.ActiveProfile));
                target.Run.AddListener(seconds => _rotation.Run(direction, _router.ActiveProfile, seconds));
            }
            _panel.SetRotationMode(_router.ActiveProfile.rotationMode == RotationMode.Smooth);
        }

        private void Update()
        {
            if (_panel && _router != null) _panel.SetRotationMode(_router.ActiveProfile.rotationMode == RotationMode.Smooth);
        }

        private void LateUpdate()
        {
            if (_router == null || !_panel) return;
            var input = _router.Current;
            _panel.ShowFocus(_pointer, input.SelectHeld);
            if (_router.SettingsModalOpen || Time.timeScale == 0) return;
            if (!input.TabDown && !input.SelectDown && _pointer.TabTarget == null)
                _rotation.Stick(input, _router.ActiveProfile, Time.deltaTime);
            transform.localRotation = _rotation.Offset * _initial;
        }

        private void OnEnable()
        {
            if (_panel) _panel.gameObject.SetActive(true);
        }

        private void OnDisable()
        {
            if (_panel) _panel.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_panel) Destroy(_panel.gameObject);
        }
    }
}
