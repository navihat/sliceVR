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

            // Thử luôn phép đổi tọa độ Android và bù gốc bất kỳ trước khi chiếu qua hai mắt.
            var space = new RoomPoseSpace();
            var origin = new Pose(new Vector3(.1f, -.04f, .2f), Quaternion.Euler(0, 76, 0));
            Assert.True(space.Center(origin));
            void ApplySample(Vector3 position, Quaternion rotation)
            {
                var p = origin.position + origin.rotation * position;
                var q = origin.rotation * rotation;
                var raw = new[] { p.x, p.y, -p.z, -q.x, -q.y, q.z, q.w };
                Assert.True(RoomPoseSpace.TryConvert(raw, out var sample));
                var view = space.ToRig(sample);
                rig.SetLocalPositionAndRotation(view.position, view.rotation);
            }

            float ProjectedWidth(Camera eye)
            {
                return eye.WorldToViewportPoint(graph.position + Vector3.right * .2f).x
                    - eye.WorldToViewportPoint(graph.position - Vector3.right * .2f).x;
            }

            var baseline = new[] { ProjectedWidth(eyes[0]), ProjectedWidth(eyes[1]) };
            foreach (float z in new[] { .4f, -.4f })
            {
                ApplySample(Vector3.forward * z, Quaternion.identity);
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
            rig.GetComponent<DuySandbox>().EnableRoomView();
            var labels = graph.GetComponentsInChildren<TextMesh>();
            Assert.GreaterOrEqual(labels.Length, 3);
            var center = new Vector3(start.x, 0, start.z);
            foreach (int direction in new[] { 1, -1 })
            {
                for (int i = 0; i <= 12; i++)
                {
                    var yaw = Quaternion.Euler(0, direction * i * 30, 0);
                    ApplySample(center - yaw * Vector3.forward * 1.9f, yaw);
                    int frame = Time.frameCount;
                    yield return new WaitUntil(() => Time.frameCount > frame);
                    Assert.AreEqual(start, graph.position);
                    foreach (var eye in eyes)
                    {
                        var projection = eye.WorldToViewportPoint(graph.position);
                        Assert.That(projection.x, Is.InRange(.4f, .6f));
                        Assert.That(projection.z, Is.EqualTo(1.9f).Within(.001f));
                    }
                    foreach (var label in labels)
                        Assert.Greater(Vector3.Dot(label.transform.forward, rig.forward), .999f);
                    if (i != 6 && i != 12) continue;
                    // Gọi từ sau khi bảng cũ vẫn đang mở và sau khi chủ động ẩn.
                    if (direction == 1) menu.SetHidden(true);
                    rig.rotation = yaw * Quaternion.Euler(-29, 0, 0);
                    yield return new WaitForSecondsRealtime(.15f);
                    var show = menu.transform.Find("Hiện bảng").GetComponent<GazeTarget>();
                    Assert.IsTrue(show.isActiveAndEnabled);
                    Assert.IsTrue(show.TryHit(new Ray(rig.position, rig.forward), 4, out _));
                    // Dùng chính đường nhìn giữ trên Rig, tránh gọi thẳng UnityEvent của nút.
                    float deadline = Time.realtimeSinceStartup + 4f;
                    while (show.isActiveAndEnabled && Time.realtimeSinceStartup < deadline) yield return null;
                    Assert.False(show.isActiveAndEnabled);
                    Assert.False(menu.Hidden);
                    Assert.Less(Vector3.Distance(yaw * labOffset, button.transform.position - rig.position), .0001f);
                    Assert.IsTrue(tools.Calibration.TryHit(new Ray(rig.position, yaw * toolsOffset), 4, out _));
                }
            }
            yield return new ExitPlayMode();
        }
    }
}
