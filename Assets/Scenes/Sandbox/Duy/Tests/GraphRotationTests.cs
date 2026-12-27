using NUnit.Framework;
using UnityEngine;
using SliceVR.XR;
using SliceVR.Core;
using SliceVR.Sandbox;
using Target = SliceVR.Sandbox.GraphRotation.Target;

namespace SliceVR.Sandbox.Tests
{
    public class GraphRotationTests
    {
        private GraphRotation _rotation;
        private VRControlsProfile _profile;
        private GazeSession _session;
        private Button[] _buttons;

        private sealed class Button : IGazeTarget
        {
            public Target Direction;
            public GraphRotationTests Owner;
            public bool IsAvailable => true;
            public int TabOrder => (int)Direction;
            public GazeMode Mode => Owner._profile.rotationMode == RotationMode.Smooth && Direction != Target.Reset
                ? GazeMode.Run : GazeMode.Select;
            public void OnGazeSelect() => Owner._rotation.Select(Direction, Owner._profile);
            public void OnGazeStay(float seconds) => Owner._rotation.Run(Direction, Owner._profile, seconds);
            public void OnGazeEnter() { }
            public void OnGazeExit() { }
            public void OnGazeProgress(float progress) { }
            public void OnTabFocus(bool focused) { }
            public bool TryHit(Ray ray, float maxDistance, out float distance)
            {
                distance = 0;
                return false;
            }
        }

        [SetUp]
        public void SetUp()
        {
            _rotation = new GraphRotation();
            _profile = new VRControlsProfile();
            _session = new GazeSession();
            _buttons = new Button[6];
            for (int i = 1; i <= 5; i++)
            {
                _buttons[i] = new Button { Direction = (Target)i, Owner = this };
                _session.Register(_buttons[i]);
            }
        }

        private void Step(VRControlFrame input, VRControlsProfile profile, Target target, float dt)
        {
            bool onPanel = _session.StepInput(_buttons[(int)target], dt, input);
            if (!onPanel && _session.TabTarget == null) _rotation.Stick(input, profile, dt);
        }

        private void Look(Target target, float dt) => Step(default, _profile, target, dt);

        private void Tab(Target gaze = Target.None) =>
            Step(new VRControlFrame { TabDown = true }, _profile, gaze, 0.016f);

        private void Select(Target gaze = Target.None) =>
            Step(new VRControlFrame { SelectDown = true }, _profile, gaze, 0.016f);

        private void ExpectOffset(float pitch, float yaw)
        {
            Assert.That(Quaternion.Angle(Quaternion.Euler(pitch, yaw, 0), _rotation.Offset), Is.LessThan(0.05f));
        }

        [Test]
        public void TabCyclesWithoutRotatingOrAutoActivating()
        {
            foreach (var target in new[] { Target.Left, Target.Up, Target.Reset, Target.Down, Target.Right, Target.Left })
            {
                Tab();
                Assert.AreEqual(target, ((_session.TabTarget as Button)?.Direction ?? Target.None));
                Step(new VRControlFrame { TabHeld = true }, _profile, Target.None, 2f);
                Assert.AreEqual(target, ((_session.TabTarget as Button)?.Direction ?? Target.None));
            }
            ExpectOffset(0, 0);
        }

        [Test]
        public void SelectActivatesOnceAndResetRestoresBothAxes()
        {
            Tab();
            Select();
            Step(new VRControlFrame { SelectHeld = true }, _profile, Target.None, 2f);
            ExpectOffset(0, -15);
            Tab();
            Select();
            ExpectOffset(-15, -15);
            Tab();
            Select();
            ExpectOffset(0, 0);
        }

        [Test]
        public void TabCancelsDwellAndASecondGazeRestoresHandsFreeControl()
        {
            Look(Target.Right, 1.4f);
            Tab(Target.Right);
            Look(Target.Right, 2f);
            ExpectOffset(0, 0);
            Select(Target.Right);
            ExpectOffset(0, -15);
            Look(Target.None, 0.1f);
            Look(Target.Reset, 1.6f);
            Assert.AreEqual(Target.None, ((_session.TabTarget as Button)?.Direction ?? Target.None));
            ExpectOffset(0, 0);
        }

        [Test]
        public void DirectSelectUsesSnapAngleAndDoesNotRepeatFromDwell()
        {
            _profile.rotationMode = RotationMode.SnapTurn;
            _profile.snapAngleDegrees = 45;
            Look(Target.Down, 0.5f);
            Select(Target.Down);
            Look(Target.Down, 2f);
            ExpectOffset(45, 0);
            _session.Clear();
            Select();
            ExpectOffset(45, 0);
        }

        [Test]
        public void TabReservesStickUntilConfirmationAndRelease()
        {
            Tab();
            Step(new VRControlFrame { RotateRaw = Vector2.right, RotateSmooth = Vector2.right },
                _profile, Target.None, 0.1f);
            Assert.AreEqual(Target.Left, (_session.TabTarget as Button)?.Direction);
            ExpectOffset(0, 0);
            Select();
            Step(new VRControlFrame { RotateRaw = Vector2.right, RotateSmooth = Vector2.right },
                _profile, Target.None, 0.1f);
            Assert.IsNull(_session.TabTarget);
            ExpectOffset(0, -6);
        }

        [Test]
        public void JoystickUsesSmoothedValueAndInterruptsGaze()
        {
            Look(Target.Left, 1.4f);
            var input = new VRControlFrame { RotateRaw = Vector2.right, RotateSmooth = Vector2.right * 0.25f };
            Step(input, _profile, Target.None, 0.2f);
            ExpectOffset(0, 4.5f);
            Assert.AreEqual(0, _session.Progress);
            Look(Target.Left, 0.5f);
            ExpectOffset(0, 4.5f);
        }

        [Test]
        public void GazeRequiresUninterruptedDwellAndStopsOnExit()
        {
            Look(Target.Left, 1);
            Look(Target.None, 0.01f);
            Look(Target.Left, 1);
            Look(Target.Right, 1);
            ExpectOffset(0, 0);
            Look(Target.Right, 0.7f);
            Look(Target.None, 1);
            ExpectOffset(0, 9);
            Look(Target.Reset, 1.5f);
            ExpectOffset(0, 0);
        }

        [Test]
        public void GazeAndStickCannotFlipGraphOver()
        {
            Look(Target.Up, 4);
            ExpectOffset(-80, 0);
            var input = new VRControlFrame { RotateSmooth = Vector2.down };
            Step(input, _profile, Target.None, 2);
            ExpectOffset(80, 0);
        }

        [Test]
        public void SnapUsesOnlyThePulseAndOneStepPerGaze()
        {
            _profile.rotationMode = RotationMode.SnapTurn;
            var input = new VRControlFrame { SnapTurnDeltaDegrees = -30, RotateSmooth = Vector2.left };
            Step(input, _profile, Target.None, 0.2f);
            ExpectOffset(0, -30);
            Look(Target.Up, 1.5f);
            Look(Target.Up, 1.5f);
            ExpectOffset(-30, -30);
            Look(Target.None, 0.1f);
            Look(Target.Up, 1.5f);
            ExpectOffset(-60, -30);
        }
    }
}
