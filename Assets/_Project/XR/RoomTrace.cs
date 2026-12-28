#if UNITY_ANDROID
using System;
using System.IO;
using UnityEngine;

namespace SliceVR.XR
{
    // Chỉ bật theo yêu cầu đo, không lưu khung camera.
    internal sealed class RoomTrace : IDisposable
    {
        private StreamWriter _poses;
        private StreamWriter _events;
        private float _flushAt;
        private float _thermalAt;
        private int _epoch;

        public static RoomTrace Open(string directory, RoomPoseSpace.Profile profile)
        {
            var trace = new RoomTrace();
            try
            {
                Directory.CreateDirectory(directory);
                string path = Path.Combine(directory, DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
                trace._poses = new StreamWriter(path + ".csv");
                trace._events = new StreamWriter(path + ".txt");
                trace._poses.WriteLine("time,frame_ns,state,valid,epoch,cx,cy,cz,qx,qy,qz,qw,x,y,z,fx,fy,fz,raw_x,raw_y,raw_z");
                trace.Event(profile == null ? "uncalibrated" : JsonUtility.ToJson(profile));
                return trace;
            }
            catch (Exception error) { trace.Stop(error); return null; }
        }

        public void Event(string message)
        {
            if (_events == null) return;
            if (message == "origin" || message == "recenter") _epoch++;
            try
            {
                _events.WriteLine(FormattableString.Invariant($"{Time.unscaledTime:F4} {message}"));
                _events.Flush();
            }
            catch (IOException error) { Stop(error); }
        }

        public void Frame(float now, long stamp, RoomSession.Phase state, bool valid,
            Pose sample, RoomPoseSpace space, AndroidJavaObject activity)
        {
            if (_poses == null) return;
            try
            {
                var c = sample.position;
                var q = sample.rotation;
                var pose = space.ToRig(sample);
                var p = pose.position;
                var f = pose.rotation * Vector3.forward;
                var r = space.Uncorrected(sample);
                _poses.WriteLine(FormattableString.Invariant($"{now:F5},{stamp},{state},{(valid ? 1 : 0)},{_epoch},{c.x:R},{c.y:R},{c.z:R},{q.x:R},{q.y:R},{q.z:R},{q.w:R},{p.x:R},{p.y:R},{p.z:R},{f.x:R},{f.y:R},{f.z:R},{r.x:R},{r.y:R},{r.z:R}"));
                if (now >= _flushAt)
                {
                    _poses.Flush();
                    _flushAt = now + 1;
                }
                if (now >= _thermalAt)
                {
                    _thermalAt = now + 60;
                    using var bridge = new AndroidJavaClass("vn.slicevr.measure.PixelProbe");
                    Event(bridge.CallStatic<string>("environment", activity));
                }
            }
            catch (IOException error) { Stop(error); }
        }

        private void Stop(Exception error)
        {
            Debug.LogWarning("[Room] Không ghi được dữ liệu đo. " + error.Message);
            Dispose();
        }

        public void Dispose()
        {
            try { _poses?.Dispose(); } catch (IOException) { }
            try { _events?.Dispose(); } catch (IOException) { }
            _poses = _events = null;
        }
    }
}
#endif
