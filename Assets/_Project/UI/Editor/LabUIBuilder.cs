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

        private static readonly Color PanelBgColor = new Color(0.05f, 0.11f, 0.20f, 0.80f);
        private static readonly Color SectionBgColor = new Color(0.03f, 0.08f, 0.15f, 0.68f);
        private static readonly Color PlotBgColor = new Color(0.02f, 0.06f, 0.13f, 0.92f);
        private static readonly Color TooltipBgColor = new Color(0.04f, 0.11f, 0.21f, 0.90f);
        private static readonly Color HeaderTextColor = new Color(0.96f, 0.98f, 1.00f, 1.00f);
        private static readonly Color MutedTextColor = new Color(0.68f, 0.80f, 0.92f, 1.00f);
        private static readonly Color AccentTextColor = new Color(1.00f, 0.82f, 0.30f, 1.00f);
        private static readonly Color CyanAccentColor = new Color(0.24f, 0.82f, 1.00f, 1.00f);
        private static readonly Color SubtleBorderColor = new Color(0.46f, 0.74f, 0.96f, 0.26f);

        [MenuItem("SliceVR/1. Tạo Assets & Prefab UI (S3-12, S3-13)")]
        public static void BuildUIPrefab()
        {
            EnsureFolder(ConfigFolder);
            EnsureFolder(PrefabFolder);

            var config = LoadOrCreateAsset<UIConfig>(UIConfigPath);
            ApplyOceanThemeToConfig(config);
            EnsureFolder(MaterialFolder);
            var ringSprite = CreateRingSprite(MaterialFolder + "/RadialRingSprite.png");
            var glassPanelSprite = CreateGlassSprite(MaterialFolder + "/LiquidGlassPanel.png", 256, 36f, 2.5f, true);
            var glassButtonSprite = CreateGlassSprite(MaterialFolder + "/LiquidGlassButton.png", 128, 20f, 1.8f, false);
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
            var attentionFader = root.AddComponent<UIAttentionFader>();
            var controller = root.AddComponent<ControlPanelController>();

            var distance = config.PanelDistanceMeters;

            // 1. Cánh trái (-48°): Chọn hàm & thẻ tham số p (kính tối xanh sapphire sắc nét trên tường xanh ngọc)
            var leftCanvas = CreateWorldCanvas("FunctionPanelCanvas", root.transform, new Vector2(480f, 650f), 0.002f);
            PlaceOnArc(leftCanvas.transform, distance, -48f, 0.05f);

            var leftBg = AddPanelBackground(leftCanvas.transform, PanelBgColor, glassPanelSprite);
            CreateSolidRect("HeaderAccentBar", leftBg.transform, new Vector2(0f, 307f), new Vector2(96f, 4f), CyanAccentColor);
            CreateLabel("HeaderText", leftBg.transform, "CHỌN HÀM z = f(x, y)", 26, FontStyles.Bold, HeaderTextColor,
                new Vector2(0f, 272f), new Vector2(440f, 40f));
            CreateLabel("HeaderSubtitle", leftBg.transform, "5 mặt bậc hai cơ bản", 15, FontStyles.Normal, MutedTextColor,
                new Vector2(0f, 238f), new Vector2(440f, 24f));

            var fnButtons = new GazeButton[5];
            for (var i = 0; i < fnButtons.Length; i++)
            {
                var y = 180f - i * 74f;
                fnButtons[i] = CreateGazeButton("FunctionButton_" + i, leftBg.transform, config, glassButtonSprite, ringSprite,
                    "Hàm " + (i + 1), new Vector2(0f, y), new Vector2(428f, 64f), 20, TextAlignmentOptions.Left);
            }

            var paramCard = CreateGlassCard("ParamSectionCard", leftBg.transform, SectionBgColor, glassButtonSprite,
                new Vector2(0f, -238f), new Vector2(432f, 132f));
            CreateLabel("ParamSectionTitle", paramCard.transform, "THAM SỐ p", 16, FontStyles.Bold, MutedTextColor,
                new Vector2(-105f, 36f), new Vector2(180f, 28f), TextAlignmentOptions.Left);
            var paramPText = CreateLabel("ParameterPText", paramCard.transform, "p = 1.00", 22, FontStyles.Bold,
                AccentTextColor, new Vector2(105f, 36f), new Vector2(180f, 32f), TextAlignmentOptions.Right);
            var paramPDec = CreateGazeButton("ParamPDecreaseButton", paramCard.transform, config, glassButtonSprite, ringSprite,
                "◀  Giảm p", new Vector2(-105f, -22f), new Vector2(198f, 52f), 19);
            paramPDec.SetBehaviorOptions(false, true, 0.65f);
            var paramPInc = CreateGazeButton("ParamPIncreaseButton", paramCard.transform, config, glassButtonSprite, ringSprite,
                "Tăng p  ▶", new Vector2(105f, -22f), new Vector2(198f, 52f), 19);
            paramPInc.SetBehaviorOptions(false, true, 0.65f);

            // 2. Bảng dưới giữa (0°): bục điều khiển nghiêng gần mắt, chia dải header + 3 hàng nút cân xứng + thanh trạng thái
            var centerCanvas = CreateWorldCanvas("ControlBarCanvas", root.transform, new Vector2(860f, 368f), 0.00145f);
            centerCanvas.transform.localPosition = new Vector3(0f, -0.56f, 1.45f);
            centerCanvas.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);

            var centerBg = AddPanelBackground(centerCanvas.transform, PanelBgColor, glassPanelSprite);

            var headerStrip = CreateGlassCard("HeaderStrip", centerBg.transform, SectionBgColor, glassButtonSprite,
                new Vector2(0f, 144f), new Vector2(820f, 54f));
            var fnTitleText = CreateLabel("FunctionTitleText", headerStrip.transform, "Yên ngựa — z = x² − y²", 23,
                FontStyles.Bold, HeaderTextColor, new Vector2(-168f, 0f), new Vector2(450f, 38f), TextAlignmentOptions.Left);
            var sliceValText = CreateLabel("SliceValueText", headerStrip.transform, "x = 0.00", 21,
                FontStyles.Bold, AccentTextColor, new Vector2(145f, 0f), new Vector2(156f, 34f), TextAlignmentOptions.Right);
            var rotText = CreateLabel("RotationText", headerStrip.transform, "Góc xoay: 0°", 18,
                FontStyles.Normal, MutedTextColor, new Vector2(315f, 0f), new Vector2(160f, 34f), TextAlignmentOptions.Right);

            // Hàng 1: Chọn trục cắt + bước c
            var axisXBtn = CreateGazeButton("AxisXButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Cắt x = c", new Vector2(-321f, 74f), new Vector2(166f, 54f), 20);
            var axisYBtn = CreateGazeButton("AxisYButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Cắt y = c", new Vector2(-145f, 74f), new Vector2(166f, 54f), 20);
            var axisZBtn = CreateGazeButton("AxisZButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Cắt z = c", new Vector2(31f, 74f), new Vector2(166f, 54f), 20);
            CreateSolidRect("Row1Divider", centerBg.transform, new Vector2(140f, 74f), new Vector2(2f, 36f), SubtleBorderColor);
            var sliceDecBtn = CreateGazeButton("SliceDecreaseButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "◀ c", new Vector2(223f, 74f), new Vector2(112f, 54f), 20);
            sliceDecBtn.SetBehaviorOptions(false, true, 0.65f);
            var sliceIncBtn = CreateGazeButton("SliceIncreaseButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "c ▶", new Vector2(348f, 74f), new Vector2(112f, 54f), 20);
            sliceIncBtn.SetBehaviorOptions(false, true, 0.65f);

            // Hàng 2: Xoay & chế độ hiển thị
            var rotLeftBtn = CreateGazeButton("RotateLeftButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "⟲ 45°", new Vector2(-340f, 4f), new Vector2(128f, 54f), 20);
            var rotRightBtn = CreateGazeButton("RotateRightButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "⟳ 45°", new Vector2(-202f, 4f), new Vector2(128f, 54f), 20);
            var hideHalfBtn = CreateGazeButton("HideHalfButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Ẩn nửa mặt: TẮT", new Vector2(0f, 4f), new Vector2(256f, 54f), 19);
            var heightColorBtn = CreateGazeButton("HeightColorButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Tô màu cao độ: BẬT", new Vector2(271f, 4f), new Vector2(266f, 54f), 18);

            // Hàng 3: Tiện ích (4 cột cân xứng hai biên ±403px)
            var recenterBtn = CreateGazeButton("RecenterButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Đặt lại góc", new Vector2(-306f, -66f), new Vector2(194f, 52f), 18);
            var stereoBtn = CreateGazeButton("StereoToggleButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Stereo: BẬT", new Vector2(-102f, -66f), new Vector2(194f, 52f), 18);
            var soundBtn = CreateGazeButton("SoundToggleButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Âm thanh: BẬT", new Vector2(102f, -66f), new Vector2(194f, 52f), 18);
            var challengeBtn = CreateGazeButton("ChallengeToggleButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Thử thách: BẬT", new Vector2(306f, -66f), new Vector2(194f, 52f), 18);

            // Thanh trạng thái gọn ở đáy
            var statusFooter = CreateGlassCard("StatusFooter", centerBg.transform, SectionBgColor, glassButtonSprite,
                new Vector2(0f, -136f), new Vector2(820f, 44f));
            var statusText = CreateLabel("StatusMessageText", statusFooter.transform,
                "Nhìn giữ 1,5 giây vào nút để chọn.", 17, FontStyles.Italic, MutedTextColor,
                Vector2.zero, new Vector2(790f, 34f));

            // 4. Box thuyết minh chức năng (kính tối + vạch nhấn cyan dọc bên trái)
            var tooltipCanvas = CreateWorldCanvas("TooltipBannerCanvas", root.transform, new Vector2(880f, 106f), 0.002f);
            tooltipCanvas.transform.localPosition = new Vector3(0f, 0.86f, distance);
            tooltipCanvas.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);

            var tooltipBoxGo = CreateGlassCard("TooltipBox", tooltipCanvas.transform, TooltipBgColor, glassButtonSprite,
                Vector2.zero, new Vector2(880f, 106f));
            var tooltipRect = tooltipBoxGo.GetComponent<RectTransform>();
            tooltipRect.anchorMin = Vector2.zero;
            tooltipRect.anchorMax = Vector2.one;
            tooltipRect.offsetMin = Vector2.zero;
            tooltipRect.offsetMax = Vector2.zero;
            CreateSolidRect("TooltipAccentBar", tooltipBoxGo.transform, new Vector2(-416f, 0f), new Vector2(6f, 68f), CyanAccentColor);

            var tooltipBody = CreateLabel("TooltipText", tooltipBoxGo.transform, string.Empty, 24,
                FontStyles.Normal, HeaderTextColor, new Vector2(12f, 0f), new Vector2(816f, 86f));
            var tooltipController = tooltipCanvas.AddComponent<TooltipBoxController>();
            tooltipController.Configure(tooltipBoxGo, tooltipBody, 1.0f);
            tooltipBoxGo.SetActive(false);

            // 5. Thẻ Thử thách thao tác khám phá mặt cong (đặt ngay dưới hộp thuyết minh, phía trên mô hình 3D)
            var challengeCanvas = CreateWorldCanvas("ChallengeBannerCanvas", root.transform, new Vector2(880f, 154f), 0.0017f);
            challengeCanvas.transform.localPosition = new Vector3(0f, 0.59f, distance);
            challengeCanvas.transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);

            var challengeCard = CreateGlassCard("ChallengeCard", challengeCanvas.transform, TooltipBgColor, glassButtonSprite,
                Vector2.zero, new Vector2(880f, 154f));
            var challengeCardBg = challengeCard.GetComponent<UnityEngine.UI.Image>();

            var challengeAccentGo = new GameObject("ChallengeAccentBar", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            challengeAccentGo.transform.SetParent(challengeCard.transform, false);
            var challengeAccentRect = challengeAccentGo.GetComponent<RectTransform>();
            challengeAccentRect.anchoredPosition = new Vector2(-422f, 0f);
            challengeAccentRect.sizeDelta = new Vector2(6f, 108f);
            var challengeAccentImg = challengeAccentGo.GetComponent<UnityEngine.UI.Image>();
            challengeAccentImg.color = CyanAccentColor;
            challengeAccentImg.raycastTarget = false;

            var challengeHeader = CreateLabel("ChallengeHeaderText", challengeCard.transform,
                "THỬ THÁCH 1/5  ·  Hai đường thẳng cắt nhau", 20, FontStyles.Bold, CyanAccentColor,
                new Vector2(-158f, 42f), new Vector2(492f, 34f), TextAlignmentOptions.Left);
            var challengeProgress = CreateLabel("ChallengeProgressText", challengeCard.transform,
                "Đã khám phá: 0/5", 17, FontStyles.Bold, MutedTextColor,
                new Vector2(266f, 42f), new Vector2(286f, 32f), TextAlignmentOptions.Right);
            var challengeBody = CreateLabel("ChallengeBodyText", challengeCard.transform,
                "Chọn mặt Yên ngựa (z = x² − y²) rồi cắt để thấy thiết diện là 2 đường thẳng cắt nhau.",
                20, FontStyles.Normal, HeaderTextColor,
                new Vector2(-108f, -16f), new Vector2(592f, 76f), TextAlignmentOptions.Left);

            var challengePrevBtn = CreateGazeButton("ChallengePrevButton", challengeCard.transform, config, glassButtonSprite, ringSprite,
                "Trước", new Vector2(260f, -18f), new Vector2(98f, 48f), 17);
            var challengeNextBtn = CreateGazeButton("ChallengeNextButton", challengeCard.transform, config, glassButtonSprite, ringSprite,
                "Tiếp", new Vector2(370f, -18f), new Vector2(98f, 48f), 17);

            var challengePanel = challengeCanvas.AddComponent<DiscoveryChallengePanel>();
            challengePanel.Configure(
                challengeCard,
                challengeCardBg,
                challengeAccentImg,
                challengeHeader,
                challengeProgress,
                challengeBody,
                challengePrevBtn,
                challengeNextBtn);

            // 3. Cánh phải (+48°): Bảng 2D thiết diện (S3-13) — đối xứng với bảng trái
            var rightCanvas = CreateWorldCanvas("SlicePlot2DCanvas", root.transform, new Vector2(540f, 650f), 0.002f);
            PlaceOnArc(rightCanvas.transform, distance, 48f, 0.05f);

            var rightBg = AddPanelBackground(rightCanvas.transform, PanelBgColor, glassPanelSprite);
            var plotPanel = rightCanvas.AddComponent<SlicePlot2DPanel>();

            CreateSolidRect("HeaderAccentBar", rightBg.transform, new Vector2(0f, 307f), new Vector2(96f, 4f), CyanAccentColor);
            var plotTitle = CreateLabel("PlotTitleText", rightBg.transform, "THIẾT DIỆN 2D", 26,
                FontStyles.Bold, HeaderTextColor, new Vector2(0f, 272f), new Vector2(480f, 40f));

            var formulaPill = CreateGlassCard("FormulaPill", rightBg.transform, SectionBgColor, glassButtonSprite,
                new Vector2(0f, 222f), new Vector2(472f, 48f));
            var plotFormula = CreateLabel("PlotFormulaText", formulaPill.transform, "x = 0.00 → z = −y²", 22,
                FontStyles.Bold, AccentTextColor, Vector2.zero, new Vector2(448f, 38f));

            var plotAreaGo = CreateGlassCard("PlotArea", rightBg.transform, PlotBgColor, glassButtonSprite,
                new Vector2(12f, -26f), new Vector2(444f, 392f));
            var plotOutline = plotAreaGo.AddComponent<UnityEngine.UI.Outline>();
            plotOutline.effectColor = SubtleBorderColor;
            plotOutline.effectDistance = new Vector2(2f, 2f);

            var graphicGo = new GameObject("PlotGraphic", typeof(RectTransform), typeof(SlicePlot2DGraphic));
            graphicGo.transform.SetParent(plotAreaGo.transform, false);
            var graphicRect = graphicGo.GetComponent<RectTransform>();
            graphicRect.anchorMin = Vector2.zero;
            graphicRect.anchorMax = Vector2.one;
            graphicRect.offsetMin = Vector2.zero;
            graphicRect.offsetMax = Vector2.zero;
            var plotGraphic = graphicGo.GetComponent<SlicePlot2DGraphic>();

            var hAxisLabel = CreateLabel("HorizontalAxisText", rightBg.transform, "y", 22,
                FontStyles.Bold, CyanAccentColor, new Vector2(220f, -236f), new Vector2(60f, 32f));
            var vAxisLabel = CreateLabel("VerticalAxisText", rightBg.transform, "z", 22,
                FontStyles.Bold, CyanAccentColor, new Vector2(-230f, 148f), new Vector2(46f, 32f));

            var boundsPill = CreateGlassCard("BoundsPill", rightBg.transform, SectionBgColor, glassButtonSprite,
                new Vector2(0f, -282f), new Vector2(444f, 36f));
            var boundsLabel = CreateLabel("BoundsText", boundsPill.transform, "y ∈ [-2, 2] | z ∈ [-4, 4]", 17,
                FontStyles.Normal, MutedTextColor, Vector2.zero, new Vector2(420f, 28f));

            var emptyLabel = CreateLabel("EmptyStateText", plotAreaGo.transform, string.Empty, 20,
                FontStyles.Italic, MutedTextColor, Vector2.zero, new Vector2(360f, 80f));
            emptyLabel.gameObject.SetActive(false);

            plotPanel.Configure(plotGraphic, plotTitle, plotFormula, hAxisLabel, vAxisLabel, boundsLabel, emptyLabel);

            attentionFader.Configure(new[]
            {
                leftCanvas.GetComponent<CanvasGroup>(),
                centerCanvas.GetComponent<CanvasGroup>(),
                rightCanvas.GetComponent<CanvasGroup>(),
                tooltipCanvas.GetComponent<CanvasGroup>(),
                challengeCanvas.GetComponent<CanvasGroup>()
            });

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
            ctrlSerialized.FindProperty("_soundToggleButton").objectReferenceValue = soundBtn;
            ctrlSerialized.FindProperty("_challengeToggleButton").objectReferenceValue = challengeBtn;
            ctrlSerialized.FindProperty("_challengePanel").objectReferenceValue = challengePanel;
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
            ClassroomRoomBuilder.BuildAllClassroomPrefabsAndRoom();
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
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            var group = go.GetComponent<CanvasGroup>();
            group.alpha = 1f;
            group.interactable = false;
            group.blocksRaycasts = false;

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

        private static GameObject CreateGlassCard(
            string name,
            Transform parent,
            Color color,
            Sprite glassSprite,
            Vector2 anchoredPos,
            Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = glassSprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return go;
        }

        private static void CreateSolidRect(
            string name,
            Transform parent,
            Vector2 anchoredPos,
            Vector2 size,
            Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.color = color;
            img.raycastTarget = false;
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
            float fontSize,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center)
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

            var ringSize = Mathf.Min(size.y - 16f, 36f);
            var progressGo = new GameObject("DwellProgress", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            progressGo.transform.SetParent(go.transform, false);
            var progressRect = progressGo.GetComponent<RectTransform>();
            progressRect.anchorMin = new Vector2(1f, 0.5f);
            progressRect.anchorMax = new Vector2(1f, 0.5f);
            progressRect.pivot = new Vector2(1f, 0.5f);
            progressRect.anchoredPosition = new Vector2(-10f, 0f);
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

            var labelOffsetX = alignment == TextAlignmentOptions.Left ? -8f : -10f;
            var labelWidth = alignment == TextAlignmentOptions.Left
                ? size.x - ringSize - 38f
                : size.x - ringSize - 22f;
            var label = CreateLabel("Label", go.transform, text, fontSize, FontStyles.Bold,
                HeaderTextColor, new Vector2(labelOffsetX, 0f), new Vector2(labelWidth, size.y - 10f), alignment);

            var button = go.GetComponent<GazeButton>();
            button.Configure(config, bg, progressImg, label);
            return button;
        }

        private static Sprite CreateRingSprite(string assetPath)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var center = (size - 1) * 0.5f;
            var outerR = size * 0.46f;
            var innerR = size * 0.33f;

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
            Vector2 size,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center)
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
            tmp.alignment = alignment;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        /// <summary>
        /// Tự sinh sprite kính mờ (Spatial Frosted Glass) bo góc 9-slice sắc nét,
        /// có phản chiếu nhẹ mép trên, viền khúc xạ mảnh và đổ bóng nội vi tinh tế ở đáy.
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
                    var sdf = outside + inside - cornerRadius;

                    var shapeAlpha = Mathf.Clamp01(0.5f - sdf);
                    if (shapeAlpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // Thân kính chuyển sắc mịn, sạch, không bị bệt trắng nửa trên
                    var bodyShade = Mathf.Lerp(0.84f, 0.98f, v);
                    var topSheen = Mathf.Pow(Mathf.Clamp01((v - 0.74f) / 0.26f), 2.0f) * (isPanel ? 0.20f : 0.15f);
                    var bottomShade = Mathf.Pow(Mathf.Clamp01((0.18f - v) / 0.18f), 1.8f) * 0.08f;

                    // Viền khúc xạ mảnh sắc nét (mạnh hơn ở cạnh trên-trái)
                    var distFromEdge = -sdf;
                    var rimFactor = Mathf.Clamp01(1f - distFromEdge / rimWidth);
                    var directionalRim = Mathf.Lerp(0.32f, 1.0f, v * 0.68f + (1f - u) * 0.32f);
                    var rimBoost = rimFactor * directionalRim;

                    var brightness = Mathf.Clamp01(bodyShade + topSheen - bottomShade + rimBoost * (isPanel ? 0.48f : 0.40f));
                    var alpha = Mathf.Clamp01(Mathf.Lerp(0.88f, 0.96f, v) + rimBoost * 0.12f) * shapeAlpha;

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
            serialized.FindProperty("_normalColor").colorValue = new Color(0.10f, 0.21f, 0.35f, 0.80f);
            serialized.FindProperty("_hoverColor").colorValue = new Color(0.16f, 0.46f, 0.74f, 0.94f);
            serialized.FindProperty("_activeColor").colorValue = new Color(0.06f, 0.58f, 0.84f, 0.96f);
            serialized.FindProperty("_dwellProgressColor").colorValue = new Color(1.00f, 0.84f, 0.26f, 1.00f);
            serialized.FindProperty("_disabledColor").colorValue = new Color(0.10f, 0.14f, 0.21f, 0.38f);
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
