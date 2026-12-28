# Thiết kế phòng học 3D, Material & Lighting — SliceVR

> Người thực hiện: Âu Mạnh Hùng · Cập nhật: 28/12/2026  
> Module phụ trách: `Assets/_Project/UI/` (namespace `SliceVR.UI`, `SliceVR.UI.Editor`)  
> Prefab tổng: `Assets/_Project/UI/Prefabs/LabRoom.prefab` (GUID: `6471f01ed090a3b4e9267f3d2ab30a31`)  
> Script dựng tự động: `Assets/_Project/UI/Editor/ClassroomRoomBuilder.cs` (menu **`SliceVR → 2. Tạo Prefab Phòng Lab Tự Dựng (S3-14)`**)

---

## 1. Tổng quan không gian phòng học

Phòng học được **tự thiết kế 100% trong Unity** theo phong cách lớp học Việt Nam (tường xanh ngọc nhạt, rèm đỏ hồng, quạt trần xanh ngọc, bảng đen phấn lì, khẩu hiệu đỏ viền vàng, bảng *5 điều Bác Hồ dạy*, bảng phân công trực nhật, tủ sắt, thùng rác và bàn ghế học sinh đôi), không dùng model 3D hay texture tải từ bên ngoài.

| Thông số kiến trúc | Giá trị | Ghi chú |
| --- | --- | --- |
| Chiều rộng (`X`) | `10,0 m` | `x ∈ [-5,0 ; +5,0]` |
| Chiều dài (`Z`) | `11,6 m` | `z ∈ [-6,0 ; +5,6]`, tâm `z = -0,20 m` |
| Cao độ sàn | `y = -1,60 m` | Mặt trên `Floor` (`center y = -1,65`, `thick = 0,10`) |
| Cao độ trần | `y = +2,65 m` | Mặt dưới `Ceiling` (`center y = +2,70`, `thick = 0,10`) |
| Bục giảng (`TeacherPlatform`) | `9,2 × 0,16 × 1,60 m` | Mặt bục ở `y = -1,44 m`, `z ∈ [3,95 ; 5,55]` |
| Viền chân tường (`LowerWallTrim*`) | Cao `1,10 m` | Đường phân cách trên ở `y = -0,50 m` |
| Điểm neo mô hình `SurfaceMountPoint` | `(0 ; 0,05 ; 2,55)` | Giữ cố định để tương thích `Main.unity` |

### Sơ đồ mặt bằng phòng học

```text
+---------------- Tường trước (z = +5,60) ----------------+
| [Bàn GV]  [5 Điều] [   Bảng đen 5,6m   ] [Công tắc]     |
|  (trên bục giảng)                                 [Cửa] | (z = +3,85)
|                                                         |
| [CS 1]          [ CenterTable (z=2,55) ]         [CS R1]|
|                                                         |
| [CS 2]              (Người dùng z=0)                    |
|                                                  [CS R2]|
|           [Bàn HS 1]              [Bàn HS 2]            | (z = -2,15)
|                                                         |
| [CS 3]    [Bàn HS 3]              [Bàn HS 4]     [Cửa]  | (z = -3,65/-3,75)
|                                                         |
| [Tủ sắt]         [ Bảng trực nhật ]        [Thùng rác]  |
+----------------- Tường sau (z = -6,00) -----------------+
```

> Toàn bộ kiến trúc, bàn ghế và nội thất tĩnh đều **gỡ bỏ `Collider`** để tia nhìn giữ (gaze raycast) chỉ bắt trúng các nút UI và vật thể tương tác chủ đích.

---

## 2. Danh mục 12 Prefab 3D độc lập

Mỗi đối tượng 3D được tạo thành **1 Prefab riêng** trong `Assets/_Project/UI/Prefabs/Classroom/` rồi lắp ghép dạng nested prefab vào `LabRoom.prefab`:

| # | Prefab | Số lượng | Vị trí đặt trong `LabRoom.prefab` | Chi tiết cấu tạo 3D |
| --- | --- | :---: | --- | --- |
| 1 | `Chalkboard.prefab` | 1 | `(0,55 ; 0,65 ; 5,46)` | Bảng đen mở rộng `5,60 × 1,80 m` chạm đường phân cách tường, khung nhôm, máng phấn, 2 viên phấn + giẻ lau; khẩu hiệu đỏ viền vàng `4,60 m` phía trên; cột phải sạch hiển thị `Sĩ số:` / `Vắng:` (góc trên phải) và **Thành viên nhóm** (góc dưới phải); bảng đỏ *5 điều Bác Hồ dạy* ở `local x = -3,48` kèm `BoxCollider`, vòng load và pop-up 3D thu nhỏ (`NoticeBoard3DPopup`). |
| 2 | `ClassroomSwitchPanel.prefab` | 1 | `(4,15 ; 0,62 ; 5,47)` | Hộp bảng điện `0,98 × 0,88 m` viền nhôm, gồm 2 công tắc nhìn giữ 3D có phím gạt xoay `±16°`, LED trạng thái và vòng load `Radial360`: **ĐÈN TRẦN** (`LightsSwitch`) và **RÈM CỬA** (`CurtainsSwitch`). |
| 3 | `ClassroomWindow.prefab` | 5 | Trái `x=-4,88`, `z={2,4 ; -0,4 ; -3,2}`<br>Phải `x=+4,88`, `z={1,4 ; -1,5}` | Cửa sổ `2,05 × 1,75 m`: kính sáng Unlit, khung gỗ 4 cạnh + đố ngang/dọc, bệ đá, 6 song sắt trắng, thanh treo rèm và nhóm rèm đỏ hồng 5 nếp (`CurtainDrapePivot`) kéo lên/xuống mượt từ thanh treo. |
| 4 | `ClassroomDoor.prefab` | 2 | `FrontRightDoor`: `(4,89 ; -0,45 ; 3,85)`<br>`BackRightDoor`: `(4,89 ; -0,45 ; -3,65)` | Cửa ra vào khung gỗ, cánh sơn xanh ngọc nhạt, ô kính trên cánh + ô thoáng trên đầu (dùng chung kính sáng Unlit), tay nắm nhôm. Cửa sau được dịch lên `z = -3,65` tách rõ khỏi thùng rác góc sau (`~0,96 m`). |
| 5 | `TeacherDesk.prefab` | 1 | `(-3,55 ; -1,44 ; 4,65)` | Bàn giáo viên `1,40 × 0,72 × 0,75 m` trên bục giảng, yếm kín phía trước, hộc tủ 3 ngăn kéo tay nắm nhôm, sổ đầu bài đỏ và ghế giáo viên phía sau. |
| 6 | `ModelTable.prefab` | 1 | `(0 ; 0 ; 2,55)` | Bàn trưng bày mô hình `z = f(x, y)` (`1,50 × 1,00 m`, mặt bàn `y = -0,83 m`), đồng bộ mặt gỗ sáng `DeskWood` + 4 chân & giằng sắt `StudentDeskSteel` với bàn học sinh, giữ dải viền nhấn xanh mảnh `TableAccentTop` ở cạnh dưới. |
| 7 | `CeilingFan.prefab` | 4 | `(±1,75 ; 2,64 ; 1,80)` & `(±1,75 ; 2,64 ; -2,40)` | Quạt trần 3 cánh xanh ngọc gắn `CeilingFanSpinner` quay chậm dịu `28°/s` quanh trục đứng. |
| 8 | `FluorescentLight.prefab` | 6 | `x ∈ {-3,3 ; 0 ; 3,3}`, `z ∈ {1,80 ; -2,40}` | Bộ đèn tuýp đôi (`FixtureHousing` + `TubeLeft` + `TubeRight` bật thật `_EMISSION`), 12 renderer ống tuýp được điều khiển bởi `ClassroomLightingController`. |
| 9 | `BackDutyBoard.prefab` | 1 | `(0 ; 0,52 ; -5,88)`, xoay `y=180°` | Bảng đen nhỏ `1,85 × 1,15 m` giữa tường sau, khung nhôm, máng phấn + 1 viên phấn; hiển thị **BẢNG PHÂN CÔNG TRỰC NHẬT** (Thứ 2 → Thứ 7, Tổ 1–4). |
| 10 | `MetalStorageCabinet.prefab` | 1 | `(-4,18 ; -1,60 ; -5,58)`, xoay `y=180°` | Tủ sắt 2 cánh `1,00 × 1,82 × 0,46 m` góc dưới trái: chân đế, thân tủ, 2 cánh có khe thông gió, tay nắm nhôm và ổ khóa nhỏ. |
| 11 | `ClassroomTrashBin.prefab` | 1 | `(4,42 ; -1,60 ; -5,38)`, xoay `y=155°` | Thùng rác nhỏ `Ø 0,34 × 0,48 m` màu xanh cổ vịt góc dưới phải, có đế, thân, vành, lòng tối và bàn đạp nhôm. |
| 12 | `StudentDeskSet.prefab` | 4 | `(-2,20 ; -1,60 ; -2,15)`, `(1,85 ; -1,60 ; -2,15)`<br>`(-2,20 ; -1,60 ; -3,75)`, `(1,85 ; -1,60 ; -3,75)` | Bộ bàn ghế đôi gỗ sáng + khung sắt (bàn có yếm, ngăn, giằng ngang và 2 quyển vở nhỏ; ghế dài có tựa lưng). Bố trí 2 dãy × 2 hàng ở nửa sau lớp, chừa lối đi giữa `~2,73 m` nhìn thẳng ra bảng trực nhật. |

---

## 3. Thiết lập Material & Texture tự sinh

Thư mục lưu trữ: `Assets/_Project/UI/Materials/Classroom/` (**2 texture PNG** + **30 material `.mat`**).

### 3.1. Texture sinh tự động bằng code C#

| Texture | Kích thước | Wrap / Tiling | Nội dung |
| --- | --- | --- | --- |
| `ClassroomFloorTile.png` | `256 × 256` | `Repeat`, tiling `(12, 14)` | Gạch lát nền phòng học sáng xen kẽ 2 sắc kem nhạt + đường ron xám mảnh. |
| `BlackboardSurface.png` | `1024 × 320` | `Clamp` (tỉ lệ `5,60 : 1,80`) | Nền bảng đen phấn lì `#1A1D20` kèm bụi phấn mờ; **68% bên trái** (`x ≤ 695px`) vẽ hệ trục `Oxy` + parabol `y = x²`, công thức đóng khung và phác thảo mặt cắt elip; **32% bên phải** (`x ≥ 700px`) sạch hoàn toàn để không đè chữ `Sĩ số / Vắng` và tên nhóm. |

### 3.2. Danh sách 30 Material trong phòng học

#### A. Nhóm `Universal Render Pipeline/Lit` (27 material chuẩn)

| Material | Màu RGBA (xấp xỉ) | Smoothness | Metallic | Vai trò |
| --- | --- | :---: | :---: | --- |
| `ClassroomFloor.mat` | `(0.96, 0.95, 0.92)` + `ClassroomFloorTile` | `0.36` | `0.02` | Sàn gạch sáng |
| `ClassroomMintWall.mat` | `(0.73, 0.87, 0.82)` | `0.12` | `0.00` | Tường trên xanh ngọc nhạt |
| `ClassroomMintLower.mat` | `(0.66, 0.82, 0.77)` | `0.18` | `0.00` | Dải tường dưới (`y ≤ -0,50 m`) |
| `ClassroomCeiling.mat` | `(0.96, 0.96, 0.94)` | `0.10` | `0.00` | Trần trắng ngà |
| `Blackboard.mat` | `(1.00, 1.00, 1.00)` + `BlackboardSurface` | `0.08` | `0.00` | Mặt bảng đen chính |
| `BackDutyBoard.mat` | `(0.102, 0.114, 0.125)` | `0.08` | `0.00` | Mặt bảng trực nhật cuối lớp |
| `AluminumFrame.mat` | `(0.80, 0.83, 0.86)` | `0.55` | `0.45` | Khung bảng, máng phấn, thanh rèm, tay nắm |
| `BannerRed.mat` | `(0.76, 0.14, 0.16)` | `0.15` | `0.00` | Nền khẩu hiệu & bảng 5 điều Bác Hồ dạy |
| `BannerGold.mat` | `(0.96, 0.82, 0.24)` | `0.35` | `0.15` | Viền vàng khẩu hiệu, bảng đỏ & pop-up 3D |
| `ChalkWhite.mat` | `(0.96, 0.96, 0.94)` | `0.05` | `0.00` | Viên phấn trắng, quyển vở |
| `EraserWood.mat` | `(0.55, 0.36, 0.22)` | `0.20` | `0.00` | Giẻ lau bảng |
| `ClassroomSwitchPanelBody.mat` | `(0.93, 0.94, 0.93)` | `0.25` | `0.00` | Thân hộp công tắc |
| `ClassroomSwitchRocker.mat` | `(0.98, 0.98, 0.97)` | `0.35` | `0.00` | Phím gạt công tắc 3D |
| `WindowFrameWood.mat` | `(0.45, 0.34, 0.24)` | `0.28` | `0.00` | Khung cửa sổ, khung cửa ra vào, chân ghế GV |
| `WindowBarsWhite.mat` | `(0.86, 0.89, 0.90)` | `0.40` | `0.25` | Song sắt bảo vệ cửa sổ |
| `CurtainRedPink.mat` | `(0.78, 0.11, 0.36)` | `0.08` | `0.00` | Rèm vải đỏ hồng |
| `StudentDeskWood.mat` | `(0.87, 0.74, 0.50)` | `0.30` | `0.00` | Gỗ bàn GV, bàn mô hình `ModelTable`, 4 bộ bàn HS |
| `StudentDeskSteel.mat` | `(0.42, 0.48, 0.50)` | `0.45` | `0.55` | Khung sắt `ModelTable` và bàn ghế HS |
| `CeilingFanTeal.mat` | `(0.36, 0.68, 0.61)` | `0.42` | `0.15` | Quạt trần xanh ngọc |
| `LightHousingWhite.mat` | `(0.90, 0.92, 0.93)` | `0.35` | `0.00` | Máng đèn tuýp, đế công tắc |
| `PedestalStone.mat` | `(0.88, 0.89, 0.87)` | `0.30` | `0.00` | Bục giảng, bệ cửa sổ |
| `ClassroomDoorWood.mat` | `(0.65, 0.80, 0.74)` | `0.25` | `0.00` | Cánh cửa ra vào |
| `MetalCabinetGray.mat` | `(0.72, 0.76, 0.79)` | `0.42` | `0.35` | Thân tủ sắt |
| `MetalCabinetDoor.mat` | `(0.78, 0.81, 0.84)` | `0.45` | `0.35` | Cánh tủ sắt |
| `MetalCabinetDark.mat` | `(0.28, 0.31, 0.34)` | `0.25` | `0.25` | Đế tủ, khe thông gió, lòng thùng rác |
| `TrashBinTeal.mat` | `(0.18, 0.52, 0.54)` | `0.38` | `0.05` | Thân thùng rác & vở xanh |
| `TrashBinDark.mat` | `(0.14, 0.36, 0.39)` | `0.30` | `0.05` | Đế & vành thùng rác |

#### B. Nhóm `Universal Render Pipeline/Lit` bật thật `_EMISSION` (`RealtimeEmissive`, `m_LightmapFlags: 1`)

| Material | Base Color | Emission Color | Ghi chú kỹ thuật |
| --- | --- | --- | --- |
| `FluorescentTubeGlow.mat` | `(1, 1, 1)` | `Color.white * 1.65` | Bật `m_ValidKeywords: [_EMISSION]` & `RealtimeEmissive`; khi tắt đèn trần, `ClassroomLightingController` đổi màu qua `MaterialPropertyBlock` về xám nguội `(0.30, 0.33, 0.36)`, emission đen. |
| `PedestalAccent.mat` | `(0.08, 0.54, 0.82)` | `(0.10, 0.62, 0.92) * 0.85` | Dải viền nhấn xanh dưới mép `ModelTable`; tự tăng sáng lên `*1.50` khi phòng dịu đèn/đóng rèm. |

#### C. Nhóm `Universal Render Pipeline/Unlit` (1 material)

| Material | Base Color | Lý do thiết kế |
| --- | --- | --- |
| `WindowGlassDaylight.mat` | `(0.90, 0.96, 1.00)` | Dùng shader **URP Unlit** nên toàn bộ 5 ô cửa sổ và kính cửa ra vào **luôn sáng tự nhiên ban ngày**, không bị tối đi bởi bất kỳ công tắc nào. Khi đóng rèm, vải rèm kéo xuống che vật lý mặt kính. |

---

## 4. Thiết lập Lighting & Tối ưu 60 FPS Android URP

Hệ thống ánh sáng tuân thủ đúng giới hạn **`m_AdditionalLightsPerObjectLimit = 4`** trong cả `PC_RPAsset.asset` và `Mobile_RPAsset.asset` (`1 Directional` + đúng `4 Point Lights`):

| Nguồn sáng | Loại | Vị trí / Hướng | Range | Màu | Cường độ BẬT ↔ TẮT | Điều khiển bởi |
| --- | --- | --- | :---: | --- | :---: | --- |
| `ClassroomWindowSunlight` | Directional | `(-4,4 ; 1,9 ; 1,2)`, rot `(34°, 74°, 0°)` | — | `(1.00, 0.96, 0.88)` nắng ấm | `0,85 ↔ 0,06` | Công tắc **RÈM CỬA** |
| `LeftWindowDaylight` | Point | `(-3,6 ; 0,9 ; 1,0)` | `10,0 m` | `(1.00, 0.98, 0.92)` sáng dịu | `1,80 ↔ 0,10` | Công tắc **RÈM CỬA** |
| `CeilingFrontRowLight` | Point | `(0 ; 2,48 ; 1,80)` | `12,5 m` | `(0.95, 0.98, 1.00)` trắng mát | `3,40 ↔ 0,00` | Công tắc **ĐÈN TRẦN** |
| `CeilingBackRowLight` | Point | `(0 ; 2,48 ; -2,40)` | `12,5 m` | `(0.95, 0.98, 1.00)` trắng mát | `2,80 ↔ 0,00` | Công tắc **ĐÈN TRẦN** |
| `ModelTableFocusLight` | Point | `(0 ; 1,35 ; 2,55)` | `3,8 m` | `(0.90, 0.96, 1.00)` nhấn xanh | `0,00 ↔ 1,45` | Tự tăng khi tắt đèn/đóng rèm |

### Các kỹ thuật tối ưu hiệu năng VR di động
- **Tắt bóng đổ động (`LightShadows.None`):** tránh chi phí render shadow map 2 lần cho stereo mắt trái/phải.
- **Ngắt đèn bằng `.enabled = false`:** khi cường độ giảm xuống `< 0,005f` (ví dụ `ModelTableFocusLight` lúc phòng sáng, hoặc 2 đèn trần khi tắt), script tắt hẳn component `Light`.
- **Dùng `MaterialPropertyBlock` tái sử dụng:** không tạo bản sao material lúc runtime và không cấp phát bộ nhớ trong `Update()`.
- **Chuyển trạng thái mượt:** cường độ đèn, màu ống tuýp và độ buông rèm nội suy bằng `Mathf.MoveTowards` (`_transitionSpeed = 2.6f`), `RenderSettings.ambientIntensity` được lưu khi vào Play Mode và **tự hoàn tác** khi thoát/disable.

---

## 5. Tích hợp vào `Main.unity` & tái tạo Prefab

1. Khi cần dựng lại toàn bộ 12 prefab con, 2 texture, 30 material và `LabRoom.prefab`: chạy menu **`SliceVR → 2. Tạo Prefab Phòng Lab Tự Dựng (S3-14)`** trong Unity Editor (giữ nguyên GUID `LabRoom.prefab.meta`).
2. Trong `Main.unity`, đặt `LabRoom.prefab` tại `(0, 0, 0)` và gắn gốc mô hình `SurfaceRoot` khớp `LabRoom/SurfaceMountPoint` `(0, 0.05, 2.55)`.
