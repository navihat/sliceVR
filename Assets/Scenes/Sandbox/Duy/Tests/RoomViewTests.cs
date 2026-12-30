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
        [TestCase(.39f, .29f, true)]
        [TestCase(.41f, .1f, false)]
        [TestCase(.2f, .31f, false)]
        public void TwoShortTapsAreRequiredAndConsumedOnce(float gap, float duration, bool expected)
        {
            var taps = new DoubleTapDetector();
            Assert.False(taps.Sample(true, 0));
            Assert.False(taps.Sample(false, .1f));
            float next = .1f + gap;
            Assert.False(taps.Sample(true, next));
            Assert.False(taps.Sample(true, next + duration / 2));
            Assert.AreEqual(expected, taps.Sample(false, next + duration));
            if (!expected) return;
            Assert.False(taps.Sample(true, next + duration + .05f));
            Assert.False(taps.Sample(false, next + duration + .1f));
        }

        [Test]
        public void CancelOrPauseForgetsPendingTap()
        {
            var taps = new DoubleTapDetector();
            taps.Sample(true, 0);
            taps.Sample(false, .1f);
            taps.Reset();
            taps.Sample(true, .2f);
            Assert.False(taps.Sample(false, .3f));
        }

        [TestCase(.69f, .71f, false)]
        [TestCase(.71f, .69f, false)]
        [TestCase(.70f, .70f, true)]
        public void BoxMustClearBothEyes(float left, float right, bool expected)
        {
            Assert.AreEqual(expected, DuyRoomBox.ClearOfEyes(Vector3.zero,
                Vector3.left * left, Vector3.right * right));
        }

        [Test]
        public void ViewedSidesKeepTheSameDisplayOrder()
        {
            Assert.AreEqual("Đã xem 0/4", DuyRoomStatusView.FormatProgress(0));
            Assert.AreEqual("Đã xem 2/4 · Phải · Sau",
                DuyRoomStatusView.FormatProgress(RoomPoseSpace.Sides.Back | RoomPoseSpace.Sides.Right));
        }

        [UnityTest]
        public IEnumerator ClosingControllerViewsDiscardsUnsavedRotation()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Sandbox/Duy.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var router = VRControlsRouter.Instance;
            var settings = new GameObject("Settings").AddComponent<VRControlsSettingsUI>();
            settings.Open();
            var original = router.ActiveProfile.invertH;
            settings.Draft.invertH = !original;
            settings.VrAvailable = true;
            settings.ShowVr(true);
            Assert.True(settings.InVr);
            settings.ShowVr(false);
            Assert.AreNotEqual(original, settings.Draft.invertH);
            settings.ToggleAxes();
            Assert.True(settings.Setup.DetectingAxes);
            settings.ToggleAxes();
            Assert.False(settings.Setup.DetectingAxes);
            settings.Close();
            Assert.False(router.SettingsModalOpen);
            settings.Open();
            Assert.AreEqual(original, settings.Draft.invertH);
            settings.Close();
            Object.Destroy(settings.gameObject);
            yield return new ExitPlayMode();
        }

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
            var front = box.Find("Front mark");
            var back = box.Find("Back mark");
            var surface = graph.GetComponent<MeshFilter>().sharedMesh.vertices;
            int side = Mathf.RoundToInt(Mathf.Sqrt(surface.Length));
            var nearVertex = surface[side / 2];
            var farVertex = surface[(side - 1) * side + side / 2];
            Assert.Less(nearVertex.z, farVertex.z);
            Assert.IsNotNull(front);
            Assert.IsNotNull(back);
            Assert.IsFalse(box.IsChildOf(rig));
            Assert.IsFalse(graph.IsChildOf(menu.transform.parent));
            ApplySample(Vector3.zero, Quaternion.identity);
            var screenStart = new[] { eyes[0].WorldToViewportPoint(start), eyes[1].WorldToViewportPoint(start) };
            foreach (var axis in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down })
            {
                ApplySample(axis * .3f, Quaternion.identity);
                int frame = Time.frameCount;
                yield return new WaitUntil(() => Time.frameCount > frame);
                Assert.AreEqual(start, graph.position);
                for (int i = 0; i < eyes.Length; ++i)
                {
                    var delta = eyes[i].WorldToViewportPoint(graph.position) - screenStart[i];
                    Assert.Less(Vector3.Dot(delta, axis), -.04f);
                    Assert.Less(Mathf.Abs(delta.z), .0001f);
                    Assert.That(ProjectedWidth(eyes[i]), Is.EqualTo(baseline[i]).Within(.0001f));
                }
            }
            foreach (int direction in new[] { 1, -1 })
            {
                for (int i = 0; i <= 12; i++)
                {
                    var yaw = Quaternion.Euler(0, direction * i * 30, 0);
                    ApplySample(center - yaw * Vector3.forward * 1.9f, yaw);
                    int frame = Time.frameCount;
                    yield return new WaitUntil(() => Time.frameCount > frame);
                    Assert.AreEqual(start, graph.position);
                    Assert.Less(Quaternion.Angle(Quaternion.identity, box.rotation), .01f);
                    // Góc nhìn thực trong hệ tọa độ của hộp.
                    Vector3 localEye = box.InverseTransformPoint(rig.position);
                    float expected = -direction * i * 30;
                    float around = Mathf.Atan2(localEye.x, -localEye.z) * Mathf.Rad2Deg;
                    Assert.Less(Mathf.Abs(Mathf.DeltaAngle(expected, around)), .01f);
                    foreach (var eye in eyes)
                    {
                        var projection = eye.WorldToViewportPoint(graph.position);
                        Assert.That(projection.x, Is.InRange(.4f, .6f));
                        Assert.That(projection.z, Is.EqualTo(1.9f).Within(.001f));
                        var a = eye.WorldToViewportPoint(front.position);
                        var b = eye.WorldToViewportPoint(back.position);
                        // Hai đỉnh mặt cong thật cũng phải đổi bên và đổi thứ tự chiều sâu như khung.
                        var v1 = eye.WorldToViewportPoint(graph.TransformPoint(nearVertex));
                        var v2 = eye.WorldToViewportPoint(graph.TransformPoint(farVertex));
                        if (i % 3 == 0)
                        {
                            if (i % 6 == 0) Assert.Greater((v1.z - v2.z) * (a.z - b.z), 0f);
                            else Assert.Greater((v1.x - v2.x) * (a.x - b.x), 0f);
                        }
                        if (i == 0 || i == 12) Assert.Less(a.z, b.z);
                        if (i == 6) Assert.Greater(a.z, b.z);
                        if (i == 3) Assert.Greater((a.x - b.x) * direction, .10f);
                        if (i == 9) Assert.Less((a.x - b.x) * direction, -.10f);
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
            ApplySample(Vector3.zero, Quaternion.identity);
            menu.transform.parent.rotation = Quaternion.identity;
            yield return new WaitForSecondsRealtime(.15f);
            var row = menu.transform.Find("Khoảng cách hộp");
            Assert.AreEqual(5, row.childCount);
            var pointer = rig.GetComponent<GazePointer>();
            pointer.Mode = InteractionMode.GazeOnly;
            var gaze = row.GetChild(1).GetComponent<GazeTarget>();
            rig.rotation = Quaternion.LookRotation(gaze.transform.position - rig.position);
            float limit = Time.realtimeSinceStartup + 4f;
            while (box.position.z > .81f && Time.realtimeSinceStartup < limit) yield return null;
            Assert.That(box.position.z, Is.EqualTo(.8f).Within(.001f));
            Assert.AreEqual(box.position, graph.position);
            Assert.AreEqual(Vector3.zero, rig.position);
            Assert.Greater(box.localScale.x, 0);
            Assert.Less(box.localScale.x, scale.x);
            var input = new GazeSession();
            input.SetMode(InteractionMode.ControllerOnly);
            foreach (Transform child in row) input.Register(child.GetComponent<GazeTarget>());
            input.StepInput(null, .02f, new VRControlFrame { TabDown = true });
            input.StepInput(null, .02f, new VRControlFrame { RotateRaw = Vector2.right });
            Assert.AreSame(gaze, input.TabTarget);
            input.StepInput(null, .02f, default);
            input.StepInput(null, .02f, new VRControlFrame { RotateRaw = Vector2.right });
            input.StepInput(null, .02f, new VRControlFrame { SelectDown = true });
            Assert.That(box.position.z, Is.EqualTo(1.2f).Within(.001f));
            row.GetChild(4).GetComponent<GazeTarget>().OnGazeSelect();
            Assert.That(box.position.z, Is.EqualTo(1.3f).Within(.001f));
            row.GetChild(0).GetComponent<GazeTarget>().OnGazeSelect();
            Assert.That(box.position.z, Is.EqualTo(1.2f).Within(.001f));
            row.GetChild(3).GetComponent<GazeTarget>().OnGazeSelect();
            Assert.AreEqual(start, box.position);
            Assert.AreEqual(scale, box.localScale);
            menu.SetHidden(true);
            Assert.False(gaze.IsAvailable);
            menu.SetHidden(false);
            Assert.True(gaze.IsAvailable);
            yield return new ExitPlayMode();
        }
    }
}
