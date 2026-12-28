using System;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace SliceVR.XR.Tests
{
    public sealed class TrackingTests
    {
        [TestCase(90, 0, 90)]
        [TestCase(89.99f, 0, 90)]
        [TestCase(90, 60, 60)]
        [TestCase(60, 0, 60)]
        [TestCase(119.98f, 0, 60)]
        [TestCase(144, 0, 72)]
        [TestCase(0, 0, 60)]
        public void FrameTargetFollowsActualModeUnlessBenchmarkPinsIt(float hz, int target, int expected)
        {
            Assert.AreEqual(expected, StereoHeadTracker.TargetForRefresh(hz, target));
        }

        [TestCase(0, false)]
        [TestCase(180, false)]
        [TestCase(-90, true)]
        [TestCase(90, true)]
        [TestCase(72, true)]
        public void LandscapeDetectionUsesPhysicalPhoneAxes(float roll, bool landscape)
        {
            var pose = Quaternion.Euler(25, -120, roll);
            Assert.AreEqual(landscape, StereoHeadTracker.IsLandscapePose(pose));
        }

        [Test]
        public void SecondNeutralPoseReplacesPreviousMountAndKeepsHeadRoll()
        {
            var first = Quaternion.Euler(8, -70, 90);
            var second = Quaternion.Euler(-22, 130, 74);
            Assert.IsTrue(StereoHeadTracker.TryGetNeutralPose(first, out var heading, out var mount));
            Assert.Greater(Quaternion.Angle(Quaternion.identity, heading * second * mount), 5f);
            Assert.IsTrue(StereoHeadTracker.TryGetNeutralPose(second, out heading, out mount));
            Assert.Less(Quaternion.Angle(Quaternion.identity, heading * second * mount), .05f);
            var roll = Quaternion.AngleAxis(12, Quaternion.Inverse(heading) * Vector3.forward);
            Assert.Less(Quaternion.Angle(Quaternion.Euler(0, 0, 12), heading * roll * second * mount), .05f);
        }

        [TestCase(179f, -18f, 90f)]
        [TestCase(-105f, 32f, -88f)]
        [TestCase(38f, -5f, 8f)]
        public void NeutralPoseCentersMountedPhoneAndKeepsHorizontalTurns(float yaw, float pitch, float roll)
        {
            var raw = Quaternion.Euler(pitch, yaw, roll);
            Assert.IsTrue(StereoHeadTracker.TryGetNeutralPose(raw, out var heading, out var mount));
            Assert.Less(Quaternion.Angle(Quaternion.identity, heading * raw * mount), .05f);
            var turn = Quaternion.Euler(0, 25, 0);
            Assert.Less(Quaternion.Angle(turn, heading * (turn * raw) * mount), .05f);
            var tilt = Quaternion.Euler(15, yaw, 0) * Quaternion.Inverse(Quaternion.Euler(0, yaw, 0));
            Assert.Less(Quaternion.Angle(Quaternion.Euler(15, 0, 0), heading * tilt * raw * mount), .05f);
        }

        [Test]
        public void NeutralPoseRejectsMissingSensorAndPhoneLyingFlat()
        {
            Assert.IsFalse(StereoHeadTracker.TryGetNeutralPose(default, out _, out _));
            Assert.IsFalse(StereoHeadTracker.TryGetNeutralPose(Quaternion.Euler(88, 20, 90), out _, out _));
        }

        [TestCase(71f, 18f, -20f)]
        [TestCase(-179.9f, -40f, 15f)]
        [TestCase(180f, 0f, 0f)]
        public void RecenterOnlyRemovesYaw(float yaw, float pitch, float roll)
        {
            var pose = Quaternion.Euler(pitch, yaw, roll);
            Assert.IsTrue(StereoHeadTracker.TryGetYawCorrection(pose, out var correction));
            var centered = correction * pose;
            Assert.Less(Quaternion.Angle(Quaternion.Euler(pitch, 0, roll), centered), 0.05f);
            Assert.IsTrue(StereoHeadTracker.TryGetYawCorrection(centered, out var again));
            Assert.Less(Quaternion.Angle(Quaternion.identity, again), 0.05f);
        }

        [TestCase(90f)]
        [TestCase(-90f)]
        public void VerticalGazeHasNoHeading(float pitch)
        {
            Assert.IsFalse(StereoHeadTracker.TryGetYawCorrection(Quaternion.Euler(pitch, 70, 0), out var correction));
            Assert.AreEqual(Quaternion.identity, correction);
        }

        [Test]
        public void RecenterPreservesSubsequentHeadMotionAcrossYawWrap()
        {
            var previousOffset = Quaternion.Euler(0, -45, 0);
            var raw = Quaternion.Euler(0, 179, 0);
            Assert.IsTrue(StereoHeadTracker.TryGetYawCorrection(previousOffset * raw, out var correction));
            var next = correction * previousOffset * Quaternion.Euler(0, -176, 0);
            Assert.Less(Quaternion.Angle(Quaternion.Euler(0, 5, 0), next), 0.05f);
        }

        private static void Add(TrackingSeries data, double time, float degrees)
        {
            data.Add(time, Quaternion.Euler(0, degrees, 0), Vector3.forward, true, false, true);
        }

        [Test]
        public void YawUnwrapAndRateUseRealTimestamps()
        {
            var series = new TrackingSeries();
            Add(series, 0, 179);
            Add(series, 0, 20);
            Add(series, 60, -179);
            Assert.AreEqual(2, series.Count);
            Assert.That(series.DriftPerMinute, Is.EqualTo(2).Within(0.001));
            Assert.AreEqual(1d / 60, series.Frequency);
        }

        [Test]
        public void RawAndFilteredJitterUseSeparateDirections()
        {
            var series = new TrackingSeries();
            Add(series, 0, -0.05f);
            Add(series, 1d / 60, 0.05f);
            Assert.That(series.JitterRms(false), Is.EqualTo(0.05).Within(0.00001));
            Assert.AreEqual(0, series.JitterRms(true));
            Assert.AreEqual(60, series.Frequency);
        }

        [Test]
        public void CsvIncludesStereoSensorValidityAndAngularPercentile()
        {
            var data = new TrackingSeries();
            Add(data, 0, -1f);
            data.Add(.5, Quaternion.Euler(0, 1, 0), Vector3.forward, false, true, false);
            string path = Path.Combine(Path.GetTempPath(), "DuyTest-" + Guid.NewGuid().ToString("N"));
            try
            {
                data.Save(path, "Jitter", false, 64, 80);
                var rows = File.ReadAllLines(path + ".csv");
                Assert.AreEqual(3, rows.Length);
                StringAssert.EndsWith(",1,0,1", rows[1]);
                StringAssert.EndsWith(",0,1,0", rows[2]);
                var summary = File.ReadAllLines(path + ".summary.csv");
                StringAssert.StartsWith("Jitter,0,2,1,0.500000,2.000,", summary[1]);
                int column = Array.IndexOf(summary[0].Split(','), "p95_raw_deg");
                Assert.That(double.Parse(summary[1].Split(',')[column], CultureInfo.InvariantCulture),
                    Is.EqualTo(1).Within(.0001));
            }
            finally
            {
                File.Delete(path + ".csv");
                File.Delete(path + ".summary.csv");
            }
        }

        [Test]
        public void FilterReducesAlternatingNoiseAndResetsAfterPause()
        {
            var filter = new DirectionFilter();
            var series = new TrackingSeries();
            for (int i = 0; i < 120; i++)
            {
                var q = Quaternion.Euler(0, i % 2 == 0 ? -.2f : .2f, 0);
                var filtered = filter.Sample(q * Vector3.forward, 1f / 60f, 1.5f, 4f);
                series.Add(i / 60d, q, filtered, true, false, true);
            }
            Assert.Less(series.JitterRms(true), series.JitterRms(false));
            Assert.AreEqual(Vector3.right, filter.Sample(Vector3.right, 1f, 1.5f, 4f));
        }

        [TestCase(true, .032f)]
        [TestCase(false, 0f)]
        public void EyeSeparationConvertsMillimetresToHalfMetres(bool stereo, float expected)
        {
            Assert.AreEqual(expected, StereoControl.EyeOffset(64, stereo));
        }
    }
}
