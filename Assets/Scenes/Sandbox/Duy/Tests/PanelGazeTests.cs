using NUnit.Framework;
using SliceVR.UI;
using SliceVR.XR;
using UnityEngine;

namespace SliceVR.Sandbox.Tests
{
    public class PanelGazeTests
    {
        private static GazeButton Button(Transform parent, GazeSession session, Vector2 position, int order)
        {
            var item = new GameObject("Button", typeof(BoxCollider), typeof(GazeButton));
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            var button = item.GetComponent<GazeButton>();
            button.BindGaze(null, order);
            session.Register(button);
            return button;
        }

        [Test]
        public void StickNavigatesTiltedPanelSkipsDisabledAndReturnsToGraphAfterSelect()
        {
            var root = new GameObject("Panel");
            try
            {
                root.transform.rotation = Quaternion.Euler(22, 34, 0);
                var session = new GazeSession();
                var first = Button(root.transform, session, Vector2.zero, 0);
                var up = Button(root.transform, session, Vector2.up, 1);
                var right = Button(root.transform, session, Vector2.right * 2, 2);
                Button(root.transform, session, Vector2.right, 3).SetInteractable(false);
                int count = 0;
                right.Clicked += () => count++;
                bool Move(Vector2 axis, float seconds = .02f) =>
                    session.StepInput(null, seconds, new VRControlFrame { RotateRaw = axis });

                Assert.IsFalse(Move(Vector2.up));
                Move(Vector2.zero);
                session.StepInput(null, 0f, new VRControlFrame { TabDown = true });
                Assert.AreSame(first, session.TabTarget);
                Assert.IsTrue(Move(Vector2.up));
                Assert.AreSame(up, session.TabTarget);
                Move(Vector2.down);
                Assert.AreSame(first, session.TabTarget);
                Move(Vector2.right);
                Assert.AreSame(right, session.TabTarget);
                Move(Vector2.left);
                Assert.AreSame(first, session.TabTarget);
                Move(Vector2.right);
                Move(Vector2.right, 2f);
                Assert.AreEqual(0, count);
                session.StepInput(null, 0f, new VRControlFrame { SelectDown = true, RotateRaw = Vector2.right });
                Assert.AreEqual(1, count);
                Assert.IsTrue(Move(Vector2.right));
                Move(Vector2.zero);
                Assert.IsFalse(Move(Vector2.right));
                Assert.IsNull(session.TabTarget);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void StickFromGazeCancelsDwellAndRepeatsOnlyAfterDelay()
        {
            var root = new GameObject("Panel");
            try
            {
                var session = new GazeSession();
                var first = Button(root.transform, session, Vector2.zero, 0);
                var middle = Button(root.transform, session, Vector2.right, 1);
                var last = Button(root.transform, session, Vector2.right * 2, 2);
                session.StepInput(first, 1.45f, default);
                var stick = new VRControlFrame { RotateRaw = Vector2.right };
                Assert.IsTrue(session.StepInput(first, .1f, stick));
                Assert.AreSame(middle, session.TabTarget);
                Assert.AreEqual(0f, session.Progress);
                session.StepInput(first, .25f, stick);
                Assert.AreSame(middle, session.TabTarget);
                session.StepInput(first, .25f, stick);
                Assert.AreSame(last, session.TabTarget);
                session.SetMode(InteractionMode.GazeOnly);
                session.StepInput(first, .5f, stick);
                Assert.AreSame(first, session.Focus);
                Assert.IsNull(session.TabTarget);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void CalibrationAcceptsStickWithoutTabAndGraphKeepsAnExistingGesture()
        {
            var root = new GameObject("Panel");
            try
            {
                var session = new GazeSession();
                var first = Button(root.transform, session, Vector2.zero, 0);
                var last = Button(root.transform, session, Vector2.down, 1);
                var stick = new VRControlFrame { RotateRaw = Vector2.down };
                Assert.IsTrue(session.StepInput(null, .1f, stick, panelOnly: true));
                Assert.AreSame(first, session.TabTarget);
                session.StepInput(null, .1f, default, panelOnly: true);
                session.StepInput(null, .1f, stick, panelOnly: true);
                Assert.AreSame(last, session.TabTarget);
                session.Clear();
                Assert.IsFalse(session.StepInput(null, .1f, stick));
                Assert.IsFalse(session.StepInput(first, .1f, stick));
                Assert.IsNull(session.TabTarget);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void LabButtonUsesTheSameSessionForDwellAndController()
        {
            var root = new GameObject("Test button", typeof(BoxCollider), typeof(GazeButton));
            try
            {
                root.transform.position = Vector3.forward * 2;
                Physics.SyncTransforms();
                var button = root.GetComponent<GazeButton>();
                var session = new GazeSession();
                button.BindGaze(null, 3);
                session.Register(button);
                int count = 0;
                button.Clicked += () => count++;
                var ray = new Ray(Vector3.zero, Vector3.forward);
                var hit = session.HitTest(ray, 4, out _);
                Assert.AreSame(button, hit);
                session.Step(hit, 1.4f);
                Assert.AreEqual(0, count);
                session.Step(hit, .2f);
                session.Step(hit, 2f);
                Assert.AreEqual(1, count);
                session.Step(null, .1f);
                session.Step(null, .1f, tabDown: true);
                Assert.IsTrue(button.IsHovered);
                session.Step(null, .1f, selectDown: true);
                Assert.AreEqual(2, count);
                button.SetInteractable(false);
                Assert.IsNull(session.HitTest(ray, 4, out _));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
