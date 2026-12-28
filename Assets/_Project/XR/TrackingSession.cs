using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace SliceVR.XR
{
    // Sidecars use the same stem as the legacy frame and summary CSVs.
    internal sealed class TrackingSession
    {
        private readonly StringBuilder _events = new StringBuilder("unity_s,event,detail\n");
        private readonly StereoHeadTracker _tracker;
        private readonly string _path;
        private readonly string _meta;
        private double _nextSample;
        private bool _valid;
        internal bool Interrupted { get; private set; }

#if SLICEVR_P0 && UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _listener;
        private AndroidJavaObject _activity;
        private AndroidJavaClass _probe;
#endif

        internal TrackingSession(string path, StereoHeadTracker tracker, double start, string trial, int index, int wait)
        {
            _path = path;
            _tracker = tracker;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var source = tracker ? tracker.Source : null;
            _meta = JsonUtility.ToJson(new Metadata {
                package = Application.identifier, version = Application.version, build = Application.buildGUID,
                scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,
                mode = trial, ordinal = index, requestedWaitSeconds = wait, unityStart = start,
                startUtc = DateTime.UtcNow.ToString("O"), source = source?.name ?? "none",
                layout = source?.layout ?? "none", device = source?.displayName ?? "none",
                requestedHz = DisplayPacing.RequestedHz, targetFps = Application.targetFrameRate,
                actualHz = DisplayPacing.ActualHz, width = Screen.width, height = Screen.height
            }, true);
            if (_tracker) _tracker.Centered += OnCenter;
            _valid = source != null && source.added && source.enabled;
            Event("start", _valid ? "enabled" : "missing");
#if SLICEVR_P0 && UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                _activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                _probe = new AndroidJavaClass("vn.slicevr.measure.PixelProbe");
                Sync();
                _listener = new AndroidJavaObject("vn.slicevr.measure.PixelProbe", _activity, path + ".sensors.csv");
                Event("sources", _listener.Call<string>("sources"));
            }
            catch (AndroidJavaException e) { Fail(e); }
#endif
        }

        [Serializable]
        private sealed class Metadata
        {
            public string package, version, build, scene, mode, startUtc, source, layout, device;
            public int ordinal, requestedWaitSeconds, requestedHz, targetFps, width, height;
            public double unityStart;
            public float actualHz;
        }

        private void Event(string key, string detail)
        {
            _events.Append(Time.realtimeSinceStartupAsDouble.ToString("F6", CultureInfo.InvariantCulture))
                .Append(',').Append(key).Append(',').Append('"').Append(detail.Replace("\"", "\"\"")).Append("\"\n");
        }

        private void OnCenter(string kind)
        {
            Interrupted = true;
            Event("recenter", kind);
        }

        internal void Sample(double now, bool valid)
        {
            if (!valid) Interrupted = true;
            if (_valid != valid)
            {
                _valid = valid;
                Event(valid ? "recovered" : "lost", "attitude");
            }
            if (now < _nextSample) return;
            _nextSample = now + 10;
            Event("target_fps", Application.targetFrameRate.ToString());
#if SLICEVR_P0 && UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (_probe != null) Event("environment", _probe.CallStatic<string>("environment", _activity));
            }
            catch (AndroidJavaException e) { Fail(e); }
#endif
        }

#if SLICEVR_P0 && UNITY_ANDROID && !UNITY_EDITOR
        private void Fail(AndroidJavaException error)
        {
            Interrupted = true;
            Event("native_error", error.GetType().Name);
            Debug.LogError("[XR-P0] Không ghi được luồng cảm biến Android. " + error.Message);
        }

        private void Sync()
        {
            // Use the lowest round-trip JNI sample to bound the time conversion error.
            double offset = 0, span = double.MaxValue;
            for (int i = 0; i < 5; i++)
            {
                double before = Time.realtimeSinceStartupAsDouble;
                double android = _probe.CallStatic<long>("now") * 1e-9;
                double after = Time.realtimeSinceStartupAsDouble;
                if (after - before >= span) continue;
                span = after - before;
                offset = android - (before + after) * .5;
            }
            Event("android_minus_unity_s", offset.ToString("F9", CultureInfo.InvariantCulture));
            Event("clock_rtt_s", span.ToString("F9", CultureInfo.InvariantCulture));
        }
#endif

        internal void Stop(bool complete)
        {
            if (_tracker) _tracker.Centered -= OnCenter;
            Event("end", complete ? "finished" : "interrupted");
#if SLICEVR_P0 && UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (_listener != null && !_listener.Call<bool>("finish"))
                {
                    Interrupted = true;
                    Event("native_error", "write");
                }
                if (_probe != null)
                {
                    Sync();
                    Event("environment", _probe.CallStatic<string>("environment", _activity));
                }
            }
            catch (AndroidJavaException e) { Fail(e); }
            finally
            {
                _listener?.Dispose();
                _probe?.Dispose();
                _activity?.Dispose();
            }
#endif
        }

        internal void Save()
        {
            File.WriteAllText(_path + ".session.json", _meta);
            File.WriteAllText(_path + ".events.csv", _events.ToString());
        }
    }
}
