using System.Collections;
using NUnit.Framework;
using SliceVR.UI;
using SliceVR.XR;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SliceVR.Sandbox.Tests
{
    public sealed class RoomViewTests
    {
        [UnityTest]
        public IEnumerator WalkingChangesGraphProjectionButPreservesPanelsAndGaze()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Sandbox/Duy.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return new WaitForSecondsRealtime(.2f);
            var rig = Object.FindAnyObjectByType<GazePointer>().transform;
            var menu = Object.FindAnyObjectByType<ExhibitControls>();
            var lab = Object.FindAnyObjectByType<ControlPanelController>();
            var tools = Object.FindAnyObjectByType<GraphGazePanel>();
            var button = lab.GetComponentInChildren<GazeButton>();
            var box = Object.FindAnyObjectByType<GraphBoxManipulator>().transform;
            var graph = box.Find("Graph");
            var start = box.position;
            var scale = box.localScale;
            var labOffset = button.transform.position - rig.position;
            var menuOffset = menu.transform.position - rig.position;
            var toolsOffset = tools.Calibration.transform.position - rig.position;
            var eyes = rig.GetComponentsInChildren<Camera>();
            Assert.AreEqual(2, eyes.Length);
            rig.rotation = Quaternion.identity;

            float ProjectedWidth(Camera eye)
            {
                return eye.WorldToViewportPoint(graph.position + Vector3.right * .2f).x
                    - eye.WorldToViewportPoint(graph.position - Vector3.right * .2f).x;
            }

            var baseline = new[] { ProjectedWidth(eyes[0]), ProjectedWidth(eyes[1]) };
            foreach (float z in new[] { .4f, -.4f })
            {
                rig.position = Vector3.forward * z;
                // EditMode có thể chạy nhiều bước của coroutine trước LateUpdate trong cùng một frame.
                int frame = Time.frameCount;
                yield return new WaitUntil(() => Time.frameCount > frame);
                Assert.AreEqual(start, box.position);
                Assert.AreEqual(start, graph.position);
                Assert.AreEqual(scale, box.localScale);
                for (int i = 0; i < eyes.Length; ++i)
                {
                    float ratio = ProjectedWidth(eyes[i]) / baseline[i];
                    Assert.That(ratio, Is.EqualTo(start.z / (start.z - z)).Within(.001f));
                }
                Assert.Less(Vector3.Distance(labOffset, button.transform.position - rig.position), .0001f);
                Assert.Less(Vector3.Distance(toolsOffset, tools.Calibration.transform.position - rig.position), .0001f);
                Assert.Less(Vector3.Distance(menuOffset, menu.transform.position - rig.position), .0001f);
            }

            menu.SetHidden(true);
            rig.position += Vector3.right * .4f;
            rig.rotation = Quaternion.LookRotation(toolsOffset);
            yield return new WaitForSecondsRealtime(.1f);
            menu.SetHidden(false);
            yield return new WaitForSecondsRealtime(.1f);
            Assert.AreEqual(start, box.position);
            Assert.Less(Vector3.Distance(labOffset, button.transform.position - rig.position), .0001f);
            Assert.IsTrue(tools.Calibration.TryHit(new Ray(rig.position, rig.forward), 4, out _));
            yield return new ExitPlayMode();
        }
    }
}
