using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace VRControls.Editor
{
    public static class VRControlsEditorMenu
    {
        private const string Menu = "Tools/VR Controls/";
        private const string Root = "Assets/_Project/VRControls";
        public const string ScenePath = Root + "/Scenes/VR_ControlsSettingsTest.unity";

        [MenuItem(Menu + "Open Sandbox Duy")]
        public static void OpenSandboxDuy()
        {
            const string folder = "Assets/Scenes/Sandbox";
            const string path = folder + "/Duy.unity";
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Only create the sandbox once. Reopening must preserve Duy's scene edits.
            if (!File.Exists(path))
            {
                if (!AssetDatabase.IsValidFolder(folder))
                    AssetDatabase.CreateFolder("Assets/Scenes", "Sandbox");
                if (!AssetDatabase.CopyAsset("Assets/Scenes/Main.unity", path))
                {
                    Debug.LogError("Không tạo được sandbox Duy. Kiểm tra scene Main và thư mục Assets/Scenes.");
                    return;
                }
            }
            EditorSceneManager.OpenScene(path);
        }

        [MenuItem(Menu + "Create Controls Settings Test Scene")]
        public static void CreateScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }

            if (!AssetDatabase.IsValidFolder(Root + "/Scenes"))
                AssetDatabase.CreateFolder(Root, "Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.stereoTargetEye = StereoTargetEyeMask.None;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(10, 16, 28, 255);
            camera.transform.position = Vector3.back * 10;

            // Only the router persists when leaving this test scene.
            new GameObject("VR Controls Router", typeof(VRControlsRouter));
            new GameObject("VR Controls Settings", typeof(VRControlsSettingsUI));
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                Debug.LogError("Không lưu được scene cài đặt điều khiển.");
        }

        [MenuItem(Menu + "Log Saved Editor Profile")]
        public static void LogSavedProfile()
        {
            Debug.Log(VRControlsPersistence.TryLoad(out var saved)
                ? JsonUtility.ToJson(saved, true)
                : "Chưa có cài đặt điều khiển đã lưu trong Editor.");
        }

        [MenuItem(Menu + "Clear Saved Editor Profile")]
        public static void ClearSavedProfile()
        {
            VRControlsPersistence.Clear();
            if (VRControlsRouter.Instance != null) VRControlsRouter.Instance.ReloadSavedProfile();
            Debug.Log("Đã xóa cài đặt điều khiển trong Editor.");
        }
    }
}
