using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SliceVR.VRInputProbe.Editor
{
    public static class VRInputProbeEditorMenu
    {
        private const string Root = "Assets/_Project/VRInputProbe";
        public const string ScenePath = Root + "/Scenes/VR_InputProbeTest.unity";
        private const string Menu = "Tools/VR Input Probe/";

        [MenuItem(Menu + "Create 2D Probe Scene")]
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
            camera.backgroundColor = new Color32(12, 20, 32, 255);
            camera.transform.position = Vector3.back * 10;
            new GameObject("VR Park Y1", typeof(InputProbeRecorder), typeof(VRInputProbeScreen));
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                Debug.LogError("Không lưu được scene đo tay cầm.");
        }

        [MenuItem(Menu + "Add Extra Joystick Axes (3-8) to InputManager")]
        public static void AddAxes()
        {
            var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/InputManager.asset");
            if (settings.Length == 0)
            {
                Debug.LogError("Không tìm thấy Input Manager.");
                return;
            }
            using var manager = new SerializedObject(settings[0]);
            SerializedProperty axes = manager.FindProperty("m_Axes");
            var names = new HashSet<string>();
            for (int i = 0; i < axes.arraySize; i++)
                names.Add(axes.GetArrayElementAtIndex(i).FindPropertyRelative("m_Name").stringValue);

            int added = 0;
            for (int number = 3; number <= 8; number++)
            {
                string name = "VRProbe_Axis" + number;
                if (names.Contains(name)) continue;
                int index = axes.arraySize;
                axes.InsertArrayElementAtIndex(index);
                var axis = axes.GetArrayElementAtIndex(index);
                axis.FindPropertyRelative("m_Name").stringValue = name;
                foreach (string field in new[] { "descriptiveName", "descriptiveNegativeName", "negativeButton",
                                                "positiveButton", "altNegativeButton", "altPositiveButton" })
                    axis.FindPropertyRelative(field).stringValue = "";
                axis.FindPropertyRelative("gravity").floatValue = 0;
                axis.FindPropertyRelative("dead").floatValue = 0.05f;
                axis.FindPropertyRelative("sensitivity").floatValue = 1;
                axis.FindPropertyRelative("snap").boolValue = false;
                axis.FindPropertyRelative("invert").boolValue = false;
                axis.FindPropertyRelative("type").intValue = 2;
                axis.FindPropertyRelative("axis").intValue = number - 1;
                axis.FindPropertyRelative("joyNum").intValue = 0;
                added++;
            }
            if (manager.ApplyModifiedProperties()) AssetDatabase.SaveAssets();
            Debug.Log($"Đã thêm {added} trục cho VR Input Probe.");
        }

        [MenuItem(Menu + "Open Logs Folder")]
        public static void OpenLogs()
        {
            try
            {
                Directory.CreateDirectory(ProbeFileStorage.LogsDirectory);
                EditorUtility.RevealInFinder(ProbeFileStorage.LogsDirectory + Path.DirectorySeparatorChar + ".");
            }
            catch (System.Exception)
            {
                Debug.LogError("Không mở được thư mục VRInputLogs.");
            }
        }
    }
}
