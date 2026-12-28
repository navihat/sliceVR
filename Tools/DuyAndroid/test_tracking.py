import csv
import math
import tempfile
import unittest
from pathlib import Path

from analyze_tracking import metrics, report, unwrap, native


def series(angles):
    output = []
    for i, angle in enumerate(angles):
        r = {"t_s": i, "yaw_deg": angle, "sensor": 1, "filter_on": 0, "stereo": 1}
        for key in ("raw", "filtered"):
            r.update(zip([key+"_"+c for c in "xyz"],
                         (math.sin(math.radians(angle)), 0, math.cos(math.radians(angle)))))
        output.append(r)
    return output


class TrackingAnalysisTests(unittest.TestCase):
    def test_constant(self):
        result = metrics(series([0]*30), "StationaryJitter")
        self.assertEqual(0, result["raw"]["rms_deg"])
        self.assertIsNone(result["reduction_pct"])

    def test_ramp(self):
        samples = series([i*.01 for i in range(121)])
        self.assertAlmostEqual(.6, metrics(samples, "Drift")["slope_deg_min"])
        self.assertLess(metrics(samples, "StationaryJitter")["raw"]["p95_deg"], 1e-10)

    def test_wrap(self):
        self.assertEqual([179, 180, 181], unwrap([179, -180, -179]))
        self.assertAlmostEqual(-60, metrics(series([-179, 180, 179]), "Drift")["slope_deg_min"])

    def test_duplicate(self):
        samples = series([0, 1, 2])
        samples[2]["t_s"] = 1
        with self.assertRaisesRegex(ValueError, "trùng"):
            metrics(samples, "Drift")

    def test_recenter_excluded_and_preserved(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            name = root / "test.events.csv"
            name.write_text("unity_s,event,detail\n1,recenter,yaw\n")
            summary = root / "test.summary.csv"
            summary.write_text("trial,complete\nDrift,1\n")
            before = [f.read_bytes() for f in (name, summary)]
            result = report(root)
            self.assertEqual([], result["accepted"])
            self.assertEqual("recenter", result["excluded"][0]["reason"])
            self.assertEqual(before, [f.read_bytes() for f in (name, summary)])

    def test_separate_android_clocks_and_missing_sensor(self):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "imu.csv"
            with path.open("w", newline="") as handle:
                writer = csv.writer(handle)
                writer.writerow(["type", "timestamp_ns"])
                for i in range(200):
                    writer.writerow([11, 5000000000 + 10000000*i])
                    if not i % 2:
                        writer.writerow([15, 5000000000 + 10000000*i])
            events = [{"event": "android_minus_unity_s", "detail": "4"}]*2
            streams = native(path, events, {"unityStart": 1}, 2)["streams"]
            self.assertAlmostEqual(100, streams["rotation_vector"]["hz"])
            self.assertAlmostEqual(50, streams["game_rotation_vector"]["hz"])
            self.assertEqual(0, streams["gyro_uncalibrated"]["n"])


if __name__ == "__main__":
    unittest.main()
