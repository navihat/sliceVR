using NUnit.Framework;
using SliceVR.Core;
using UnityEngine;

namespace SliceVR.XR.Tests
{
    public sealed class GazeSessionTests
    {
        private sealed class Target : IGazeTarget
        {
            public bool IsAvailable { get; set; } = true;
            public int TabOrder { get; set; }
            public GazeMode Mode { get; set; }
            public float Distance = 2f;
            public int Enters, Exits, Clicks;
            public float Seconds, Progress;
            public bool Highlighted;
            public void OnGazeEnter() => Enters++;
            public void OnGazeExit() => Exits++;
            public void OnGazeProgress(float progress) => Progress = progress;
            public void OnGazeSelect() => Clicks++;
            public void OnGazeStay(float seconds) => Seconds += seconds;
            public void OnTabFocus(bool focused) => Highlighted = focused;
            public bool TryHit(Ray ray, float maxDistance, out float distance)
            {
                distance = Distance;
                return true;
            }
        }

        [Test]
        public void ControllerOnlyIgnoresGazeAndKeepsTabWhenLookingAround()
        {
            var session = new GazeSession();
            var first = new Target();
            var second = new Target { TabOrder = 1 };
            session.Register(first);
            session.Register(second);
            session.SetMode(InteractionMode.ControllerOnly);
            session.Step(first, 3);
            session.Step(first, 0, selectDown: true);
            Assert.IsNull(session.Focus);
            Assert.AreEqual(0, first.Clicks);
            session.Step(null, 0, tabDown: true);
            session.Step(second, 3);
            session.Step(second, 0, selectDown: true);
            Assert.AreEqual(1, first.Clicks);
            Assert.AreEqual(0, second.Clicks);
        }

        [Test]
        public void GazeOnlyIgnoresShortcutAndStickAndSwitchClearsOldProgress()
        {
            var session = new GazeSession();
            var target = new Target();
            session.Register(target);
            session.Step(target, 1);
            session.SetMode(InteractionMode.GazeOnly);
            session.Step(target, 1, tabDown: true, selectDown: true, rotating: true);
            Assert.AreEqual(0, target.Clicks);
            Assert.IsNull(session.TabTarget);
            session.Step(target, .5f, rotating: true);
            Assert.AreEqual(1, target.Clicks);
            session.SetMode(InteractionMode.Combined);
            Assert.IsNull(session.Focus);
            session.Step(null, 0, tabDown: true);
            Assert.AreSame(target, session.TabTarget);
        }

        [Test]
        public void SelectOnceUntilExitAndResetProgress()
        {
            var s = new GazeSession();
            var target = new Target();
            int notifications = 0;
            s.Selected += t => { Assert.AreSame(target, t); notifications++; };
            s.Step(target, 0.75f);
            Assert.AreEqual(0.5f, target.Progress);
            s.Step(target, 0.75f);
            s.Step(target, 2f);
            Assert.AreEqual(1, target.Clicks);
            Assert.AreEqual(1, target.Enters);
            s.Step(null, 1);
            Assert.AreEqual(0, target.Progress);
            Assert.AreEqual(1, target.Exits);
            s.Step(target, 1.5f);
            Assert.AreEqual(2, target.Clicks);
            Assert.AreEqual(2, notifications);
        }

        [Test]
        public void RunDoesNotSpendDwellTimeOrContinueAfterExit()
        {
            var s = new GazeSession();
            var run = new Target { Mode = GazeMode.Run };
            s.Step(run, 1);
            s.Step(run, .75f);
            s.Step(run, .5f);
            s.Step(null, 2);
            Assert.AreEqual(.75f, run.Seconds);
            Assert.AreEqual(0, run.Clicks);
            Assert.AreEqual(1, run.Exits);
        }

        [Test]
        public void SwitchingTargetOrPausingCancelsPartialDwell()
        {
            var s = new GazeSession();
            var first = new Target();
            var second = new Target();
            s.Step(first, 1.4f);
            s.Step(second, .8f);
            s.Clear();
            s.Step(second, .8f);
            Assert.AreEqual(0, first.Clicks + second.Clicks);
            Assert.AreEqual(1, first.Exits);
            Assert.AreEqual(2, second.Enters);
        }

        [Test]
        public void TabUsesOrderSkipsDisabledAndUnregisterClearsFocus()
        {
            var s = new GazeSession();
            var a = new Target { TabOrder = 1 };
            var b = new Target { TabOrder = 2, IsAvailable = false };
            var c = new Target { TabOrder = 3 };
            s.Register(c);
            s.Register(a);
            s.Register(b);
            s.Register(a);
            s.Step(null, 0, tabDown: true);
            Assert.IsTrue(a.Highlighted);
            s.Step(null, 0, tabDown: true, selectDown: true);
            Assert.IsFalse(a.Highlighted);
            Assert.AreEqual(1, c.Clicks);
            s.Unregister(c);
            Assert.IsFalse(c.Highlighted);
            s.Step(a, 1);
            s.Unregister(a);
            Assert.IsNull(s.Focus);
            Assert.AreEqual(0, s.Progress);
            s.Step(null, .2f, tabDown: true);
            Assert.IsNull(s.TabTarget);
        }

        [Test]
        public void NearestAvailableHitWinsWithinRange()
        {
            var s = new GazeSession();
            var a = new Target();
            var b = new Target { Distance = 1 };
            s.Register(a);
            s.Register(b);
            Assert.AreSame(b, s.HitTest(default, 3, out float d));
            Assert.AreEqual(1, d);
            b.IsAvailable = false;
            Assert.AreSame(a, s.HitTest(default, 3, out _));
            Assert.IsNull(s.HitTest(default, 1, out _));
        }

        [Test]
        public void ToleranceOnlyRetainsExistingHitAndCannotWalkAwayOrMaskAnotherButton()
        {
            var session = new GazeSession { ToleranceDegrees = 1f };
            var a = new Target();
            var b = new Target { IsAvailable = false };
            session.Register(a);
            session.Register(b);
            Ray Aim(float degrees) => new Ray(Vector3.zero, Quaternion.Euler(0, degrees, 0) * Vector3.forward);
            session.Step(session.HitTest(Aim(0), 4, out _), .4f);
            a.Distance = 10;
            session.Step(session.HitTest(Aim(.8f), 4, out _), .4f);
            Assert.AreSame(a, session.Focus);
            Assert.IsNull(session.HitTest(Aim(1.4f), 4, out _));
            b.IsAvailable = true;
            Assert.AreSame(b, session.HitTest(Aim(.9f), 4, out _));
            session.Clear();
            b.IsAvailable = false;
            Assert.IsNull(session.HitTest(Aim(.9f), 4, out _));
        }

        [Test]
        public void FadeCancelsPartialDwellButKeepsCompletedSelectLatched()
        {
            var s = new GazeSession();
            var t = new Target { Mode = GazeMode.Select };
            s.Step(t, 1.4f);
            s.CancelDwell();
            Assert.AreEqual(0f, s.Progress);
            s.Step(t, .2f);
            Assert.AreEqual(0, t.Clicks);
            s.Step(t, 1.4f);
            s.CancelDwell();
            s.Step(t, 2f);
            Assert.AreEqual(1, t.Clicks);
        }

        [Test]
        public void DirectClickBlocksFollowingDwellAndStickInterruptsRun()
        {
            var s = new GazeSession();
            var t = new Target { Mode = GazeMode.Run };
            s.Step(t, 1.49f);
            s.Step(t, .2f, selectDown: true);
            s.Step(t, 5);
            Assert.AreEqual(1, t.Clicks);
            Assert.AreEqual(0, t.Seconds);
            s.Step(null, .2f);
            s.Step(t, 2);
            s.Step(t, .5f, rotating: true);
            Assert.AreEqual(.5f, t.Seconds);
            Assert.AreEqual(0, s.Progress);
        }
    }
}
