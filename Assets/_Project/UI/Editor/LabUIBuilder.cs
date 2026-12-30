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

        private static readonly Color PanelBgColor = new Color(0.04f, 0.09f, 0.17f, 0.93f);
        private static readonly Color SectionBgColor = new Color(0.02f, 0.06f, 0.12f, 0.84f);
        private static readonly Color PlotBgColor = new Color(0.02f, 0.06f, 0.13f, 0.95f);
        private static readonly Color TooltipBgColor = new Color(0.03f, 0.09f, 0.18f, 0.96f);
        private static readonly Color HeaderTextColor = new Color(0.96f, 0.98f, 1.00f, 1.00f);
        private static readonly Color MutedTextColor = new Color(0.82f, 0.90f, 0.98f, 1.00f);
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
            var glassPanelSprite = CreateGlassSprite(MaterialFolder + "/LiquidGlassPanel.png", 256, 18f, 2.5f, true);
            var glassButtonSprite = CreateGlassSprite(MaterialFolder + "/LiquidGlassButton.png", 128, 10f, 1.8f, false);
            var gearIconSprite = CreateGearIconSprite(MaterialFolder + "/SettingsGearIcon.png");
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
            var panelMover = root.AddComponent<UIPanelMover>();

            var distance = config.PanelDistanceMeters;

            // 1. Cánh trái (-57°): Chọn hàm & tham số p — mở rộng để không che Sổ ghi đầu bài trên bàn giáo viên (-41°..-36°)
            var leftCanvas = CreateWorldCanvas("FunctionPanelCanvas", root.transform, new Vector2(480f, 650f), 0.0019f);
            PlaceOnArc(leftCanvas.transform, distance, -57f, 0.05f);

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
                "Giảm p", new Vector2(-105f, -22f), new Vector2(198f, 52f), 19);
            paramPDec.SetBehaviorOptions(false, true, 0.65f);
            var paramPInc = CreateGazeButton("ParamPIncreaseButton", paramCard.transform, config, glassButtonSprite, ringSprite,
                "Tăng p", new Vector2(105f, -22f), new Vector2(198f, 52f), 19);
            paramPInc.SetBehaviorOptions(false, true, 0.65f);

            // 2. Bảng dưới giữa (0°): chỉ giữ điều khiển đồ thị ở màn chính; gom cài đặt hệ thống vào bảng ẩn sau icon bánh răng
            var centerCanvas = CreateWorldCanvas("ControlBarCanvas", root.transform, new Vector2(860f, 328f), 0.00145f);
            centerCanvas.transform.localPosition = new Vector3(0f, -0.57f, 1.45f);
            centerCanvas.transform.localRotation = Quaternion.Euler(22f, 0f, 0f);

            var mainControlsView = new GameObject("MainControlsView", typeof(RectTransform));
            mainControlsView.transform.SetParent(centerCanvas.transform, false);
            var mainViewRect = mainControlsView.GetComponent<RectTransform>();
            mainViewRect.anchoredPosition = Vector2.zero;
            mainViewRect.sizeDelta = new Vector2(860f, 328f);
            var centerBg = AddPanelBackground(mainControlsView.transform, PanelBgColor, glassPanelSprite);

            // Header gọn + nút bánh răng Cài đặt góc trên phải
            var headerStrip = CreateGlassCard("HeaderStrip", centerBg.transform, SectionBgColor, glassButtonSprite,
                new Vector2(-40f, 122f), new Vector2(740f, 54f));
            var fnTitleText = CreateLabel("FunctionTitleText", headerStrip.transform, "Yên ngựa — z = x² − y²", 22,
                FontStyles.Bold, HeaderTextColor, new Vector2(-152f, 0f), new Vector2(406f, 38f), TextAlignmentOptions.Left);
            var sliceValText = CreateLabel("SliceValueText", headerStrip.transform, "x = 0.00", 21,
                FontStyles.Bold, AccentTextColor, new Vector2(126f, 0f), new Vector2(136f, 34f), TextAlignmentOptions.Right);
            var rotText = CreateLabel("RotationText", headerStrip.transform, "Góc xoay: 0°", 19,
                FontStyles.Bold, HeaderTextColor, new Vector2(276f, 0f), new Vector2(152f, 34f), TextAlignmentOptions.Right);

            var settingsToggleBtn = CreateGearToggleButton("SettingsToggleButton", centerBg.transform, config,
                glassButtonSprite, gearIconSprite, ringSprite, new Vector2(376f, 122f), new Vector2(68f, 54f));

            // Mục 1: Mặt phẳng cắt & giá trị c
            CreateLabel("CutSectionLabel", centerBg.transform, "MẶT PHẲNG CẮT & GIÁ TRỊ c", 17,
                FontStyles.Bold, CyanAccentColor, new Vector2(-200f, 77f), new Vector2(420f, 24f), TextAlignmentOptions.Left);
            var axisXBtn = CreateGazeButton("AxisXButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Cắt x = c", new Vector2(-344f, 35f), new Vector2(132f, 56f), 20);
            var axisYBtn = CreateGazeButton("AxisYButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Cắt y = c", new Vector2(-204f, 35f), new Vector2(132f, 56f), 20);
            var axisZBtn = CreateGazeButton("AxisZButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Cắt z = c", new Vector2(-64f, 35f), new Vector2(132f, 56f), 20);
            CreateSolidRect("Row1Divider", centerBg.transform, new Vector2(154f, 35f), new Vector2(2f, 38f), SubtleBorderColor);
            var sliceDecBtn = CreateGazeButton("SliceDecreaseButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "c −", new Vector2(224f, 35f), new Vector2(116f, 56f), 21);
            sliceDecBtn.SetBehaviorOptions(false, true, 0.65f);
            var sliceIncBtn = CreateGazeButton("SliceIncreaseButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "c +", new Vector2(352f, 35f), new Vector2(116f, 56f), 21);
            sliceIncBtn.SetBehaviorOptions(false, true, 0.65f);

            // Mục 2: Xoay & hiển thị mặt cong (chỉ 4 nút lớn, rõ nét)
            CreateLabel("SurfaceSectionLabel", centerBg.transform, "XOAY & HIỂN THỊ MẶT CONG", 17,
                FontStyles.Bold, CyanAccentColor, new Vector2(-200f, -11f), new Vector2(420f, 24f), TextAlignmentOptions.Left);
            var rotLeftBtn = CreateGazeButton("RotateLeftButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Trái 45°", new Vector2(-322f, -53f), new Vector2(176f, 58f), 21);
            var rotRightBtn = CreateGazeButton("RotateRightButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Phải 45°", new Vector2(-134f, -53f), new Vector2(176f, 58f), 21);
            var hideHalfBtn = CreateGazeButton("HideHalfButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Hiện cả mặt", new Vector2(82f, -53f), new Vector2(232f, 58f), 21);
            var heightColorBtn = CreateGazeButton("HeightColorButton", centerBg.transform, config, glassButtonSprite, ringSprite,
                "Tô màu độ cao", new Vector2(308f, -53f), new Vector2(204f, 58f), 21);

            // Thanh trạng thái gọn ở đáy
            var statusFooter = CreateGlassCard("StatusFooter", centerBg.transform, SectionBgColor, glassButtonSprite,
                new Vector2(0f, -124f), new Vector2(820f, 44f));
            var statusText = CreateLabel("StatusMessageText", statusFooter.transform,
                "Nhìn giữ 1,5 giây vào nút để chọn.", 19, FontStyles.Normal, HeaderTextColor,
                Vector2.zero, new Vector2(790f, 34f));

            // Bảng Cài đặt tách thành Canvas độc lập ở khoảng trống phải trên icon bánh răng (chữ to ≥ 0,95° trong VR)
            var settingsCanvas = CreateWorldCanvas("SettingsPanelCanvas", root.transform, new Vector2(540f, 600f), 0.00118f);
            PlaceOnArc(settingsCanvas.transform, 1.62f, 21.3f, 0.00f);
            var settingsBg = AddPanelBackground(settingsCanvas.transform, PanelBgColor, glassPanelSprite);

            var settingsIconGo = new GameObject("SettingsHeaderIcon", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            settingsIconGo.transform.SetParent(settingsBg.transform, false);
            var settingsIconRect = settingsIconGo.GetComponent<RectTransform>();
            settingsIconRect.anchoredPosition = new Vector2(-236f, 266f);
            settingsIconRect.sizeDelta = new Vector2(28f, 28f);
            var settingsIconImg = settingsIconGo.GetComponent<UnityEngine.UI.Image>();
            settingsIconImg.sprite = gearIconSprite;
            settingsIconImg.color = CyanAccentColor;
            settingsIconImg.raycastTarget = false;

            CreateLabel("SettingsHeaderTitle", settingsBg.transform, "CÀI ĐẶT", 27, FontStyles.Bold,
                HeaderTextColor, new Vector2(-124f, 266f), new Vector2(180f, 42f), TextAlignmentOptions.Left);
            var settingsCloseBtn = CreateGazeButton("SettingsCloseButton", settingsBg.transform, config, glassButtonSprite, ringSprite,
                "Đóng", new Vector2(194f, 266f), new Vector2(124f, 42f), 23);
            CreateSolidRect("SettingsHeaderDivider", settingsBg.transform, new Vector2(0f, 240f), new Vector2(508f, 2.5f), SubtleBorderColor);

            // Mục 1: Vị trí bảng trong phòng (2 hàng rộng rãi cho VR)
            var positionCard = CreateGlassCard("PanelPositionSectionCard", settingsBg.transform, SectionBgColor, glassButtonSprite,
                new Vector2(0f, 162f), new Vector2(512f, 146f));
            CreateLabel("PositionSectionTitle", positionCard.transform, "VỊ TRÍ BẢNG", 20, FontStyles.Bold,
                CyanAccentColor, new Vector2(-86f, 54f), new Vector2(300f, 26f), TextAlignmentOptions.Left);
            var panelDistanceText = CreateLabel("PanelDistanceText", positionCard.transform, "2,0 m", 21, FontStyles.Bold,
                AccentTextColor, new Vector2(184f, 54f), new Vector2(116f, 26f), TextAlignmentOptions.Right);
            var movePanelBtn = CreateGazeButton("MovePanelButton", positionCard.transform, config, glassButtonSprite, ringSprite,
                "Di chuyển", new Vector2(-124f, 12f), new Vector2(236f, 46f), 23);
            var resetPanelPosBtn = CreateGazeButton("ResetPanelPosButton", positionCard.transform, config, glassButtonSprite, ringSprite,
                "Về chỗ cũ", new Vector2(124f, 12f), new Vector2(236f, 46f), 23);
            var moveCloserBtn = CreateGazeButton("MoveCloserButton", positionCard.transform, config, glassButtonSprite, ringSprite,
                "Gần −", new Vector2(-124f, -42f), new Vector2(236f, 46f), 23);
            moveCloserBtn.SetBehaviorOptions(false, true, 0.55f);
            var moveFartherBtn = CreateGazeButton("MoveFartherButton", positionCard.transform, config, glassButtonSprite, ringSprite,
                "Xa +", new Vector2(124f, -42f), new Vector2(236f, 46f), 23);
            moveFartherBtn.SetBehaviorOptions(false, true, 0.55f);

            // Mục 2: Hiển thị & góc nhìn
            var displayCard = CreateGlassCard("DisplaySectionCard", settingsBg.transform, SectionBgColor, glassButtonSprite,
                new Vector2(0f, 6f), new Vector2(512f, 146f));
            CreateLabel("DisplaySectionTitle", displayCard.transform, "HIỂN THỊ & GÓC NHÌN", 20, FontStyles.Bold,
                CyanAccentColor, new Vector2(-86f, 54f), new Vector2(320f, 26f), TextAlignmentOptions.Left);
            var recenterBtn = CreateGazeButton("RecenterButton", displayCard.transform, config, glassButtonSprite, ringSprite,
                "Đặt lại góc", new Vector2(-124f, -12f), new Vector2(236f, 58f), 22);
            var stereoBtn = CreateGazeButton("StereoToggleButton", displayCard.transform, config, glassButtonSprite, ringSprite,
                "Stereo: BẬT", new Vector2(124f, -12f), new Vector2(236f, 58f), 22);

            // Mục 3: Điều khiển (VR tự thêm 3 nút Kết hợp / Nhìn giữ / Tay cầm vào đây)
            var inputModeCard = CreateGlassCard("InputModeSectionCard", settingsBg.transform, SectionBgColor, glassButtonSprite,
                new Vector2(0f, -128f), new Vector2(512f, 102f));
            CreateLabel("InputModeSectionTitle", inputModeCard.transform, "ĐIỀU KHIỂN", 20, FontStyles.Bold,
                CyanAccentColor, new Vector2(-86f, 32f), new Vector2(300f, 26f), TextAlignmentOptions.Left);
            var inputModeFallbackNote = CreateLabel("InputModeFallbackNote", inputModeCard.transform,
                "Chế độ PC: xoay chuột & nhìn giữ 1,5s (VR hiện khi có kính).",
                20, FontStyles.Normal, MutedTextColor, new Vector2(0f, -16f), new Vector2(472f, 48f));

            // Mục 4: Tiện ích
            var utilityCard = CreateGlassCard("RoomUtilitySectionCard", settingsBg.transform, SectionBgColor, glassButtonSprite,
                new Vector2(0f, -238f), new Vector2(512f, 102f));
            CreateLabel("RoomUtilitySectionTitle", utilityCard.transform, "TIỆN ÍCH", 20, FontStyles.Bold,
                CyanAccentColor, new Vector2(-86f, 32f), new Vector2(300f, 26f), TextAlignmentOptions.Left);
            var soundBtn = CreateGazeButton("SoundToggleButton", utilityCard.transform, config, glassButtonSprite, ringSprite,
                "Âm thanh: BẬT", new Vector2(-124f, -16f), new Vector2(236f, 52f), 21);
            var challengeBtn = CreateGazeButton("ChallengeToggleButton", utilityCard.transform, config, glassButtonSprite, ringSprite,
                "Thử thách: BẬT", new Vector2(124f, -16f), new Vector2(236f, 52f), 21);

            settingsCanvas.SetActive(false);

            // 4. Box thuyết minh chức năng (kính tối + vạch nhấn cyan dọc bên trái)
            var tooltipCanvas = CreateWorldCanvas("TooltipBannerCanvas", root.transform, new Vector2(880f, 106f), 0.002f);
            tooltipCanvas.transform.localPosition = new Vector3(0f, 0.89f, distance);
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
            var challengeCanvas = CreateWorldCanvas("ChallengeBannerCanvas", root.transform, new Vector2(880f, 164f), 0.00185f);
            challengeCanvas.transform.localPosition = new Vector3(0f, 0.62f, distance);
            challengeCanvas.transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            var challengeCanvasComp = challengeCanvas.GetComponent<Canvas>();
            if (challengeCanvasComp != null)
            {
                challengeCanvasComp.sortingOrder = 5;
            }

            var challengeCard = CreateGlassCard("ChallengeCard", challengeCanvas.transform, TooltipBgColor, glassButtonSprite,
                Vector2.zero, new Vector2(880f, 164f));
            var challengeCardBg = challengeCard.GetComponent<UnityEngine.UI.Image>();
            challengeCardBg.sprite = null;
            challengeCardBg.type = UnityEngine.UI.Image.Type.Simple;
            challengeCardBg.color = new Color(0.03f, 0.08f, 0.16f, 1.00f);

            var challengeAccentGo = new GameObject("ChallengeAccentBar", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            challengeAccentGo.transform.SetParent(challengeCard.transform, false);
            var challengeAccentRect = challengeAccentGo.GetComponent<RectTransform>();
            challengeAccentRect.anchoredPosition = new Vector2(-422f, 0f);
            challengeAccentRect.sizeDelta = new Vector2(6f, 108f);
            var challengeAccentImg = challengeAccentGo.GetComponent<UnityEngine.UI.Image>();
            challengeAccentImg.color = new Color(0.36f, 0.88f, 1.00f, 1.00f);
            challengeAccentImg.raycastTarget = false;

            var challengeHeader = CreateLabel("ChallengeHeaderText", challengeCard.transform,
                "THỬ THÁCH 1/5  ·  Hai đường thẳng cắt nhau", 23, FontStyles.Bold, new Color(0.36f, 0.88f, 1.00f, 1.00f),
                new Vector2(-84f, 46f), new Vector2(640f, 36f), TextAlignmentOptions.Left);
            var challengeProgress = CreateLabel("ChallengeProgressText", challengeCard.transform,
                "Đã khám phá: 0/5", 21, FontStyles.Bold, new Color(0.84f, 0.92f, 1.00f, 1.00f),
                new Vector2(310f, 46f), new Vector2(210f, 34f), TextAlignmentOptions.Right);
            var challengeBody = CreateLabel("ChallengeBodyText", challengeCard.transform,
                "Chọn mặt Yên ngựa (z = x² − y²) rồi cắt để thấy thiết diện là 2 đường thẳng cắt nhau.",
                23, FontStyles.Bold, Color.white,
                new Vector2(-126f, -18f), new Vector2(554f, 88f), TextAlignmentOptions.Left);

            var challengePrevBtn = CreateGazeButton("ChallengePrevButton", challengeCard.transform, config, glassButtonSprite, ringSprite,
                "Trước", new Vector2(232f, -18f), new Vector2(124f, 50f), 22);
            var challengeNextBtn = CreateGazeButton("ChallengeNextButton", challengeCard.transform, config, glassButtonSprite, ringSprite,
                "Tiếp", new Vector2(364f, -18f), new Vector2(124f, 50f), 22);
            ConfigureSingleLineChallengeButtonLabel(challengePrevBtn);
            ConfigureSingleLineChallengeButtonLabel(challengeNextBtn);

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

            // 3. Cánh phải (+58°): Bảng 2D thiết diện (S3-13) — mở rộng để không che hộp công tắc ánh sáng (+34°..+40°)
            var rightCanvas = CreateWorldCanvas("SlicePlot2DCanvas", root.transform, new Vector2(540f, 650f), 0.0019f);
            PlaceOnArc(rightCanvas.transform, distance, 58f, 0.05f);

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
            var boundsLabel = CreateLabel("BoundsText", boundsPill.transform, "y [-2, 2]  |  z [-4, 4]", 17,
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
                challengeCanvas.GetComponent<CanvasGroup>(),
                settingsCanvas.GetComponent<CanvasGroup>()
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
            ctrlSerialized.FindProperty("_mainControlsView").objectReferenceValue = mainControlsView;
            ctrlSerialized.FindProperty("_settingsPanelRoot").objectReferenceValue = settingsCanvas;
            ctrlSerialized.FindProperty("_settingsToggleButton").objectReferenceValue = settingsToggleBtn;
            ctrlSerialized.FindProperty("_settingsCloseButton").objectReferenceValue = settingsCloseBtn;
            ctrlSerialized.FindProperty("_displaySectionBody").objectReferenceValue = displayCard.transform;
            ctrlSerialized.FindProperty("_inputModeSectionBody").objectReferenceValue = inputModeCard.transform;
            ctrlSerialized.FindProperty("_inputModeFallbackNote").objectReferenceValue = inputModeFallbackNote.gameObject;
            ctrlSerialized.FindProperty("_panelMover").objectReferenceValue = panelMover;
            ctrlSerialized.FindProperty("_movePanelButton").objectReferenceValue = movePanelBtn;
            ctrlSerialized.FindProperty("_moveCloserButton").objectReferenceValue = moveCloserBtn;
            ctrlSerialized.FindProperty("_moveFartherButton").objectReferenceValue = moveFartherBtn;
            ctrlSerialized.FindProperty("_resetPanelPosButton").objectReferenceValue = resetPanelPosBtn;
            ctrlSerialized.FindProperty("_panelDistanceText").objectReferenceValue = panelDistanceText;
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

        private static void ConfigureSingleLineChallengeButtonLabel(GazeButton button)
        {
            if (button == null)
            {
                return;
            }

            var labelTransform = button.transform.Find("Label");
            if (labelTransform == null)
            {
                return;
            }

            var labelRect = labelTransform.GetComponent<RectTransform>();
            if (labelRect != null)
            {
                labelRect.anchoredPosition = new Vector2(-14f, 0f);
                labelRect.sizeDelta = new Vector2(86f, 40f);
            }

            var tmp = labelTransform.GetComponent<TMP_Text>();
            if (tmp != null)
            {
                tmp.fontSize = 22f;
                tmp.color = Color.white;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
            }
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

        private static GazeButton CreateGearToggleButton(
            string name,
            Transform parent,
            UIConfig config,
            Sprite buttonSprite,
            Sprite gearSprite,
            Sprite ringSprite,
            Vector2 anchoredPos,
            Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(BoxCollider), typeof(GazeButton));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            var bg = go.GetComponent<UnityEngine.UI.Image>();
            bg.sprite = buttonSprite;
            bg.type = UnityEngine.UI.Image.Type.Sliced;
            bg.color = config != null ? config.NormalColor : new Color(0.10f, 0.21f, 0.35f, 0.80f);
            bg.raycastTarget = false;

            var col = go.GetComponent<BoxCollider>();
            col.center = Vector3.zero;
            col.size = new Vector3(size.x, size.y, 6f);

            var iconGo = new GameObject("GearIcon", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            iconGo.transform.SetParent(go.transform, false);
            var iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.anchoredPosition = Vector2.zero;
            iconRect.sizeDelta = new Vector2(34f, 34f);
            var iconImg = iconGo.GetComponent<UnityEngine.UI.Image>();
            iconImg.sprite = gearSprite;
            iconImg.color = Color.white;
            iconImg.raycastTarget = false;

            var ringGo = new GameObject("DwellProgress", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            ringGo.transform.SetParent(go.transform, false);
            var ringRect = ringGo.GetComponent<RectTransform>();
            ringRect.anchoredPosition = Vector2.zero;
            ringRect.sizeDelta = new Vector2(48f, 48f);
            var ringImg = ringGo.GetComponent<UnityEngine.UI.Image>();
            ringImg.sprite = ringSprite;
            ringImg.type = UnityEngine.UI.Image.Type.Filled;
            ringImg.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            ringImg.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
            ringImg.fillClockwise = true;
            ringImg.fillAmount = 0f;
            ringImg.color = config != null ? config.DwellProgressColor : new Color(1.00f, 0.84f, 0.26f, 1.00f);
            ringImg.raycastTarget = false;

            var btn = go.GetComponent<GazeButton>();
            btn.Configure(config, bg, ringImg, null);
            return btn;
        }

        private static Sprite CreateGearIconSprite(string assetPath)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var center = (size - 1) * 0.5f;
            const int teeth = 8;

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x - center) / center;
                    var dy = (y - center) / center;
                    var r = Mathf.Sqrt(dx * dx + dy * dy);
                    var angle = Mathf.Atan2(dy, dx);

                    // 8 răng bánh răng đều, bo mềm để khử răng cưa trong VR
                    var toothWave = Mathf.Cos(angle * teeth);
                    var toothProfile = Mathf.Clamp01((toothWave - 0.12f) / 0.30f);
                    var outerR = Mathf.Lerp(0.62f, 0.88f, toothProfile);
                    const float innerR = 0.29f;

                    var outerAlpha = Mathf.Clamp01((outerR - r) * 32f + 0.5f);
                    var innerAlpha = Mathf.Clamp01((r - innerR) * 32f + 0.5f);
                    var alpha = outerAlpha * innerAlpha;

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
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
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
            serialized.FindProperty("_normalColor").colorValue = new Color(0.10f, 0.21f, 0.35f, 0.92f);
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
