using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SliceVR.UI.Tests
{
    public class ClassroomWallClockTests
    {
        private readonly List<UnityEngine.Object> _createdObjects = new List<UnityEngine.Object>();
        private ClassroomWallClock _clock;
        private Transform _hourPivot;
        private Transform _minutePivot;
        private Transform _secondPivot;

        [SetUp]
        public void SetUp()
        {
            var root = CreateGameObject("WallClockTestRoot");
            _clock = root.AddComponent<ClassroomWallClock>();
            _hourPivot = CreateGameObject("HourPivot").transform;
            _minutePivot = CreateGameObject("MinutePivot").transform;
            _secondPivot = CreateGameObject("SecondPivot").transform;

            _clock.ConfigureHands(_hourPivot, _minutePivot, _secondPivot, smoothSeconds: false);
        }

        [TearDown]
        public void TearDown()
        {
            for (var i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }

            _createdObjects.Clear();
        }

        [Test]
        public void GetVietnamTime_AddsSevenHoursToUtc()
        {
            var daytimeUtc = new DateTime(2026, 12, 30, 12, 30, 15, DateTimeKind.Utc);
            var daytimeVn = ClassroomWallClock.GetVietnamTime(daytimeUtc);
            Assert.That(daytimeVn, Is.EqualTo(new DateTime(2026, 12, 30, 19, 30, 15)));

            var rolloverUtc = new DateTime(2026, 12, 30, 20, 45, 0, DateTimeKind.Utc);
            var rolloverVn = ClassroomWallClock.GetVietnamTime(rolloverUtc);
            Assert.That(rolloverVn, Is.EqualTo(new DateTime(2026, 12, 31, 3, 45, 0)));
        }

        [Test]
        public void ApplyTime_ThreeOClock_RotatesHourHandClockwiseTo3AndMinuteTo12()
        {
            _clock.ApplyTime(new DateTime(2026, 12, 30, 15, 0, 0));

            var hourTip = _hourPivot.localRotation * Vector3.up;
            var minuteTip = _minutePivot.localRotation * Vector3.up;
            var secondTip = _secondPivot.localRotation * Vector3.up;

            Assert.That(hourTip.x, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(hourTip.y, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(minuteTip.x, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(minuteTip.y, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(secondTip.x, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(secondTip.y, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void ApplyTime_HalfPastSixAnd15Seconds_InterpolatesHandsAndFormatsDigitalTime()
        {
            var time = new DateTime(2026, 12, 30, 6, 30, 15);
            _clock.ApplyTime(time);

            Assert.That(Mathf.DeltaAngle(-195.125f, _hourPivot.localEulerAngles.z), Is.EqualTo(0f).Within(1e-2f));
            Assert.That(Mathf.DeltaAngle(-181.5f, _minutePivot.localEulerAngles.z), Is.EqualTo(0f).Within(1e-2f));
            Assert.That(Mathf.DeltaAngle(-90f, _secondPivot.localEulerAngles.z), Is.EqualTo(0f).Within(1e-2f));
            Assert.That(ClassroomWallClock.FormatDigitalTime(time), Is.EqualTo("06:30:15"));
        }

        [Test]
        public void FormatDigitalTime_EveningTime_Uses24HourClock()
        {
            var formatted = ClassroomWallClock.FormatDigitalTime(new DateTime(2026, 12, 30, 19, 57, 28));
            Assert.That(formatted, Is.EqualTo("19:57:28"));
        }

        private GameObject CreateGameObject(string name)
        {
            var go = new GameObject(name);
            _createdObjects.Add(go);
            return go;
        }
    }
}
