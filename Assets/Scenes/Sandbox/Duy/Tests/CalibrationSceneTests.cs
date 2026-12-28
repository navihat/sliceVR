using System.Linq;
using NUnit.Framework;
using SliceVR.XR;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace SliceVR.Sandbox.Tests
{
    public sealed class CalibrationSceneTests
    {
        [Test]
        public void SavedSceneKeepsControllerAndDuyDestinationAfterRefactor()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Sandbox/VR_ControlsSettingsTest.unity");
            try
            {
                var roots = scene.GetRootGameObjects();
                var router = roots.SelectMany(root => root.GetComponentsInChildren<VRControlsRouter>(true)).Single();
                var ui = roots.SelectMany(root => root.GetComponentsInChildren<VRControlsSettingsUI>(true)).Single();
                using var settings = new SerializedObject(ui);
                Assert.AreEqual(router, settings.FindProperty("_targetRouter").objectReferenceValue);
                Assert.AreEqual("Duy", settings.FindProperty("_nextSceneName").stringValue);
                Assert.IsTrue(settings.FindProperty("_openOnStart").boolValue);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
