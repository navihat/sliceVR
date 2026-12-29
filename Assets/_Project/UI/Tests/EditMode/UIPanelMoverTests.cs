using NUnit.Framework;
using UnityEngine;

namespace SliceVR.UI.Tests
{
    public sealed class UIPanelMoverTests
    {
        private GameObject _rigGo;
        private GameObject _headGo;
        private UIPanelMover _mover;

        [SetUp]
        public void SetUp()
        {
            _rigGo = new GameObject("TestLabControlRig");
            _headGo = new GameObject("TestHead");
            _mover = _rigGo.AddComponent<UIPanelMover>();
            _mover.SetHeadTransform(_headGo.transform);
            _mover.CaptureInitialPose();
        }

        [TearDown]
        public void TearDown()
        {
            if (_mover != null && _mover.IsMoving)
            {
                _mover.EndMove(playSound: false);
            }
            if (_headGo != null) Object.DestroyImmediate(_headGo);
            if (_rigGo != null) Object.DestroyImmediate(_rigGo);
        }

        [Test]
        public void StepDistance_ClampsStrictlyBetweenMinAndMax()
        {
            Assert.That(_mover.CurrentDistance, Is.EqualTo(UIPanelMover.DefaultDistance).Within(1e-3f));

            for (var i = 0; i < 10; i++) _mover.StepDistance(-1);
            Assert.That(_mover.CurrentDistance, Is.EqualTo(UIPanelMover.MinDistance).Within(1e-3f));
            Assert.IsFalse(_mover.CanMoveCloser);
            Assert.IsFalse(_mover.StepDistance(-1));

            for (var i = 0; i < 20; i++) _mover.StepDistance(1);
            Assert.That(_mover.CurrentDistance, Is.EqualTo(UIPanelMover.MaxDistance).Within(1e-3f));
            Assert.IsFalse(_mover.CanMoveFarther);
            Assert.IsFalse(_mover.StepDistance(1));
        }

        [Test]
        public void BeginMove_HeadMovementResetsSettleTimer_HoldingStillPlacesPanel()
        {
            _mover.BeginMove();
            Assert.IsTrue(_mover.IsMoving);
            Assert.IsTrue(UIPanelMover.IsAnyPanelMoving);

            var rightForward = Vector3.right;
            _mover.StepMove(Vector3.zero, rightForward, 0.4f, selectPressed: false);
            _mover.StepMove(Vector3.zero, rightForward, 1.0f, selectPressed: false);
            Assert.IsTrue(_mover.IsMoving);

            // Xoay đầu mạnh -> đặt lại đồng hồ giữ yên
            var leftForward = Vector3.left;
            _mover.StepMove(Vector3.zero, leftForward, 0.1f, selectPressed: false);
            Assert.That(_mover.SettleProgress, Is.EqualTo(0f).Within(1e-3f));
            Assert.IsTrue(_mover.IsMoving);

            // Giữ yên đủ 1,5 giây -> tự đặt bảng xuống
            for (var i = 0; i < 16; i++)
            {
                _mover.StepMove(Vector3.zero, leftForward, 0.1f, selectPressed: false);
            }

            Assert.IsFalse(_mover.IsMoving);
            Assert.IsFalse(UIPanelMover.IsAnyPanelMoving);
            Assert.That(Vector3.Angle(_rigGo.transform.forward, leftForward), Is.LessThan(1f));
        }

        [Test]
        public void BeginMove_SelectPressedAfterGuard_PlacesPanelImmediately()
        {
            _mover.BeginMove();
            var dir = new Vector3(0f, 0f, -1f);

            // Trước guard 0,25s -> bỏ qua bấm Chọn để tránh đặt nhầm
            _mover.StepMove(Vector3.zero, dir, 0.1f, selectPressed: true);
            Assert.IsTrue(_mover.IsMoving);

            // Sau guard -> bấm Chọn đặt bảng ngay
            _mover.StepMove(Vector3.zero, dir, 0.25f, selectPressed: true);
            Assert.IsFalse(_mover.IsMoving);
            Assert.That(Vector3.Angle(_rigGo.transform.forward, dir), Is.LessThan(1f));
        }

        [Test]
        public void ResetToInitialPose_RestoresOriginRotationAndDefaultDistance()
        {
            _mover.StepDistance(2);
            _mover.BeginMove();
            _mover.StepMove(new Vector3(1f, 0f, 2f), Vector3.right, 0.5f, selectPressed: true);

            _mover.ResetToInitialPose();

            Assert.IsFalse(_mover.IsMoving);
            Assert.That(_mover.CurrentDistance, Is.EqualTo(UIPanelMover.DefaultDistance).Within(1e-3f));
            Assert.That(Vector3.Distance(_rigGo.transform.position, Vector3.zero), Is.LessThan(1e-4f));
            Assert.That(Quaternion.Angle(_rigGo.transform.rotation, Quaternion.identity), Is.LessThan(1e-3f));
        }
    }
}
