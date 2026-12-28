using UnityEngine;

namespace SliceVR.XR
{
    public sealed class RoomSession
    {
        public enum Phase { Scan, Live, Hold, Locate, Confirm, Level, Fallback }

        private sealed class Scan
        {
            private float _detectedAt = -1;
            private float _stableAt = -1;
            private Quaternion _direction;
            public bool Detected => _detectedAt >= 0;

            public bool Ready(float now, bool tracking, Quaternion orientation, bool planeVisible)
            {
                if (!tracking)
                {
                    _detectedAt = _stableAt = -1;
                    return false;
                }
                if (!Detected && planeVisible) _detectedAt = now;
                if (!Detected || Mathf.Abs((orientation * Vector3.forward).y) > .35f)
                {
                    _stableAt = -1;
                    return false;
                }
                if (_stableAt < 0 || Quaternion.Angle(_direction, orientation) > 3)
                {
                    _stableAt = now;
                    _direction = orientation;
                }
                return now - _detectedAt >= 2f && now - _stableAt >= .6f;
            }
        }

        private readonly Scan _scan = new Scan();
        private Pose _last;
        private Pose _candidate;
        private float _lostAt;
        private float _steadyAt = -1;
        private float _heldAt = -1;
        private bool _interrupted;

        public Phase State { get; private set; }
        public bool PlaneFound => _scan.Detected;
        public float JumpMeters { get; private set; }
        public float JumpDegrees { get; private set; }

        public void Interrupt(float now)
        {
            _scan.Ready(now, false, Quaternion.identity, false);
            _steadyAt = _heldAt = -1;
            if (State == Phase.Scan || State == Phase.Fallback) return;
            State = Phase.Locate;
            _interrupted = true;
        }

        public void Fallback() => State = Phase.Fallback;

        private bool Steady(float now, Pose sample)
        {
            if (_steadyAt < 0 || Quaternion.Angle(_candidate.rotation, sample.rotation) > 3 ||
                Vector3.Distance(_candidate.position, sample.position) > .03f)
            {
                _candidate = sample;
                _steadyAt = now;
            }
            return now - _steadyAt >= .6f;
        }

        // true yêu cầu StereoHeadTracker chuyển tối rồi gọi Commit tại khung hình đen.
        public bool Step(float now, bool valid, Pose sample, bool plane)
        {
            if (State == Phase.Fallback) return false;
            if (State == Phase.Scan)
                return _scan.Ready(now, valid, sample.rotation, plane);
            if (State == Phase.Live)
            {
                if (valid && Vector3.Distance(_last.position, sample.position) < .25f &&
                    Quaternion.Angle(_last.rotation, sample.rotation) < 35f)
                {
                    _last = sample;
                    return false;
                }
                _lostAt = now;
                _interrupted = valid;
                State = Phase.Hold;
            }
            if (!valid)
            {
                _steadyAt = _heldAt = -1;
                if (State != Phase.Hold || now - _lostAt >= .5f) State = Phase.Locate;
                return false;
            }

            JumpMeters = Vector3.Distance(_last.position, sample.position);
            JumpDegrees = Quaternion.Angle(_last.rotation, sample.rotation);
            float y = (sample.rotation * Vector3.forward).y;
            if (State == Phase.Confirm)
            {
                if (y < .25f || y > .57f) _heldAt = -1;
                else if (_heldAt < 0) _heldAt = now;
                else if (now - _heldAt >= GazeSession.DefaultDwellSeconds)
                {
                    State = Phase.Level;
                    _steadyAt = -1;
                }
                return false;
            }
            if (State == Phase.Level)
            {
                if (Mathf.Abs(y) > .15f) { _steadyAt = -1; return false; }
                return Steady(now, sample);
            }
            State = Phase.Locate;
            if (!Steady(now, sample)) return false;
            if (_interrupted || JumpMeters > .05f || JumpDegrees > 5f)
            {
                State = Phase.Confirm;
                _interrupted = true;
                _heldAt = -1;
                return false;
            }
            return true;
        }

        public void Commit(Pose sample)
        {
            _last = sample;
            _steadyAt = _heldAt = -1;
            _interrupted = false;
            State = Phase.Live;
        }
    }
}
