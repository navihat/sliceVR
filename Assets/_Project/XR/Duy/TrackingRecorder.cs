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
        public enum Trial { Drift, Jitter }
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
            var data = _series;
            _series = null;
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
