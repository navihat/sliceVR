using NUnit.Framework;
using SliceVR.UI;
using SliceVR.XR;
using UnityEngine;

namespace SliceVR.Sandbox.Tests
{
    public class PanelGazeTests
    {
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
