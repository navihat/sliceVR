using NUnit.Framework;
using UnityEngine;

namespace SliceVR.XR.Tests
{
    public sealed class RoomSessionTests
    {
        private static Pose At(float x, float pitch = 0) =>
            new Pose(Vector3.right * x, Quaternion.Euler(pitch, 0, 0));

        [Test]
        public void DiagnosticPollsLossTwicePerSecondButReportsTransitionsImmediately()
        {
            var diagnostics = new RoomDiagnostics();
            const RoomSession.Phase hold = RoomSession.Phase.Hold;
            Assert.True(diagnostics.ShouldCheck(1, hold, false));
            Assert.True(diagnostics.Record(1, hold, "STALE"));
            Assert.False(diagnostics.ShouldCheck(1.49f, hold, false));
            Assert.True(diagnostics.ShouldCheck(1.5f, hold, false));
            Assert.False(diagnostics.Record(1.5f, hold, "STALE"));
            Assert.True(diagnostics.ShouldCheck(1.51f, hold, true));
            Assert.True(diagnostics.Record(1.51f, hold, "OK"));
            Assert.False(diagnostics.ShouldCheck(3f, hold, true));
            Assert.True(diagnostics.ShouldCheck(3f, hold, false));
            Assert.True(diagnostics.ShouldCheck(3f, RoomSession.Phase.Live, true));
            diagnostics.Reset();
            Assert.True(diagnostics.ShouldCheck(3f, hold, true));
        }

        [TestCase("INSUFFICIENT_LIGHT", "Thiếu sáng")]
        [TestCase("INSUFFICIENT_FEATURES", "Ít chi tiết")]
        [TestCase("EXCESSIVE_MOTION", "chuyển động nhanh")]
        [TestCase("STALE", "Gián đoạn")]
        [TestCase("OUT_OF_ORDER", "Gián đoạn")]
        [TestCase(null, "Mất định vị")]
        public void LostTrackingExplainsTheReason(string reason, string expected)
        {
            StringAssert.Contains(expected, RoomDiagnostics.LossHint(reason));
        }

        [Test]
        public void RoomPreviewFollowsOpticalCentersAndRestoresSecondEye()
        {
            var parent = new GameObject("Rig");
            try
            {
                var preview = new RoomPreviewView(parent.transform);
                var cover = parent.transform.Find("Room tracking status");
                var left = (RectTransform)cover.GetChild(0);
                var right = (RectTransform)cover.GetChild(2);
                var l = new Vector2(.276f, .5f);
                var r = new Vector2(.724f, .5f);
                preview.Layout(false, l, r);
                Assert.AreEqual(l.x, left.anchorMin.x);
                Assert.AreEqual(r.x, right.anchorMin.x);
                preview.Layout(true, Vector2.one * .5f, Vector2.one * .5f);
                Assert.False(right.gameObject.activeSelf);
                Assert.AreEqual(.5f, left.anchorMin.x);
                preview.Layout(false, l, r);
                Assert.True(right.gameObject.activeSelf);
                Assert.AreEqual(l.x, left.anchorMin.x);
                preview.Hide();
                Assert.False(preview.Visible);
                preview.Show("Đã tìm lại mốc");
                Assert.True(preview.Visible);
            }
            finally { Object.DestroyImmediate(parent); }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CameraWaitsForBothFocusAndResume(bool pauseFirst)
        {
            var gate = new RoomSession.CameraGate();
            Assert.True(gate.CanOpen(0));
            gate.Opened(0);
            Assert.False(gate.CanOpen(.1f));
            Assert.True(gate.SetActivity(1, pauseFirst, pauseFirst));
            Assert.False(gate.Running);
            Assert.False(gate.SetActivity(2, true, false));
            Assert.False(gate.CanOpen(10));
            Assert.False(gate.SetActivity(11, !pauseFirst, !pauseFirst));
            Assert.False(gate.CanOpen(12));
            Assert.True(gate.SetActivity(13, false, true));
            Assert.False(gate.CanOpen(13.1f));
            Assert.True(gate.CanOpen(13.4f));
            gate.Opened(13.4f);
            Assert.False(gate.SetActivity(14, false, true));
            Assert.True(gate.Running);
        }

        [Test]
        public void CameraRetriesBackOffAndStopWhileLocked()
        {
            var gate = new RoomSession.CameraGate();
            gate.Opened(0);
            float now = 0;
            foreach (float delay in new[] { .5f, 1f, 2f, 4f, 4f })
            {
                gate.Retry(now);
                Assert.False(gate.Running);
                Assert.False(gate.CanOpen(now + delay - .1f));
                now += delay;
                Assert.True(gate.CanOpen(now));
            }
            gate.SetActivity(now, true, false);
            Assert.False(gate.CanOpen(now + 10));
            gate.SetActivity(now + 11, false, true);
            Assert.True(gate.CanOpen(now + 12));
            gate.Opened(now + 12);
            gate.Retry(now + 13);
            Assert.True(gate.CanOpen(now + 13.5f));
        }

        [Test]
        public void ResumeWithoutNewPoseCannotRestartCameraEveryHalfSecond()
        {
            var gate = new RoomSession.CameraGate();
            gate.Opened(0);
            gate.ReceivedPose();
            Assert.False(gate.WaitingForFrame(.1f));
            gate.Retry(1);
            gate.Opened(1.5f);
            Assert.True(gate.WaitingForFrame(1.51f));
            Assert.False(gate.WaitingForFrame(3.5f));
            gate.Retry(3.5f);
            Assert.False(gate.CanOpen(4));
            Assert.True(gate.CanOpen(4.5f));
            gate.Opened(4.5f);
            gate.ReceivedPose();
            gate.Retry(5);
            Assert.True(gate.CanOpen(5.5f));
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void ReflectsCameraPoseAcrossXY(int sign)
        {
            var q = Quaternion.Euler(27, -130, 61);
            var s = Matrix4x4.Scale(new Vector3(1, 1, -1));
            var target = s * Matrix4x4.Rotate(q) * s;
            Assert.True(RoomPoseSpace.TryConvert(new[] { 1, 2, 3, sign*q.x, sign*q.y, sign*q.z, sign*q.w }, out var pose));
            Assert.AreEqual(new Vector3(1, 2, -3), pose.position);
            foreach (var axis in new[] { Vector3.forward, Vector3.up, Vector3.right })
                Assert.Less(Vector3.Distance(target.MultiplyVector(axis), pose.rotation * axis), .00001f);
        }

        [Test]
        public void RejectsNonFiniteOrUnusableRotation()
        {
            Assert.False(RoomPoseSpace.TryConvert(null, out _));
            Assert.False(RoomPoseSpace.TryConvert(new float[7], out _));
            Assert.False(RoomPoseSpace.TryConvert(new[] { float.NaN, 0, 0, 0, 0, 0, 1 }, out _));
            Assert.False(RoomPoseSpace.TryConvert(new[] { 1f, 0, 0, 0, 0, 0, 20 }, out _));
        }

        [Test]
        public void FixedEyePivotTranslationAndRecenter()
        {
            var profile = new RoomPoseSpace.Profile
            {
                version = 1, mount = "Shinecon-LandscapeLeft", eyeToCameraMm = new Vector3(-37, 18, 64),
                lensSpacingMm = 63, uncertaintyMm = 1
            };
            var space = new RoomPoseSpace(profile);
            var pivot = new Vector3(2, 1, -3);
            Pose Sample(Quaternion q) => new Pose(pivot + q * (profile.eyeToCameraMm * .001f), q);
            Assert.True(space.Center(Sample(Quaternion.identity)));
            for (int i = -180; i <= 180; i += 15)
                Assert.Less(space.ToRig(Sample(Quaternion.Euler(i/4f, i, i/8f))).position.magnitude, .00001f);
            pivot += Vector3.forward * .6f;
            var moved = Sample(Quaternion.Euler(10, 112, -14));
            Assert.Less(Vector3.Distance(space.ToRig(moved).position, Vector3.forward * .6f), .00001f);
            Assert.True(space.Center(moved));
            Assert.Less(space.ToRig(moved).position.magnitude, .00001f);
            Assert.Less(Quaternion.Angle(Quaternion.identity, space.ToRig(moved).rotation), .05f);
            profile.version = 2;
            Assert.False(profile.Valid);
            Assert.AreEqual(moved.position, new RoomPoseSpace(profile).Eye(moved));
        }

        [Test]
        public void VisiblePlaneRequiresStableOrientation()
        {
            var s = new RoomSession();
            Assert.False(s.Step(0, true, At(0), false));
            Assert.False(s.Step(3, true, At(0), true));
            Assert.False(s.Step(4.9f, true, At(0), false));
            Assert.False(s.Step(5, true, At(0, 10), false));
            Assert.True(s.Step(5.7f, true, At(0, 10), false));
            Assert.False(s.Step(5.8f, false, default, false));
            Assert.False(s.PlaneFound);
        }

        [Test]
        public void ShortLossNeedsStableRecoveryWithoutMovingOrigin()
        {
            var s = new RoomSession();
            s.Commit(At(0));
            Assert.False(s.Step(1, false, default, false));
            Assert.AreEqual(RoomSession.Phase.Hold, s.State);
            Assert.False(s.Step(1.1f, true, At(.01f), false));
            Assert.False(s.Step(1.3f, true, At(.01f), false));
            Assert.False(s.Step(1.5f, true, At(.01f), false));
            Assert.True(s.Step(1.75f, true, At(.01f), false));
            Assert.AreEqual(RoomSession.Phase.Locate, s.State);
            s.Commit(At(.01f));
            Assert.AreEqual(RoomSession.Phase.Live, s.State);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void JumpOrPauseResumesAutomaticallyAtStablePose(bool pause)
        {
            var s = new RoomSession();
            s.Commit(At(0));
            if (pause) s.Interrupt(0);
            var moved = new Pose(Vector3.right * 1.237f, Quaternion.Euler(0, 99.7f, 0));
            for (int i = 0; i < 18; i++)
                Assert.False(s.Step(1 + i / 30f, true, moved, false));
            Assert.True(s.Step(1.65f, true, moved, false));
            Assert.AreEqual(RoomSession.Phase.Locate, s.State);
            Assert.False(s.NeedsOrigin);
            s.Commit(moved);
            Assert.AreEqual(RoomSession.Phase.Live, s.State);
            Assert.False(s.TryFallback(true, true));
            Assert.False(s.TryFallback(false, true));
            s.Interrupt(8);
            Assert.False(s.TryFallback(true, false));
            Assert.True(s.TryFallback(true, true));
            Assert.False(s.Step(8, true, moved, true));
            Assert.AreEqual(RoomSession.Phase.Fallback, s.State);
        }

        [Test]
        public void RepeatedDropMovementAndGapsRestartStabilityWindow()
        {
            var s = new RoomSession();
            s.Commit(At(0));
            s.Step(0, false, default, false);
            s.Step(.51f, false, default, false);
            Assert.AreEqual(RoomSession.Phase.Locate, s.State);
            Assert.False(s.Step(1, true, At(.1f), false));
            Assert.False(s.Step(1.7f, true, At(.1f), false));
            Assert.False(s.Step(1.9f, true, At(.1f), false));
            Assert.False(s.Step(2.1f, true, At(.1f), false));
            Assert.False(s.Step(2.35f, true, At(.2f), false));
            Assert.False(s.Step(2.55f, true, At(.2f), false));
            Assert.False(s.Step(2.75f, true, At(.2f, 8), false));
            Assert.False(s.Step(3, true, At(.2f, 8), false));
            Assert.False(s.Step(3.2f, false, default, false));
            Assert.False(s.Step(3.4f, true, At(.2f, 8), false));
            Assert.False(s.Step(3.6f, true, At(.2f, 8), false));
            Assert.False(s.Step(3.8f, true, At(.2f, 8), false));
            Assert.True(s.Step(4.05f, true, At(.2f, 8), false));
            Assert.False(s.Step(4.1f, false, default, false));
        }

        [Test]
        public void FrameMonitorWarnsBeforeRejectingFrozenOrDiscontinuousCamera()
        {
            var frames = new RoomSession.FrameMonitor();
            Assert.True(frames.Accept(0, 100, Quaternion.identity));
            Assert.True(frames.Accept(.017f, 100, Quaternion.identity));
            Assert.AreEqual(RoomSession.Signal.Stable, frames.Quality);
            Assert.True(frames.Accept(.12f, 100, Quaternion.identity));
            Assert.AreEqual(RoomSession.Signal.SlowFrames, frames.Quality);
            Assert.False(frames.Accept(.31f, 100, Quaternion.identity));
            Assert.True(frames.Accept(.32f, 200, Quaternion.identity));
            Assert.False(frames.Accept(.33f, 199, Quaternion.identity));
            Assert.True(frames.Accept(.34f, 300, Quaternion.identity));
            Assert.False(frames.Accept(.36f, 310000300, Quaternion.identity));
            Assert.False(frames.Accept(.37f, 0, Quaternion.identity));
        }

        [Test]
        public void SignalRecoversAfterFastTurnAndHasPointCountHysteresis()
        {
            var frames = new RoomSession.FrameMonitor();
            for (int i = 0; i < 3; i++) frames.ObservePoints(14);
            frames.ObservePoints(20);
            Assert.AreEqual(RoomSession.Signal.FewPoints, frames.Quality);
            for (int i = 0; i < 3; i++) frames.ObservePoints(30);
            Assert.AreEqual(RoomSession.Signal.Stable, frames.Quality);
            var turn = Quaternion.Euler(0, 10, 0);
            frames.Accept(0, 1, Quaternion.identity);
            frames.Accept(.033f, 33000001, turn);
            Assert.AreEqual(RoomSession.Signal.FastTurn, frames.Quality);
            for (int i = 2; i <= 30; i++) Assert.True(frames.Accept(i * .033f, 33000000L * i + 1, turn));
            Assert.AreEqual(RoomSession.Signal.Stable, frames.Quality);
            frames.ObservePoints(0);
            frames.Reset();
            Assert.AreEqual(RoomSession.Signal.Stable, frames.Quality);
        }

        [Test]
        public void IntermittentCloudsDoNotFlashQualityEveryQuarterSecond()
        {
            var frames = new RoomSession.FrameMonitor();
            for (int i = 0; i < 20; i++)
            {
                frames.ObservePoints(i % 2 == 0 ? 0 : 45);
                Assert.AreEqual(RoomSession.Signal.Stable, frames.Quality);
            }
            for (int i = 0; i < 3; i++)
            {
                frames.ObservePoints(5);
                frames.ObservePoints(-1);
            }
            Assert.AreEqual(RoomSession.Signal.FewPoints, frames.Quality);
            for (int i = 0; i < 3; i++) frames.ObservePoints(-1);
            Assert.AreEqual(RoomSession.Signal.Stable, frames.Quality);
        }

        [Test]
        public void ScanningFloorCannotCloseCameraAndDoesNotRequireAPolygon()
        {
            var s = new RoomSession();
            for (int i = 0; i < 150; ++i)
            {
                Assert.False(s.Step(i / 30f, true, At(0, 60), false));
                Assert.False(s.TryFallback(false, true));
            }
            Assert.True(s.NeedsOrigin);
            Assert.False(s.Step(5, true, At(0), false));
            Assert.False(s.Step(5.5f, true, At(.1f), false));
            Assert.True(s.Step(6.2f, true, At(.1f), false));
            Assert.False(s.PlaneFound);
        }

        [Test]
        public void AnchorMustTrackContinuouslyBeforeEnteringWithoutPlane()
        {
            var s = new RoomSession();
            Assert.False(s.Step(0, true, At(0), false));
            Assert.False(s.Step(2.9f, false, default, false));
            Assert.False(s.Step(3, true, At(0), false));
            Assert.False(s.Step(5.9f, true, At(0), false));
            Assert.True(s.Step(6.1f, true, At(0), false));
        }

        [Test]
        public void RecoveryBehindBoxPreservesOrigin()
        {
            var s = new RoomSession();
            var space = new RoomPoseSpace();
            Assert.True(space.Center(At(0)));
            s.Commit(At(0));
            s.Interrupt(0);
            var back = new Pose(Vector3.forward * 3.8f, Quaternion.Euler(0, 180, 0));
            for (int i = 0; i < 18; i++)
                Assert.False(s.Step(1 + i / 30f, true, back, false));
            Assert.True(s.Step(1.65f, true, back, false));
            Assert.False(s.NeedsOrigin);
            s.Commit(back);
            Assert.AreEqual(3.8f, space.ToRig(back).position.z);
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void ContinuousCameraOrbitDoesNotTriggerRecoveryOrRecenter(int direction)
        {
            var session = new RoomSession();
            var space = new RoomPoseSpace();
            var origin = new Pose(new Vector3(.2f, .1f, -.3f), Quaternion.Euler(0, 133, 0));
            Assert.True(space.Center(origin));
            session.Commit(origin);
            Vector3 center = Vector3.forward * 1.9f;
            var orbit = new RoomPoseSpace.Orbit();
            for (int i = 0; i <= 720; i++)
            {
                var turn = Quaternion.Euler(0, direction * i * .5f, 0);
                var pos = origin.position + origin.rotation * (center - turn * center);
                var q = origin.rotation * turn;
                var raw = new[] { pos.x, pos.y, -pos.z, -q.x, -q.y, q.z, q.w };
                Assert.True(RoomPoseSpace.TryConvert(raw, out var sample));
                Assert.False(session.Step(i / 30f, true, sample, false));
                Assert.AreEqual(RoomSession.Phase.Live, session.State);
                var rig = space.ToRig(sample);
                var toCenter = center - rig.position;
                Assert.That(toCenter.magnitude, Is.EqualTo(1.9f).Within(.0001f));
                Assert.Greater(Vector3.Dot(toCenter.normalized, rig.rotation * Vector3.forward), .9999f);
                orbit.Sample(-toCenter);
                Assert.That(orbit.Degrees, Is.EqualTo(-direction * i * .5f).Within(.01f));
            }
        }

        [Test]
        public void ViewedSidesSurviveGapsWithoutCreatingAFullOrbit()
        {
            var orbit = new RoomPoseSpace.Orbit();
            orbit.Observe(Vector3.back, Vector3.back);
            orbit.Observe(Vector3.left * .49f, Vector3.right);
            Assert.AreEqual(RoomPoseSpace.Sides.None, orbit.Viewed);
            orbit.Observe(Vector3.back, Vector3.forward);
            orbit.Observe(Vector3.right, Vector3.left);
            orbit.Reset();
            orbit.Observe(Vector3.forward, Vector3.back);
            orbit.Observe(Vector3.zero, Vector3.back);
            orbit.Observe(Vector3.left, Vector3.right);
            Assert.AreEqual(RoomPoseSpace.Sides.Front | RoomPoseSpace.Sides.Right |
                RoomPoseSpace.Sides.Back | RoomPoseSpace.Sides.Left, orbit.Viewed);
            Assert.AreEqual(0, orbit.Degrees);
            Assert.AreEqual(RoomPoseSpace.Sides.None, new RoomPoseSpace.Orbit().Viewed);
        }

        [TestCase(60, 80)]
        [TestCase(110, 110)]
        [TestCase(200, 190)]
        public void RoomPlacementLimits(int cm, int expected)
        {
            Assert.AreEqual(expected, RoomPoseSpace.ClampBoxCm(cm));
        }

        [Test]
        public void OrbitRejectsStationarySpinBacktrackingAndCrossingTheCenter()
        {
            var orbit = new RoomPoseSpace.Orbit();
            for (int i = 0; i <= 360; ++i)
                orbit.Sample(Vector3.back * (1.9f + .3f * Mathf.Sin(i)));
            Assert.AreEqual(0, orbit.Degrees);
            for (int i = 0; i <= 200; ++i)
                orbit.Sample(Quaternion.Euler(0, -i, 0) * Vector3.back);
            Assert.That(orbit.Degrees, Is.EqualTo(200).Within(.01f));
            for (int i = 200; i >= 0; --i)
                orbit.Sample(Quaternion.Euler(0, -i, 0) * Vector3.back);
            Assert.That(orbit.Degrees, Is.EqualTo(0).Within(.01f));
            orbit.Sample(Vector3.right);
            Assert.AreEqual(0, orbit.Degrees);
            orbit.Sample(Vector3.right + .2f * Vector3.forward);
            Assert.Greater(orbit.Degrees, 10);
            orbit.Sample(Vector3.zero);
            orbit.Sample(Vector3.forward);
            Assert.AreEqual(0, orbit.Degrees);
            orbit.Sample(Vector3.left * .2f + Vector3.forward);
            Assert.Greater(orbit.Degrees, 10);
            orbit.Reset();
            orbit.Sample(Vector3.right);
            Assert.AreEqual(0, orbit.Degrees);
        }
    }
}
