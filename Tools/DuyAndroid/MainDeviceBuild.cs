using System.IO;
using System.Linq;
using SliceVR.UI;
using SliceVR.XR;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SliceVR.XR.Editor
{
    public static class MainDeviceBuild
    {
        private const string Main = "Assets/Scenes/Main.unity";

        public static void Run() => Build(false);
        public static void RunRoom() => Build(true);

        private static void Build(bool room)
        {
            if (room != File.Exists("Assets/Plugins/Android/DuyRoom.aar"))
                throw new BuildFailedException("Plugin ARCore không khớp với bản Main.");
            var scene = EditorSceneManager.OpenScene(Main);
            var roots = scene.GetRootGameObjects();
            var rig = roots.Single(root => root.name == "Rig");
            var eyes = rig.GetComponentsInChildren<Camera>();
            if (roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .Any(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0)
                || eyes.Length != 2 || eyes.Count(eye => eye.CompareTag("MainCamera")) != 1
                || !rig.GetComponent<StereoHeadTracker>() || !rig.GetComponent<StereoControl>()
                || !rig.GetComponent<GazePointer>() || !rig.GetComponent<VRParkShortcutBridge>()
                || !roots.Single(x => x.name == "LabControlRig").GetComponent<ControlPanelController>()
                || !roots.Single(x => x.name == "LabRoom").transform.Find("SurfaceMountPoint/GraphBoxContainer/Graph"))
                throw new BuildFailedException("Main thiếu script, bộ điều khiển, đồ thị hoặc camera.");

            EditorUserBuildSettings.buildAppBundle = false;
            string path = Path.GetFullPath(room ? "DeviceBuild/SliceVR-Main-v1.1.3-6DoF.apk" : "DeviceBuild/SliceVR-Main-v1.1.3-3DoF.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Main },
                target = BuildTarget.Android,
                locationPathName = path,
                extraScriptingDefines = room ? new[] { "SLICEVR_P0", "SLICEVR_MAIN_ROOM" } : new[] { "SLICEVR_P0" },
                options = BuildOptions.DetailedBuildReport
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Không build được Main G10.");
            Debug.Log($"[MAIN-APK] scene={Main} room={room} result={report.summary.result} bytes={report.summary.totalSize}");
        }
    }
}
