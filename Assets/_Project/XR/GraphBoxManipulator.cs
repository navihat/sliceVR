using SliceVR.Core;
using UnityEngine;

namespace SliceVR.XR
{
    [DisallowMultipleComponent]
    public sealed class GraphBoxManipulator : MonoBehaviour, IModelYaw
    {
        [SerializeField] private Transform _targetRoot;
        [SerializeField] private Transform _eye;
        [SerializeField] private Transform _otherEye;
        [SerializeField, Range(1, 90)] private float _stepDegrees = 45f;
        [SerializeField, Range(.1f, 1f)] private float _minScale = .65f;
        [SerializeField, Min(1f)] private float _maxScale = 1.35f;

        private GraphBoxWireframe _frame;
        private Quaternion _initialRotation;
        private Vector3 _initialScale;
        private float _scale = 1f;
        private float _requestedScale = 1f;
        private float _highlightUntil;
        private bool _highlighted;
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public float ScaleFactor => _scale;
        public event System.Action<float> YawChanged;

        private void Awake()
        {
            if (!_targetRoot) _targetRoot = transform;
            if (!_eye && Camera.main) _eye = Camera.main.transform;
            _frame = _targetRoot.GetComponent<GraphBoxWireframe>();
            if (_targetRoot.GetComponentInChildren<Camera>(true) ||
                (_eye && _eye.IsChildOf(_targetRoot)) || (_otherEye && _otherEye.IsChildOf(_targetRoot)))
            {
                Debug.LogError("Gốc hộp đồ thị không được chứa camera hoặc Rig.", this);
                _targetRoot = null;
                enabled = false;
                return;
            }
            _initialRotation = _targetRoot.localRotation;
            _initialScale = _targetRoot.localScale;
            Apply(false);
        }

        public void BindEyes(Transform left, Transform right)
        {
            _eye = left;
            _otherEye = right;
            Apply(false);
        }

        public void RotateStep(int yawSteps, int pitchSteps) =>
            RotateContinuous(yawSteps * _stepDegrees, pitchSteps * _stepDegrees);

        public void SetModelRotationYaw(float yawDegrees)
        {
            float delta = Mathf.DeltaAngle(Yaw, yawDegrees);
            if (delta != 0f) RotateContinuous(delta, 0f);
        }

        public void RotateContinuous(float yawDeltaDeg, float pitchDeltaDeg)
        {
            if (!float.IsFinite(yawDeltaDeg) || !float.IsFinite(pitchDeltaDeg)) return;
            float previous = Yaw;
            Yaw = GraphBoxManipulatorMath.Yaw(Yaw + yawDeltaDeg);
            Pitch = GraphBoxManipulatorMath.Pitch(Pitch + pitchDeltaDeg);
            Apply(true);
            if (Yaw != previous) YawChanged?.Invoke(Yaw);
        }

        public void AdjustScale(float delta)
        {
            if (!_eye || !_frame || !float.IsFinite(delta)) return;
            _requestedScale = Mathf.Clamp(_scale + delta, _minScale, _maxScale);
            _scale = _requestedScale;
            Apply(true);
        }

        // Khi thay đổi vị trí đặt, tính lại khoảng hở cho cả hai mắt tại vị trí mới.
        public void RefreshPlacement()
        {
            _scale = _requestedScale;
            Apply(false);
        }

        public void ResetTransform()
        {
            Yaw = Pitch = 0;
            _scale = _requestedScale = 1f;
            Apply(true);
            YawChanged?.Invoke(Yaw);
        }

        // Nút UnityEvent một đối số, kể cả nút Run nhận số giây sau ngưỡng.
        public void StepYaw(int steps) => RotateStep(steps, 0);
        public void StepPitch(int steps) => RotateStep(0, steps);
        public void RunLeft(float seconds) => RotateContinuous(-45f * seconds, 0f);
        public void RunRight(float seconds) => RotateContinuous(45f * seconds, 0f);
        public void RunUp(float seconds) => RotateContinuous(0f, -45f * seconds);
        public void RunDown(float seconds) => RotateContinuous(0f, 45f * seconds);

        private void Apply(bool highlight)
        {
            if (!_targetRoot) return;
            var rotation = Quaternion.Euler(Pitch, Yaw, 0) * _initialRotation;
            if (_frame && _eye)
            {
                var half = Vector3.Scale(_frame.BoxSize, _initialScale) * .5f;
                // Bốn cặp đỉnh đối xứng, tính cả scale không đều của các cấp cha.
                float radiusSquared = 0f;
                var parent = _targetRoot.parent;
                for (int i = 0; i < 4; i++)
                {
                    var v = rotation * new Vector3(half.x, (i & 1) == 0 ? half.y : -half.y,
                        (i & 2) == 0 ? half.z : -half.z);
                    if (parent) v = parent.TransformVector(v);
                    radiusSquared = Mathf.Max(radiusSquared, v.sqrMagnitude);
                }
                var center = _targetRoot.position;
                float distance = Vector3.Distance(_eye.position, center);
                if (_otherEye) distance = Mathf.Min(distance, Vector3.Distance(_otherEye.position, center));
                _scale = GraphBoxManipulatorMath.SafeScale(_scale, _minScale, _maxScale,
                    Mathf.Sqrt(radiusSquared), distance);
            }
            _targetRoot.localRotation = rotation;
            _targetRoot.localScale = _initialScale * _scale;
            if (!highlight || !_frame) return;
            if (!_highlighted) _frame.SetHighlightState(true);
            _highlighted = true;
            _highlightUntil = Time.unscaledTime + .2f;
        }

        private void Update()
        {
            if (_highlighted && Time.unscaledTime >= _highlightUntil) ClearHighlight();
        }

        private void OnDisable() => ClearHighlight();

        private void ClearHighlight()
        {
            if (_highlighted && _frame) _frame.SetHighlightState(false);
            _highlighted = false;
        }
    }
}
