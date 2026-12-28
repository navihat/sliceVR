using NUnit.Framework;
using UnityEngine;

namespace SliceVR.XR.Tests
{
    public sealed class GraphBoxManipulatorMathTests
    {
        [TestCase(-45f, 315f)]
        [TestCase(360f, 0f)]
        [TestCase(765f, 45f)]
        public void YawWraps(float angle, float expected) =>
            Assert.AreEqual(expected, GraphBoxManipulatorMath.Yaw(angle));

        [TestCase(-90f, -75f)]
        [TestCase(34f, 34f)]
        [TestCase(120f, 75f)]
        public void PitchCannotFlip(float angle, float expected) =>
            Assert.AreEqual(expected, GraphBoxManipulatorMath.Pitch(angle));

        [TestCase(-1f, 2f, .6f)]
        [TestCase(5f, 2f, 1.4f)]
        [TestCase(2f, 1f, 1f)]
        [TestCase(2f, .7f, .4f)]
        [TestCase(1f, .4f, 0f)]
        public void ZoomRespectsEyeClearance(float request, float distance, float expected)
        {
            var scale = GraphBoxManipulatorMath.SafeScale(request, .6f, 1.4f, .5f, distance);
            Assert.AreEqual(expected, scale, .0001f);
        }

        [Test]
        public void AbsoluteYawPreservesPitchAndDoesNotApplyTwice()
        {
            var root = new GameObject("Graph box");
            try
            {
                var box = root.AddComponent<GraphBoxManipulator>();
                typeof(GraphBoxManipulator).GetMethod("Awake", System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic).Invoke(box, null);
                box.RotateStep(0, 1);
                int updates = 0;
                box.YawChanged += _ => updates++;
                box.SetModelRotationYaw(-45f);
                box.SetModelRotationYaw(315f);
                Assert.AreEqual(315f, box.Yaw);
                Assert.AreEqual(45f, box.Pitch);
                Assert.AreEqual(1, updates);
                Assert.Less(Quaternion.Angle(Quaternion.Euler(45f, -45f, 0f), root.transform.rotation), .1f);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void StickRepeatsOnlyAfterCooldownAndRearmsOnRelease()
        {
            var root = new GameObject("Shortcut test");
            try
            {
                var bridge = root.AddComponent<VRParkShortcutBridge>();
                Assert.AreEqual(Vector2Int.right, bridge.ReadStep(Vector2.right, 0));
                Assert.AreEqual(Vector2Int.zero, bridge.ReadStep(Vector2.right, .15f));
                Assert.AreEqual(Vector2Int.right, bridge.ReadStep(Vector2.right, .41f));
                Assert.AreEqual(Vector2Int.zero, bridge.ReadStep(Vector2.zero, .42f));
                Assert.AreEqual(Vector2Int.right, bridge.ReadStep(Vector2.right, .43f));
                Assert.AreEqual(Vector2Int.down, bridge.ReadStep(new Vector2(.2f, -.9f), .44f));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
