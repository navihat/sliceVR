using System;
using System.Linq;
using SliceVR.Graphing;
using SliceVR.UI;
using SliceVR.XR;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SliceVR.Editor
{
    // Ghép các module trong Unity Editor. Không thêm tham chiếu giữa các assembly runtime.
    public static class MainSceneSetup
    {
        private const string MainPath = "Assets/Scenes/Main.unity";
        private const string Prefabs = "Assets/_Project/UI/Prefabs/";
        private const string ActionName = "Ghép phòng lab và XR";

        [MenuItem("Tools/SliceVR/Main/" + ActionName)]
        public static void Assemble()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null ||
                scene.path != MainPath || SceneManager.sceneCount != 1)
            {
                Debug.LogWarning("Hãy dừng Play, thoát Prefab Mode và chỉ mở Assets/Scenes/Main.unity.");
                return;
            }

            var roots = scene.GetRootGameObjects();
            var objects = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            if (objects.Any(t => t.name == "LabRoom" || t.name == "LabControlRig" ||
                t.name == "GraphBoxContainer" || t.GetComponent<ControlPanelController>() ||
                t.GetComponent<VRParkShortcutBridge>() || t.GetComponent<VRControlsRouter>()))
            {
                Debug.LogWarning("Main đã có thành phần tích hợp. Giữ nguyên cảnh để tránh gắn trùng.");
                return;
            }

            var rig = roots.FirstOrDefault(root => root.name == "Rig");
            var graph = roots.FirstOrDefault(root => root.name == "Graph");
            var light = roots.FirstOrDefault(root => root.name == "Directional Light");
            var roomPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "LabRoom.prefab");
            var panelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "LabControlRig.prefab");
            if (!rig || !rig.TryGetComponent<StereoHeadTracker>(out var tracker) ||
                !graph || !graph.GetComponent<SurfaceRenderer>() || graph.GetComponentInChildren<Camera>(true) ||
                !roomPrefab || !roomPrefab.transform.Find("SurfaceMountPoint") ||
                !panelPrefab || !panelPrefab.GetComponent<ControlPanelController>() || !panelPrefab.GetComponent<UIViewFollower>())
            {
                Debug.LogError("Kiểm tra Rig, Graph và hai prefab LabRoom, LabControlRig trước khi ghép Main.");
                return;
            }

            var left = rig.transform.Find("LeftEye")?.GetComponent<Camera>();
            var right = rig.transform.Find("RightEye")?.GetComponent<Camera>();
            var slice = graph.GetComponentInChildren<SliceRenderer>();
            if (!left || !right || !left.CompareTag("MainCamera") || !slice ||
                objects.Count(t => t.CompareTag("MainCamera") && t.GetComponent<Camera>()) != 1)
            {
                Debug.LogError("Cần SliceRenderer dưới Graph, hai camera trên Rig và chỉ LeftEye mang tag MainCamera.");
                return;
            }

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(ActionName);
            try
            {
                BindEyes(tracker, left, right);
                BindEyes(Ensure<StereoControl>(rig), left, right);
                Ensure<GazePointer>(rig);
                Ensure<GazeCursor>(rig);

                var room = Place(roomPrefab, rig.transform);
                if (light && light.TryGetComponent<Light>(out var oldLight) && oldLight.type == LightType.Directional)
                {
                    Undo.RecordObject(oldLight, ActionName);
                    oldLight.enabled = false;
                }
                var mount = room.transform.Find("SurfaceMountPoint");
                var container = Create("GraphBoxContainer");
                Attach(container.transform, mount);
                Attach(graph.transform, container.transform);
                var frame = Undo.AddComponent<GraphBoxWireframe>(container);
                // Chừa chỗ cho nhãn trục z (1,1 × 1,05 lần giới hạn độ cao).
                var surface = graph.GetComponent<SurfaceRenderer>();
                float scale = Mathf.Min(frame.BoxSize.x / (2.8f * surface.Range),
                    frame.BoxSize.y / (2.5f * surface.ZLimit));
                graph.transform.localScale = Vector3.one * scale;
                var box = Undo.AddComponent<GraphBoxManipulator>(container);
                var target = new SerializedObject(box);
                target.FindProperty("_targetRoot").objectReferenceValue = container.transform;
                target.FindProperty("_eye").objectReferenceValue = left.transform;
                target.FindProperty("_otherEye").objectReferenceValue = right.transform;
                target.ApplyModifiedProperties();

                var cut = new SerializedObject(slice);
                cut.FindProperty("_animate").boolValue = false;
                cut.ApplyModifiedProperties();

                var ui = Place(panelPrefab, rig.transform);
                var follow = new SerializedObject(ui.GetComponent<UIViewFollower>());
                follow.FindProperty("_followEnabled").boolValue = false;
                follow.FindProperty("_followPosition").boolValue = false;
                follow.FindProperty("_headTransform").objectReferenceValue = rig.transform;
                follow.ApplyModifiedProperties();
                var panel = ui.GetComponent<ControlPanelController>();
                var settings = new SerializedObject(panel);
                settings.FindProperty("_allowMockBackend").boolValue = false;
                settings.FindProperty("_previewModel").objectReferenceValue = box;
                settings.ApplyModifiedProperties();

                var router = Undo.AddComponent<VRControlsRouter>(Create("VR Controls Router"));
                var input = new SerializedObject(router);
                input.FindProperty("_dontDestroyOnLoad").boolValue = false;
                input.ApplyModifiedProperties();
                var shortcuts = Undo.AddComponent<VRParkShortcutBridge>(rig);
                Undo.RecordObject(shortcuts, ActionName);
                UnityEventTools.AddPersistentListener<int>(shortcuts.OnSliceStep, panel.OnSliceStepped);
                UnityEventTools.AddPersistentListener<int>(shortcuts.OnModelRotateStep, panel.OnRotateStepped);
                UnityEventTools.AddPersistentListener(shortcuts.OnC, panel.CycleAxis);
                UnityEventTools.AddPersistentListener(shortcuts.OnD, panel.OnRecenterClicked);

                Undo.CollapseUndoOperations(group);
                Debug.Log("Đã ghép Main, chưa lưu. Kiểm tra XR bằng Play. Cần gán backend thật để dùng thiết diện.", panel);
            }
            catch (Exception error)
            {
                Undo.RevertAllDownToGroup(group);
                Debug.LogError("Không ghép được Main. Đã hoàn tác thao tác ghép. " + error);
            }
        }

        private static T Ensure<T>(GameObject root) where T : Component =>
            root.TryGetComponent<T>(out var component) ? component : Undo.AddComponent<T>(root);

        private static void BindEyes(Component component, Camera left, Camera right)
        {
            var data = new SerializedObject(component);
            data.FindProperty("_leftEye").objectReferenceValue = left;
            data.FindProperty("_rightEye").objectReferenceValue = right;
            data.ApplyModifiedProperties();
        }

        private static GameObject Create(string name)
        {
            var obj = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(obj, ActionName);
            return obj;
        }

        private static GameObject Place(GameObject prefab, Transform rig)
        {
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, rig.gameObject.scene);
            Undo.RegisterCreatedObjectUndo(obj, ActionName);
            Undo.RecordObject(obj.transform, ActionName);
            obj.transform.SetPositionAndRotation(rig.position, rig.rotation);
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj.transform);
            return obj;
        }

        private static void Attach(Transform child, Transform parent)
        {
            Undo.SetTransformParent(child, parent, ActionName);
            Undo.RecordObject(child, ActionName);
            child.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }
    }
}
