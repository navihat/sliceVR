using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace SliceVR.XR
{
    /// <summary>Một mẫu cho mỗi frame có dữ liệu. Không chèn mẫu để đạt 60 Hz.</summary>
    public sealed class TrackingSeries
    {
        private struct Sample
        {
            public double Time;
            public Quaternion Rotation;
            public Vector3 Forward;
            public Vector3 Filtered;
            public double Yaw;
            public bool Stereo;
            public bool Filter;
            public bool Sensor;
        }

        private readonly List<Sample> _rows = new List<Sample>(7500);
        public int Count => _rows.Count;
        public double Duration => Count < 2 ? 0 : _rows[Count - 1].Time - _rows[0].Time;
        public double Frequency => Duration <= 0 ? 0 : (Count - 1) / Duration;
        public double DriftPerMinute => Duration <= 0 ? 0 :
            (_rows[Count - 1].Yaw - _rows[0].Yaw) * 60 / Duration;
        public int SensorSamples { get; private set; }

        public void Add(double time, Quaternion rotation, Vector3 filtered, bool stereo, bool filter, bool sensor)
        {
            if (Count > 0 && time <= _rows[Count - 1].Time) return;
            Vector3 forward = rotation * Vector3.forward;
            double yaw = Math.Atan2(forward.x, forward.z) * 180 / Math.PI;
            if (Count > 0)
            {
                double previous = _rows[Count - 1].Yaw;
                yaw = previous + Math.IEEERemainder(yaw - previous, 360);
            }
            if (sensor) SensorSamples++;
            _rows.Add(new Sample { Time = time, Rotation = rotation, Forward = forward, Filtered = filtered,
                Stereo = stereo, Filter = filter, Yaw = yaw, Sensor = sensor });
        }

        public double JitterRms(bool filtered) => JitterRms(filtered, null);

        // atan2 avoids the precision loss of acos(dot) for very small head tremors.
        private double JitterRms(bool filtered, double[] angles)
        {
            if (Count == 0) return 0;
            Vector3 sum = Vector3.zero;
            foreach (var s in _rows) sum += filtered ? s.Filtered : s.Forward;
            Vector3 mean = sum.normalized;
            if (mean == Vector3.zero) return double.NaN;
            double squares = 0;
            int index = 0;
            foreach (var s in _rows)
            {
                var v = filtered ? s.Filtered : s.Forward;
                double angle = Math.Atan2(Vector3.Cross(v, mean).magnitude, Vector3.Dot(v, mean)) * 180 / Math.PI;
                if (angles != null) angles[index++] = angle;
                squares += angle * angle;
            }
            return Math.Sqrt(squares / Count);
        }

        public void Save(string path, string mode, bool complete, float ipdMm, float fov)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var ci = CultureInfo.InvariantCulture;
            using (var csv = new StreamWriter(path + ".csv", false, Encoding.UTF8))
            {
                csv.WriteLine("t_s,qx,qy,qz,qw,yaw_deg,raw_x,raw_y,raw_z,filtered_x,filtered_y,filtered_z,stereo,filter_on,sensor");
                foreach (var s in _rows)
                {
                    var q = s.Rotation;
                    var v = s.Forward;
                    var f = s.Filtered;
                    csv.WriteLine(string.Format(ci,
                        "{0:F6},{1:R},{2:R},{3:R},{4:R},{5:F6},{6:R},{7:R},{8:R},{9:R},{10:R},{11:R},{12},{13},{14}",
                        s.Time, q.x, q.y, q.z, q.w, s.Yaw, v.x, v.y, v.z, f.x, f.y, f.z,
                        s.Stereo ? 1 : 0, s.Filter ? 1 : 0, s.Sensor ? 1 : 0));
                }
            }
            var angles = new double[Count];
            double rms = JitterRms(false, angles);
            Array.Sort(angles);
            double p95 = Count > 0 && !double.IsNaN(rms) ? angles[(int)Math.Ceiling(.95 * Count) - 1] : double.NaN;
            using var summary = new StreamWriter(path + ".summary.csv", false, Encoding.UTF8);
            summary.WriteLine("trial,complete,samples,sensor_samples,seconds,hz,yaw_deg_min,rms_raw_deg,rms_filtered_deg,ipd_on_mm,vertical_fov_deg,p95_raw_deg");
            summary.WriteLine(string.Format(ci, "{0},{1},{2},{3},{4:F6},{5:F3},{6:F6},{7:F6},{8:F6},{9:F2},{10:F2},{11:F6}",
                mode, complete ? 1 : 0, Count, SensorSamples, Duration, Frequency,
                DriftPerMinute, rms, JitterRms(true), ipdMm, fov, p95));
        }
    }
}
