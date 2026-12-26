using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using SliceVR.Sandbox;
using SliceVR.UI;

public sealed class DuyDeviceBuild : IProcessSceneWithReport
{
    private const string ScenePath = "Assets/Scenes/Sandbox/Duy.unity";
    private const string LabPath = "Assets/_Project/UI/Prefabs/LabControlRig.prefab";
    public int callbackOrder => 1000;
    private static bool _building;
    private static bool _wired;
    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (!_building || scene.path != ScenePath) return;
        var roots = scene.GetRootGameObjects();
        var rig = roots.Single(go => go.name == "Rig");
        if (!rig.transform.Find("LeftEye") || !rig.transform.Find("RightEye") ||
            !roots.Any(go => go.name == "Graph"))
            throw new BuildFailedException("Thiếu rig hoặc đồ thị Duy.");
        var lab = AssetDatabase.LoadAssetAtPath<GameObject>(LabPath).GetComponent<ControlPanelController>();
        var buttons = lab.GetComponentsInChildren<GazeButton>(true);
        if (buttons.Length < 10 || !buttons.Any(b => b.name=="RecenterButton") ||
            !buttons.Any(b => b.name=="SliceIncreaseButton"))
            throw new BuildFailedException("Thiếu nút LabControlRig.");
        var sandbox = rig.GetComponent<DuySandbox>() ?? rig.AddComponent<DuySandbox>();
        var fields = new SerializedObject(sandbox);
        fields.FindProperty("_toolsOnly").boolValue = false;
        fields.FindProperty("_labPrefab").objectReferenceValue = lab;
        fields.ApplyModifiedPropertiesWithoutUndo();
        fields.Update();
        if (fields.FindProperty("_labPrefab").objectReferenceValue != lab ||
            fields.FindProperty("_toolsOnly").boolValue) throw new BuildFailedException("Lỗi gán bảng UI.");
        _wired = true;
        Debug.Log("[DUY-APK] Bound " + scene.path + " > Rig > DuySandbox > " + AssetDatabase.GetAssetPath(lab) + " (" + buttons.Length + " gaze buttons), ToolsOnly=false");
    }

    public static void Run()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android) throw new BuildFailedException("Cần Android.");
        EditorUserBuildSettings.buildAppBundle = false;
        bool room = File.Exists("Assets/Plugins/Android/DuyRoom.aar");
        string path = Path.GetFullPath(room ? "DeviceBuild/SliceVR-Room.apk" : "DeviceBuild/SliceVR-Duy-Gallery.apk");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        _building = true;
        _wired = false;
        BuildReport report;
        try {
            report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new [] {ScenePath},
                target = BuildTarget.Android,
                extraScriptingDefines = room ? new[] { "SLICEVR_ROOM" } : Array.Empty<string>(),
                locationPathName = path,
                options = BuildOptions.DetailedBuildReport
            });
        } finally { _building = false; }
        Debug.Log("[DUY-APK] " + report.summary.result + " bytes=" + report.summary.totalSize + " errors=" + report.summary.totalErrors + " warnings=" + report.summary.totalWarnings);
        if (report.summary.result != BuildResult.Succeeded || !_wired)
            throw new BuildFailedException("Không thể xác minh bản build Duy.");
        var sources = report.packedAssets.SelectMany(a=>a.contents).Select(c=>c.sourceAssetPath).Where(p=>!string.IsNullOrEmpty(p)).Distinct().OrderBy(p=>p).ToArray();
        if (!sources.Contains(LabPath)) throw new BuildFailedException("Thiếu bảng điều khiển trong APK.");
        Debug.Log("[DUY-APK] PackedLab=" + sources.Contains(LabPath) + " packedAssets=" + sources.Length);
    }
}
