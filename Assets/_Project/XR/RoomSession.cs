using UnityEngine;

namespace SliceVR.XR
{
    public sealed class RoomSession
    {
        public enum Phase { Scan, Live, Hold, Locate, Fallback }
        public enum Signal { Stable, SlowFrames, FastTurn, FewPoints }

        // Unity có thể báo focus và pause theo hai thứ tự khác nhau.
        public sealed class CameraGate
        {
            private bool _paused;
            private bool _focused = true;
            private float _nextAttempt;
            private float _delay = .5f;
            private float _startupUntil;
            public bool Foreground => !_paused && _focused;
            public bool Running { get; private set; }
            public bool CanOpen(float now) => Foreground && !Running && now >= _nextAttempt;

            public bool SetActivity(float now, bool paused, bool focused)
            {
                bool wasForeground = Foreground;
                _paused = paused;
                _focused = focused;
                if (Foreground == wasForeground) return false;
                Running = false;
                _delay = .5f;
                _nextAttempt = now + .35f;
                return true;
            }

            public void Retry(float now)
            {
                Running = false;
                _nextAttempt = now + _delay;
                _delay = Mathf.Min(_delay * 2, 4f);
            }

            public void Opened(float now)
            {
                Running = Foreground;
                // Sau resume ARCore có thể trả trạng thái của khung trước khi tạm dừng.
                _startupUntil = now + 2f;
            }

            public bool WaitingForFrame(float now) => Running && now < _startupUntil;

            public void ReceivedPose()
            {
                _startupUntil = 0;
                _delay = .5f;
            }
        }

        // Đo nhịp khung camera, không đếm lần Unity đọc lại cùng một khung.
        public sealed class FrameMonitor
        {
            private long _stamp;
            private float _changedAt;
            private float _warnUntil;
            private Quaternion _rotation;
            private Signal _motion;
            private bool _fewPoints;
            private int _pointStreak;
            private int _missingPoints;
            public Signal Quality => _motion != Signal.Stable ? _motion :
                _fewPoints ? Signal.FewPoints : Signal.Stable;

            // Ngưỡng thử trên Pixel, có khoảng đệm để nhãn không nhấp nháy.
            public void ObservePoints(int count)
            {
                if (count < 0)
                {
                    if (++_missingPoints >= 4)
                    {
                        _fewPoints = false;
                        _pointStreak = 0;
                    }
                    return;
                }
                _missingPoints = 0;
                bool change = _fewPoints ? count >= 30 : count < 15;
                _pointStreak = change ? _pointStreak + 1 : 0;
                if (_pointStreak < 3) return;
                _fewPoints = !_fewPoints;
                _pointStreak = 0;
            }

            public void Reset()
            {
                _stamp = 0;
                _warnUntil = 0;
                _motion = Signal.Stable;
                _fewPoints = false;
                _pointStreak = _missingPoints = 0;
            }

            public bool Accept(float now, long stamp, Quaternion rotation)
            {
                long elapsed = stamp - _stamp;
                if (stamp <= 0 || (_stamp != 0 && (elapsed < 0 || elapsed > 300000000L ||
                    now - _changedAt > .3f)))
                {
                    Reset();
                    return false;
                }
                if (now >= _warnUntil) _motion = Signal.Stable;
                if (_stamp != 0)
                {
                    if (elapsed > 100000000L || now - _changedAt > .1f)
                    {
                        _motion = Signal.SlowFrames;
                        _warnUntil = now + .8f;
                    }
                    else if (elapsed > 0 && Quaternion.Angle(_rotation, rotation) > 120f * (elapsed * 1e-9f))
                    {
                        _motion = Signal.FastTurn;
                        _warnUntil = now + .8f;
                    }
                }
                if (elapsed > 0)
                {
                    _stamp = stamp;
                    _changedAt = now;
                    _rotation = rotation;
                }
                return true;
            }
        }

        private sealed class Scan
        {
            private float _detectedAt = -1;
            private float _trackingAt = -1;
            private float _stableAt = -1;
            private Pose _reference;
            public bool Detected => _detectedAt >= 0;

            public bool Ready(float now, bool tracking, Pose pose, bool planeVisible)
            {
                if (!tracking)
                {
                    _trackingAt = _detectedAt = _stableAt = -1;
                    return false;
                }
                if (_trackingAt < 0) _trackingAt = now;
                if (!Detected && planeVisible) _detectedAt = now;
                // Hộp ở trước mắt, không gắn vào sàn. Anchor theo dõi được ngay cả khi
                // đường viền của mặt phẳng nằm ngoài ảnh xem trước.
                if (Mathf.Abs((pose.rotation * Vector3.forward).y) > .35f)
                {
                    _stableAt = -1;
                    return false;
                }
                if (_stableAt < 0 || Quaternion.Angle(_reference.rotation, pose.rotation) > 3 ||
                    Vector3.Distance(_reference.position, pose.position) > .04f)
                {
                    _stableAt = now;
                    _reference = pose;
                }
                bool mapped = Detected ? now - _detectedAt >= 2f : now - _trackingAt >= 3f;
                return mapped && now - _stableAt >= .6f;
            }
        }

        private readonly Scan _scan = new Scan();
        private Pose _last;
        private Pose _candidate;
        private float _lostAt;
        private float _steadyAt = -1;
        private float _lastStableSample;

        public Phase State { get; private set; }
        public bool PlaneFound => _scan.Detected;
        public bool NeedsOrigin => State == Phase.Scan;
        public float JumpMeters { get; private set; }
        public float JumpDegrees { get; private set; }

        public void Interrupt(float now)
        {
            _scan.Ready(now, false, Pose.identity, false);
            _steadyAt = -1;
            if (State == Phase.Scan || State == Phase.Fallback) return;
            State = Phase.Locate;
        }

        // Chỉ cho phép rời 6DoF khi không có camera/dịch vụ. Cúi quét sàn là thao tác AR bình thường.
        public bool TryFallback(bool unavailable, bool confirmed)
        {
            if (!unavailable || !confirmed || State == Phase.Live) return false;
            State = Phase.Fallback;
            return true;
        }

        private bool Steady(float now, Pose sample)
        {
            if (_steadyAt < 0 || now - _lastStableSample > .3f ||
                Quaternion.Angle(_candidate.rotation, sample.rotation) > 3 ||
                Vector3.Distance(_candidate.position, sample.position) > .03f)
            {
                _candidate = sample;
                _steadyAt = now;
            }
            _lastStableSample = now;
            return now - _steadyAt >= .6f;
        }

        // true yêu cầu StereoHeadTracker chuyển tối rồi gọi Commit tại khung hình đen.
        public bool Step(float now, bool valid, Pose sample, bool plane)
        {
            if (State == Phase.Fallback) return false;
            if (State == Phase.Scan)
                return _scan.Ready(now, valid, sample, plane);
            if (State == Phase.Live)
            {
                if (valid && Vector3.Distance(_last.position, sample.position) < .25f &&
                    Quaternion.Angle(_last.rotation, sample.rotation) < 35f)
                {
                    _last = sample;
                    return false;
                }
                _lostAt = now;
                State = Phase.Hold;
            }
            if (!valid)
            {
                _steadyAt = -1;
                if (State != Phase.Hold || now - _lostAt >= .5f) State = Phase.Locate;
                return false;
            }

            JumpMeters = Vector3.Distance(_last.position, sample.position);
            JumpDegrees = Quaternion.Angle(_last.rotation, sample.rotation);
            // Chênh lệch lớn với vị trí cũ có thể do người dùng đã đi tiếp.
            // Chỉ xét độ ổn định tại vị trí mới, luôn giữ cùng anchor.
            State = Phase.Locate;
            return Steady(now, sample);
        }

        public void Commit(Pose sample)
        {
            _last = sample;
            _steadyAt = -1;
            State = Phase.Live;
        }
    }
}
