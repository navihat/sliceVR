using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SliceVR.XR
{
    [DefaultExecutionOrder(150)]
    [DisallowMultipleComponent]
    public sealed class TrackingRecorder : MonoBehaviour
    {
        public enum Trial { Drift, Jitter, StationaryJitter }
        [SerializeField, Min(1)] private float _countdownSeconds = 5;
        [SerializeField, Min(1)] private float _driftSeconds = 120;
        [SerializeField, Min(1)] private float _jitterSeconds = 30;
        private GazePointer _pointer;
        private StereoControl _stereo;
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
        private float Length => Mode == Trial.Drift ? _driftSeconds : _jitterSeconds;

#if UNITY_ANDROID && !UNITY_EDITOR
        // Chỉ chạy khi khởi động ứng dụng với tùy chọn đo. Không cần chạm giá đỡ giữa các lượt.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CheckTrialRequest()
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var intent = activity.Call<AndroidJavaObject>("getIntent");
            string trial = intent.Call<string>("getStringExtra", "slicevrTrial");
            if (trial != "drift" && trial != "jitter" && trial != "jitter-static") return;
            intent.Call("removeExtra", "slicevrTrial");
            var camera = Camera.main;
            var tracker = camera ? camera.GetComponentInParent<StereoHeadTracker>() : null;
            if (!tracker || tracker.TryGetComponent<TrackingRecorder>(out _)) return;
            var recorder = tracker.gameObject.AddComponent<TrackingRecorder>();
            var mode = trial == "jitter-static" ? Trial.StationaryJitter :
                trial == "jitter" ? Trial.Jitter : Trial.Drift;
            recorder.StartCoroutine(recorder.RecordTrials(tracker, mode));
        }
#endif

        internal System.Collections.IEnumerator RecordTrials(StereoHeadTracker tracker, Trial trial)
        {
            Mode = trial;
            Debug.Log($"[{Mode}] Chờ máy ngang và IMU ổn định.");
            yield return null;
            while (tracker.WaitingForNeutral) yield return null;
            if (AttitudeSensor.current == null || !AttitudeSensor.current.enabled) yield break;
            JitterTarget target = null;
            if (Mode != Trial.Drift)
            {
                target = gameObject.AddComponent<JitterTarget>();
                yield return target.Prepare(_pointer, tracker, Mode == Trial.StationaryJitter);
                if (!target.Ready) yield break;
            }
            for (int index = 1; index <= 3; index++)
            {
                Debug.Log($"[{Mode}] Lượt {index}/3");
                Toggle();
                string previous = null;
                while (Busy)
                {
                    if (target && Status != previous)
                    {
                        previous = Status;
                        target.Show($"Lượt {index}/3 · {Status}");
                    }
                    yield return null;
                }
                if (_writeFailed || !_complete || (target && !_allValid))
                {
                    if (target) target.Finish(false);
                    yield break;
                }
            }
            if (target) target.Finish(true);
            Debug.Log($"[{Mode}] Đã ghi xong 3 lượt.");
        }

        private bool _writeFailed;
        private bool _complete;
        private bool _allValid;

        private void Start()
        {
            _pointer = GetComponent<GazePointer>();
            _stereo = GetComponent<StereoControl>();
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
                _start = now;
                elapsed = 0;
                _lastSecond = int.MinValue;
            }

            var sensor = AttitudeSensor.current;
            var raw = sensor != null && sensor.enabled ? sensor.attitude.ReadValue() : default;
            bool valid = Quaternion.Dot(raw, raw) > 0.5f;
            _series.Add(elapsed, transform.rotation, _pointer ? _pointer.FilteredDirection : transform.forward,
                _stereo && _stereo.StereoEnabled, _pointer && _pointer.SmoothingEnabled, valid);
            if (elapsed >= Length) Finish(true);
        }

        private void Finish(bool complete)
        {
            _complete = complete;
            var data = _series;
            _series = null;
            _allValid = data.SensorSamples == data.Count;
            if (data.Count < 2)
            {
                Status = "Đã hủy trước khi đủ mẫu";
                return;
            }

            string mode = Mode.ToString();
#if UNITY_EDITOR
            string root = Path.GetFullPath("Builds");
#else
            string root = Application.persistentDataPath;
#endif
            string path = Path.Combine(root, "DuyTracking",
                DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff") + "_" + mode);
            OutputPath = path + ".csv";
            float spacing = _stereo ? _stereo.SpacingMm : 0;
            float fov = _stereo ? _stereo.VerticalFov : 0;
            string label = !complete ? "Dừng sớm" : data.SensorSamples < data.Count ? "Thiếu cảm biến" : "Đã lưu";
            Status = "Đang lưu CSV";
            _write = Task.Run(() =>
            {
                data.Save(path, mode, complete, spacing, fov);
                string value = mode == nameof(Trial.Drift) ? $"{data.DriftPerMinute:F3}°/phút" :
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
