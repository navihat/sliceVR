using System;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace SliceVR.XR.Tests
{
    public sealed class TrackingTests
    {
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
