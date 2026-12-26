using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SliceVR.UI.Editor
{
    /// <summary>
    /// Công cụ Unity Editor giúp Hùng dựng nhanh các asset ScriptableObject, Prefab UI vòng cung (S3-12, S3-13),
    /// Prefab phòng lab tự dựng (S3-14) và scene thử nghiệm Assets/Scenes/Sandbox/Hung.unity.
    /// </summary>
    public static class LabUIBuilder
    {
        private const string ConfigFolder = "Assets/_Project/UI/Config";
        private const string PrefabFolder = "Assets/_Project/UI/Prefabs";
        private const string MaterialFolder = "Assets/_Project/UI/Materials";
        private const string SandboxFolder = "Assets/Scenes/Sandbox";

        private const string UIConfigPath = ConfigFolder + "/UIConfig.asset";
        private const string CatalogPath = ConfigFolder + "/FunctionCatalog.asset";
        private const string UIRigPrefabPath = PrefabFolder + "/LabControlRig.prefab";
        private const string LabRoomPrefabPath = PrefabFolder + "/LabRoom.prefab";
        private const string SandboxScenePath = SandboxFolder + "/HungTest.unity";

        private static readonly Color PanelBgColor = new Color(0.10f, 0.44f, 0.74f, 0.66f);
        private static readonly Color PlotBgColor = new Color(0.04f, 0.18f, 0.34f, 0.78f);
        private static readonly Color HeaderTextColor = new Color(0.95f, 0.97f, 1.00f, 1.00f);
        private static readonly Color MutedTextColor = new Color(0.75f, 0.82f, 0.90f, 1.00f);
        private static readonly Color AccentTextColor = new Color(0.98f, 0.78f, 0.25f, 1.00f);

        [MenuItem("SliceVR/1. Tạo Assets & Prefab UI (S3-12, S3-13)")]
        public static void BuildUIPrefab()
        {
            EnsureFolder(ConfigFolder);
            EnsureFolder(PrefabFolder);

            var config = LoadOrCreateAsset<UIConfig>(UIConfigPath);
            ApplyOceanThemeToConfig(config);
            EnsureFolder(MaterialFolder);
            var ringSprite = CreateOrLoadRingSprite(MaterialFolder + "/RadialRingSprite.png");
            var glassPanelSprite = CreateGlassSprite(MaterialFolder + "/LiquidGlassPanel.png", 256, 34f, 3.0f, true);
            var glassButtonSprite = CreateGlassSprite(MaterialFolder + "/LiquidGlassButton.png", 128, 22f, 2.0f, false);
            var catalog = LoadOrCreateAsset<FunctionCatalog>(CatalogPath);
            if (catalog.Presets == null || catalog.Presets.Count == 0)
            {
                var serialized = new SerializedObject(catalog);
                serialized.Update();
                var defaults = FunctionCatalog.CreateDefaultPresets();
                var prop = serialized.FindProperty("_presets");
                prop.arraySize = defaults.Count;
                for (var i = 0; i < defaults.Count; i++)
                {
                    var elem = prop.GetArrayElementAtIndex(i);
                    elem.FindPropertyRelative("_displayName").stringValue = defaults[i].DisplayName;
                    elem.FindPropertyRelative("_displayFormula").stringValue = defaults[i].DisplayFormula;
                    elem.FindPropertyRelative("_expression").stringValue = defaults[i].Expression;
                    elem.FindPropertyRelative("_learningNote").stringValue = defaults[i].LearningNote;
                    elem.FindPropertyRelative("_range").floatValue = defaults[i].Range;
                    elem.FindPropertyRelative("_zLimit").floatValue = defaults[i].ZLimit;
                    elem.FindPropertyRelative("_hasParameterP").boolValue = defaults[i].HasParameterP;
                    elem.FindPropertyRelative("_pMin").floatValue = defaults[i].PMin;
                    elem.FindPropertyRelative("_pMax").floatValue = defaults[i].PMax;
                    elem.FindPropertyRelative("_pDefault").floatValue = defaults[i].PDefault;
                }

                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(catalog);
            }

            AssetDatabase.SaveAssets();

            var root = new GameObject("LabControlRig");
            var viewFollower = root.AddComponent<UIViewFollower>();
            var controller = root.AddComponent<ControlPanelController>();

            var distance = config.PanelDistanceMeters;

            // 1. Cánh trái (-34°): Chọn hàm & tham số p
            var leftCanvas = CreateWorldCanvas("FunctionPanelCanvas", root.transform, new Vector2(460f, 620f), 0.002f);
            PlaceOnArc(leftCanvas.transform, distance, -34f, 0.05f);

            var leftBg = AddPanelBackground(leftCanvas.transform, PanelBgColor, glassPanelSprite);
            CreateLabel("HeaderText", leftBg.transform, "CHỌN HÀM z = f(x, y)", 28, FontStyles.Bold, HeaderTextColor,
                new Vector2(0f, 268f), new Vector2(420f, 44f));

            var fnButtons = new GazeButton[5];
            for (var i = 0; i < fnButtons.Length; i++)
            {
                var y = 195f - i * 80f;
                fnButtons[i] = CreateGazeButton("FunctionButton_" + i, leftBg.transform, config, glassButtonSprite, ringSprite,
                    "Hàm " + (i + 1), new Vector2(0f, y), new Vector2(400f, 68f), 20);
            }

            var paramPText = CreateLabel("ParameterPText", leftBg.transform, "p = 1.00", 22, FontStyles.Normal,
                AccentTextColor, new Vector2(0f, -205f), new Vector2(400f, 34f));
            var paramPDec = CreateGazeButton("ParamPDecreaseButton", leftBg.transform, config, glassButtonSprite, ringSprite,
                "◀  Giảm p", new Vector2(-105f, -258f), new Vector2(190f, 56f), 20);
            var paramPInc = CreateGazeButton("ParamPIncreaseButton", leftBg.transform, config, glassButtonSprite, ringSprite,
                "Tăng p  ▶", new Vector2(105f, -258f), new Vector2(190f, 56f), 20);

            // 2. Bảng dưới giữa (0°): đặt gần người dùng hơn (z = 1.45m) như bục điều khiển nghiêng, không bị bệ mô hình (z = 2.55m) che
            var centerCanvas = CreateWorldCanvas("ControlBarCanvas", root.transform, new Vector2(820f, 340f), 0.00145f);
            centerCanvas.transform.localPosition = new Vector3(0f, -0.56f, 1.45f);
            centerCanvas.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);

            var centerBg = AddPanelBackground(centerCanvas.transform, PanelBgColor, glassPanelSprite);
            var fnTitleText = CreateLabel("FunctionTitleText", centerBg.transform, "Yên ngựa — z = x² − y²", 24,
                FontStyles.Bold, HeaderTextColor, new Vector2(0f, 134f), new Vector2(780f, 36f));

            var axisXBtn = CreateGazeButton("AxisXButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Cắt x = c", new Vector2(-280f, 70f), new Vector2(160f, 56f), 22);
            var axisYBtn = CreateGazeButton("AxisYButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Cắt y = c", new Vector2(-110f, 70f), new Vector2(160f, 56f), 22);
            var axisZBtn = CreateGazeButton("AxisZButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Cắt z = c", new Vector2(60f, 70f), new Vector2(160f, 56f), 22);

            var sliceDecBtn = CreateGazeButton("SliceDecreaseButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "◀ c", new Vector2(210f, 70f), new Vector2(96f, 56f), 22);
            var sliceIncBtn = CreateGazeButton("SliceIncreaseButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "c ▶", new Vector2(320f, 70f), new Vector2(96f, 56f), 22);

            var sliceValText = CreateLabel("SliceValueText", centerBg.transform, "x = 0.00", 24,
                FontStyles.Bold, AccentTextColor, new Vector2(-260f, 4f), new Vector2(220f, 36f));
            var rotText = CreateLabel("RotationText", centerBg.transform, "Góc xoay: 0°", 22,
                FontStyles.Normal, MutedTextColor, new Vector2(0f, 4f), new Vector2(220f, 36f));

            var rotLeftBtn = CreateGazeButton("RotateLeftButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "⟲ 45°", new Vector2(-315f, -56f), new Vector2(125f, 56f), 22);
            var rotRightBtn = CreateGazeButton("RotateRightButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "⟳ 45°", new Vector2(-180f, -56f), new Vector2(125f, 56f), 22);
            var hideHalfBtn = CreateGazeButton("HideHalfButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Ẩn nửa mặt: TẮT", new Vector2(-5f, -56f), new Vector2(205f, 56f), 19);
            var heightColorBtn = CreateGazeButton("HeightColorButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Tô màu cao độ: BẬT", new Vector2(205f, -56f), new Vector2(200f, 56f), 18);

            var recenterBtn = CreateGazeButton("RecenterButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Đặt lại hướng nhìn", new Vector2(-200f, -124f), new Vector2(260f, 52f), 20);
            var stereoBtn = CreateGazeButton("StereoToggleButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Stereo: BẬT", new Vector2(70f, -124f), new Vector2(190f, 52f), 20);
            var statusText = CreateLabel("StatusMessageText", centerBg.transform,
                "Nhìn giữ 1,5 giây vào nút để chọn.", 18, FontStyles.Italic, MutedTextColor,
                new Vector2(280f, -124f), new Vector2(220f, 52f));

            // 4. Box thuyết minh chức năng (Liquid Glass) đặt cao phía trên cả 2 bảng trái/phải
            var tooltipCanvas = CreateWorldCanvas("TooltipBannerCanvas", root.transform, new Vector2(860f, 112f), 0.002f);
            tooltipCanvas.transform.localPosition = new Vector3(0f, 0.86f, distance);
            tooltipCanvas.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);

            var tooltipBoxGo = new GameObject("TooltipBox", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            tooltipBoxGo.transform.SetParent(tooltipCanvas.transform, false);
            var tooltipRect = tooltipBoxGo.GetComponent<RectTransform>();
            tooltipRect.anchorMin = Vector2.zero;
            tooltipRect.anchorMax = Vector2.one;
            tooltipRect.offsetMin = Vector2.zero;
            tooltipRect.offsetMax = Vector2.zero;
            var tooltipImg = tooltipBoxGo.GetComponent<UnityEngine.UI.Image>();
            tooltipImg.sprite = glassButtonSprite;
            tooltipImg.type = UnityEngine.UI.Image.Type.Sliced;
            tooltipImg.color = new Color(0.05f, 0.30f, 0.54f, 0.84f);
            tooltipImg.raycastTarget = false;

            var tooltipBody = CreateLabel("TooltipText", tooltipBoxGo.transform, string.Empty, 24,
                FontStyles.Normal, HeaderTextColor, Vector2.zero, new Vector2(810f, 92f));
            var tooltipController = tooltipCanvas.AddComponent<TooltipBoxController>();
            tooltipController.Configure(tooltipBoxGo, tooltipBody, 1.0f);
            tooltipBoxGo.SetActive(false);

            // 3. Cánh phải (+34°): Bảng 2D thiết diện (S3-13)
            var rightCanvas = CreateWorldCanvas("SlicePlot2DCanvas", root.transform, new Vector2(520f, 620f), 0.002f);
            PlaceOnArc(rightCanvas.transform, distance, 34f, 0.05f);

            var rightBg = AddPanelBackground(rightCanvas.transform, PanelBgColor, glassPanelSprite);
            var plotPanel = rightCanvas.AddComponent<SlicePlot2DPanel>();

            var plotTitle = CreateLabel("PlotTitleText", rightBg.transform, "Thiết diện 2D", 28,
                FontStyles.Bold, HeaderTextColor, new Vector2(0f, 272f), new Vector2(480f, 40f));
            var plotFormula = CreateLabel("PlotFormulaText", rightBg.transform, "x = 0.00 → z = −y²", 24,
                FontStyles.Bold, AccentTextColor, new Vector2(0f, 224f), new Vector2(480f, 42f));

            var plotAreaGo = new GameObject("PlotArea", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            plotAreaGo.transform.SetParent(rightBg.transform, false);
            var plotAreaRect = plotAreaGo.GetComponent<RectTransform>();
            plotAreaRect.anchoredPosition = new Vector2(12f, -20f);
            plotAreaRect.sizeDelta = new Vector2(430f, 390f);
            var plotAreaImg = plotAreaGo.GetComponent<UnityEngine.UI.Image>();
            plotAreaImg.sprite = glassButtonSprite;
            plotAreaImg.type = UnityEngine.UI.Image.Type.Sliced;
            plotAreaImg.color = PlotBgColor;
            plotAreaImg.raycastTarget = false;

            var graphicGo = new GameObject("PlotGraphic", typeof(RectTransform), typeof(SlicePlot2DGraphic));
            graphicGo.transform.SetParent(plotAreaGo.transform, false);
            var graphicRect = graphicGo.GetComponent<RectTransform>();
            graphicRect.anchorMin = Vector2.zero;
            graphicRect.anchorMax = Vector2.one;
            graphicRect.offsetMin = Vector2.zero;
            graphicRect.offsetMax = Vector2.zero;
            var plotGraphic = graphicGo.GetComponent<SlicePlot2DGraphic>();

            var hAxisLabel = CreateLabel("HorizontalAxisText", rightBg.transform, "y", 24,
                FontStyles.Bold, HeaderTextColor, new Vector2(210f, -230f), new Vector2(60f, 34f));
            var vAxisLabel = CreateLabel("VerticalAxisText", rightBg.transform, "z", 24,
                FontStyles.Bold, HeaderTextColor, new Vector2(-225f, 155f), new Vector2(46f, 34f));
            var boundsLabel = CreateLabel("BoundsText", rightBg.transform, "y ∈ [-2, 2] | z ∈ [-4, 4]", 18,
                FontStyles.Normal, MutedTextColor, new Vector2(0f, -268f), new Vector2(480f, 30f));
            var emptyLabel = CreateLabel("EmptyStateText", plotAreaGo.transform, string.Empty, 20,
                FontStyles.Italic, MutedTextColor, Vector2.zero, new Vector2(360f, 80f));
            emptyLabel.gameObject.SetActive(false);

            plotPanel.Configure(plotGraphic, plotTitle, plotFormula, hAxisLabel, vAxisLabel, boundsLabel, emptyLabel);

            // Gán tham chiếu cho ControlPanelController qua SerializedObject để lưu vào Prefab
            var ctrlSerialized = new SerializedObject(controller);
            ctrlSerialized.FindProperty("_config").objectReferenceValue = config;
            ctrlSerialized.FindProperty("_catalog").objectReferenceValue = catalog;
            ctrlSerialized.FindProperty("_slicePlotPanel").objectReferenceValue = plotPanel;
            ctrlSerialized.FindProperty("_viewFollower").objectReferenceValue = viewFollower;
            ctrlSerialized.FindProperty("_tooltipBox").objectReferenceValue = tooltipController;

            var fnArrayProp = ctrlSerialized.FindProperty("_functionButtons");
            fnArrayProp.arraySize = fnButtons.Length;
            for (var i = 0; i < fnButtons.Length; i++)
            {
                fnArrayProp.GetArrayElementAtIndex(i).objectReferenceValue = fnButtons[i];
            }

            ctrlSerialized.FindProperty("_axisXButton").objectReferenceValue = axisXBtn;
            ctrlSerialized.FindProperty("_axisYButton").objectReferenceValue = axisYBtn;
            ctrlSerialized.FindProperty("_axisZButton").objectReferenceValue = axisZBtn;
            ctrlSerialized.FindProperty("_sliceDecreaseButton").objectReferenceValue = sliceDecBtn;
            ctrlSerialized.FindProperty("_sliceIncreaseButton").objectReferenceValue = sliceIncBtn;
            ctrlSerialized.FindProperty("_rotateLeftButton").objectReferenceValue = rotLeftBtn;
            ctrlSerialized.FindProperty("_rotateRightButton").objectReferenceValue = rotRightBtn;
            ctrlSerialized.FindProperty("_recenterButton").objectReferenceValue = recenterBtn;
            ctrlSerialized.FindProperty("_hideHalfButton").objectReferenceValue = hideHalfBtn;
            ctrlSerialized.FindProperty("_heightColorButton").objectReferenceValue = heightColorBtn;
            ctrlSerialized.FindProperty("_paramPDecreaseButton").objectReferenceValue = paramPDec;
            ctrlSerialized.FindProperty("_paramPIncreaseButton").objectReferenceValue = paramPInc;
            ctrlSerialized.FindProperty("_stereoToggleButton").objectReferenceValue = stereoBtn;
            ctrlSerialized.FindProperty("_functionTitleText").objectReferenceValue = fnTitleText;
            ctrlSerialized.FindProperty("_sliceValueText").objectReferenceValue = sliceValText;
            ctrlSerialized.FindProperty("_rotationText").objectReferenceValue = rotText;
            ctrlSerialized.FindProperty("_parameterPText").objectReferenceValue = paramPText;
            ctrlSerialized.FindProperty("_statusMessageText").objectReferenceValue = statusText;
            ctrlSerialized.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, UIRigPrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.Refresh();
            Debug.Log("[SliceVR] Đã tạo Prefab UI tại: " + UIRigPrefabPath);
        }

        [MenuItem("SliceVR/2. Tạo Prefab Phòng Lab Tự Dựng (S3-14)")]
        public static void BuildLabRoomPrefab()
        {
            EnsureFolder(PrefabFolder);
            EnsureFolder(MaterialFolder);

            var floorTex = CreateOrLoadFloorGridTexture(MaterialFolder + "/LabFloorGrid.png");
            var floorMat = CreateUrpMaterial(MaterialFolder + "/LabFloor.mat", new Color(0.98f, 0.96f, 0.92f), 0.35f, 0.02f, floorTex, new Vector2(10f, 10f));
            var wallMat = CreateUrpMaterial(MaterialFolder + "/LabWall.mat", new Color(0.95f, 0.92f, 0.85f), 0.14f);
            var wallPanelMat = CreateUrpMaterial(MaterialFolder + "/LabWallPanel.mat", new Color(0.98f, 0.96f, 0.91f), 0.18f);
            var trimMat = CreateUrpMaterial(MaterialFolder + "/LabTrim.mat", new Color(0.56f, 0.46f, 0.36f), 0.32f, 0.05f);
            var pedestalMat = CreateUrpMaterial(MaterialFolder + "/LabPedestal.mat", new Color(0.86f, 0.87f, 0.89f), 0.38f, 0.05f);
            var deskMat = CreateUrpMaterial(MaterialFolder + "/LabDesk.mat", new Color(0.89f, 0.82f, 0.72f), 0.30f, 0.02f);
            var glassMat = CreateEmissiveUrpMaterial(MaterialFolder + "/LabGlass.mat", new Color(0.78f, 0.90f, 1.00f), new Color(0.84f, 0.93f, 1.00f) * 1.15f);
            var accentGlowMat = CreateEmissiveUrpMaterial(MaterialFolder + "/LabAccentGlow.mat", new Color(0.06f, 0.52f, 0.82f), new Color(0.08f, 0.62f, 0.92f) * 0.9f);
            var ceilingLightMat = CreateEmissiveUrpMaterial(MaterialFolder + "/LabCeilingLight.mat", new Color(1.00f, 0.98f, 0.93f), new Color(1.00f, 0.97f, 0.90f) * 1.15f);

            var root = new GameObject("LabRoom");

            // 1. Sàn phòng lab 10m x 10m (y = -1.6m tương ứng chiều cao mắt đứng ~1.6m)
            var structure = new GameObject("Architecture");
            structure.transform.SetParent(root.transform, false);

            CreateRoomPrimitive("Floor", PrimitiveType.Cube, structure.transform,
                new Vector3(0f, -1.65f, 0f), new Vector3(10f, 0.1f, 10f), floorMat);
            CreateRoomPrimitive("StandingPadBase", PrimitiveType.Cylinder, structure.transform,
                new Vector3(0f, -1.595f, 0f), new Vector3(1.5f, 0.012f, 1.5f), trimMat);
            CreateRoomPrimitive("StandingPadGlowRing", PrimitiveType.Cylinder, structure.transform,
                new Vector3(0f, -1.598f, 0f), new Vector3(1.58f, 0.008f, 1.58f), accentGlowMat);
            CreateRoomPrimitive("FloorGuideStrip", PrimitiveType.Cube, structure.transform,
                new Vector3(0f, -1.592f, 1.30f), new Vector3(0.10f, 0.008f, 1.3f), accentGlowMat);

            // 2. Trần giật cấp & 4 dải đèn trần phát sáng
            CreateRoomPrimitive("CeilingOuter", PrimitiveType.Cube, structure.transform,
                new Vector3(0f, 3.25f, 0f), new Vector3(10f, 0.1f, 10f), wallMat);
            CreateRoomPrimitive("CeilingCofferFrameLeft", PrimitiveType.Cube, structure.transform,
                new Vector3(-3.8f, 3.05f, 0f), new Vector3(2.4f, 0.30f, 10f), wallPanelMat);
            CreateRoomPrimitive("CeilingCofferFrameRight", PrimitiveType.Cube, structure.transform,
                new Vector3(3.8f, 3.05f, 0f), new Vector3(2.4f, 0.30f, 10f), wallPanelMat);
            CreateRoomPrimitive("CeilingLightBarLeft", PrimitiveType.Cube, structure.transform,
                new Vector3(-1.8f, 3.16f, 0.8f), new Vector3(0.24f, 0.05f, 5.2f), ceilingLightMat);
            CreateRoomPrimitive("CeilingLightBarRight", PrimitiveType.Cube, structure.transform,
                new Vector3(1.8f, 3.16f, 0.8f), new Vector3(0.24f, 0.05f, 5.2f), ceilingLightMat);
            CreateRoomPrimitive("CeilingLightBarFront", PrimitiveType.Cube, structure.transform,
                new Vector3(0f, 3.16f, 3.4f), new Vector3(3.4f, 0.05f, 0.24f), ceilingLightMat);
            CreateRoomPrimitive("CeilingLightBarBack", PrimitiveType.Cube, structure.transform,
                new Vector3(0f, 3.16f, -1.8f), new Vector3(3.4f, 0.05f, 0.24f), ceilingLightMat);

            // 3. 4 bức tường + phào chân tường + phào trần
            CreateRoomPrimitive("WallFront", PrimitiveType.Cube, structure.transform,
                new Vector3(0f, 0.8f, 5f), new Vector3(10f, 4.9f, 0.15f), wallMat);
            CreateRoomPrimitive("WallBack", PrimitiveType.Cube, structure.transform,
                new Vector3(0f, 0.8f, -5f), new Vector3(10f, 4.9f, 0.15f), wallMat);
            CreateRoomPrimitive("WallLeft", PrimitiveType.Cube, structure.transform,
                new Vector3(-5f, 0.8f, 0f), new Vector3(0.15f, 4.9f, 10f), wallMat);
            CreateRoomPrimitive("WallRight", PrimitiveType.Cube, structure.transform,
                new Vector3(5f, 0.8f, 0f), new Vector3(0.15f, 4.9f, 10f), wallMat);

            CreateRoomPrimitive("BaseboardFront", PrimitiveType.Cube, structure.transform,
                new Vector3(0f, -1.50f, 4.88f), new Vector3(9.8f, 0.20f, 0.08f), trimMat);
            CreateRoomPrimitive("BaseboardBack", PrimitiveType.Cube, structure.transform,
                new Vector3(0f, -1.50f, -4.88f), new Vector3(9.8f, 0.20f, 0.08f), trimMat);
            CreateRoomPrimitive("BaseboardLeft", PrimitiveType.Cube, structure.transform,
                new Vector3(-4.88f, -1.50f, 0f), new Vector3(0.08f, 0.20f, 9.8f), trimMat);
            CreateRoomPrimitive("BaseboardRight", PrimitiveType.Cube, structure.transform,
                new Vector3(4.88f, -1.50f, 0f), new Vector3(0.08f, 0.20f, 9.8f), trimMat);

            // 4. Cột góc + dải đèn LED đứng tạo chiều sâu stereo rõ rệt
            CreateCornerColumn(structure.transform, "ColumnFrontLeft", new Vector3(-4.72f, 0.8f, 4.72f), new Vector3(0.20f, 0f, -0.20f), trimMat, accentGlowMat);
            CreateCornerColumn(structure.transform, "ColumnFrontRight", new Vector3(4.72f, 0.8f, 4.72f), new Vector3(-0.20f, 0f, -0.20f), trimMat, accentGlowMat);
            CreateCornerColumn(structure.transform, "ColumnBackLeft", new Vector3(-4.72f, 0.8f, -4.72f), new Vector3(0.20f, 0f, 0.20f), trimMat, accentGlowMat);
            CreateCornerColumn(structure.transform, "ColumnBackRight", new Vector3(4.72f, 0.8f, -4.72f), new Vector3(-0.20f, 0f, 0.20f), trimMat, accentGlowMat);

            // 5. Cửa sổ đón ánh sáng tự nhiên phía trước & tấm ốp tường 2 bên
            CreateRoomPrimitive("FrontWindowFrame", PrimitiveType.Cube, structure.transform,
                new Vector3(0f, 0.95f, 4.88f), new Vector3(6.4f, 2.7f, 0.08f), trimMat);
            CreateRoomPrimitive("FrontWindowGlass", PrimitiveType.Cube, structure.transform,
                new Vector3(0f, 0.95f, 4.84f), new Vector3(6.1f, 2.4f, 0.04f), glassMat);
            CreateRoomPrimitive("FrontWindowSill", PrimitiveType.Cube, structure.transform,
                new Vector3(0f, -0.40f, 4.78f), new Vector3(6.6f, 0.10f, 0.28f), deskMat);
            CreateRoomPrimitive("FrontWindowMullionLeft", PrimitiveType.Cube, structure.transform,
                new Vector3(-1.55f, 0.95f, 4.81f), new Vector3(0.08f, 2.45f, 0.06f), trimMat);
            CreateRoomPrimitive("FrontWindowMullionRight", PrimitiveType.Cube, structure.transform,
                new Vector3(1.55f, 0.95f, 4.81f), new Vector3(0.08f, 2.45f, 0.06f), trimMat);
            CreateRoomPrimitive("FrontWindowTransom", PrimitiveType.Cube, structure.transform,
                new Vector3(0f, 1.45f, 4.81f), new Vector3(6.15f, 0.07f, 0.06f), trimMat);

            for (var i = -1; i <= 1; i++)
            {
                var z = i * 2.4f;
                CreateRoomPrimitive("LeftWallPanel_" + (i + 1), PrimitiveType.Cube, structure.transform,
                    new Vector3(-4.88f, 0.9f, z), new Vector3(0.06f, 2.8f, 1.8f), wallPanelMat);
                CreateRoomPrimitive("RightWallPanel_" + (i + 1), PrimitiveType.Cube, structure.transform,
                    new Vector3(4.88f, 0.9f, z), new Vector3(0.06f, 2.8f, 1.8f), wallPanelMat);
            }

            // 6. Bệ trưng bày mô hình trung tâm nhiều tầng tại z = 2.55m (lùi ra sau bảng điều khiển dưới 1.45m để không che khuất)
            var pedestal = new GameObject("CenterPedestal");
            pedestal.transform.SetParent(root.transform, false);
            pedestal.transform.localPosition = new Vector3(0f, 0f, 2.55f);

            CreateRoomPrimitive("PedestalStepBottom", PrimitiveType.Cylinder, pedestal.transform,
                new Vector3(0f, -1.53f, 0f), new Vector3(1.45f, 0.07f, 1.45f), trimMat);
            CreateRoomPrimitive("PedestalGlowBottom", PrimitiveType.Cylinder, pedestal.transform,
                new Vector3(0f, -1.45f, 0f), new Vector3(1.30f, 0.016f, 1.30f), accentGlowMat);
            CreateRoomPrimitive("PedestalCoreColumn", PrimitiveType.Cylinder, pedestal.transform,
                new Vector3(0f, -1.16f, 0f), new Vector3(0.95f, 0.28f, 0.95f), pedestalMat);
            CreateRoomPrimitive("PedestalTopPlate", PrimitiveType.Cylinder, pedestal.transform,
                new Vector3(0f, -0.87f, 0f), new Vector3(1.18f, 0.04f, 1.18f), trimMat);
            CreateRoomPrimitive("PedestalGlowTop", PrimitiveType.Cylinder, pedestal.transform,
                new Vector3(0f, -0.83f, 0f), new Vector3(1.22f, 0.015f, 1.22f), accentGlowMat);

            // Điểm neo đặt SurfaceRoot của Graphing
            var anchor = new GameObject("SurfaceMountPoint");
            anchor.transform.SetParent(root.transform, false);
            anchor.transform.localPosition = new Vector3(0f, 0.05f, 2.55f);

            // 7. Nội thất lab tối giản tự dựng đặt sát hai tường bên (không vướng UI 2.0m)
            var furniture = new GameObject("LabFurniture");
            furniture.transform.SetParent(root.transform, false);

            BuildLabBench(furniture.transform, "LeftLabBench", new Vector3(-4.15f, -1.6f, 1.6f), 90f, deskMat, trimMat, glassMat, accentGlowMat, withMonitor: true);
            BuildLabBench(furniture.transform, "RightLabBench", new Vector3(4.15f, -1.6f, 1.6f), -90f, deskMat, trimMat, glassMat, accentGlowMat, withMonitor: false);

            // Tủ kỹ thuật thấp sát tường phải phía sau
            CreateRoomPrimitive("TechCabinetBody", PrimitiveType.Cube, furniture.transform,
                new Vector3(4.35f, -1.05f, -1.6f), new Vector3(0.75f, 1.1f, 1.5f), pedestalMat);
            CreateRoomPrimitive("TechCabinetTop", PrimitiveType.Cube, furniture.transform,
                new Vector3(4.35f, -0.48f, -1.6f), new Vector3(0.80f, 0.06f, 1.56f), deskMat);
            CreateRoomPrimitive("TechCabinetLed", PrimitiveType.Cube, furniture.transform,
                new Vector3(3.96f, -0.65f, -1.6f), new Vector3(0.03f, 0.04f, 1.2f), accentGlowMat);

            // 8. Hệ thống ánh sáng tự nhiên từ cửa sổ + đèn phòng nhẹ (tắt shadows để giữ 60 FPS trên Android)
            var lighting = new GameObject("Lighting");
            lighting.transform.SetParent(root.transform, false);

            var sunLightGo = new GameObject("LabWindowSunlight");
            sunLightGo.transform.SetParent(lighting.transform, false);
            sunLightGo.transform.localPosition = new Vector3(0f, 2.4f, 4.6f);
            sunLightGo.transform.localRotation = Quaternion.Euler(32f, 180f, 0f);
            var sunLight = sunLightGo.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.intensity = 1.25f;
            sunLight.color = new Color(1.00f, 0.95f, 0.85f);
            sunLight.shadows = LightShadows.None;

            var windowBounceGo = new GameObject("LabWindowDaylight");
            windowBounceGo.transform.SetParent(lighting.transform, false);
            windowBounceGo.transform.localPosition = new Vector3(0f, 1.15f, 4.1f);
            var windowBounce = windowBounceGo.AddComponent<Light>();
            windowBounce.type = LightType.Point;
            windowBounce.range = 10f;
            windowBounce.intensity = 2.0f;
            windowBounce.color = new Color(1.00f, 0.97f, 0.90f);
            windowBounce.shadows = LightShadows.None;

            var centerFillGo = new GameObject("LabCeilingFillLight");
            centerFillGo.transform.SetParent(lighting.transform, false);
            centerFillGo.transform.localPosition = new Vector3(0f, 2.6f, 0.8f);
            var centerFill = centerFillGo.AddComponent<Light>();
            centerFill.type = LightType.Point;
            centerFill.range = 11f;
            centerFill.intensity = 1.45f;
            centerFill.color = new Color(0.99f, 0.98f, 0.95f);
            centerFill.shadows = LightShadows.None;

            PrefabUtility.SaveAsPrefabAsset(root, LabRoomPrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.Refresh();
            Debug.Log("[SliceVR] Đã tạo Prefab phòng lab tự dựng (nâng cấp) tại: " + LabRoomPrefabPath);
        }

        [MenuItem("SliceVR/3. Gắn UI & Phòng Lab vào HungTest.unity")]
        public static void BuildHungSandboxScene()
        {
            EnsureFolder(SandboxFolder);

            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                TMP_PackageResourceImporter.ImportResources(true, false, false);
                AssetDatabase.Refresh();
            }

            BuildUIPrefab();
            BuildLabRoomPrefab();

            Scene scene;
            if (System.IO.File.Exists(SandboxScenePath))
            {
                scene = EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);
            }
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }

            // Dọn bản cũ nếu chạy lại nhiều lần để không bị trùng
            RemoveRootByName(scene, "LabRoom");
            RemoveRootByName(scene, "LabControlRig");
            RemoveRootByName(scene, "Directional Light");

            var cam = Object.FindFirstObjectByType<Camera>();
            GameObject camGo;
            if (cam == null)
            {
                camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
            }
            else
            {
                camGo = cam.gameObject;
            }

            camGo.transform.position = Vector3.zero;
            camGo.transform.rotation = Quaternion.identity;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.07f, 0.11f);
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 40f;

            var tester = camGo.GetComponent<SandboxGazeTester>();
            if (tester == null)
            {
                tester = camGo.AddComponent<SandboxGazeTester>();
            }

            var config = AssetDatabase.LoadAssetAtPath<UIConfig>(UIConfigPath);
            var testerSerialized = new SerializedObject(tester);
            testerSerialized.FindProperty("_rayCamera").objectReferenceValue = cam;
            testerSerialized.FindProperty("_config").objectReferenceValue = config;
            testerSerialized.ApplyModifiedPropertiesWithoutUndo();

            var roomPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LabRoomPrefabPath);
            if (roomPrefab != null)
            {
                PrefabUtility.InstantiatePrefab(roomPrefab, scene);
            }

            var uiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(UIRigPrefabPath);
            if (uiPrefab != null)
            {
                PrefabUtility.InstantiatePrefab(uiPrefab, scene);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, SandboxScenePath);
            AssetDatabase.Refresh();
            Debug.Log("[SliceVR] Đã gắn LabRoom + LabControlRig + SandboxGazeTester vào: " + SandboxScenePath);
        }

        /// <summary>
        /// Điểm vào cho Unity batchmode (-executeMethod SliceVR.UI.Editor.LabUIBuilder.BuildAllForHungTest).
        /// </summary>
        public static void BuildAllForHungTest()
        {
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                TMP_PackageResourceImporter.ImportResources(true, false, false);
                AssetDatabase.Refresh();
            }

            BuildUIPrefab();
            BuildLabRoomPrefab();
            BuildHungSandboxScene();
        }

        private static void RemoveRootByName(Scene scene, string objectName)
        {
            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == objectName)
                {
                    Object.DestroyImmediate(roots[i]);
                }
            }
        }

        private static GameObject CreateWorldCanvas(string name, Transform parent, Vector2 size, float worldScale)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(parent, false);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            rect.localScale = Vector3.one * worldScale;
            return go;
        }

        private static void PlaceOnArc(Transform target, float radius, float angleDegrees, float heightOffset)
        {
            var rad = angleDegrees * Mathf.Deg2Rad;
            target.localPosition = new Vector3(Mathf.Sin(rad) * radius, heightOffset, Mathf.Cos(rad) * radius);
            target.localRotation = Quaternion.Euler(0f, angleDegrees, 0f);
        }

        private static GameObject AddPanelBackground(Transform parent, Color color, Sprite glassSprite)
        {
            var bg = new GameObject("Background", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            bg.transform.SetParent(parent, false);
            var rect = bg.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var img = bg.GetComponent<UnityEngine.UI.Image>();
            img.sprite = glassSprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return bg;
        }

        private static GazeButton CreateGazeButton(
            string name,
            Transform parent,
            UIConfig config,
            Sprite buttonGlassSprite,
            Sprite ringSprite,
            string text,
            Vector2 anchoredPos,
            Vector2 size,
            float fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(BoxCollider), typeof(GazeButton));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            var bg = go.GetComponent<UnityEngine.UI.Image>();
            bg.sprite = buttonGlassSprite;
            bg.type = UnityEngine.UI.Image.Type.Sliced;
            bg.color = config.NormalColor;
            bg.raycastTarget = false;

            var collider = go.GetComponent<BoxCollider>();
            collider.size = new Vector3(size.x, size.y, 4f);
            collider.center = Vector3.zero;

            var ringSize = Mathf.Min(size.y - 12f, 40f);
            var progressGo = new GameObject("DwellProgress", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            progressGo.transform.SetParent(go.transform, false);
            var progressRect = progressGo.GetComponent<RectTransform>();
            progressRect.anchorMin = new Vector2(1f, 0.5f);
            progressRect.anchorMax = new Vector2(1f, 0.5f);
            progressRect.pivot = new Vector2(1f, 0.5f);
            progressRect.anchoredPosition = new Vector2(-8f, 0f);
            progressRect.sizeDelta = new Vector2(ringSize, ringSize);

            var progressImg = progressGo.GetComponent<UnityEngine.UI.Image>();
            progressImg.sprite = ringSprite;
            progressImg.type = UnityEngine.UI.Image.Type.Filled;
            progressImg.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            progressImg.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
            progressImg.fillClockwise = true;
            progressImg.fillAmount = 0f;
            progressImg.color = config.DwellProgressColor;
            progressImg.raycastTarget = false;

            var label = CreateLabel("Label", go.transform, text, fontSize, FontStyles.Bold,
                HeaderTextColor, new Vector2(-10f, 0f), new Vector2(size.x - ringSize - 20f, size.y - 10f));

            var button = go.GetComponent<GazeButton>();
            button.Configure(config, bg, progressImg, label);
            return button;
        }

        private static Sprite CreateOrLoadRingSprite(string assetPath)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var center = (size - 1) * 0.5f;
            var outerR = size * 0.46f;
            var innerR = size * 0.30f;

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = x - center;
                    var dy = y - center;
                    var dist = Mathf.Sqrt(dx * dx + dy * dy);
                    var alphaOuter = Mathf.Clamp01(outerR - dist + 1f);
                    var alphaInner = Mathf.Clamp01(dist - innerR + 1f);
                    var alpha = Mathf.Min(alphaOuter, alphaInner);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            var pngBytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            System.IO.File.WriteAllBytes(assetPath, pngBytes);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static TMP_Text CreateLabel(
            string name,
            Transform parent,
            string text,
            float fontSize,
            FontStyles style,
            Color color,
            Vector2 anchoredPos,
            Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void CreateRoomPrimitive(
            string name,
            PrimitiveType type,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }

            // Xoá collider không cần thiết trên tường/trần để không cản tia nhìn UI
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }
        }

        private static void CreateCornerColumn(
            Transform parent,
            string name,
            Vector3 position,
            Vector3 ledOffset,
            Material trimMat,
            Material glowMat)
        {
            var col = new GameObject(name);
            col.transform.SetParent(parent, false);
            col.transform.localPosition = position;

            CreateRoomPrimitive("Pillar", PrimitiveType.Cube, col.transform,
                Vector3.zero, new Vector3(0.42f, 4.9f, 0.42f), trimMat);
            CreateRoomPrimitive("VerticalLed", PrimitiveType.Cube, col.transform,
                ledOffset, new Vector3(0.05f, 4.2f, 0.05f), glowMat);
        }

        private static void BuildLabBench(
            Transform parent,
            string name,
            Vector3 floorPos,
            float yawDegrees,
            Material deskMat,
            Material trimMat,
            Material glassMat,
            Material glowMat,
            bool withMonitor)
        {
            var bench = new GameObject(name);
            bench.transform.SetParent(parent, false);
            bench.transform.localPosition = floorPos;
            bench.transform.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);

            // Mặt bàn (cao 0.85m so với sàn)
            CreateRoomPrimitive("TableTop", PrimitiveType.Cube, bench.transform,
                new Vector3(0f, 0.85f, 0f), new Vector3(2.2f, 0.07f, 0.85f), deskMat);

            // 4 chân bàn
            CreateRoomPrimitive("LegFL", PrimitiveType.Cube, bench.transform,
                new Vector3(-0.98f, 0.41f, -0.34f), new Vector3(0.08f, 0.82f, 0.08f), trimMat);
            CreateRoomPrimitive("LegFR", PrimitiveType.Cube, bench.transform,
                new Vector3(0.98f, 0.41f, -0.34f), new Vector3(0.08f, 0.82f, 0.08f), trimMat);
            CreateRoomPrimitive("LegBL", PrimitiveType.Cube, bench.transform,
                new Vector3(-0.98f, 0.41f, 0.34f), new Vector3(0.08f, 0.82f, 0.08f), trimMat);
            CreateRoomPrimitive("LegBR", PrimitiveType.Cube, bench.transform,
                new Vector3(0.98f, 0.41f, 0.34f), new Vector3(0.08f, 0.82f, 0.08f), trimMat);

            if (withMonitor)
            {
                CreateRoomPrimitive("MonitorStand", PrimitiveType.Cube, bench.transform,
                    new Vector3(0f, 0.99f, -0.15f), new Vector3(0.14f, 0.22f, 0.14f), trimMat);
                CreateRoomPrimitive("MonitorFrame", PrimitiveType.Cube, bench.transform,
                    new Vector3(0f, 1.24f, -0.15f), new Vector3(0.86f, 0.50f, 0.05f), trimMat);
                CreateRoomPrimitive("MonitorScreen", PrimitiveType.Cube, bench.transform,
                    new Vector3(0f, 1.24f, -0.12f), new Vector3(0.78f, 0.42f, 0.02f), glassMat);
                CreateRoomPrimitive("MonitorAccentBar", PrimitiveType.Cube, bench.transform,
                    new Vector3(0f, 1.02f, -0.11f), new Vector3(0.76f, 0.025f, 0.02f), glowMat);
            }
        }

        private static Texture2D CreateOrLoadFloorGridTexture(string assetPath)
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var baseCol = new Color(0.93f, 0.90f, 0.83f, 1f);
            var minorLine = new Color(0.81f, 0.77f, 0.70f, 1f);
            var majorLine = new Color(0.72f, 0.67f, 0.59f, 1f);

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var isMajor = x < 3 || y < 3 || x >= size - 2 || y >= size - 2;
                    var isMinor = (x % 128) < 2 || (y % 128) < 2;
                    tex.SetPixel(x, y, isMajor ? majorLine : (isMinor ? minorLine : baseCol));
                }
            }

            tex.Apply();
            var pngBytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            System.IO.File.WriteAllBytes(assetPath, pngBytes);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.anisoLevel = 4;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static Material CreateUrpMaterial(
            string assetPath,
            Color color,
            float smoothness,
            float metallic = 0f,
            Texture2D mainTex = null,
            Vector2? tiling = null)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }

            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            if (mainTex != null)
            {
                mat.mainTexture = mainTex;
                if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", mainTex);
                    if (tiling.HasValue)
                    {
                        mat.SetTextureScale("_BaseMap", tiling.Value);
                    }
                }
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateEmissiveUrpMaterial(string assetPath, Color baseColor, Color emissionColor)
        {
            var mat = CreateUrpMaterial(assetPath, baseColor, 0.6f, 0.1f);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.SetColor("_EmissionColor", emissionColor);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Tự sinh sprite kính lỏng (Liquid Glass) bo góc 9-slice có vệt sáng phản chiếu phía trên và viền kính sáng mảnh.
        /// Tối ưu 60 FPS trên VR mobile (không cần grab-pass blur nặng).
        /// </summary>
        private static Sprite CreateGlassSprite(string assetPath, int size, float cornerRadius, float rimWidth, bool isPanel)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var half = (size - 1) * 0.5f;
            var boxHalf = half - cornerRadius - 1f;

            for (var y = 0; y < size; y++)
            {
                var v = (float)y / (size - 1); // 0 = đáy, 1 = đỉnh
                for (var x = 0; x < size; x++)
                {
                    var u = (float)x / (size - 1);
                    var px = Mathf.Abs(x - half) - boxHalf;
                    var py = Mathf.Abs(y - half) - boxHalf;
                    var outside = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude;
                    var inside = Mathf.Min(Mathf.Max(px, py), 0f);
                    var sdf = outside + inside - cornerRadius; // âm = bên trong bo góc

                    var shapeAlpha = Mathf.Clamp01(0.5f - sdf);
                    if (shapeAlpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // Vệt bóng phản chiếu Liquid Glass mạnh ở mép trên & góc trái-trên
                    var topSheen = Mathf.Pow(Mathf.Clamp01((v - 0.52f) / 0.48f), 2.2f) * (isPanel ? 0.34f : 0.28f);
                    var diagGlow = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs((u * 0.7f + (1f - v) * 0.7f) - 0.35f) * 2.4f), 2f) * 0.14f;

                    // Viền khúc xạ sáng quanh mép kính (mạnh hơn ở cạnh trên/trái)
                    var distFromEdge = -sdf;
                    var rimFactor = Mathf.Clamp01(1f - distFromEdge / rimWidth);
                    var directionalRim = Mathf.Lerp(0.45f, 1.0f, (v * 0.65f + (1f - u) * 0.35f));
                    var rimBoost = rimFactor * directionalRim;

                    var bodyShade = Mathf.Lerp(0.76f, 1.0f, v);
                    var brightness = Mathf.Clamp01(bodyShade + topSheen + diagGlow + rimBoost * 0.55f);
                    var alpha = Mathf.Clamp01(Mathf.Lerp(0.78f, 0.92f, v) + rimBoost * 0.25f) * shapeAlpha;

                    tex.SetPixel(x, y, new Color(brightness, brightness, brightness, alpha));
                }
            }

            tex.Apply();
            var pngBytes = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            System.IO.File.WriteAllBytes(assetPath, pngBytes);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.alphaIsTransparency = true;
                var border = Mathf.Ceil(cornerRadius + 4f);
                importer.spriteBorder = new Vector4(border, border, border, border);
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static void ApplyOceanThemeToConfig(UIConfig config)
        {
            if (config == null)
            {
                return;
            }

            var serialized = new SerializedObject(config);
            serialized.FindProperty("_normalColor").colorValue = new Color(0.08f, 0.34f, 0.58f, 0.64f);
            serialized.FindProperty("_hoverColor").colorValue = new Color(0.18f, 0.58f, 0.88f, 0.80f);
            serialized.FindProperty("_activeColor").colorValue = new Color(0.06f, 0.68f, 0.94f, 0.88f);
            serialized.FindProperty("_dwellProgressColor").colorValue = new Color(1.00f, 0.82f, 0.28f, 1.00f);
            serialized.FindProperty("_disabledColor").colorValue = new Color(0.16f, 0.26f, 0.38f, 0.34f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
        }

        private static T LoadOrCreateAsset<T>(string assetPath) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, assetPath);
            return asset;
        }

        private static void EnsureFolder(string folderPath)
        {
            var parts = folderPath.Split('/');
            var current = parts[0];
            for (var i = 1; i < parts.Length; i++)
            {
                var next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }
    }
}
