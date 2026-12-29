using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace SliceVR.XR.Tests
{
    public sealed class StereoCalibrationTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        // EditMode không chạy vòng lặp Update. Tiến thẳng đến khung hình đen rồi kết thúc fade.
        private static void CompleteFade(ViewFade fade, StereoControl control)
        {
            Assert.IsTrue(control.IsSwitching);
            typeof(ViewFade).GetField("_elapsed", Private).SetValue(fade, .15f);
            typeof(ViewFade).GetMethod("Update", Private).Invoke(fade, null);
            fade.Cancel(control);
        }

        [Test]
        public void FixedProfileDoesNotAccumulateAndSurvivesMonoButNotSingleScreen()
        {
            var rig = new GameObject("Calibration rig");
            Camera Eye(string name, float x, float start)
            {
                var camera = new GameObject(name).AddComponent<Camera>();
                camera.transform.SetParent(rig.transform, false);
                camera.transform.localPosition = Vector3.right * x;
                camera.rect = new Rect(start, 0, .5f, 1);
                camera.fieldOfView = 80;
                return camera;
            }
            try
            {
                var a = Eye("Left", -.032f, 0);
                var b = Eye("Right", .032f, .5f);
                var control = rig.AddComponent<StereoControl>();
                control.Bind(a, b);
                typeof(StereoControl).GetMethod("Start", Private).Invoke(control, null);
                var fade = rig.GetComponent<ViewFade>();
                // Giả lập đúng mẫu máy trên Editor, không dùng cấu hình lưu của người kiểm thử.
                typeof(StereoControl).GetField("_profile", Private).SetValue(control, StereoOptics.DefaultFor("Pixel 4 XL"));
                var refresh = typeof(StereoControl).GetMethod("RefreshProjection", Private);
                refresh.Invoke(control, null);
                var projection = a.projectionMatrix;
                if (Screen.width > Screen.height)
                {
                    Assert.That(projection.m02, Is.EqualTo(-3.75f / 36).Within(.0001f));
                    Assert.That(b.projectionMatrix.m02, Is.EqualTo(-projection.m02).Within(.0001f));
                }
                refresh.Invoke(control, null);
                Assert.AreEqual(projection, a.projectionMatrix);
                control.SetStereo(false);
                CompleteFade(fade, control);
                Assert.AreEqual(a.transform.position, b.transform.position);
                Assert.AreEqual(projection, a.projectionMatrix);
                Assert.IsTrue(control.TrySetSingleScreen(true));
                CompleteFade(fade, control);
                Assert.IsFalse(b.enabled);
                Assert.AreEqual(0, a.projectionMatrix.m02, .0001);
                Assert.IsTrue(control.TrySetSingleScreen(false));
                CompleteFade(fade, control);
                Assert.IsTrue(b.enabled);
                Assert.AreEqual(projection, a.projectionMatrix);
                control.SetStereo(true);
                CompleteFade(fade, control);
                Assert.That(b.transform.localPosition.x - a.transform.localPosition.x, Is.EqualTo(.064f).Within(.0001));
                typeof(StereoControl).GetMethod("OnDisable", Private).Invoke(control, null);
                Assert.AreEqual(0, a.projectionMatrix.m02, .0001);
                Assert.AreEqual(0, b.projectionMatrix.m02, .0001);
            }
            finally
            {
                var overlay = rig.transform.Find("View fade");
                if (overlay) Object.DestroyImmediate(overlay.gameObject);
                Object.DestroyImmediate(rig);
            }
        }
    }
}
