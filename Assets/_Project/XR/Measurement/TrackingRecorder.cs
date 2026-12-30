using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace SliceVR.XR
{
    [DefaultExecutionOrder(150)]
    [DisallowMultipleComponent]
    public sealed class TrackingRecorder : MonoBehaviour
    {
        public enum Trial { Drift, Jitter, StationaryJitter, Timing }
        [SerializeField, Min(1)] private float _countdownSeconds = 5;
        [SerializeField, Min(1)] private float _driftSeconds = 120;
        [SerializeField, Min(1)] private float _jitterSeconds = 30;
        private GazePointer _pointer;
        private StereoControl _stereo;
        private StereoHeadTracker _tracker;
        private TrackingSession _session;
        private string _path;
        private int _index = 1;
        private int _wait;
        private int _timingSeconds = 15;
        private double _start;
        private int _lastSecond;
        private TrackingSeries _series;
        private Task _write;
        private string _result;

        public Trial Mode { get; private set; }
        public string Status { get; private set; } = "Chọn bài đo rồi nhìn giữ Ghi CSV";
        public bool Busy => _series != null || _write != null;
        public bool Recording => _series != null;
        public string OutputPath { get; private set; }
        private float Length => Mode == Trial.Timing ? _timingSeconds :
            Mode == Trial.Drift ? _driftSeconds : _jitterSeconds;

#if UNITY_ANDROID && !UNITY_EDITOR
        // Chỉ chạy khi khởi động ứng dụng với tùy chọn đo. Không cần chạm giá đỡ giữa các lượt.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CheckTrialRequest()
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var intent = activity.Call<AndroidJavaObject>("getIntent");
            string trial = intent.Call<string>("getStringExtra", "slicevrTrial");
            if (trial != "drift" && trial != "jitter" && trial != "jitter-static" && trial != "timing") return;
            intent.Call("removeExtra", "slicevrTrial");
            var camera = Camera.main;
            var tracker = camera ? camera.GetComponentInParent<StereoHeadTracker>() : null;
            if (!tracker || tracker.TryGetComponent<TrackingRecorder>(out _)) return;
            var recorder = tracker.gameObject.AddComponent<TrackingRecorder>();
            var mode = trial == "timing" ? Trial.Timing : trial == "jitter-static" ? Trial.StationaryJitter :
                trial == "jitter" ? Trial.Jitter : Trial.Drift;
            int count = Math.Clamp(intent.Call<int>("getIntExtra", "slicevrCount", mode == Trial.Timing ? 1 : 3), 1, 3);
            recorder._wait = Math.Clamp(intent.Call<int>("getIntExtra", "slicevrWait", 0), 0, 1800);
            recorder._timingSeconds = Math.Clamp(intent.Call<int>("getIntExtra", "slicevrSeconds", 15), 10, 120);
            recorder.StartCoroutine(recorder.RecordTrials(tracker, mode, count));
        }
#endif

        internal System.Collections.IEnumerator RecordTrials(StereoHeadTracker tracker, Trial trial, int count)
        {
            Mode = trial;
            Debug.Log($"[{Mode}] Số lượt {count}, chờ tối thiểu {_wait} s từ khi mở.");
            yield return null;
            while (Time.realtimeSinceStartupAsDouble + _countdownSeconds < _wait) yield return null;
            if (Mode != Trial.Timing)
            {
                while (tracker.WaitingForNeutral) yield return null;
                if (tracker.Source == null || !tracker.Source.added || !tracker.Source.enabled)
                {
                    Debug.LogWarning("[XR-P0] Thiếu cảm biến tư thế, hủy bài đo.");
                    yield break;
                }
            }
            JitterTarget target = null;
            if (Mode == Trial.Jitter || Mode == Trial.StationaryJitter)
            {
                target = gameObject.AddComponent<JitterTarget>();
                yield return target.Prepare(_pointer, tracker, Mode == Trial.StationaryJitter);
                if (!target.Ready) yield break;
            }
            for (int index = 1; index <= count; index++)
            {
                _index = index;
                Debug.Log($"[{Mode}] Lượt {index}/{count}");
                Toggle();
                string previous = null;
                while (Busy)
                {
                    if (target && Status != previous)
                    {
                        previous = Status;
                        target.Show($"Lượt {index}/{count} · {Status}");
                    }
                    yield return null;
                }
                if (_writeFailed || !_complete || !_allValid)
                {
                    if (target) target.Finish(false);
                    yield break;
                }
            }
            if (target) target.Finish(true);
            Debug.Log($"[{Mode}] Đã ghi xong {count} lượt.");
        }

        private bool _writeFailed;
        private bool _complete;
        private bool _allValid;

        private void Start()
        {
            _pointer = GetComponent<GazePointer>();
            _stereo = GetComponent<StereoControl>();
            _tracker = GetComponent<StereoHeadTracker>();
        }

        public void ChangeTrial()
        {
            if (Busy) return;
            Mode = Mode == Trial.Drift ? Trial.Jitter : Trial.Drift;
            Status = Mode == Trial.Drift ? "Trôi · Đặt điện thoại nằm yên" : "Rung · Nhìn vào một điểm cố định";
        }

        public void Toggle()
        {
            if (_write != null) return;
            if (Recording)
            {
                Finish(false);
                return;
            }
            _series = new TrackingSeries();
            _writeFailed = false;
            Status = $"Chuẩn bị · {Mathf.CeilToInt(_countdownSeconds)} s";
            _start = Time.realtimeSinceStartupAsDouble + _countdownSeconds;
            _lastSecond = int.MinValue;
        }

        private void LateUpdate()
        {
            if (_write != null && _write.IsCompleted) CheckWrite();
            if (!Recording) return;
            double now = Time.realtimeSinceStartupAsDouble;
            double elapsed = now - _start;
            int remaining = Mathf.CeilToInt((float)(elapsed < 0 ? -elapsed : Length - elapsed));
            if (remaining != _lastSecond)
            {
                _lastSecond = remaining;
                Status = elapsed < 0 ? $"Chuẩn bị · {remaining} s" : $"Đang ghi · Còn {Math.Max(0, remaining)} s";
            }
            if (elapsed < 0) return;

            if (_series.Count == 0)
            {
                _path = Path.Combine(OutputRoot, "DuyTracking",
                    DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff") + "_" + Mode);
                try { _session = new TrackingSession(_path, _tracker, now, Mode.ToString(), _index, _wait); }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    _writeFailed = true;
                    _series = null;
                    Status = "Không tạo được thư mục đo.";
                    Debug.LogError(Status);
                    return;
                }
                _start = now;
                elapsed = 0;
                _lastSecond = int.MinValue;
            }

            var sensor = _tracker ? _tracker.Source : null;
            var raw = sensor != null && sensor.added && sensor.enabled ? sensor.attitude.ReadValue() : default;
            bool valid = Quaternion.Dot(raw, raw) > 0.5f;
            _session.Sample(now, valid);
            _series.Add(elapsed, transform.rotation, _pointer ? _pointer.FilteredDirection : transform.forward,
                _stereo && _stereo.StereoEnabled, _pointer && _pointer.SmoothingEnabled, valid);
            if (elapsed >= Length) Finish(true);
        }

#if UNITY_EDITOR
        private static string OutputRoot => Path.GetFullPath("Builds");
#else
        private static string OutputRoot => Application.persistentDataPath;
#endif

        private void Finish(bool complete)
        {
            var data = _series;
            _series = null;
            var session = _session;
            _session = null;
            session?.Stop(complete);
            _complete = complete = complete && session != null && !session.Interrupted;
            _allValid = data.SensorSamples == data.Count;
            if (session == null)
            {
                Status = "Đã hủy trước khi đủ mẫu";
                return;
            }

            string mode = Mode.ToString();
            string path = _path;
            OutputPath = path + ".csv";
            float spacing = _stereo ? _stereo.SpacingMm : 0;
            float fov = _stereo ? _stereo.VerticalFov : 0;
            string label = !complete ? "Lượt đo bị gián đoạn" : "Đã lưu";
            Status = "Đang lưu CSV";
            _write = Task.Run(() =>
            {
                session.Save();
                data.Save(path, mode, complete, spacing, fov);
                string value = mode == nameof(Trial.Timing) ? "Nhịp khung hình" :
                    mode == nameof(Trial.Drift) ? $"{data.DriftPerMinute:F3}°/phút" :
                    $"RMS {data.JitterRms(false):F3}°";
                _result = $"{label} · {data.Frequency:F1} Hz · {value}";
            });
        }

        private void CheckWrite()
        {
            _writeFailed = _write.IsFaulted;
            Status = _write.IsFaulted ? "Không lưu được CSV. Kiểm tra bộ nhớ." : _result;
            if (_write.IsFaulted) Debug.LogError(Status + " " + _write.Exception?.GetBaseException().Message);
            else Debug.Log("Đã lưu bản đo tại " + OutputPath);
            _write = null;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Flush();
        }

        private void OnDisable() => Flush();

        private void Flush()
        {
            if (Recording) Finish(false);
            if (_write == null) return;
            try { _write.GetAwaiter().GetResult(); }
            catch (Exception) { /* CheckWrite reports the failure on the main thread. */ }
            CheckWrite();
        }
    }
}
