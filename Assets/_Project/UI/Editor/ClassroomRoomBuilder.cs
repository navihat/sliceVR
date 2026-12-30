using TMPro;
using UnityEditor;
using UnityEngine;

namespace SliceVR.UI.Editor
{
    /// <summary>
    /// Dựng phòng học Việt Nam tự thiết kế (100% trong module UI):
    /// tạo từng đối tượng 3D thành Prefab riêng trong Assets/_Project/UI/Prefabs/Classroom/
    /// (bảng đen mở rộng, hộp công tắc ánh sáng, cửa sổ rèm đỏ hồng kéo lên/xuống, cửa ra vào, bàn giáo viên, bàn trưng bày mô hình, quạt trần, đèn tuýp)
    /// rồi nhóm toàn bộ thành Prefab tổng Assets/_Project/UI/Prefabs/LabRoom.prefab.
    /// </summary>
    public static class ClassroomRoomBuilder
    {
        private const string PrefabFolder = "Assets/_Project/UI/Prefabs";
        private const string ClassroomPrefabFolder = PrefabFolder + "/Classroom";
        private const string MaterialFolder = "Assets/_Project/UI/Materials/Classroom";

        public const string LabRoomPrefabPath = PrefabFolder + "/LabRoom.prefab";
        private const string ChalkboardPrefabPath = ClassroomPrefabFolder + "/Chalkboard.prefab";
        private const string SwitchPanelPrefabPath = ClassroomPrefabFolder + "/ClassroomSwitchPanel.prefab";
        private const string ClassroomWindowPrefabPath = ClassroomPrefabFolder + "/ClassroomWindow.prefab";
        private const string ClassroomDoorPrefabPath = ClassroomPrefabFolder + "/ClassroomDoor.prefab";
        private const string TeacherDeskPrefabPath = ClassroomPrefabFolder + "/TeacherDesk.prefab";
        private const string ModelTablePrefabPath = ClassroomPrefabFolder + "/ModelTable.prefab";
        private const string CeilingFanPrefabPath = ClassroomPrefabFolder + "/CeilingFan.prefab";
        private const string FluorescentLightPrefabPath = ClassroomPrefabFolder + "/FluorescentLight.prefab";
        private const string BackDutyBoardPrefabPath = ClassroomPrefabFolder + "/BackDutyBoard.prefab";
        private const string MetalCabinetPrefabPath = ClassroomPrefabFolder + "/MetalStorageCabinet.prefab";
        private const string TrashBinPrefabPath = ClassroomPrefabFolder + "/ClassroomTrashBin.prefab";
        private const string StudentDeskSetPrefabPath = ClassroomPrefabFolder + "/StudentDeskSet.prefab";
        public const string WallClockPrefabPath = ClassroomPrefabFolder + "/ClassroomWallClock.prefab";

        private const string UIConfigPath = "Assets/_Project/UI/Config/UIConfig.asset";
        private const string RingSpritePath = "Assets/_Project/UI/Materials/RadialRingSprite.png";
        private const string GlassButtonSpritePath = "Assets/_Project/UI/Materials/LiquidGlassButton.png";
        private const string AmbienceClipPath = "Assets/_Project/UI/Audio/ClassroomAmbience.mp3";
        private const string FiveTeachingsClipPath = "Assets/_Project/UI/Audio/FiveTeachingsVoice.mp3";
        private const string BookCoverTexturePath = MaterialFolder + "/AttendanceBookCover.png";
        private const string FloorTileTexturePath = MaterialFolder + "/ClassroomFloorTile.png";
        private const string DeskWoodTexturePath = MaterialFolder + "/DeskWood.png";
        private const string WindowDaylightTexturePath = MaterialFolder + "/WindowDaylightSky.png";
        private const string CurtainFabricTexturePath = MaterialFolder + "/CurtainFabric.png";
        private const string WallPlasterTexturePath = MaterialFolder + "/WallPlaster.png";
        private const string WindowFramePaintTexturePath = MaterialFolder + "/WindowFramePaint.png";
        private const string PlatformStoneTexturePath = MaterialFolder + "/PlatformStone.png";
        private const string BackDutyBoardTexturePath = MaterialFolder + "/BackDutyBoardSurface.png";

        private const string TopBannerMessage = "HỌC TẬP VÀ LÀM THEO TẤM GƯƠNG ĐẠO ĐỨC HỒ CHÍ MINH";
        private const string FiveTeachingsTitle = "5 ĐIỀU BÁC HỒ DẠY";
        private const string FiveTeachingsSummary =
            "1. Yêu Tổ quốc...\n" +
            "2. Học tập tốt...\n" +
            "3. Đoàn kết tốt...\n" +
            "4. Giữ gìn vệ sinh...\n" +
            "5. Khiêm tốn, thật thà...";
        private const string FiveTeachingsFull =
            "1. Yêu Tổ quốc, yêu đồng bào.\n\n" +
            "2. Học tập tốt, lao động tốt.\n\n" +
            "3. Đoàn kết tốt, kỷ luật tốt.\n\n" +
            "4. Giữ gìn vệ sinh thật tốt.\n\n" +
            "5. Khiêm tốn, thật thà, dũng cảm.";

        private struct ClassroomMaterials
        {
            public Material Floor;
            public Material MintWall;
            public Material MintLowerWall;
            public Material CeilingWhite;
            public Material BlackboardMat;
            public Material AluminumFrame;
            public Material BannerRed;
            public Material BannerGold;
            public Material ChalkWhite;
            public Material EraserWood;
            public Material SwitchPanelBody;
            public Material SwitchRocker;
            public Material WindowFrameWood;
            public Material WindowGlassDaylight;
            public Material WindowGlassCorridor;
            public Material WindowBarsWhite;
            public Material CurtainRedPink;
            public Material DeskWood;
            public Material FanTeal;
            public Material LightTubeGlow;
            public Material LightHousingWhite;
            public Material PedestalStone;
            public Material PedestalAccent;
            public Material DoorWood;
            public Material BackDutyBoardMat;
            public Material MetalCabinetGray;
            public Material MetalCabinetDoor;
            public Material MetalCabinetDark;
            public Material TrashBinTeal;
            public Material TrashBinDark;
            public Material StudentDeskSteel;
            public Material BookPaperCream;
            public Material BookCoverWhite;
            public Material BookTrimNavy;
            public Material BookCoverTop;
            public Material ClockFrameDark;
            public Material ClockDialWhite;
            public Material ClockHandDark;
            public Material ClockSecondRed;
        }

        [MenuItem("SliceVR/2b. Tạo Riêng Các Prefab 3D Phòng Học")]
        public static void BuildIndividualClassroomPrefabsOnly()
        {
            EnsureFolder(ClassroomPrefabFolder);
            EnsureFolder(MaterialFolder);
            var mats = CreateMaterials();
            BuildAllObjectPrefabs(mats);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SliceVR] Đã tạo 8 Prefab 3D phòng học riêng tại: " + ClassroomPrefabFolder);
        }

        [MenuItem("SliceVR/2c. Cập Nhật Material & Texture Phòng Học")]
        public static void ApplyClassroomMaterialsOnly()
        {
            EnsureFolder(MaterialFolder);
            CreateMaterials();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SliceVR] Đã cập nhật toàn bộ Material & Texture phòng học tại: " + MaterialFolder);
        }

        [MenuItem("SliceVR/2d. Thêm Đồng Hồ Treo Tường Vào LabRoom")]
        public static void AddOrUpdateWallClockInLabRoom()
        {
            EnsureFolder(ClassroomPrefabFolder);
            EnsureFolder(MaterialFolder);

            var aluminumFrame = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/AluminumFrame.mat")
                                ?? CreateUrpMaterial(MaterialFolder + "/AluminumFrame.mat", new Color(0.80f, 0.83f, 0.86f), 0.55f, 0.45f);
            var clockMats = new ClassroomMaterials
            {
                AluminumFrame = aluminumFrame,
                ClockFrameDark = CreateUrpMaterial(MaterialFolder + "/ClockFrameDark.mat", new Color(0.18f, 0.17f, 0.16f), 0.38f, 0.25f),
                ClockDialWhite = CreateUrpMaterial(MaterialFolder + "/ClockDialWhite.mat", new Color(0.97f, 0.97f, 0.95f), 0.10f),
                ClockHandDark = CreateUrpMaterial(MaterialFolder + "/ClockHandDark.mat", new Color(0.10f, 0.11f, 0.13f), 0.20f),
                ClockSecondRed = CreateUrpMaterial(MaterialFolder + "/ClockSecondRed.mat", new Color(0.80f, 0.13f, 0.15f), 0.25f)
            };

            BuildWallClockPrefab(clockMats);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var wallClockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WallClockPrefabPath);
            var prefabRoot = PrefabUtility.LoadPrefabContents(LabRoomPrefabPath);
            try
            {
                var backArea = prefabRoot.transform.Find("BackClassroomArea");
                if (backArea == null)
                {
                    backArea = CreateGroup("BackClassroomArea", prefabRoot.transform).transform;
                }

                var existingClock = backArea.Find("ClassroomWallClock");
                if (existingClock != null)
                {
                    Object.DestroyImmediate(existingClock.gameObject);
                }

                InstantiatePrefabAt(
                    wallClockPrefab,
                    backArea,
                    "ClassroomWallClock",
                    new Vector3(0f, 1.88f, -5.89f),
                    Quaternion.Euler(0f, 180f, 0f));

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, LabRoomPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SliceVR] Đã thêm/cập nhật ClassroomWallClock.prefab vào LabRoom.prefab (giữ nguyên toàn bộ fileID cũ).");
        }

        [MenuItem("SliceVR/2e. Cập Nhật Kính Hành Lang Tường Phải")]
        public static void ApplyCorridorGlassToRightWall()
        {
            EnsureFolder(MaterialFolder);
            var corridorGlass = CreateUnlitUrpMaterial(
                MaterialFolder + "/WindowGlassCorridor.mat",
                new Color(0.88f, 0.92f, 0.93f));
            AssetDatabase.SaveAssets();

            var doorRoot = PrefabUtility.LoadPrefabContents(ClassroomDoorPrefabPath);
            try
            {
                AssignChildMaterial(doorRoot.transform, "DoorWindowPane", corridorGlass);
                AssignChildMaterial(doorRoot.transform, "DoorTransomGlass", corridorGlass);
                PrefabUtility.SaveAsPrefabAsset(doorRoot, ClassroomDoorPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(doorRoot);
            }

            var roomRoot = PrefabUtility.LoadPrefabContents(LabRoomPrefabPath);
            try
            {
                AssignChildMaterial(roomRoot.transform, "Windows/ClassroomWindowRight_1/DaylightGlass", corridorGlass);
                AssignChildMaterial(roomRoot.transform, "Windows/ClassroomWindowRight_2/DaylightGlass", corridorGlass);
                PrefabUtility.SaveAsPrefabAsset(roomRoot, LabRoomPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(roomRoot);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SliceVR] Đã chuyển kính 2 cửa ra vào và 2 cửa sổ tường phải sang kính hành lang không ảnh.");
        }

        private static void AssignChildMaterial(Transform root, string relativePath, Material material)
        {
            if (root == null || material == null)
            {
                return;
            }

            var target = root.Find(relativePath);
            if (target == null)
            {
                Debug.LogWarning("[SliceVR] Không tìm thấy object để gán material: " + relativePath);
                return;
            }

            var rend = target.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.sharedMaterial = material;
            }
        }

        /// <summary>
        /// Tạo 8 Prefab 3D riêng lẻ rồi lắp ghép và nhóm lại thành LabRoom.prefab.
        /// Giữ nguyên SurfaceMountPoint tại (0, 0.05, 2.55) để tương thích Main.unity và Duy.unity.
        /// </summary>
        public static void BuildAllClassroomPrefabsAndRoom()
        {
            EnsureFolder(PrefabFolder);
            EnsureFolder(ClassroomPrefabFolder);
            EnsureFolder(MaterialFolder);

            var mats = CreateMaterials();
            BuildAllObjectPrefabs(mats);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var chalkboardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChalkboardPrefabPath);
            var switchPanelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SwitchPanelPrefabPath);
            var windowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ClassroomWindowPrefabPath);
            var doorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ClassroomDoorPrefabPath);
            var teacherDeskPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TeacherDeskPrefabPath);
            var modelTablePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelTablePrefabPath);
            var fanPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CeilingFanPrefabPath);
            var lightPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FluorescentLightPrefabPath);
            var backDutyBoardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BackDutyBoardPrefabPath);
            var metalCabinetPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MetalCabinetPrefabPath);
            var trashBinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TrashBinPrefabPath);
            var studentDeskSetPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StudentDeskSetPrefabPath);
            var wallClockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WallClockPrefabPath);

            var root = new GameObject("LabRoom");

            // 1. Khung kiến trúc phòng học (10m x 11.6m, z in [-6.0, +5.6], tâm z = -0.20m — tường trước gần mắt hơn để dễ đọc)
            var architecture = CreateGroup("Architecture", root.transform);
            CreatePart("Floor", PrimitiveType.Cube, architecture.transform,
                new Vector3(0f, -1.65f, -0.20f), new Vector3(10f, 0.10f, 11.6f), mats.Floor);
            CreatePart("Ceiling", PrimitiveType.Cube, architecture.transform,
                new Vector3(0f, 2.70f, -0.20f), new Vector3(10f, 0.10f, 11.6f), mats.CeilingWhite);

            // 4 bức tường sơn xanh ngọc nhạt (mint green) đặc trưng phòng học Việt Nam
            CreatePart("WallFront", PrimitiveType.Cube, architecture.transform,
                new Vector3(0f, 0.55f, 5.60f), new Vector3(10f, 4.35f, 0.15f), mats.MintWall);
            CreatePart("WallBack", PrimitiveType.Cube, architecture.transform,
                new Vector3(0f, 0.55f, -6.00f), new Vector3(10f, 4.35f, 0.15f), mats.MintWall);
            CreatePart("WallLeft", PrimitiveType.Cube, architecture.transform,
                new Vector3(-5.0f, 0.55f, -0.20f), new Vector3(0.15f, 4.35f, 11.60f), mats.MintWall);
            CreatePart("WallRight", PrimitiveType.Cube, architecture.transform,
                new Vector3(5.0f, 0.55f, -0.20f), new Vector3(0.15f, 4.35f, 11.60f), mats.MintWall);

            // Viền chân tường & dải tường dưới sạch mắt
            CreatePart("LowerWallTrimFront", PrimitiveType.Cube, architecture.transform,
                new Vector3(0f, -1.05f, 5.51f), new Vector3(9.85f, 1.10f, 0.04f), mats.MintLowerWall);
            CreatePart("LowerWallTrimBack", PrimitiveType.Cube, architecture.transform,
                new Vector3(0f, -1.05f, -5.91f), new Vector3(9.85f, 1.10f, 0.04f), mats.MintLowerWall);
            CreatePart("LowerWallTrimLeft", PrimitiveType.Cube, architecture.transform,
                new Vector3(-4.91f, -1.05f, -0.20f), new Vector3(0.04f, 1.10f, 11.45f), mats.MintLowerWall);
            CreatePart("LowerWallTrimRight", PrimitiveType.Cube, architecture.transform,
                new Vector3(4.91f, -1.05f, -0.20f), new Vector3(0.04f, 1.10f, 11.45f), mats.MintLowerWall);

            // Bục giảng thấp phía trước bảng đen chính (mặt bục ở y = -1.44f, z in [3.95, 5.55])
            CreatePart("TeacherPlatform", PrimitiveType.Cube, architecture.transform,
                new Vector3(0f, -1.52f, 4.75f), new Vector3(9.2f, 0.16f, 1.60f), mats.PedestalStone);

            // 2 cửa ra vào lớp học trên tường phải (Prefab riêng): dịch cửa dưới lên z = -3.65f để tách hẳn khỏi thùng rác góc sau
            var doors = CreateGroup("Doors", root.transform);
            InstantiatePrefabAt(doorPrefab, doors.transform, "FrontRightDoor",
                new Vector3(4.89f, -0.45f, 3.85f), Quaternion.identity);
            InstantiatePrefabAt(doorPrefab, doors.transform, "BackRightDoor",
                new Vector3(4.89f, -0.45f, -3.65f), Quaternion.identity);

            // Khu vực cuối lớp (Prefab riêng): bảng trực nhật giữa tường sau, tủ sắt góc dưới trái, thùng rác góc dưới phải
            var backArea = CreateGroup("BackClassroomArea", root.transform);
            InstantiatePrefabAt(backDutyBoardPrefab, backArea.transform, "BackDutyBoard",
                new Vector3(0f, 0.52f, -5.88f), Quaternion.Euler(0f, 180f, 0f));
            InstantiatePrefabAt(wallClockPrefab, backArea.transform, "ClassroomWallClock",
                new Vector3(0f, 1.88f, -5.89f), Quaternion.Euler(0f, 180f, 0f));
            InstantiatePrefabAt(metalCabinetPrefab, backArea.transform, "MetalStorageCabinet",
                new Vector3(-4.18f, -1.60f, -5.58f), Quaternion.Euler(0f, 180f, 0f));
            InstantiatePrefabAt(trashBinPrefab, backArea.transform, "ClassroomTrashBin",
                new Vector3(4.42f, -1.60f, -5.38f), Quaternion.Euler(0f, 155f, 0f));

            // 4 bộ bàn ghế học sinh đôi (Phương án 1: 2 dãy x 2 hàng ở nửa sau lớp, chừa lối đi giữa nhìn bảng trực nhật)
            var studentDesks = CreateGroup("StudentDesks", root.transform);
            var deskPositions = new[]
            {
                new Vector3(-2.20f, -1.60f, -2.15f),
                new Vector3(1.85f, -1.60f, -2.15f),
                new Vector3(-2.20f, -1.60f, -3.75f),
                new Vector3(1.85f, -1.60f, -3.75f)
            };
            for (var i = 0; i < deskPositions.Length; i++)
            {
                InstantiatePrefabAt(studentDeskSetPrefab, studentDesks.transform, "StudentDeskSet_" + (i + 1),
                    deskPositions[i], Quaternion.identity);
            }

            // 2. Nhóm Tường Giảng Đường phía trước: Bảng đen mở rộng (lấp phần màn chiếu cũ) + Hộp công tắc ánh sáng 3D
            var frontWall = CreateGroup("FrontTeachingWall", root.transform);
            InstantiatePrefabAt(chalkboardPrefab, frontWall.transform, "Chalkboard",
                new Vector3(0.55f, 0.65f, 5.46f), Quaternion.identity);
            var switchPanelGo = InstantiatePrefabAt(switchPanelPrefab, frontWall.transform, "ClassroomSwitchPanel",
                new Vector3(4.15f, 0.62f, 5.47f), Quaternion.identity);

            // 3. Bàn giáo viên ở góc trên bên trái trên bục giảng (Prefab riêng, quay về -Z)
            var teacherArea = CreateGroup("TeacherArea", root.transform);
            InstantiatePrefabAt(teacherDeskPrefab, teacherArea.transform, "TeacherDesk",
                new Vector3(-3.55f, -1.44f, 4.65f), Quaternion.identity);

            // 4. Nhóm Cửa Sổ dọc tường trái (3 bộ) và tường phải (2 bộ nằm giữa 2 cửa ra vào)
            var curtainDrapePivots = new System.Collections.Generic.List<Transform>();
            var windows = CreateGroup("Windows", root.transform);
            var windowZPositions = new[] { 2.4f, -0.4f, -3.2f };
            for (var i = 0; i < windowZPositions.Length; i++)
            {
                var winGo = InstantiatePrefabAt(windowPrefab, windows.transform, "ClassroomWindow_" + (i + 1),
                    new Vector3(-4.88f, 0.42f, windowZPositions[i]), Quaternion.Euler(0f, -90f, 0f));
                CollectCurtainPivot(winGo, curtainDrapePivots);
            }

            var rightWindowZPositions = new[] { 1.4f, -1.5f };
            for (var i = 0; i < rightWindowZPositions.Length; i++)
            {
                var winGo = InstantiatePrefabAt(windowPrefab, windows.transform, "ClassroomWindowRight_" + (i + 1),
                    new Vector3(4.88f, 0.42f, rightWindowZPositions[i]), Quaternion.Euler(0f, 90f, 0f));
                if (winGo != null)
                {
                    AssignChildMaterial(winGo.transform, "DaylightGlass", mats.WindowGlassCorridor);
                }

                CollectCurtainPivot(winGo, curtainDrapePivots);
            }

            // 5. Nhóm Thiết Bị Trần: 4 quạt trần xanh ngọc + 6 đèn tuýp đôi (Prefab riêng)
            var ceilingFixtures = CreateGroup("CeilingFixtures", root.transform);
            var fanPositions = new[]
            {
                new Vector3(-1.75f, 2.64f, 1.80f),
                new Vector3(1.75f, 2.64f, 1.80f),
                new Vector3(-1.75f, 2.64f, -2.40f),
                new Vector3(1.75f, 2.64f, -2.40f)
            };
            for (var i = 0; i < fanPositions.Length; i++)
            {
                InstantiatePrefabAt(fanPrefab, ceilingFixtures.transform, "CeilingFan_" + (i + 1),
                    fanPositions[i], Quaternion.Euler(0f, i * 35f, 0f));
            }

            var fluorescentTubeRenderers = new System.Collections.Generic.List<Renderer>();
            var lightPositions = new[]
            {
                new Vector3(-3.3f, 2.64f, 1.80f),
                new Vector3(0.0f, 2.64f, 1.80f),
                new Vector3(3.3f, 2.64f, 1.80f),
                new Vector3(-3.3f, 2.64f, -2.40f),
                new Vector3(0.0f, 2.64f, -2.40f),
                new Vector3(3.3f, 2.64f, -2.40f)
            };
            for (var i = 0; i < lightPositions.Length; i++)
            {
                var lightGo = InstantiatePrefabAt(lightPrefab, ceilingFixtures.transform, "FluorescentLight_" + (i + 1),
                    lightPositions[i], Quaternion.identity);
                CollectTubeRenderers(lightGo, fluorescentTubeRenderers);
            }

            // 6. Bàn trưng bày mô hình 3D trung tâm (thay cho bệ trụ cũ) + điểm neo SurfaceMountPoint tại (0, 0.05, 2.55)
            var centerTableGo = InstantiatePrefabAt(modelTablePrefab, root.transform, "CenterTable",
                new Vector3(0f, 0f, 2.55f), Quaternion.identity);
            Renderer tableAccentRenderer = null;
            if (centerTableGo != null)
            {
                var accent = centerTableGo.transform.Find("TableAccentTop");
                if (accent != null)
                {
                    tableAccentRenderer = accent.GetComponent<Renderer>();
                }
            }

            var mountPoint = new GameObject("SurfaceMountPoint");
            mountPoint.transform.SetParent(root.transform, false);
            mountPoint.transform.localPosition = new Vector3(0f, 0.05f, 2.55f);

            // 7. Ánh sáng tự nhiên + 2 đèn trần thật (hàng trước/sau) + đèn nhấn bàn mô hình (đúng giới hạn 4 Additional Lights URP, tắt shadow)
            var lighting = CreateGroup("Lighting", root.transform);

            var sunLightGo = new GameObject("ClassroomWindowSunlight");
            sunLightGo.transform.SetParent(lighting.transform, false);
            sunLightGo.transform.localPosition = new Vector3(-4.4f, 1.9f, 1.2f);
            sunLightGo.transform.localRotation = Quaternion.Euler(34f, 74f, 0f);
            var sunLight = sunLightGo.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.intensity = 0.85f;
            sunLight.color = new Color(1.00f, 0.96f, 0.88f);
            sunLight.shadows = LightShadows.None;

            var windowBounceGo = new GameObject("LeftWindowDaylight");
            windowBounceGo.transform.SetParent(lighting.transform, false);
            windowBounceGo.transform.localPosition = new Vector3(-3.6f, 0.9f, 1.0f);
            var windowBounce = windowBounceGo.AddComponent<Light>();
            windowBounce.type = LightType.Point;
            windowBounce.range = 10f;
            windowBounce.intensity = 1.80f;
            windowBounce.color = new Color(1.00f, 0.98f, 0.92f);
            windowBounce.shadows = LightShadows.None;

            var ceilingFrontGo = new GameObject("CeilingFrontRowLight");
            ceilingFrontGo.transform.SetParent(lighting.transform, false);
            ceilingFrontGo.transform.localPosition = new Vector3(0f, 2.48f, 1.80f);
            var ceilingFrontLight = ceilingFrontGo.AddComponent<Light>();
            ceilingFrontLight.type = LightType.Point;
            ceilingFrontLight.range = 12.5f;
            ceilingFrontLight.intensity = 3.4f;
            ceilingFrontLight.color = new Color(0.95f, 0.98f, 1.00f);
            ceilingFrontLight.shadows = LightShadows.None;

            var ceilingBackGo = new GameObject("CeilingBackRowLight");
            ceilingBackGo.transform.SetParent(lighting.transform, false);
            ceilingBackGo.transform.localPosition = new Vector3(0f, 2.48f, -2.40f);
            var ceilingBackLight = ceilingBackGo.AddComponent<Light>();
            ceilingBackLight.type = LightType.Point;
            ceilingBackLight.range = 12.5f;
            ceilingBackLight.intensity = 2.8f;
            ceilingBackLight.color = new Color(0.95f, 0.98f, 1.00f);
            ceilingBackLight.shadows = LightShadows.None;

            var tableFocusGo = new GameObject("ModelTableFocusLight");
            tableFocusGo.transform.SetParent(lighting.transform, false);
            tableFocusGo.transform.localPosition = new Vector3(0f, 1.35f, 2.55f);
            var tableFocusLight = tableFocusGo.AddComponent<Light>();
            tableFocusLight.type = LightType.Point;
            tableFocusLight.range = 3.8f;
            tableFocusLight.intensity = 0f;
            tableFocusLight.enabled = false;
            tableFocusLight.color = new Color(0.90f, 0.96f, 1.00f);
            tableFocusLight.shadows = LightShadows.None;

            ClassroomWallSwitch lightsSwitch = null;
            ClassroomWallSwitch curtainsSwitch = null;
            if (switchPanelGo != null)
            {
                var switches = switchPanelGo.GetComponentsInChildren<ClassroomWallSwitch>(true);
                for (var i = 0; i < switches.Length; i++)
                {
                    var sw = switches[i];
                    if (sw.gameObject.name == "LightsSwitch") lightsSwitch = sw;
                    else if (sw.gameObject.name == "CurtainsSwitch") curtainsSwitch = sw;
                }
            }

            var lightingController = lighting.AddComponent<ClassroomLightingController>();
            lightingController.Configure(
                lightsSwitch,
                curtainsSwitch,
                sunLight,
                windowBounce,
                new[] { ceilingFrontLight, ceilingBackLight },
                new[] { 3.4f, 2.8f },
                tableFocusLight,
                fluorescentTubeRenderers.ToArray(),
                tableAccentRenderer,
                curtainDrapePivots.ToArray());

            // 8. Âm nền phòng học phát lặp liên tục (tự dịu khi mở lời đọc 5 điều Bác Hồ dạy)
            var audioGroup = CreateGroup("ClassroomAudio", root.transform);
            var ambienceSource = audioGroup.AddComponent<AudioSource>();
            ambienceSource.playOnAwake = false;
            ambienceSource.loop = true;
            ambienceSource.spatialBlend = 0f;
            var ambienceClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AmbienceClipPath);
            var audioController = audioGroup.AddComponent<ClassroomAudioController>();
            audioController.Configure(ambienceSource, ambienceClip, 0.10f);

            PrefabUtility.SaveAsPrefabAsset(root, LabRoomPrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SliceVR] Đã tạo 8 Prefab 3D phòng học và nhóm thành LabRoom.prefab tại: " + LabRoomPrefabPath);
        }

        private static void BuildAllObjectPrefabs(ClassroomMaterials mats)
        {
            BuildChalkboardPrefab(mats);
            BuildSwitchPanelPrefab(mats);
            BuildClassroomWindowPrefab(mats);
            BuildClassroomDoorPrefab(mats);
            BuildTeacherDeskPrefab(mats);
            BuildModelTablePrefab(mats);
            BuildCeilingFanPrefab(mats);
            BuildFluorescentLightPrefab(mats);
            BuildBackDutyBoardPrefab(mats);
            BuildMetalCabinetPrefab(mats);
            BuildTrashBinPrefab(mats);
            BuildStudentDeskSetPrefab(mats);
            BuildWallClockPrefab(mats);
        }

        /// <summary>1. Bảng đen phấn lì mở rộng (5.6m x 1.8m, chạm đường phân cách tường) + khung nhôm + cột sĩ số/thành viên nhóm.</summary>
        private static void BuildChalkboardPrefab(ClassroomMaterials mats)
        {
            var root = new GameObject("Chalkboard");

            // Mặt bảng đen phấn lì mở rộng sang phải & kéo xuống sát đường phân cách tường (5.60m x 1.80m)
            CreatePart("BoardSurface", PrimitiveType.Cube, root.transform,
                new Vector3(0f, -0.225f, 0f), new Vector3(5.60f, 1.80f, 0.04f), mats.BlackboardMat);

            // Khung nhôm 4 cạnh (mép dưới nằm đúng đường phân cách tường y_world ≈ -0.50m)
            CreatePart("FrameTop", PrimitiveType.Cube, root.transform,
                new Vector3(0f, 0.69f, -0.01f), new Vector3(5.68f, 0.05f, 0.06f), mats.AluminumFrame);
            CreatePart("FrameBottom", PrimitiveType.Cube, root.transform,
                new Vector3(0f, -1.14f, -0.01f), new Vector3(5.68f, 0.05f, 0.06f), mats.AluminumFrame);
            CreatePart("FrameLeft", PrimitiveType.Cube, root.transform,
                new Vector3(-2.82f, -0.225f, -0.01f), new Vector3(0.05f, 1.87f, 0.06f), mats.AluminumFrame);
            CreatePart("FrameRight", PrimitiveType.Cube, root.transform,
                new Vector3(2.82f, -0.225f, -0.01f), new Vector3(0.05f, 1.87f, 0.06f), mats.AluminumFrame);

            // Máng đựng phấn + 2 viên phấn trắng + giẻ lau bảng
            CreatePart("ChalkTray", PrimitiveType.Cube, root.transform,
                new Vector3(0f, -1.16f, -0.07f), new Vector3(4.80f, 0.03f, 0.11f), mats.AluminumFrame);
            CreatePart("ChalkStick_1", PrimitiveType.Cylinder, root.transform,
                new Vector3(-0.65f, -1.135f, -0.07f), new Vector3(0.018f, 0.045f, 0.018f), mats.ChalkWhite,
                Quaternion.Euler(0f, 0f, 90f));
            CreatePart("ChalkStick_2", PrimitiveType.Cylinder, root.transform,
                new Vector3(-0.50f, -1.135f, -0.07f), new Vector3(0.018f, 0.042f, 0.018f), mats.ChalkWhite,
                Quaternion.Euler(0f, 12f, 90f));
            CreatePart("BoardEraser", PrimitiveType.Cube, root.transform,
                new Vector3(0.65f, -1.125f, -0.07f), new Vector3(0.16f, 0.045f, 0.06f), mats.EraserWood);

            // Thông tin góc phải bảng đen: Sĩ số / Vắng (sát góc trên phải) và Thành viên nhóm (sát góc dưới phải)
            var boardCanvas = CreateWorldCanvas("ChalkboardTextCanvas", root.transform, new Vector2(2240f, 720f), 0.0025f);
            boardCanvas.transform.localPosition = new Vector3(0f, -0.225f, -0.025f);

            var chalkDividerColor = new Color(0.90f, 0.92f, 0.90f, 0.42f);

            CreateText(
                "AttendanceText",
                boardCanvas.transform,
                "Sĩ số:\nVắng:",
                34f,
                FontStyles.Bold,
                new Color(0.96f, 0.97f, 0.94f, 1.00f),
                new Vector2(975f, 294f),
                new Vector2(240f, 96f),
                TextAlignmentOptions.TopLeft);

            CreateSolidBar("AttendanceDivider", boardCanvas.transform, new Vector2(975f, 236f), new Vector2(240f, 2.5f), chalkDividerColor);

            CreateText(
                "GroupTitleText",
                boardCanvas.transform,
                "Thành viên nhóm:",
                30f,
                FontStyles.Bold,
                new Color(1.00f, 0.89f, 0.42f, 1.00f),
                new Vector2(755f, -152f),
                new Vector2(660f, 44f),
                TextAlignmentOptions.Left);

            CreateText(
                "GroupMembersText",
                boardCanvas.transform,
                "• Trương Văn Thái - 20231627\n• Âu Mạnh Hùng - 20231593\n• Đào Khánh Duy - 20231583",
                29f,
                FontStyles.Bold,
                new Color(0.97f, 0.98f, 0.96f, 1.00f),
                new Vector2(755f, -258f),
                new Vector2(660f, 160f),
                TextAlignmentOptions.TopLeft);

            // Khẩu hiệu đỏ viền vàng phía trên bảng đen (cân đối chính giữa bảng mở rộng)
            var banner = CreateGroup("TopRedBanner", root.transform);
            banner.transform.localPosition = new Vector3(0f, 1.04f, -0.01f);
            CreatePart("BannerBackRed", PrimitiveType.Cube, banner.transform,
                Vector3.zero, new Vector3(4.60f, 0.36f, 0.03f), mats.BannerRed);
            CreatePart("BannerTrimTop", PrimitiveType.Cube, banner.transform,
                new Vector3(0f, 0.17f, -0.01f), new Vector3(4.64f, 0.028f, 0.036f), mats.BannerGold);
            CreatePart("BannerTrimBottom", PrimitiveType.Cube, banner.transform,
                new Vector3(0f, -0.17f, -0.01f), new Vector3(4.64f, 0.028f, 0.036f), mats.BannerGold);
            CreatePart("BannerTrimLeft", PrimitiveType.Cube, banner.transform,
                new Vector3(-2.31f, 0f, -0.01f), new Vector3(0.028f, 0.37f, 0.036f), mats.BannerGold);
            CreatePart("BannerTrimRight", PrimitiveType.Cube, banner.transform,
                new Vector3(2.31f, 0f, -0.01f), new Vector3(0.028f, 0.37f, 0.036f), mats.BannerGold);

            var bannerCanvas = CreateWorldCanvas("BannerTextCanvas", banner.transform, new Vector2(1380f, 106f), 0.00325f);
            bannerCanvas.transform.localPosition = new Vector3(0f, 0f, -0.022f);
            var bannerText = CreateText(
                "BannerText",
                bannerCanvas.transform,
                TopBannerMessage,
                36f,
                FontStyles.Bold,
                new Color(1.00f, 0.88f, 0.36f, 1.00f),
                Vector2.zero,
                new Vector2(1320f, 84f),
                TextAlignmentOptions.Center);
            bannerText.enableAutoSizing = true;
            bannerText.fontSizeMin = 24f;
            bannerText.fontSizeMax = 40f;

            // Bảng đỏ bên trái bảng đen: hiển thị vắn tắt "5 ĐIỀU BÁC HỒ DẠY", nhìn giữ để mở pop-up 3D thu nhỏ
            var ringSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RingSpritePath);
            var glassButtonSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GlassButtonSpritePath);
            var uiConfig = AssetDatabase.LoadAssetAtPath<UIConfig>(UIConfigPath);

            var notice = CreateGroup("LeftNoticeBoard", root.transform);
            notice.transform.localPosition = new Vector3(-3.48f, 0.20f, -0.01f);
            CreatePart("NoticeRedBack", PrimitiveType.Cube, notice.transform,
                Vector3.zero, new Vector3(0.90f, 1.20f, 0.03f), mats.BannerRed);
            CreatePart("NoticeGoldFrame", PrimitiveType.Cube, notice.transform,
                new Vector3(0f, 0f, 0.008f), new Vector3(0.95f, 1.25f, 0.02f), mats.BannerGold);

            var noticeCollider = notice.AddComponent<BoxCollider>();
            noticeCollider.center = Vector3.zero;
            noticeCollider.size = new Vector3(0.95f, 1.25f, 0.14f);

            var noticeCanvas = CreateWorldCanvas("NoticeTextCanvas", notice.transform, new Vector2(450f, 600f), 0.0019f);
            noticeCanvas.transform.localPosition = new Vector3(0f, 0f, -0.022f);

            var highlightGo = new GameObject("HoverHighlight", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            highlightGo.transform.SetParent(noticeCanvas.transform, false);
            var highlightRect = highlightGo.GetComponent<RectTransform>();
            highlightRect.anchorMin = Vector2.zero;
            highlightRect.anchorMax = Vector2.one;
            highlightRect.offsetMin = new Vector2(-12f, -12f);
            highlightRect.offsetMax = new Vector2(12f, 12f);
            var highlightImg = highlightGo.GetComponent<UnityEngine.UI.Image>();
            highlightImg.color = new Color(1.00f, 0.84f, 0.28f, 0.00f);
            highlightImg.fillCenter = false;
            highlightImg.raycastTarget = false;
            var outline = highlightGo.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(1.00f, 0.88f, 0.36f, 0.90f);
            outline.effectDistance = new Vector2(6f, 6f);

            CreateText("NoticeTitle", noticeCanvas.transform, FiveTeachingsTitle, 31f, FontStyles.Bold,
                new Color(1.00f, 0.88f, 0.36f, 1.00f), new Vector2(0f, 224f), new Vector2(390f, 88f), TextAlignmentOptions.Center);

            CreateSolidBar("NoticeDivider", noticeCanvas.transform, new Vector2(0f, 165f), new Vector2(340f, 4f),
                new Color(1.00f, 0.86f, 0.32f, 0.92f));

            CreateText("NoticeSummary", noticeCanvas.transform, FiveTeachingsSummary, 27f, FontStyles.Normal,
                new Color(1.00f, 0.97f, 0.91f, 1.00f), new Vector2(0f, -18f), new Vector2(380f, 320f), TextAlignmentOptions.Left);

            CreateText("NoticeHint", noticeCanvas.transform, "[Nhìn giữ để xem đầy đủ]", 21f, FontStyles.Italic,
                new Color(1.00f, 0.90f, 0.52f, 1.00f), new Vector2(0f, -236f), new Vector2(400f, 52f), TextAlignmentOptions.Center);

            var progressGo = new GameObject("NoticeDwellProgress", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            progressGo.transform.SetParent(noticeCanvas.transform, false);
            var progressRect = progressGo.GetComponent<RectTransform>();
            progressRect.anchorMin = new Vector2(1f, 1f);
            progressRect.anchorMax = new Vector2(1f, 1f);
            progressRect.pivot = new Vector2(1f, 1f);
            progressRect.anchoredPosition = new Vector2(-18f, -18f);
            progressRect.sizeDelta = new Vector2(56f, 56f);
            var progressImg = progressGo.GetComponent<UnityEngine.UI.Image>();
            progressImg.sprite = ringSprite;
            progressImg.type = UnityEngine.UI.Image.Type.Filled;
            progressImg.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            progressImg.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
            progressImg.fillClockwise = true;
            progressImg.fillAmount = 0f;
            progressImg.color = new Color(1.00f, 0.88f, 0.30f, 1.00f);
            progressImg.raycastTarget = false;

            // Mô hình 3D thu nhỏ của bảng đỏ bật lên dạng pop-up khi nhìn giữ
            var popupRoot = BuildNoticeBoard3DPopup(notice.transform, mats, uiConfig, glassButtonSprite, ringSprite, out var closeButton);
            popupRoot.SetActive(false);

            // Âm thanh đọc "5 điều Bác Hồ dạy" khi mở pop-up 3D
            var voiceSource = notice.AddComponent<AudioSource>();
            voiceSource.playOnAwake = false;
            voiceSource.loop = false;
            voiceSource.spatialBlend = 0f;
            var voiceClip = AssetDatabase.LoadAssetAtPath<AudioClip>(FiveTeachingsClipPath);

            var interactable = notice.AddComponent<ClassroomNoticeInteractable>();
            interactable.Configure(noticeCollider, progressImg, highlightImg, popupRoot, closeButton, voiceSource, voiceClip, tabOrder: 900);

            SavePrefabAndDestroy(root, ChalkboardPrefabPath);
        }

        private static GameObject BuildNoticeBoard3DPopup(
            Transform parent,
            ClassroomMaterials mats,
            UIConfig uiConfig,
            Sprite buttonSprite,
            Sprite ringSprite,
            out GazeButton closeButton)
        {
            var popup = CreateGroup("NoticeBoard3DPopup", parent);

            // Thân bảng đỏ 3D thu nhỏ (0.96m x 1.18m x 0.045m) — đã gỡ collider để không chắn nút Đóng
            CreatePart("PopupBodyRed", PrimitiveType.Cube, popup.transform,
                Vector3.zero, new Vector3(0.96f, 1.18f, 0.045f), mats.BannerRed);

            // Khung viền vàng 3D nổi quanh 4 cạnh + 4 nẹp góc tạo chiều sâu stereo rõ rệt
            CreatePart("PopupFrameTop", PrimitiveType.Cube, popup.transform,
                new Vector3(0f, 0.605f, -0.008f), new Vector3(1.03f, 0.045f, 0.068f), mats.BannerGold);
            CreatePart("PopupFrameBottom", PrimitiveType.Cube, popup.transform,
                new Vector3(0f, -0.605f, -0.008f), new Vector3(1.03f, 0.045f, 0.068f), mats.BannerGold);
            CreatePart("PopupFrameLeft", PrimitiveType.Cube, popup.transform,
                new Vector3(-0.495f, 0f, -0.008f), new Vector3(0.045f, 1.24f, 0.068f), mats.BannerGold);
            CreatePart("PopupFrameRight", PrimitiveType.Cube, popup.transform,
                new Vector3(0.495f, 0f, -0.008f), new Vector3(0.045f, 1.24f, 0.068f), mats.BannerGold);

            var cornerOffsets = new[]
            {
                new Vector3(-0.495f, 0.605f, -0.020f),
                new Vector3(0.495f, 0.605f, -0.020f),
                new Vector3(-0.495f, -0.605f, -0.020f),
                new Vector3(0.495f, -0.605f, -0.020f)
            };
            for (var i = 0; i < cornerOffsets.Length; i++)
            {
                CreatePart("PopupCornerCap_" + i, PrimitiveType.Cube, popup.transform,
                    cornerOffsets[i], new Vector3(0.075f, 0.075f, 0.062f), mats.BannerGold);
            }

            var popupCanvas = CreateWorldCanvas("PopupContentCanvas", popup.transform, new Vector2(620f, 760f), 0.00148f);
            popupCanvas.transform.localPosition = new Vector3(0f, 0f, -0.028f);

            CreateText("PopupTitle", popupCanvas.transform, FiveTeachingsTitle, 38f, FontStyles.Bold,
                new Color(1.00f, 0.88f, 0.36f, 1.00f), new Vector2(0f, 310f), new Vector2(560f, 64f), TextAlignmentOptions.Center);

            CreateSolidBar("PopupDivider", popupCanvas.transform, new Vector2(0f, 260f), new Vector2(500f, 4f),
                new Color(1.00f, 0.86f, 0.32f, 0.95f));

            CreateText("PopupBodyFullText", popupCanvas.transform, FiveTeachingsFull, 29f, FontStyles.Normal,
                new Color(1.00f, 0.97f, 0.91f, 1.00f), new Vector2(0f, -2f), new Vector2(520f, 470f), TextAlignmentOptions.Left);

            // Nút nhìn giữ "Đóng" đặt ở chân pop-up 3D thu nhỏ
            var closeGo = new GameObject("CloseButton", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(BoxCollider), typeof(GazeButton));
            closeGo.transform.SetParent(popupCanvas.transform, false);
            var closeRect = closeGo.GetComponent<RectTransform>();
            closeRect.anchoredPosition = new Vector2(0f, -312f);
            closeRect.sizeDelta = new Vector2(210f, 62f);

            var closeBg = closeGo.GetComponent<UnityEngine.UI.Image>();
            closeBg.sprite = buttonSprite;
            closeBg.type = UnityEngine.UI.Image.Type.Sliced;
            closeBg.color = uiConfig != null ? uiConfig.NormalColor : new Color(0.08f, 0.34f, 0.58f, 0.85f);
            closeBg.raycastTarget = false;

            var closeCol = closeGo.GetComponent<BoxCollider>();
            closeCol.center = Vector3.zero;
            closeCol.size = new Vector3(210f, 62f, 8f);

            var closeRingGo = new GameObject("DwellProgress", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            closeRingGo.transform.SetParent(closeGo.transform, false);
            var closeRingRect = closeRingGo.GetComponent<RectTransform>();
            closeRingRect.anchorMin = new Vector2(1f, 0.5f);
            closeRingRect.anchorMax = new Vector2(1f, 0.5f);
            closeRingRect.pivot = new Vector2(1f, 0.5f);
            closeRingRect.anchoredPosition = new Vector2(-10f, 0f);
            closeRingRect.sizeDelta = new Vector2(40f, 40f);
            var closeRingImg = closeRingGo.GetComponent<UnityEngine.UI.Image>();
            closeRingImg.sprite = ringSprite;
            closeRingImg.type = UnityEngine.UI.Image.Type.Filled;
            closeRingImg.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            closeRingImg.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
            closeRingImg.fillClockwise = true;
            closeRingImg.fillAmount = 0f;
            closeRingImg.color = uiConfig != null ? uiConfig.DwellProgressColor : new Color(1.00f, 0.82f, 0.28f, 1.00f);
            closeRingImg.raycastTarget = false;

            var closeLabel = CreateText("Label", closeGo.transform, "Đóng", 26f, FontStyles.Bold,
                Color.white, new Vector2(-14f, 0f), new Vector2(140f, 48f), TextAlignmentOptions.Center);

            closeButton = closeGo.GetComponent<GazeButton>();
            closeButton.Configure(uiConfig, closeBg, closeRingImg, closeLabel);
            closeButton.SetBehaviorOptions(allowWhileModalOpen: true, repeatWhileHeld: false);

            return popup;
        }

        /// <summary>2. Hộp công tắc điều khiển ánh sáng phòng học (đèn trần và rèm cửa sổ).</summary>
        private static void BuildSwitchPanelPrefab(ClassroomMaterials mats)
        {
            var ringSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RingSpritePath);
            var root = new GameObject("ClassroomSwitchPanel");

            // Thân hộp bảng điện gắn tường gọn cho 2 công tắc + viền khung nhôm
            CreatePart("PanelBody", PrimitiveType.Cube, root.transform,
                Vector3.zero, new Vector3(0.98f, 0.88f, 0.05f), mats.SwitchPanelBody);
            CreatePart("PanelFrame", PrimitiveType.Cube, root.transform,
                new Vector3(0f, 0f, 0.010f), new Vector3(1.03f, 0.93f, 0.036f), mats.AluminumFrame);

            // Tiêu đề phía trên bảng công tắc
            var headerCanvas = CreateWorldCanvas("PanelHeaderCanvas", root.transform, new Vector2(460f, 100f), 0.002f);
            headerCanvas.transform.localPosition = new Vector3(0f, 0.32f, -0.028f);
            CreateText(
                "PanelTitle",
                headerCanvas.transform,
                "ĐIỀU KHIỂN ÁNH SÁNG",
                26f,
                FontStyles.Bold,
                new Color(0.08f, 0.28f, 0.46f, 1.00f),
                Vector2.zero,
                new Vector2(440f, 64f),
                TextAlignmentOptions.Center);
            CreateSolidBar("HeaderDivider", headerCanvas.transform, new Vector2(0f, -34f), new Vector2(410f, 4f),
                new Color(0.14f, 0.48f, 0.72f, 0.85f));

            // 2 cụm công tắc 3D xếp dọc (đèn trần, rèm cửa)
            BuildWallSwitchItem(
                root.transform,
                "LightsSwitch",
                new Vector3(0f, 0.06f, -0.026f),
                "ĐÈN TRẦN",
                "SÁNG",
                new Color(0.26f, 0.92f, 0.48f, 1f),
                true,
                910,
                mats,
                ringSprite);

            BuildWallSwitchItem(
                root.transform,
                "CurtainsSwitch",
                new Vector3(0f, -0.25f, -0.026f),
                "RÈM CỬA",
                "MỞ",
                new Color(0.28f, 0.78f, 0.98f, 1f),
                true,
                911,
                mats,
                ringSprite);

            SavePrefabAndDestroy(root, SwitchPanelPrefabPath);
        }

        private static void BuildWallSwitchItem(
            Transform parent,
            string objectName,
            Vector3 localPos,
            string title,
            string initialState,
            Color initialLedColor,
            bool initialRockerOn,
            int tabOrder,
            ClassroomMaterials mats,
            Sprite ringSprite)
        {
            var group = CreateGroup(objectName, parent);
            group.transform.localPosition = localPos;

            // Đế công tắc + phím gạt 3D xoay quanh trục X
            CreatePart("SwitchBase", PrimitiveType.Cube, group.transform,
                new Vector3(0f, 0f, -0.008f), new Vector3(0.86f, 0.25f, 0.016f), mats.LightHousingWhite);

            var rockerPivot = CreateGroup("RockerPivot", group.transform);
            rockerPivot.transform.localPosition = new Vector3(-0.30f, 0f, -0.022f);
            CreatePart("RockerPaddle", PrimitiveType.Cube, rockerPivot.transform,
                Vector3.zero, new Vector3(0.14f, 0.18f, 0.022f), mats.SwitchRocker);

            var hitCollider = group.AddComponent<BoxCollider>();
            hitCollider.center = new Vector3(0f, 0f, -0.02f);
            hitCollider.size = new Vector3(0.86f, 0.27f, 0.14f);

            var canvas = CreateWorldCanvas("SwitchCanvas", group.transform, new Vector2(430f, 130f), 0.002f);
            canvas.transform.localPosition = new Vector3(0f, 0f, -0.020f);

            // Viền vàng nổi bật khi đưa tâm ngắm vào
            var highlightGo = new GameObject("HoverHighlight", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            highlightGo.transform.SetParent(canvas.transform, false);
            var highlightRect = highlightGo.GetComponent<RectTransform>();
            highlightRect.anchorMin = Vector2.zero;
            highlightRect.anchorMax = Vector2.one;
            highlightRect.offsetMin = new Vector2(-4f, -4f);
            highlightRect.offsetMax = new Vector2(4f, 4f);
            var highlightImg = highlightGo.GetComponent<UnityEngine.UI.Image>();
            highlightImg.color = new Color(1.00f, 0.84f, 0.28f, 0.00f);
            highlightImg.fillCenter = false;
            highlightImg.raycastTarget = false;
            var outline = highlightGo.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(1.00f, 0.88f, 0.36f, 0.92f);
            outline.effectDistance = new Vector2(4f, 4f);

            // Đèn LED trạng thái + Tiêu đề + Trạng thái
            var ledGo = new GameObject("LedIndicator", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            ledGo.transform.SetParent(canvas.transform, false);
            var ledRect = ledGo.GetComponent<RectTransform>();
            ledRect.anchoredPosition = new Vector2(-78f, 24f);
            ledRect.sizeDelta = new Vector2(20f, 20f);
            var ledImg = ledGo.GetComponent<UnityEngine.UI.Image>();
            ledImg.color = initialLedColor;
            ledImg.raycastTarget = false;

            CreateText(
                "SwitchTitle",
                canvas.transform,
                title,
                25f,
                FontStyles.Bold,
                new Color(0.10f, 0.20f, 0.30f, 1.00f),
                new Vector2(34f, 24f),
                new Vector2(190f, 44f),
                TextAlignmentOptions.Left);

            var stateLabel = CreateText(
                "StateLabel",
                canvas.transform,
                initialState,
                28f,
                FontStyles.Bold,
                new Color(0.06f, 0.38f, 0.62f, 1.00f),
                new Vector2(26f, -24f),
                new Vector2(210f, 44f),
                TextAlignmentOptions.Left);

            // Vòng tròn load nhìn giữ (Radial360) ở góc phải công tắc
            var progressGo = new GameObject("DwellProgress", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            progressGo.transform.SetParent(canvas.transform, false);
            var progressRect = progressGo.GetComponent<RectTransform>();
            progressRect.anchorMin = new Vector2(1f, 0.5f);
            progressRect.anchorMax = new Vector2(1f, 0.5f);
            progressRect.pivot = new Vector2(1f, 0.5f);
            progressRect.anchoredPosition = new Vector2(-18f, 0f);
            progressRect.sizeDelta = new Vector2(58f, 58f);
            var progressImg = progressGo.GetComponent<UnityEngine.UI.Image>();
            progressImg.sprite = ringSprite;
            progressImg.type = UnityEngine.UI.Image.Type.Filled;
            progressImg.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            progressImg.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
            progressImg.fillClockwise = true;
            progressImg.fillAmount = 0f;
            progressImg.color = new Color(1.00f, 0.84f, 0.28f, 1.00f);
            progressImg.raycastTarget = false;

            var wallSwitch = group.AddComponent<ClassroomWallSwitch>();
            wallSwitch.Configure(hitCollider, progressImg, highlightImg, ledImg, stateLabel, rockerPivot.transform, tabOrder);
            wallSwitch.SetVisualState(initialState, initialLedColor, initialRockerOn, immediate: true);
        }

        /// <summary>3. Cửa sổ lớp học Việt Nam: kính đón nắng, song sắt đứng và rèm đỏ hồng vén phía trên.</summary>
        private static void BuildClassroomWindowPrefab(ClassroomMaterials mats)
        {
            var root = new GameObject("ClassroomWindow");

            const float width = 2.05f;
            const float height = 1.75f;

            // Mặt kính phát sáng tự nhiên ban ngày
            CreatePart("DaylightGlass", PrimitiveType.Cube, root.transform,
                new Vector3(0f, 0f, 0.02f), new Vector3(width - 0.14f, height - 0.14f, 0.03f), mats.WindowGlassDaylight);

            // Khung gỗ 4 cạnh + thanh đố ngang + bệ cửa sổ
            CreatePart("FrameTop", PrimitiveType.Cube, root.transform,
                new Vector3(0f, height * 0.5f, 0f), new Vector3(width + 0.08f, 0.09f, 0.12f), mats.WindowFrameWood);
            CreatePart("FrameBottom", PrimitiveType.Cube, root.transform,
                new Vector3(0f, -height * 0.5f, 0f), new Vector3(width + 0.08f, 0.09f, 0.12f), mats.WindowFrameWood);
            CreatePart("FrameLeft", PrimitiveType.Cube, root.transform,
                new Vector3(-width * 0.5f, 0f, 0f), new Vector3(0.09f, height + 0.08f, 0.12f), mats.WindowFrameWood);
            CreatePart("FrameRight", PrimitiveType.Cube, root.transform,
                new Vector3(width * 0.5f, 0f, 0f), new Vector3(0.09f, height + 0.08f, 0.12f), mats.WindowFrameWood);
            CreatePart("CenterMullion", PrimitiveType.Cube, root.transform,
                new Vector3(0f, 0f, -0.01f), new Vector3(0.06f, height - 0.08f, 0.08f), mats.WindowFrameWood);
            CreatePart("HorizontalTransom", PrimitiveType.Cube, root.transform,
                new Vector3(0f, 0.28f, -0.01f), new Vector3(width - 0.08f, 0.06f, 0.08f), mats.WindowFrameWood);
            CreatePart("WindowSill", PrimitiveType.Cube, root.transform,
                new Vector3(0f, -height * 0.5f - 0.03f, -0.08f), new Vector3(width + 0.18f, 0.06f, 0.24f), mats.PedestalStone);

            // 6 song sắt dọc bảo vệ màu trắng xám
            for (var i = 0; i < 6; i++)
            {
                var x = -0.80f + i * 0.32f;
                CreatePart("SecurityBar_" + i, PrimitiveType.Cylinder, root.transform,
                    new Vector3(x, -0.14f, -0.02f), new Vector3(0.022f, height * 0.38f, 0.022f), mats.WindowBarsWhite);
            }

            // Rèm vải đỏ hồng treo từ đỉnh cửa sổ: thanh treo cố định, CurtainDrapePivot scale Y để kéo buông mượt xuống sát bệ
            var curtain = CreateGroup("RedPinkCurtain", root.transform);
            CreatePart("CurtainRod", PrimitiveType.Cylinder, curtain.transform,
                new Vector3(0f, 0.88f, -0.08f), new Vector3(0.025f, width * 0.55f, 0.025f), mats.AluminumFrame,
                Quaternion.Euler(0f, 0f, 90f));

            var drapePivot = CreateGroup("CurtainDrapePivot", curtain.transform);
            drapePivot.transform.localPosition = new Vector3(0f, 0.87f, -0.08f);
            CreatePart("CurtainMainValance", PrimitiveType.Cube, drapePivot.transform,
                new Vector3(0f, -0.27f, -0.01f), new Vector3(width - 0.06f, 0.54f, 0.05f), mats.CurtainRedPink);

            // Tạo các nếp vải mềm cho rèm (neo mép trên ở y = 0 của CurtainDrapePivot)
            for (var i = -2; i <= 2; i++)
            {
                CreatePart("CurtainPleat_" + (i + 2), PrimitiveType.Cylinder, drapePivot.transform,
                    new Vector3(i * 0.38f, -0.27f, -0.035f), new Vector3(0.11f, 0.27f, 0.05f), mats.CurtainRedPink);
            }

            SavePrefabAndDestroy(root, ClassroomWindowPrefabPath);
        }

        /// <summary>4. Quạt trần 3 cánh màu xanh ngọc đặc trưng lớp học Việt Nam.</summary>
        private static void BuildCeilingFanPrefab(ClassroomMaterials mats)
        {
            var root = new GameObject("CeilingFan");

            // Đế gắn trần & ty treo
            CreatePart("Canopy", PrimitiveType.Cylinder, root.transform,
                new Vector3(0f, -0.04f, 0f), new Vector3(0.18f, 0.04f, 0.18f), mats.FanTeal);
            CreatePart("Downrod", PrimitiveType.Cylinder, root.transform,
                new Vector3(0f, -0.24f, 0f), new Vector3(0.035f, 0.20f, 0.035f), mats.FanTeal);

            // Cụm bầu quạt + 3 cánh (gắn CeilingFanSpinner quay chậm dịu)
            var bladesPivot = CreateGroup("BladesPivot", root.transform);
            bladesPivot.transform.localPosition = new Vector3(0f, -0.46f, 0f);

            CreatePart("MotorHousing", PrimitiveType.Cylinder, bladesPivot.transform,
                Vector3.zero, new Vector3(0.28f, 0.06f, 0.28f), mats.FanTeal);

            for (var i = 0; i < 3; i++)
            {
                var angle = i * 120f;
                var bladeArm = CreateGroup("Blade_" + (i + 1), bladesPivot.transform);
                bladeArm.transform.localRotation = Quaternion.Euler(0f, angle, 0f);
                CreatePart("BladeMesh", PrimitiveType.Cube, bladeArm.transform,
                    new Vector3(0f, 0f, 0.42f), new Vector3(0.13f, 0.015f, 0.62f), mats.FanTeal,
                    Quaternion.Euler(0f, 0f, 6f));
            }

            var spinner = root.AddComponent<CeilingFanSpinner>();
            spinner.Configure(bladesPivot.transform, 28f);

            SavePrefabAndDestroy(root, CeilingFanPrefabPath);
        }

        /// <summary>5. Bộ đèn tuýp huỳnh quang đôi gắn trần.</summary>
        private static void BuildFluorescentLightPrefab(ClassroomMaterials mats)
        {
            var root = new GameObject("FluorescentLight");

            CreatePart("FixtureHousing", PrimitiveType.Cube, root.transform,
                new Vector3(0f, -0.025f, 0f), new Vector3(0.20f, 0.05f, 1.32f), mats.LightHousingWhite);
            CreatePart("TubeLeft", PrimitiveType.Cylinder, root.transform,
                new Vector3(-0.048f, -0.06f, 0f), new Vector3(0.032f, 0.62f, 0.032f), mats.LightTubeGlow,
                Quaternion.Euler(90f, 0f, 0f));
            CreatePart("TubeRight", PrimitiveType.Cylinder, root.transform,
                new Vector3(0.048f, -0.06f, 0f), new Vector3(0.032f, 0.62f, 0.032f), mats.LightTubeGlow,
                Quaternion.Euler(90f, 0f, 0f));

            SavePrefabAndDestroy(root, FluorescentLightPrefabPath);
        }

        /// <summary>6. Bàn trưng bày mô hình 3D trung tâm (đồng bộ gỗ + khung sắt với bàn học sinh phía sau), mặt bàn tại y = -0.83m.</summary>
        private static void BuildModelTablePrefab(ClassroomMaterials mats)
        {
            var root = new GameObject("ModelTable");

            // Mặt bàn gỗ (1.50m x 1.00m, dày 0.06m) đỉnh tại y = -0.83m
            CreatePart("TableTop", PrimitiveType.Cube, root.transform,
                new Vector3(0f, -0.86f, 0f), new Vector3(1.50f, 0.06f, 1.00f), mats.DeskWood);
            // Dải viền nhấn xanh biển mảnh bao quanh mép cạnh dưới (không che mặt gỗ, giữ tên cho ClassroomLightingController)
            CreatePart("TableAccentTop", PrimitiveType.Cube, root.transform,
                new Vector3(0f, -0.875f, 0f), new Vector3(1.508f, 0.010f, 1.008f), mats.PedestalAccent);

            // Yếm khung dưới mặt bàn đồng bộ gỗ bàn học sinh
            CreatePart("ApronFront", PrimitiveType.Cube, root.transform,
                new Vector3(0f, -0.95f, -0.42f), new Vector3(1.34f, 0.12f, 0.04f), mats.DeskWood);
            CreatePart("ApronBack", PrimitiveType.Cube, root.transform,
                new Vector3(0f, -0.95f, 0.42f), new Vector3(1.34f, 0.12f, 0.04f), mats.DeskWood);
            CreatePart("ApronLeft", PrimitiveType.Cube, root.transform,
                new Vector3(-0.67f, -0.95f, 0f), new Vector3(0.04f, 0.12f, 0.84f), mats.DeskWood);
            CreatePart("ApronRight", PrimitiveType.Cube, root.transform,
                new Vector3(0.67f, -0.95f, 0f), new Vector3(0.04f, 0.12f, 0.84f), mats.DeskWood);

            // Kệ gỗ tầng dưới đồng bộ
            CreatePart("LowerShelf", PrimitiveType.Cube, root.transform,
                new Vector3(0f, -1.28f, 0f), new Vector3(1.30f, 0.04f, 0.80f), mats.DeskWood);

            // 4 chân bàn sắt + 2 thanh giằng ngang đồng bộ với bộ bàn ghế phía sau
            var legOffsets = new[]
            {
                new Vector3(-0.65f, -1.245f, -0.40f),
                new Vector3(0.65f, -1.245f, -0.40f),
                new Vector3(-0.65f, -1.245f, 0.40f),
                new Vector3(0.65f, -1.245f, 0.40f)
            };
            for (var i = 0; i < legOffsets.Length; i++)
            {
                CreatePart("TableLeg_" + (i + 1), PrimitiveType.Cube, root.transform,
                    legOffsets[i], new Vector3(0.055f, 0.71f, 0.055f), mats.StudentDeskSteel);
            }

            CreatePart("TableCrossbarLeft", PrimitiveType.Cube, root.transform,
                new Vector3(-0.65f, -1.46f, 0f), new Vector3(0.04f, 0.04f, 0.80f), mats.StudentDeskSteel);
            CreatePart("TableCrossbarRight", PrimitiveType.Cube, root.transform,
                new Vector3(0.65f, -1.46f, 0f), new Vector3(0.04f, 0.04f, 0.80f), mats.StudentDeskSteel);

            SavePrefabAndDestroy(root, ModelTablePrefabPath);
        }

        /// <summary>7. Bàn giáo viên đặt góc trên bên trái bục giảng (y = 0 local là mặt bục).</summary>
        private static void BuildTeacherDeskPrefab(ClassroomMaterials mats)
        {
            var root = new GameObject("TeacherDesk");

            // Mặt bàn gỗ (1.40m x 0.72m, cao 0.75m)
            CreatePart("DeskTop", PrimitiveType.Cube, root.transform,
                new Vector3(0f, 0.74f, 0f), new Vector3(1.40f, 0.045f, 0.72f), mats.DeskWood);
            // Yếm kín phía trước (-Z hướng về người dùng)
            CreatePart("ModestyPanel", PrimitiveType.Cube, root.transform,
                new Vector3(0f, 0.42f, -0.31f), new Vector3(1.28f, 0.60f, 0.03f), mats.DeskWood);
            // Chân ván bên trái
            CreatePart("LeftSidePanel", PrimitiveType.Cube, root.transform,
                new Vector3(-0.64f, 0.36f, 0f), new Vector3(0.045f, 0.72f, 0.66f), mats.DeskWood);

            // Hộc tủ 3 ngăn kéo bên phải + 3 tay nắm nhôm
            var cabinet = CreateGroup("DrawerCabinet", root.transform);
            cabinet.transform.localPosition = new Vector3(0.45f, 0.36f, 0f);
            CreatePart("CabinetBody", PrimitiveType.Cube, cabinet.transform,
                Vector3.zero, new Vector3(0.40f, 0.72f, 0.64f), mats.DeskWood);
            for (var i = 0; i < 3; i++)
            {
                var dy = 0.21f - i * 0.21f;
                CreatePart("DrawerFront_" + (i + 1), PrimitiveType.Cube, cabinet.transform,
                    new Vector3(0f, dy, 0.325f), new Vector3(0.36f, 0.17f, 0.02f), mats.DeskWood);
                CreatePart("DrawerHandle_" + (i + 1), PrimitiveType.Cube, cabinet.transform,
                    new Vector3(0f, dy, 0.345f), new Vector3(0.11f, 0.02f, 0.02f), mats.AluminumFrame);
            }

            // Sổ chi tiết đề tài tương tác trên mặt bàn giáo viên (nhìn giữ 1,5s để mở pop-up 2 trang)
            var ringSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RingSpritePath);
            var glassButtonSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GlassButtonSpritePath);
            var uiConfig = AssetDatabase.LoadAssetAtPath<UIConfig>(UIConfigPath);

            var bookGroup = CreateGroup("AttendanceBook", root.transform);
            bookGroup.transform.localPosition = new Vector3(-0.22f, 0.769f, 0.02f);
            bookGroup.transform.localRotation = Quaternion.Euler(0f, -18f, 0f);

            // Khổ sách dọc mỏng thực tế (1,2 cm), đúng tỉ lệ ảnh bìa "SỔ GHI ĐẦU BÀI" (315:447 ≈ 0.28m × 0.392m)
            CreatePart("BookCover", PrimitiveType.Cube, bookGroup.transform,
                Vector3.zero, new Vector3(0.28f, 0.012f, 0.392f), mats.BookCoverWhite);
            CreatePart("BookPagesBlock", PrimitiveType.Cube, bookGroup.transform,
                new Vector3(0.006f, 0f, 0f), new Vector3(0.268f, 0.009f, 0.378f), mats.BookPaperCream);
            CreatePart("BookSpine", PrimitiveType.Cube, bookGroup.transform,
                new Vector3(-0.142f, 0f, 0f), new Vector3(0.012f, 0.014f, 0.396f), mats.BookTrimNavy);

            // Dán trực tiếp ảnh bìa lên mặt trên của cuốn sổ (không dùng bảng dựng đứng phía trên)
            CreatePart("BookCoverTopQuad", PrimitiveType.Quad, bookGroup.transform,
                new Vector3(0f, 0.007f, 0f), new Vector3(0.278f, 0.390f, 1f), mats.BookCoverTop,
                Quaternion.Euler(90f, 0f, 0f));

            var bookCollider = bookGroup.AddComponent<BoxCollider>();
            bookCollider.center = new Vector3(0f, 0.035f, 0f);
            bookCollider.size = new Vector3(0.36f, 0.12f, 0.46f);

            // Lớp phủ phẳng trong suốt trên mặt bìa chỉ để hiện viền hover & vòng tròn load nhìn giữ
            var bookOverlayCanvas = CreateWorldCanvas("BookCoverOverlayCanvas", bookGroup.transform, new Vector2(278f, 390f), 0.001f);
            bookOverlayCanvas.transform.localPosition = new Vector3(0f, 0.0085f, 0f);
            bookOverlayCanvas.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var bookHighlightGo = new GameObject("HoverHighlight", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            bookHighlightGo.transform.SetParent(bookOverlayCanvas.transform, false);
            var bookHighlightRect = bookHighlightGo.GetComponent<RectTransform>();
            bookHighlightRect.anchorMin = Vector2.zero;
            bookHighlightRect.anchorMax = Vector2.one;
            bookHighlightRect.offsetMin = new Vector2(-4f, -4f);
            bookHighlightRect.offsetMax = new Vector2(4f, 4f);
            var bookHighlightImg = bookHighlightGo.GetComponent<UnityEngine.UI.Image>();
            bookHighlightImg.color = new Color(0.08f, 0.24f, 0.68f, 0.00f);
            bookHighlightImg.fillCenter = false;
            bookHighlightImg.raycastTarget = false;
            var bookOutline = bookHighlightGo.AddComponent<UnityEngine.UI.Outline>();
            bookOutline.effectColor = new Color(0.08f, 0.24f, 0.68f, 0.92f);
            bookOutline.effectDistance = new Vector2(5f, 5f);

            var bookProgressGo = new GameObject("BookDwellProgress", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            bookProgressGo.transform.SetParent(bookOverlayCanvas.transform, false);
            var bookProgressRect = bookProgressGo.GetComponent<RectTransform>();
            bookProgressRect.anchoredPosition = new Vector2(0f, -60f);
            bookProgressRect.sizeDelta = new Vector2(76f, 76f);
            var bookProgressImg = bookProgressGo.GetComponent<UnityEngine.UI.Image>();
            bookProgressImg.sprite = ringSprite;
            bookProgressImg.type = UnityEngine.UI.Image.Type.Filled;
            bookProgressImg.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            bookProgressImg.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
            bookProgressImg.fillClockwise = true;
            bookProgressImg.fillAmount = 0f;
            bookProgressImg.color = new Color(0.09f, 0.42f, 0.88f, 1.00f);
            bookProgressImg.raycastTarget = false;

            var bookPopupRoot = BuildProjectBook3DPopup(bookGroup.transform, mats, uiConfig, glassButtonSprite, ringSprite, out var bookCloseButton);
            bookPopupRoot.SetActive(false);

            var bookInteractable = bookGroup.AddComponent<ClassroomNoticeInteractable>();
            bookInteractable.Configure(bookCollider, bookProgressImg, bookHighlightImg, bookPopupRoot, bookCloseButton, null, null, tabOrder: 902, openScale: 0.98f);

            // Ghế giáo viên đặt phía sau bàn (+Z)
            var chair = CreateGroup("TeacherChair", root.transform);
            chair.transform.localPosition = new Vector3(-0.18f, 0f, 0.56f);
            CreatePart("ChairSeat", PrimitiveType.Cube, chair.transform,
                new Vector3(0f, 0.45f, 0f), new Vector3(0.44f, 0.04f, 0.42f), mats.DeskWood);
            CreatePart("ChairBackrest", PrimitiveType.Cube, chair.transform,
                new Vector3(0f, 0.78f, 0.19f), new Vector3(0.44f, 0.26f, 0.035f), mats.DeskWood);
            var chairLegs = new[]
            {
                new Vector3(-0.19f, 0.22f, -0.18f),
                new Vector3(0.19f, 0.22f, -0.18f),
                new Vector3(-0.19f, 0.44f, 0.18f),
                new Vector3(0.19f, 0.44f, 0.18f)
            };
            var chairLegHeights = new[] { 0.44f, 0.44f, 0.88f, 0.88f };
            for (var i = 0; i < chairLegs.Length; i++)
            {
                CreatePart("ChairLeg_" + (i + 1), PrimitiveType.Cube, chair.transform,
                    chairLegs[i], new Vector3(0.035f, chairLegHeights[i], 0.035f), mats.DeskWood);
            }

            SavePrefabAndDestroy(root, TeacherDeskPrefabPath);
        }

        private static GameObject BuildProjectBook3DPopup(
            Transform parent,
            ClassroomMaterials mats,
            UIConfig uiConfig,
            Sprite buttonSprite,
            Sprite ringSprite,
            out GazeButton closeButton)
        {
            var popup = CreateGroup("ProjectBook3DPopup", parent);

            // Bìa trắng viền xanh mực cổ điển chuẩn mẫu "SỔ GHI ĐẦU BÀI", hướng về -Z local
            CreatePart("BookBackCover", PrimitiveType.Cube, popup.transform,
                new Vector3(0f, 0f, 0.018f), new Vector3(1.44f, 1.00f, 0.024f), mats.BookCoverWhite);
            CreatePart("BookBorderTop", PrimitiveType.Cube, popup.transform,
                new Vector3(0f, 0.505f, 0.012f), new Vector3(1.47f, 0.024f, 0.036f), mats.BookTrimNavy);
            CreatePart("BookBorderBottom", PrimitiveType.Cube, popup.transform,
                new Vector3(0f, -0.505f, 0.012f), new Vector3(1.47f, 0.024f, 0.036f), mats.BookTrimNavy);
            CreatePart("BookBorderLeft", PrimitiveType.Cube, popup.transform,
                new Vector3(-0.725f, 0f, 0.012f), new Vector3(0.024f, 1.03f, 0.036f), mats.BookTrimNavy);
            CreatePart("BookBorderRight", PrimitiveType.Cube, popup.transform,
                new Vector3(0.725f, 0f, 0.012f), new Vector3(0.024f, 1.03f, 0.036f), mats.BookTrimNavy);
            CreatePart("BookSpine", PrimitiveType.Cube, popup.transform,
                new Vector3(0f, 0f, 0.006f), new Vector3(0.036f, 1.01f, 0.034f), mats.BookTrimNavy);

            CreatePart("LeftPageMesh", PrimitiveType.Cube, popup.transform,
                new Vector3(-0.345f, 0.040f, -0.002f), new Vector3(0.65f, 0.85f, 0.020f), mats.BookPaperCream);
            CreatePart("RightPageMesh", PrimitiveType.Cube, popup.transform,
                new Vector3(0.345f, 0.040f, -0.002f), new Vector3(0.65f, 0.85f, 0.020f), mats.BookPaperCream);
            CreatePart("CenterCrease", PrimitiveType.Cube, popup.transform,
                new Vector3(0f, 0.040f, -0.011f), new Vector3(0.010f, 0.85f, 0.006f), mats.AluminumFrame);

            var popupCanvas = CreateWorldCanvas("PopupContentCanvas", popup.transform, new Vector2(1360f, 940f), 0.00102f);
            popupCanvas.transform.localPosition = new Vector3(0f, 0f, -0.024f);

            // Hai trang giấy Unlit trắng sáng đặt ngay sau chữ để không bị bóng tối ngược sáng của đèn phòng làm xám
            var pageColor = new Color(0.97f, 0.97f, 0.95f, 1.00f);
            var leftPaperGo = new GameObject("LeftPagePaper", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            leftPaperGo.transform.SetParent(popupCanvas.transform, false);
            var leftPaperRect = leftPaperGo.GetComponent<RectTransform>();
            leftPaperRect.anchoredPosition = new Vector2(-338f, 39f);
            leftPaperRect.sizeDelta = new Vector2(636f, 830f);
            var leftPaperImg = leftPaperGo.GetComponent<UnityEngine.UI.Image>();
            leftPaperImg.color = pageColor;
            leftPaperImg.raycastTarget = false;

            var rightPaperGo = new GameObject("RightPagePaper", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            rightPaperGo.transform.SetParent(popupCanvas.transform, false);
            var rightPaperRect = rightPaperGo.GetComponent<RectTransform>();
            rightPaperRect.anchoredPosition = new Vector2(338f, 39f);
            rightPaperRect.sizeDelta = new Vector2(636f, 830f);
            var rightPaperImg = rightPaperGo.GetComponent<UnityEngine.UI.Image>();
            rightPaperImg.color = pageColor;
            rightPaperImg.raycastTarget = false;

            var inkNavy = new Color(0.05f, 0.10f, 0.37f, 1.00f);
            var royalNavy = new Color(0.08f, 0.20f, 0.51f, 1.00f);
            var jetInk = new Color(0.05f, 0.07f, 0.12f, 1.00f);
            var footerColor = new Color(0.24f, 0.29f, 0.40f, 1.00f);

            // Trang trái: thông tin đề tài, phạm vi & nhóm thực hiện kèm vai trò
            CreateText("LeftCourseHeader", popupCanvas.transform,
                "HỌC PHẦN AC4010 (THỰC TẠI ẢO)", 23f, FontStyles.Bold, inkNavy,
                new Vector2(-338f, 408f), new Vector2(596f, 36f), TextAlignmentOptions.Center);
            CreateText("LeftProjectTitle", popupCanvas.transform,
                "SLICEVR", 48f, FontStyles.Bold, inkNavy,
                new Vector2(-338f, 350f), new Vector2(596f, 62f), TextAlignmentOptions.Center);
            CreateText("LeftTopicName", popupCanvas.transform,
                "Mô phỏng thiết diện hình học 3D", 29f, FontStyles.Bold, royalNavy,
                new Vector2(-338f, 286f), new Vector2(596f, 42f), TextAlignmentOptions.Center);
            CreateText("LeftTopicSubtitle", popupCanvas.transform,
                "Khảo sát mặt cong z = f(x, y) bằng lát cắt\ntrong thực tại ảo", 22f, FontStyles.Normal, jetInk,
                new Vector2(-338f, 224f), new Vector2(596f, 62f), TextAlignmentOptions.Center);
            CreateSolidBar("LeftGoldDivider", popupCanvas.transform,
                new Vector2(-338f, 178f), new Vector2(500f, 3.5f), royalNavy);
            CreateText("LeftScopeTitle", popupCanvas.transform,
                "ĐỐI TƯỢNG & PHẠM VI", 24f, FontStyles.Bold, inkNavy,
                new Vector2(-338f, 146f), new Vector2(596f, 34f), TextAlignmentOptions.Left);
            CreateText("LeftScopeBody", popupCanvas.transform,
                "Phòng lab VR khám phá tự do cho sinh viên Giải tích nhiều biến — xem mặt cong, đường đồng mức và yên ngựa.",
                22f, FontStyles.Normal, jetInk,
                new Vector2(-338f, 70f), new Vector2(596f, 108f), TextAlignmentOptions.TopLeft);
            CreateText("LeftTeamTitle", popupCanvas.transform,
                "NHÓM THỰC HIỆN & PHÂN CÔNG", 24f, FontStyles.Bold, inkNavy,
                new Vector2(-338f, -10f), new Vector2(596f, 34f), TextAlignmentOptions.Left);
            CreateText("LeftTeamMembers", popupCanvas.transform,
                "• <b>Trương Văn Thái — 20231627</b>\n   Mặt cong, lát cắt, Core & quản lý\n• <b>Âu Mạnh Hùng — 20231593</b>\n   Phòng học 3D, UI & đánh giá\n• <b>Đào Khánh Duy — 20231583</b>\n   Stereo VR, đầu, tay cầm & build",
                22f, FontStyles.Normal, jetInk,
                new Vector2(-338f, -176f), new Vector2(596f, 264f), TextAlignmentOptions.TopLeft);
            CreateText("LeftPageFooter", popupCanvas.transform,
                "Trang 1 / 2 · Sổ ghi đầu bài — Thông tin đề tài", 19f, FontStyles.Bold, footerColor,
                new Vector2(-338f, -346f), new Vector2(596f, 32f), TextAlignmentOptions.Center);

            // Trang phải: mục tiêu, chức năng chính, công nghệ & phần cứng
            CreateText("RightGoalTitle", popupCanvas.transform,
                "1. MỤC TIÊU ĐỀ TÀI", 24f, FontStyles.Bold, inkNavy,
                new Vector2(338f, 412f), new Vector2(596f, 34f), TextAlignmentOptions.Left);
            CreateText("RightGoalBody", popupCanvas.transform,
                "Giúp đọc hình dạng z = f(x, y) qua lát cắt x, y, z = c (đường đồng mức), phân biệt cực trị – yên ngựa và tham số p.",
                22f, FontStyles.Normal, jetInk,
                new Vector2(338f, 326f), new Vector2(596f, 126f), TextAlignmentOptions.TopLeft);

            CreateText("RightFeaturesTitle", popupCanvas.transform,
                "2. CHỨC NĂNG CHÍNH", 24f, FontStyles.Bold, inkNavy,
                new Vector2(338f, 232f), new Vector2(596f, 34f), TextAlignmentOptions.Left);
            CreateText("RightFeaturesBody", popupCanvas.transform,
                "• 5 hàm mẫu, nhập hàm & mặt phẳng\n• Cắt 3 trục, trượt c, xoay 45°\n• Ẩn nửa mặt, tô màu độ cao, bảng 2D\n• Kéo bảng, công tắc đèn – rèm, thử thách",
                22f, FontStyles.Normal, jetInk,
                new Vector2(338f, 108f), new Vector2(596f, 198f), TextAlignmentOptions.TopLeft);

            CreateText("RightTechTitle", popupCanvas.transform,
                "3. CÔNG NGHỆ & PHẦN CỨNG", 24f, FontStyles.Bold, inkNavy,
                new Vector2(338f, -16f), new Vector2(596f, 34f), TextAlignmentOptions.Left);
            CreateText("RightTechBody", popupCanvas.transform,
                "• Unity 6 (URP), C#, NCalc, TMP\n• Kiến trúc: Core ← XR, Graphing ← UI\n• Android + kính VR Shinecon (3DoF)\n• Nhìn giữ 1,5s + tay cầm VR Park",
                22f, FontStyles.Normal, jetInk,
                new Vector2(338f, -162f), new Vector2(596f, 236f), TextAlignmentOptions.TopLeft);

            CreateText("RightPageFooter", popupCanvas.transform,
                "Trang 2 / 2 · Mục tiêu, chức năng & công nghệ", 19f, FontStyles.Bold, footerColor,
                new Vector2(338f, -346f), new Vector2(596f, 32f), TextAlignmentOptions.Center);

            // Nút nhìn giữ "Đóng" đặt chính giữa chân pop-up
            var closeGo = new GameObject("CloseButton", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(BoxCollider), typeof(GazeButton));
            closeGo.transform.SetParent(popupCanvas.transform, false);
            var closeRect = closeGo.GetComponent<RectTransform>();
            closeRect.anchoredPosition = new Vector2(0f, -418f);
            closeRect.sizeDelta = new Vector2(240f, 62f);

            var closeBg = closeGo.GetComponent<UnityEngine.UI.Image>();
            closeBg.sprite = buttonSprite;
            closeBg.type = UnityEngine.UI.Image.Type.Sliced;
            closeBg.color = uiConfig != null ? uiConfig.NormalColor : new Color(0.08f, 0.34f, 0.58f, 0.85f);
            closeBg.raycastTarget = false;

            var closeCol = closeGo.GetComponent<BoxCollider>();
            closeCol.center = Vector3.zero;
            closeCol.size = new Vector3(240f, 62f, 8f);

            var closeRingGo = new GameObject("DwellProgress", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            closeRingGo.transform.SetParent(closeGo.transform, false);
            var closeRingRect = closeRingGo.GetComponent<RectTransform>();
            closeRingRect.anchorMin = new Vector2(1f, 0.5f);
            closeRingRect.anchorMax = new Vector2(1f, 0.5f);
            closeRingRect.pivot = new Vector2(1f, 0.5f);
            closeRingRect.anchoredPosition = new Vector2(-10f, 0f);
            closeRingRect.sizeDelta = new Vector2(40f, 40f);
            var closeRingImg = closeRingGo.GetComponent<UnityEngine.UI.Image>();
            closeRingImg.sprite = ringSprite;
            closeRingImg.type = UnityEngine.UI.Image.Type.Filled;
            closeRingImg.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            closeRingImg.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
            closeRingImg.fillClockwise = true;
            closeRingImg.fillAmount = 0f;
            closeRingImg.color = uiConfig != null ? uiConfig.DwellProgressColor : new Color(1.00f, 0.82f, 0.28f, 1.00f);
            closeRingImg.raycastTarget = false;

            var closeLabel = CreateText("Label", closeGo.transform, "Đóng", 26f, FontStyles.Bold,
                Color.white, new Vector2(-14f, 0f), new Vector2(150f, 48f), TextAlignmentOptions.Center);

            closeButton = closeGo.GetComponent<GazeButton>();
            closeButton.Configure(uiConfig, closeBg, closeRingImg, closeLabel);
            closeButton.SetBehaviorOptions(allowWhileModalOpen: true, repeatWhileHeld: false);

            return popup;
        }

        /// <summary>8. Cửa ra vào lớp học (dùng cho góc trên bên phải và góc dưới bên phải).</summary>
        private static void BuildClassroomDoorPrefab(ClassroomMaterials mats)
        {
            var root = new GameObject("ClassroomDoor");

            CreatePart("DoorFrame", PrimitiveType.Cube, root.transform,
                Vector3.zero, new Vector3(0.10f, 2.30f, 1.16f), mats.WindowFrameWood);
            CreatePart("DoorLeaf", PrimitiveType.Cube, root.transform,
                new Vector3(-0.028f, -0.10f, 0f), new Vector3(0.06f, 2.02f, 1.00f), mats.DoorWood);
            CreatePart("DoorWindowPane", PrimitiveType.Cube, root.transform,
                new Vector3(-0.052f, 0.44f, 0f), new Vector3(0.028f, 0.56f, 0.60f), mats.WindowGlassCorridor);
            CreatePart("DoorTransomGlass", PrimitiveType.Cube, root.transform,
                new Vector3(-0.048f, 0.99f, 0f), new Vector3(0.028f, 0.24f, 0.96f), mats.WindowGlassCorridor);
            CreatePart("DoorHandle", PrimitiveType.Cube, root.transform,
                new Vector3(-0.083f, -0.08f, -0.36f), new Vector3(0.05f, 0.04f, 0.14f), mats.AluminumFrame);

            SavePrefabAndDestroy(root, ClassroomDoorPrefabPath);
        }

        /// <summary>9. Bảng đen nhỏ cuối lớp hiển thị lịch phân công trực nhật.</summary>
        private static void BuildBackDutyBoardPrefab(ClassroomMaterials mats)
        {
            var root = new GameObject("BackDutyBoard");

            // Mặt bảng đen lì (1.85m x 1.15m) + khung nhôm 4 cạnh
            CreatePart("DutyBoardSurface", PrimitiveType.Cube, root.transform,
                Vector3.zero, new Vector3(1.85f, 1.15f, 0.035f), mats.BackDutyBoardMat);
            CreatePart("FrameTop", PrimitiveType.Cube, root.transform,
                new Vector3(0f, 0.59f, -0.008f), new Vector3(1.91f, 0.04f, 0.052f), mats.AluminumFrame);
            CreatePart("FrameBottom", PrimitiveType.Cube, root.transform,
                new Vector3(0f, -0.59f, -0.008f), new Vector3(1.91f, 0.04f, 0.052f), mats.AluminumFrame);
            CreatePart("FrameLeft", PrimitiveType.Cube, root.transform,
                new Vector3(-0.94f, 0f, -0.008f), new Vector3(0.04f, 1.21f, 0.052f), mats.AluminumFrame);
            CreatePart("FrameRight", PrimitiveType.Cube, root.transform,
                new Vector3(0.94f, 0f, -0.008f), new Vector3(0.04f, 1.21f, 0.052f), mats.AluminumFrame);

            // Máng phấn nhỏ và 1 viên phấn trắng
            CreatePart("DutyChalkTray", PrimitiveType.Cube, root.transform,
                new Vector3(0f, -0.605f, -0.055f), new Vector3(1.40f, 0.025f, 0.08f), mats.AluminumFrame);
            CreatePart("DutyChalkStick", PrimitiveType.Cylinder, root.transform,
                new Vector3(-0.22f, -0.585f, -0.055f), new Vector3(0.016f, 0.042f, 0.016f), mats.ChalkWhite,
                Quaternion.Euler(0f, 0f, 90f));

            var canvas = CreateWorldCanvas("DutyBoardCanvas", root.transform, new Vector2(920f, 560f), 0.0019f);
            canvas.transform.localPosition = new Vector3(0f, 0f, -0.022f);

            CreateText(
                "DutyTitle",
                canvas.transform,
                "BẢNG PHÂN CÔNG TRỰC NHẬT",
                36f,
                FontStyles.Bold,
                new Color(1.00f, 0.89f, 0.42f, 1.00f),
                new Vector2(0f, 218f),
                new Vector2(840f, 58f),
                TextAlignmentOptions.Center);

            CreateSolidBar("DutyDivider", canvas.transform, new Vector2(0f, 178f), new Vector2(760f, 4f),
                new Color(1.00f, 0.89f, 0.42f, 0.85f));

            const string dutySchedule =
                "Thứ 2:  Tổ 1 — Quét lớp, lau bảng\n" +
                "Thứ 3:  Tổ 2 — Kê bàn ghế, đổ rác\n" +
                "Thứ 4:  Tổ 3 — Quét lớp, lau bảng\n" +
                "Thứ 5:  Tổ 4 — Lau cửa sổ, tưới cây\n" +
                "Thứ 6:  Tổ 1 & 2 — Tổng vệ sinh lớp\n" +
                "Thứ 7:  Tổ 3 & 4 — Sắp xếp cuối tuần";

            CreateText(
                "DutyScheduleText",
                canvas.transform,
                dutySchedule,
                28f,
                FontStyles.Normal,
                new Color(0.95f, 0.96f, 0.94f, 1.00f),
                new Vector2(0f, -8f),
                new Vector2(800f, 320f),
                TextAlignmentOptions.Left);

            CreateText(
                "DutyFooter",
                canvas.transform,
                "Giữ gìn lớp học xanh - sạch - đẹp!",
                22f,
                FontStyles.Italic,
                new Color(0.76f, 0.92f, 0.88f, 1.00f),
                new Vector2(0f, -224f),
                new Vector2(760f, 44f),
                TextAlignmentOptions.Center);

            SavePrefabAndDestroy(root, BackDutyBoardPrefabPath);
        }

        /// <summary>9b. Đồng hồ treo tường 3D chạy theo giờ thực Việt Nam (UTC+7), đặt chính giữa trên bảng trực nhật cuối lớp.</summary>
        private static void BuildWallClockPrefab(ClassroomMaterials mats)
        {
            var root = new GameObject("ClassroomWallClock");

            // Vành đồng hồ tròn hướng mặt về local -Z (lật 180° quanh Y khi đặt lên tường sau để hướng vào lớp)
            CreatePart("ClockRim", PrimitiveType.Cylinder, root.transform,
                Vector3.zero, new Vector3(0.68f, 0.024f, 0.68f), mats.ClockFrameDark,
                Quaternion.Euler(90f, 0f, 0f));
            CreatePart("ClockInnerRing", PrimitiveType.Cylinder, root.transform,
                Vector3.zero, new Vector3(0.63f, 0.025f, 0.63f), mats.AluminumFrame,
                Quaternion.Euler(90f, 0f, 0f));
            CreatePart("ClockDial", PrimitiveType.Cylinder, root.transform,
                Vector3.zero, new Vector3(0.605f, 0.026f, 0.605f), mats.ClockDialWhite,
                Quaternion.Euler(90f, 0f, 0f));

            var faceCanvas = CreateWorldCanvas("ClockFaceCanvas", root.transform, new Vector2(600f, 600f), 0.001f);
            faceCanvas.transform.localPosition = new Vector3(0f, 0f, -0.0285f);

            var hourTickColor = new Color(0.094f, 0.118f, 0.149f, 1f);   // #181E26
            var minuteTickColor = new Color(0.361f, 0.396f, 0.439f, 1f); // #5C6570
            for (var i = 0; i < 60; i++)
            {
                var isHour = i % 5 == 0;
                var rad = (90f - i * 6f) * Mathf.Deg2Rad;
                var tickGo = new GameObject("Tick_" + i, typeof(RectTransform), typeof(UnityEngine.UI.Image));
                tickGo.transform.SetParent(faceCanvas.transform, false);
                var tickRect = tickGo.GetComponent<RectTransform>();
                tickRect.anchoredPosition = new Vector2(Mathf.Cos(rad) * 274f, Mathf.Sin(rad) * 274f);
                tickRect.sizeDelta = isHour ? new Vector2(6f, 20f) : new Vector2(2.5f, 10f);
                tickRect.localRotation = Quaternion.Euler(0f, 0f, -i * 6f);
                var tickImg = tickGo.GetComponent<UnityEngine.UI.Image>();
                tickImg.color = isHour ? hourTickColor : minuteTickColor;
                tickImg.raycastTarget = false;
            }

            var numeralColor = new Color(0.086f, 0.106f, 0.133f, 1f); // #161B22
            for (var h = 1; h <= 12; h++)
            {
                var rad = (90f - h * 30f) * Mathf.Deg2Rad;
                CreateText(
                    "Hour_" + h,
                    faceCanvas.transform,
                    h.ToString(),
                    48f,
                    FontStyles.Bold,
                    numeralColor,
                    new Vector2(Mathf.Cos(rad) * 218f, Mathf.Sin(rad) * 218f),
                    new Vector2(90f, 64f),
                    TextAlignmentOptions.Center);
            }

            CreateText(
                "TimezoneLabel",
                faceCanvas.transform,
                "VN (UTC+7)",
                20f,
                FontStyles.Bold,
                new Color(0.290f, 0.333f, 0.392f, 1f), // #4A5564
                new Vector2(0f, 92f),
                new Vector2(220f, 34f),
                TextAlignmentOptions.Center);

            CreateSolidBar("DigitalBacking", faceCanvas.transform,
                new Vector2(0f, -104f), new Vector2(164f, 44f), new Color(0.87f, 0.90f, 0.87f, 1f));
            var digitalText = CreateText(
                "DigitalTimeText",
                faceCanvas.transform,
                "00:00:00",
                28f,
                FontStyles.Bold,
                new Color(0.078f, 0.125f, 0.094f, 1f), // #142018
                new Vector2(0f, -104f),
                new Vector2(160f, 40f),
                TextAlignmentOptions.Center);

            // 3 kim đồng hồ 3D xếp lớp trước mặt số (giờ → phút → giây đỏ → chốt tâm)
            var hourPivot = CreateGroup("HourHandPivot", root.transform);
            hourPivot.transform.localPosition = new Vector3(0f, 0f, -0.032f);
            CreatePart("HourHandBar", PrimitiveType.Cube, hourPivot.transform,
                new Vector3(0f, 0.068f, 0f), new Vector3(0.018f, 0.175f, 0.004f), mats.ClockHandDark);

            var minutePivot = CreateGroup("MinuteHandPivot", root.transform);
            minutePivot.transform.localPosition = new Vector3(0f, 0f, -0.037f);
            CreatePart("MinuteHandBar", PrimitiveType.Cube, minutePivot.transform,
                new Vector3(0f, 0.095f, 0f), new Vector3(0.012f, 0.245f, 0.004f), mats.ClockHandDark);

            var secondPivot = CreateGroup("SecondHandPivot", root.transform);
            secondPivot.transform.localPosition = new Vector3(0f, 0f, -0.042f);
            CreatePart("SecondHandBar", PrimitiveType.Cube, secondPivot.transform,
                new Vector3(0f, 0.095f, 0f), new Vector3(0.005f, 0.275f, 0.003f), mats.ClockSecondRed);

            CreatePart("CenterPin", PrimitiveType.Cylinder, root.transform,
                new Vector3(0f, 0f, -0.044f), new Vector3(0.028f, 0.005f, 0.028f), mats.ClockSecondRed,
                Quaternion.Euler(90f, 0f, 0f));

            var clock = root.AddComponent<ClassroomWallClock>();
            clock.Configure(hourPivot.transform, minutePivot.transform, secondPivot.transform, digitalText, smoothSeconds: false);
            clock.ApplyTime(ClassroomWallClock.GetVietnamTime(System.DateTime.UtcNow));

            SavePrefabAndDestroy(root, WallClockPrefabPath);
        }

        /// <summary>10. Tủ sắt đựng đồ 2 cánh đặt góc dưới bên trái phòng học (y = 0 local là mặt sàn).</summary>
        private static void BuildMetalCabinetPrefab(ClassroomMaterials mats)
        {
            var root = new GameObject("MetalStorageCabinet");

            CreatePart("CabinetPlinth", PrimitiveType.Cube, root.transform,
                new Vector3(0f, 0.04f, 0f), new Vector3(0.96f, 0.08f, 0.44f), mats.MetalCabinetDark);
            CreatePart("CabinetBody", PrimitiveType.Cube, root.transform,
                new Vector3(0f, 0.94f, 0f), new Vector3(1.00f, 1.76f, 0.46f), mats.MetalCabinetGray);
            CreatePart("LeftDoor", PrimitiveType.Cube, root.transform,
                new Vector3(-0.245f, 0.95f, -0.235f), new Vector3(0.47f, 1.66f, 0.02f), mats.MetalCabinetDoor);
            CreatePart("RightDoor", PrimitiveType.Cube, root.transform,
                new Vector3(0.245f, 0.95f, -0.235f), new Vector3(0.47f, 1.66f, 0.02f), mats.MetalCabinetDoor);
            CreatePart("CenterSeam", PrimitiveType.Cube, root.transform,
                new Vector3(0f, 0.95f, -0.242f), new Vector3(0.012f, 1.66f, 0.01f), mats.MetalCabinetDark);

            // 2 tay nắm nhôm và ổ khóa nhỏ
            CreatePart("HandleLeft", PrimitiveType.Cube, root.transform,
                new Vector3(-0.055f, 0.96f, -0.256f), new Vector3(0.022f, 0.14f, 0.03f), mats.AluminumFrame);
            CreatePart("HandleRight", PrimitiveType.Cube, root.transform,
                new Vector3(0.055f, 0.96f, -0.256f), new Vector3(0.022f, 0.14f, 0.03f), mats.AluminumFrame);
            CreatePart("LockPlate", PrimitiveType.Cube, root.transform,
                new Vector3(0.055f, 1.09f, -0.248f), new Vector3(0.036f, 0.036f, 0.014f), mats.MetalCabinetDark);

            // 3 khe thông gió mảnh ở phần trên mỗi cánh cửa
            var ventHeights = new[] { 1.58f, 1.53f, 1.48f };
            for (var i = 0; i < ventHeights.Length; i++)
            {
                var vy = ventHeights[i];
                CreatePart("LeftVent_" + (i + 1), PrimitiveType.Cube, root.transform,
                    new Vector3(-0.245f, vy, -0.247f), new Vector3(0.26f, 0.016f, 0.008f), mats.MetalCabinetDark);
                CreatePart("RightVent_" + (i + 1), PrimitiveType.Cube, root.transform,
                    new Vector3(0.245f, vy, -0.247f), new Vector3(0.26f, 0.016f, 0.008f), mats.MetalCabinetDark);
            }

            SavePrefabAndDestroy(root, MetalCabinetPrefabPath);
        }

        /// <summary>11. Thùng rác nhỏ đặt góc dưới bên phải phòng học (y = 0 local là mặt sàn).</summary>
        private static void BuildTrashBinPrefab(ClassroomMaterials mats)
        {
            var root = new GameObject("ClassroomTrashBin");

            CreatePart("BinBase", PrimitiveType.Cylinder, root.transform,
                new Vector3(0f, 0.02f, 0f), new Vector3(0.30f, 0.02f, 0.30f), mats.TrashBinDark);
            CreatePart("BinBody", PrimitiveType.Cylinder, root.transform,
                new Vector3(0f, 0.24f, 0f), new Vector3(0.34f, 0.22f, 0.34f), mats.TrashBinTeal);
            CreatePart("BinRim", PrimitiveType.Cylinder, root.transform,
                new Vector3(0f, 0.455f, 0f), new Vector3(0.37f, 0.022f, 0.37f), mats.TrashBinDark);
            CreatePart("BinInnerDark", PrimitiveType.Cylinder, root.transform,
                new Vector3(0f, 0.468f, 0f), new Vector3(0.31f, 0.008f, 0.31f), mats.MetalCabinetDark);
            CreatePart("BinPedal", PrimitiveType.Cube, root.transform,
                new Vector3(0f, 0.045f, -0.175f), new Vector3(0.11f, 0.025f, 0.06f), mats.AluminumFrame);

            SavePrefabAndDestroy(root, TrashBinPrefabPath);
        }

        /// <summary>12. Bộ bàn ghế học sinh đôi chuẩn lớp học Việt Nam (y = 0 local là mặt sàn, mặt hướng về +Z).</summary>
        private static void BuildStudentDeskSetPrefab(ClassroomMaterials mats)
        {
            var root = new GameObject("StudentDeskSet");

            // Bàn học sinh đôi (z = +0.26f, rộng 1.32m, sâu 0.52m, cao 0.72m)
            CreatePart("DeskTop", PrimitiveType.Cube, root.transform,
                new Vector3(0f, 0.72f, 0.26f), new Vector3(1.32f, 0.035f, 0.52f), mats.DeskWood);
            CreatePart("DeskModesty", PrimitiveType.Cube, root.transform,
                new Vector3(0f, 0.56f, 0.48f), new Vector3(1.24f, 0.24f, 0.025f), mats.DeskWood);
            CreatePart("DeskShelf", PrimitiveType.Cube, root.transform,
                new Vector3(0f, 0.56f, 0.28f), new Vector3(1.22f, 0.02f, 0.36f), mats.DeskWood);

            var deskLegCoords = new[]
            {
                new Vector3(-0.58f, 0.355f, 0.06f),
                new Vector3(0.58f, 0.355f, 0.06f),
                new Vector3(-0.58f, 0.355f, 0.46f),
                new Vector3(0.58f, 0.355f, 0.46f)
            };
            for (var i = 0; i < deskLegCoords.Length; i++)
            {
                CreatePart("DeskLeg_" + (i + 1), PrimitiveType.Cube, root.transform,
                    deskLegCoords[i], new Vector3(0.035f, 0.71f, 0.035f), mats.StudentDeskSteel);
            }

            CreatePart("DeskCrossbarLeft", PrimitiveType.Cube, root.transform,
                new Vector3(-0.58f, 0.14f, 0.26f), new Vector3(0.028f, 0.028f, 0.42f), mats.StudentDeskSteel);
            CreatePart("DeskCrossbarRight", PrimitiveType.Cube, root.transform,
                new Vector3(0.58f, 0.14f, 0.26f), new Vector3(0.028f, 0.028f, 0.42f), mats.StudentDeskSteel);

            // 2 quyển vở nhỏ đặt tự nhiên trên mặt bàn
            CreatePart("NotebookLeft", PrimitiveType.Cube, root.transform,
                new Vector3(-0.34f, 0.748f, 0.26f), new Vector3(0.19f, 0.016f, 0.26f), mats.TrashBinTeal,
                Quaternion.Euler(0f, 7f, 0f));
            CreatePart("NotebookRight", PrimitiveType.Cube, root.transform,
                new Vector3(0.30f, 0.748f, 0.24f), new Vector3(0.19f, 0.016f, 0.26f), mats.ChalkWhite,
                Quaternion.Euler(0f, -9f, 0f));

            // Ghế dài có tựa lưng (z = -0.34f, rộng 1.28m)
            CreatePart("BenchSeat", PrimitiveType.Cube, root.transform,
                new Vector3(0f, 0.43f, -0.34f), new Vector3(1.28f, 0.03f, 0.28f), mats.DeskWood);
            CreatePart("BenchBackrest", PrimitiveType.Cube, root.transform,
                new Vector3(0f, 0.72f, -0.47f), new Vector3(1.28f, 0.18f, 0.025f), mats.DeskWood);

            var benchLegCoords = new[]
            {
                new Vector3(-0.56f, 0.215f, -0.24f),
                new Vector3(0.56f, 0.215f, -0.24f),
                new Vector3(-0.56f, 0.39f, -0.46f),
                new Vector3(0.56f, 0.39f, -0.46f)
            };
            var benchLegHeights = new[] { 0.43f, 0.43f, 0.78f, 0.78f };
            for (var i = 0; i < benchLegCoords.Length; i++)
            {
                CreatePart("BenchLeg_" + (i + 1), PrimitiveType.Cube, root.transform,
                    benchLegCoords[i], new Vector3(0.032f, benchLegHeights[i], 0.032f), mats.StudentDeskSteel);
            }

            SavePrefabAndDestroy(root, StudentDeskSetPrefabPath);
        }

        private static ClassroomMaterials CreateMaterials()
        {
            var floorTex = LoadClassroomTexture(FloorTileTexturePath, TextureWrapMode.Repeat)
                           ?? CreateClassroomTileTexture(FloorTileTexturePath);
            var deskWoodTex = LoadClassroomTexture(DeskWoodTexturePath, TextureWrapMode.Repeat);
            var windowDaylightTex = LoadClassroomTexture(WindowDaylightTexturePath, TextureWrapMode.Clamp);
            var curtainFabricTex = LoadClassroomTexture(CurtainFabricTexturePath, TextureWrapMode.Repeat);
            var wallPlasterTex = LoadClassroomTexture(WallPlasterTexturePath, TextureWrapMode.Repeat);
            var windowFramePaintTex = LoadClassroomTexture(WindowFramePaintTexturePath, TextureWrapMode.Repeat);
            var platformStoneTex = LoadClassroomTexture(PlatformStoneTexturePath, TextureWrapMode.Repeat);
            var blackboardTex = CreateBlackboardTexture(MaterialFolder + "/BlackboardSurface.png");
            var backDutyBoardTex = CreateBackDutyBoardTexture(BackDutyBoardTexturePath);
            var bookCoverTex = LoadBookCoverTexture(BookCoverTexturePath);

            return new ClassroomMaterials
            {
                Floor = CreateUrpMaterial(MaterialFolder + "/ClassroomFloor.mat", new Color(0.98f, 0.98f, 0.97f), 0.32f, 0.02f, floorTex, new Vector2(10f, 12f)),
                MintWall = CreateUrpMaterial(MaterialFolder + "/ClassroomMintWall.mat", new Color(0.80f, 0.93f, 0.88f), 0.08f, 0f, wallPlasterTex, new Vector2(4f, 2f)),
                MintLowerWall = CreateUrpMaterial(MaterialFolder + "/ClassroomMintLower.mat", new Color(0.72f, 0.87f, 0.82f), 0.15f, 0f, wallPlasterTex, new Vector2(5f, 1f)),
                CeilingWhite = CreateUrpMaterial(MaterialFolder + "/ClassroomCeiling.mat", new Color(0.99f, 0.99f, 0.98f), 0.06f, 0f, wallPlasterTex, new Vector2(4f, 5f)),
                BlackboardMat = CreateUrpMaterial(MaterialFolder + "/Blackboard.mat", Color.white, 0.08f, 0f, blackboardTex),
                AluminumFrame = CreateUrpMaterial(MaterialFolder + "/AluminumFrame.mat", new Color(0.80f, 0.83f, 0.86f), 0.55f, 0.45f),
                BannerRed = CreateUrpMaterial(MaterialFolder + "/BannerRed.mat", new Color(0.76f, 0.14f, 0.16f), 0.15f),
                BannerGold = CreateUrpMaterial(MaterialFolder + "/BannerGold.mat", new Color(0.96f, 0.82f, 0.24f), 0.35f, 0.15f),
                ChalkWhite = CreateUrpMaterial(MaterialFolder + "/ChalkWhite.mat", new Color(0.96f, 0.96f, 0.94f), 0.05f),
                EraserWood = CreateUrpMaterial(MaterialFolder + "/EraserWood.mat", new Color(0.95f, 0.90f, 0.84f), 0.20f, 0f, deskWoodTex, Vector2.one),
                SwitchPanelBody = CreateUrpMaterial(MaterialFolder + "/ClassroomSwitchPanelBody.mat", new Color(0.93f, 0.94f, 0.93f), 0.25f),
                SwitchRocker = CreateUrpMaterial(MaterialFolder + "/ClassroomSwitchRocker.mat", new Color(0.98f, 0.98f, 0.97f), 0.35f),
                WindowFrameWood = CreateUrpMaterial(MaterialFolder + "/WindowFrameWood.mat", new Color(0.98f, 0.97f, 0.93f), 0.24f, 0f, windowFramePaintTex, new Vector2(2f, 2f)),
                WindowGlassDaylight = CreateUnlitUrpMaterial(MaterialFolder + "/WindowGlassDaylight.mat", new Color(0.96f, 0.98f, 0.96f), windowDaylightTex, Vector2.one),
                WindowGlassCorridor = CreateUnlitUrpMaterial(MaterialFolder + "/WindowGlassCorridor.mat", new Color(0.88f, 0.92f, 0.93f)),
                WindowBarsWhite = CreateUrpMaterial(MaterialFolder + "/WindowBarsWhite.mat", new Color(0.86f, 0.89f, 0.90f), 0.40f, 0.25f),
                CurtainRedPink = CreateUrpMaterial(MaterialFolder + "/CurtainRedPink.mat", new Color(0.96f, 0.98f, 0.96f), 0.06f, 0f, curtainFabricTex, new Vector2(2f, 1f)),
                DeskWood = CreateUrpMaterial(MaterialFolder + "/StudentDeskWood.mat", new Color(1.00f, 0.98f, 0.95f), 0.30f, 0f, deskWoodTex, Vector2.one),
                FanTeal = CreateUrpMaterial(MaterialFolder + "/CeilingFanTeal.mat", new Color(0.36f, 0.68f, 0.61f), 0.42f, 0.15f),
                LightTubeGlow = CreateEmissiveUrpMaterial(MaterialFolder + "/FluorescentTubeGlow.mat", Color.white, Color.white * 1.65f),
                LightHousingWhite = CreateUrpMaterial(MaterialFolder + "/LightHousingWhite.mat", new Color(0.90f, 0.92f, 0.93f), 0.35f),
                PedestalStone = CreateUrpMaterial(MaterialFolder + "/PedestalStone.mat", new Color(0.96f, 0.96f, 0.95f), 0.30f, 0f, platformStoneTex, new Vector2(5f, 1.5f)),
                PedestalAccent = CreateEmissiveUrpMaterial(MaterialFolder + "/PedestalAccent.mat", new Color(0.28f, 0.30f, 0.32f), Color.black, 0.26f, 0.18f),
                DoorWood = CreateUrpMaterial(MaterialFolder + "/ClassroomDoorWood.mat", new Color(0.96f, 0.93f, 0.88f), 0.28f, 0f, deskWoodTex, new Vector2(1f, 2f)),
                BackDutyBoardMat = CreateUrpMaterial(MaterialFolder + "/BackDutyBoard.mat", Color.white, 0.08f, 0f, backDutyBoardTex, Vector2.one),
                MetalCabinetGray = CreateUrpMaterial(MaterialFolder + "/MetalCabinetGray.mat", new Color(0.72f, 0.76f, 0.79f), 0.42f, 0.35f),
                MetalCabinetDoor = CreateUrpMaterial(MaterialFolder + "/MetalCabinetDoor.mat", new Color(0.78f, 0.81f, 0.84f), 0.45f, 0.35f),
                MetalCabinetDark = CreateUrpMaterial(MaterialFolder + "/MetalCabinetDark.mat", new Color(0.28f, 0.31f, 0.34f), 0.25f, 0.25f),
                TrashBinTeal = CreateUrpMaterial(MaterialFolder + "/TrashBinTeal.mat", new Color(0.18f, 0.52f, 0.54f), 0.38f, 0.05f),
                TrashBinDark = CreateUrpMaterial(MaterialFolder + "/TrashBinDark.mat", new Color(0.14f, 0.36f, 0.39f), 0.30f, 0.05f),
                StudentDeskSteel = CreateUrpMaterial(MaterialFolder + "/StudentDeskSteel.mat", new Color(0.42f, 0.48f, 0.50f), 0.45f, 0.55f),
                BookPaperCream = CreateUrpMaterial(MaterialFolder + "/BookPaperCream.mat", new Color(0.98f, 0.98f, 0.99f), 0.08f),
                BookCoverWhite = CreateUrpMaterial(MaterialFolder + "/BookCoverWhite.mat", new Color(0.95f, 0.96f, 0.98f), 0.14f),
                BookTrimNavy = CreateUrpMaterial(MaterialFolder + "/BookTrimNavy.mat", new Color(0.08f, 0.14f, 0.40f), 0.22f),
                BookCoverTop = CreateUrpMaterial(MaterialFolder + "/AttendanceBookCover.mat", Color.white, 0.10f, 0f, bookCoverTex),
                ClockFrameDark = CreateUrpMaterial(MaterialFolder + "/ClockFrameDark.mat", new Color(0.18f, 0.17f, 0.16f), 0.38f, 0.25f),
                ClockDialWhite = CreateUrpMaterial(MaterialFolder + "/ClockDialWhite.mat", new Color(0.97f, 0.97f, 0.95f), 0.10f),
                ClockHandDark = CreateUrpMaterial(MaterialFolder + "/ClockHandDark.mat", new Color(0.10f, 0.11f, 0.13f), 0.20f),
                ClockSecondRed = CreateUrpMaterial(MaterialFolder + "/ClockSecondRed.mat", new Color(0.80f, 0.13f, 0.15f), 0.25f)
            };
        }

        private static Texture2D LoadClassroomTexture(string assetPath, TextureWrapMode wrapMode)
        {
            if (!System.IO.File.Exists(assetPath))
            {
                return null;
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.mipmapEnabled = true;
                importer.wrapMode = wrapMode;
                importer.anisoLevel = 4;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static Texture2D LoadBookCoverTexture(string assetPath)
        {
            if (!System.IO.File.Exists(assetPath))
            {
                return null;
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.anisoLevel = 4;
                importer.sRGBTexture = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        /// <summary>
        /// Sinh texture mặt bảng đen phấn lì (1024x320, khớp tỉ lệ bảng 5.60x1.80) kèm bụi phấn nhẹ.
        /// Giữ hình vẽ phấn gọn trong 68% bên trái (x <= 695px) để vùng phải (x >= 700px) hoàn toàn thoáng
        /// cho mục Sĩ số / Vắng (góc trên phải) và Thành viên nhóm (góc dưới phải).
        /// </summary>
        private static Texture2D CreateBlackboardTexture(string assetPath)
        {
            const int width = 1024;
            const int height = 320;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

            var bgDark = new Color(0.102f, 0.114f, 0.125f, 1f); // #1A1D20
            var chalk = new Color(0.88f, 0.90f, 0.89f, 1f);

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    // Bụi phấn mờ nhẹ tạo cảm giác bảng đen thật
                    var haze = (Mathf.Sin(x * 0.032f + y * 0.018f) * 0.5f + 0.5f)
                             * (Mathf.Sin(x * 0.015f - y * 0.039f) * 0.5f + 0.5f);
                    var centerFade = 1f - Mathf.Clamp01(new Vector2((x - width * 0.42f) / (width * 0.52f), (y - height * 0.5f) / (height * 0.6f)).magnitude);
                    var dust = haze * centerFade * 0.045f;
                    tex.SetPixel(x, y, new Color(bgDark.r + dust, bgDark.g + dust, bgDark.b + dust, 1f));
                }
            }

            // Vùng trái (x = 52..236): Hệ trục tọa độ Oxy + đường parabol y = x^2
            const int ox = 142;
            const int oy = 118;
            DrawChalkLine(tex, ox - 88, oy, ox + 94, oy, chalk, 0.85f, 1); // Ox
            DrawChalkLine(tex, ox, oy - 68, ox, oy + 128, chalk, 0.85f, 1); // Oy
            DrawChalkLine(tex, ox + 88, oy + 6, ox + 95, oy, chalk, 0.85f, 1);
            DrawChalkLine(tex, ox + 88, oy - 6, ox + 95, oy, chalk, 0.85f, 1);
            DrawChalkLine(tex, ox - 6, oy + 121, ox, oy + 129, chalk, 0.85f, 1);
            DrawChalkLine(tex, ox + 6, oy + 121, ox, oy + 129, chalk, 0.85f, 1);

            var prevX = -1;
            var prevY = -1;
            for (var i = -52; i <= 52; i += 2)
            {
                var px = ox + i;
                var norm = i / 35f;
                var py = oy + Mathf.RoundToInt(norm * norm * 50f);
                if (prevX >= 0 && py >= 16 && py < height - 16)
                {
                    DrawChalkLine(tex, prevX, prevY, px, py, chalk, 0.90f, 1);
                }

                prevX = px;
                prevY = py;
            }

            for (var tick = -2; tick <= 2; tick++)
            {
                if (tick == 0) continue;
                var tx = ox + tick * 30;
                DrawChalkLine(tex, tx, oy - 4, tx, oy + 4, chalk, 0.7f, 0);
            }

            // Vùng giữa (x = 278..466): Các dòng công thức toán & kết quả đóng khung
            DrawChalkLine(tex, 282, 252, 452, 252, chalk, 0.74f, 1);
            DrawChalkLine(tex, 282, 212, 416, 212, chalk, 0.64f, 1);
            DrawChalkLine(tex, 282, 176, 462, 176, chalk, 0.70f, 1);
            DrawChalkLine(tex, 282, 140, 392, 140, chalk, 0.60f, 1);
            DrawChalkLine(tex, 282, 92, 434, 92, chalk, 0.66f, 1);
            DrawChalkLine(tex, 278, 108, 438, 108, chalk, 0.55f, 0);
            DrawChalkLine(tex, 278, 76, 438, 76, chalk, 0.55f, 0);
            DrawChalkLine(tex, 278, 76, 278, 108, chalk, 0.55f, 0);
            DrawChalkLine(tex, 438, 76, 438, 108, chalk, 0.55f, 0);

            // Vách phân chia phấn mảnh ngắn giữa vùng công thức và vùng phác thảo elip
            for (var y = 40; y < height - 38; y += 16)
            {
                DrawChalkLine(tex, 498, y, 498, Mathf.Min(y + 7, height - 38), chalk, 0.25f, 0);
            }

            // Vùng giữa-phải (x = 532..690): Phác thảo mặt cắt elip + 2 dòng chú thích ngắn
            const int ex = 610;
            const int ey = 166;
            DrawChalkLine(tex, ex - 76, ey, ex + 76, ey, chalk, 0.62f, 0);
            DrawChalkLine(tex, ex, ey - 68, ex, ey + 68, chalk, 0.62f, 0);
            var prevEx = -1;
            var prevEy = -1;
            for (var deg = 0; deg <= 360; deg += 6)
            {
                var rad = deg * Mathf.Deg2Rad;
                var px = ex + Mathf.RoundToInt(Mathf.Cos(rad) * 60f);
                var py = ey + Mathf.RoundToInt(Mathf.Sin(rad) * 48f);
                if (prevEx >= 0)
                {
                    DrawChalkLine(tex, prevEx, prevEy, px, py, chalk, 0.88f, 1);
                }

                prevEx = px;
                prevEy = py;
            }

            DrawChalkLine(tex, ex - 70, ey + 18, ex + 70, ey - 18, chalk, 0.48f, 0);
            DrawChalkLine(tex, 540, 66, 678, 66, chalk, 0.64f, 1);
            DrawChalkLine(tex, 558, 44, 662, 44, chalk, 0.56f, 1);

            // Lật ngang trục X vì mặt -Z của Cube trong Unity có UV U chạy từ phải sang trái:
            // đảm bảo toàn bộ hình vẽ phấn nằm hẳn ở 68% bên trái, để trống 32% bên phải cho Sĩ số & MSSV.
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width / 2; x++)
                {
                    var mirrorX = width - 1 - x;
                    var leftPx = tex.GetPixel(x, y);
                    var rightPx = tex.GetPixel(mirrorX, y);
                    tex.SetPixel(x, y, rightPx);
                    tex.SetPixel(mirrorX, y, leftPx);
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
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.anisoLevel = 4;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        /// <summary>
        /// Sinh texture nền bảng trực nhật cuối lớp (512x320) kèm lớp bụi phấn xóa mờ nhẹ,
        /// không vẽ hình để giữ độ tương phản cao cho chữ lịch trực nhật.
        /// </summary>
        private static Texture2D CreateBackDutyBoardTexture(string assetPath)
        {
            const int width = 512;
            const int height = 320;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var bgDark = new Color(0.102f, 0.114f, 0.125f, 1f); // #1A1D20

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var haze = (Mathf.Sin(x * 0.036f + y * 0.022f) * 0.5f + 0.5f)
                             * (Mathf.Sin(x * 0.019f - y * 0.041f) * 0.5f + 0.5f);
                    var swipe = Mathf.Sin(x * 0.014f + Mathf.Sin(y * 0.055f) * 0.8f) * 0.5f + 0.5f;
                    var centerFade = 1f - Mathf.Clamp01(new Vector2(
                        (x - width * 0.5f) / (width * 0.55f),
                        (y - height * 0.5f) / (height * 0.62f)).magnitude);
                    var dust = (haze * 0.65f + swipe * 0.35f) * centerFade * 0.038f;
                    tex.SetPixel(x, y, new Color(bgDark.r + dust, bgDark.g + dust, bgDark.b + dust, 1f));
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
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.anisoLevel = 4;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static void DrawChalkLine(Texture2D tex, int x0, int y0, int x1, int y1, Color chalkColor, float strength, int radius)
        {
            var dx = x1 - x0;
            var dy = y1 - y0;
            var steps = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
            if (steps == 0)
            {
                BlendPixel(tex, x0, y0, chalkColor, strength);
                return;
            }

            for (var s = 0; s <= steps; s++)
            {
                var t = (float)s / steps;
                var px = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
                var py = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                for (var oy = -radius; oy <= radius; oy++)
                {
                    for (var ox = -radius; ox <= radius; ox++)
                    {
                        var falloff = radius == 0 ? 1f : Mathf.Clamp01(1f - new Vector2(ox, oy).magnitude / (radius + 0.8f));
                        BlendPixel(tex, px + ox, py + oy, chalkColor, strength * falloff);
                    }
                }
            }
        }

        private static void BlendPixel(Texture2D tex, int x, int y, Color src, float alpha)
        {
            if (x < 0 || x >= tex.width || y < 0 || y >= tex.height)
            {
                return;
            }

            var dst = tex.GetPixel(x, y);
            tex.SetPixel(x, y, Color.Lerp(dst, src, Mathf.Clamp01(alpha)));
        }

        private static Texture2D CreateClassroomTileTexture(string assetPath)
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var tileBase = new Color(0.91f, 0.90f, 0.86f, 1f);
            var tileAlt = new Color(0.88f, 0.87f, 0.83f, 1f);
            var grout = new Color(0.73f, 0.72f, 0.68f, 1f);

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var isGrout = x < 3 || y < 3 || (x >= 127 && x <= 129) || (y >= 127 && y <= 129);
                    if (isGrout)
                    {
                        tex.SetPixel(x, y, grout);
                    }
                    else
                    {
                        var checker = ((x / 128) + (y / 128)) % 2 == 0;
                        tex.SetPixel(x, y, checker ? tileBase : tileAlt);
                    }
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

        private static GameObject CreateGroup(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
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

        private static TMP_Text CreateText(
            string name,
            Transform parent,
            string text,
            float fontSize,
            FontStyles style,
            Color color,
            Vector2 anchoredPos,
            Vector2 size,
            TextAlignmentOptions alignment)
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

        private static void CreateSolidBar(string name, Transform parent, Vector2 anchoredPos, Vector2 size, Color color)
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

        private static void CollectCurtainPivot(
            GameObject windowGo,
            System.Collections.Generic.List<Transform> drapePivots)
        {
            if (windowGo == null)
            {
                return;
            }

            var pivot = windowGo.transform.Find("RedPinkCurtain/CurtainDrapePivot");
            if (pivot != null)
            {
                drapePivots.Add(pivot);
            }
        }

        private static void CollectTubeRenderers(
            GameObject lightGo,
            System.Collections.Generic.List<Renderer> tubeRenderers)
        {
            if (lightGo == null)
            {
                return;
            }

            var left = lightGo.transform.Find("TubeLeft");
            if (left != null)
            {
                var rend = left.GetComponent<Renderer>();
                if (rend != null) tubeRenderers.Add(rend);
            }

            var right = lightGo.transform.Find("TubeRight");
            if (right != null)
            {
                var rend = right.GetComponent<Renderer>();
                if (rend != null) tubeRenderers.Add(rend);
            }
        }

        private static GameObject InstantiatePrefabAt(GameObject prefab, Transform parent, string instanceName, Vector3 localPosition, Quaternion localRotation)
        {
            if (prefab == null)
            {
                return null;
            }

            var instance = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (instance == null)
            {
                return null;
            }

            instance.name = instanceName;
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = localRotation;
            return instance;
        }

        private static void CreatePart(
            string name,
            PrimitiveType type,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Material material,
            Quaternion? localRot = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot ?? Quaternion.identity;
            go.transform.localScale = localScale;

            var renderer = go.GetComponent<Renderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }

            // Gỡ collider trên kiến trúc và nội thất để không cản tia nhìn giữ của VR UI
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }
        }

        private static void SavePrefabAndDestroy(GameObject root, string prefabPath)
        {
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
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
                var scale = tiling ?? Vector2.one;
                mat.mainTexture = mainTex;
                mat.mainTextureScale = scale;
                if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", mainTex);
                    mat.SetTextureScale("_BaseMap", scale);
                }
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateUnlitUrpMaterial(
            string assetPath,
            Color color,
            Texture2D mainTex = null,
            Vector2? tiling = null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            mat.color = color;
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }

            if (mainTex != null)
            {
                var scale = tiling ?? Vector2.one;
                mat.mainTexture = mainTex;
                mat.mainTextureScale = scale;
                if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", mainTex);
                    mat.SetTextureScale("_BaseMap", scale);
                }
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateEmissiveUrpMaterial(
            string assetPath,
            Color baseColor,
            Color emissionColor,
            float smoothness = 0.55f,
            float metallic = 0.05f)
        {
            var mat = CreateUrpMaterial(assetPath, baseColor, smoothness, metallic);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.SetColor("_EmissionColor", emissionColor);
            }

            EditorUtility.SetDirty(mat);
            return mat;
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
