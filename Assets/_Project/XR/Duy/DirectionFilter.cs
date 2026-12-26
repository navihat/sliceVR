using UnityEngine;

namespace SliceVR.XR
{
    // One Euro on the unit gaze vector. Doesn't modify the Rig or the measured sensor pose.
    public sealed class DirectionFilter
    {
        private Vector3 _previous;
        private Vector3 _velocity;
        private Vector3 _filtered;

        public void Reset() => _previous = _velocity = _filtered = Vector3.zero;

        public Vector3 Sample(Vector3 direction, float dt, float minCutoff, float beta)
        {
            if (_previous == Vector3.zero || dt <= 0f || dt > 0.25f)
            {
                _velocity = Vector3.zero;
                return _previous = _filtered = direction;
            }
            _velocity = Vector3.Lerp(_velocity, (direction - _previous) / dt, Alpha(1, dt));
            _previous = direction;
            float cutoff = minCutoff + beta * _velocity.magnitude;
            _filtered = Vector3.Lerp(_filtered, direction, Alpha(cutoff, dt)).normalized;
            if (_filtered == Vector3.zero) _filtered = direction;
            return _filtered;
        }

        private static float Alpha(float cutoff, float dt) => 1f / (1f + 1f / (2f * Mathf.PI * cutoff * dt));
    }
}
