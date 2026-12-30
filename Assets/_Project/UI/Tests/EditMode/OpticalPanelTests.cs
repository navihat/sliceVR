using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SliceVR.Core;
using UnityEditor;
using UnityEngine;

namespace SliceVR.UI.Tests
{
    public sealed class OpticalPanelTests
    {
        private sealed class TestDisplay : MonoBehaviour, IStereoControl, IStereoCalibration, IDisplayLayout
        {
            public OpticalProfile DefaultProfile => new OpticalProfile(144, true);
            public OpticalProfile CurrentProfile { get; private set; } = new OpticalProfile(144, true);
            public OpticalProfile Saved { get; private set; }
            public bool TryPreview(OpticalProfile profile) { CurrentProfile = profile; return true; }
            public void SaveProfile() => Saved = CurrentProfile;
            public Vector2 OpticalCenter(bool right) => new Vector2(right ? .72f : .28f, .5f);
            public bool SingleScreen { get; private set; }
            public bool TrySetSingleScreen(bool single) { SingleScreen = single; return true; }
            public float SpacingMm => 64;
            public bool StereoEnabled => true;
            public bool IsSwitching => false;
            public void SetStereo(bool enabled) { }
        }

        [Test]
        public void MainSettingsUseFullWidthLayoutWithoutCalibrationControls()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/UI/Prefabs/LabControlRig.prefab");
            var lab = Object.Instantiate(prefab);
            var rig = new GameObject("Rig");
            try
            {
                var display = rig.AddComponent<TestDisplay>();
                var panel = lab.GetComponent<ControlPanelController>();
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(ControlPanelController);
                type.GetField("_allowMockBackend", flags).SetValue(panel, false);
                type.GetMethod("Awake", flags).Invoke(panel, null);
                type.GetField("_stereo", flags).SetValue(panel, display);
                type.GetMethod("SetupMainControls", flags).Invoke(panel, null);
                panel.SetSettingsOpen(true);
                GazeButton Find(string label) => lab.GetComponentsInChildren<GazeButton>().Single(b => b.name == label);
                Assert.IsFalse(lab.GetComponentsInChildren<Transform>(true).Any(t =>
                    t.name == "Căn kính G10" || t.name == "G10Calibration" ||
                    t.name == "G10 optical centers" || t.name == "G10 depth grid"));
                var layout = Find("1 màn hình");
                Assert.AreEqual(484f, ((RectTransform)layout.transform).sizeDelta.x);
                Assert.AreEqual(0f, ((RectTransform)layout.transform).anchoredPosition.x);
                Assert.AreEqual(484f, layout.GetComponent<BoxCollider>().size.x);
                layout.OnGazeSelect();
                Assert.IsTrue(display.SingleScreen);
                layout.OnGazeSelect();
                Assert.IsFalse(display.SingleScreen);
            }
            finally
            {
                Object.DestroyImmediate(lab);
                Object.DestroyImmediate(rig);
            }
        }
    }
}
