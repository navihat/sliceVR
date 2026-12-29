# Phòng học 3D, giao diện Spatial UI và tương tác — SliceVR

> Phụ trách: Âu Mạnh Hùng (`20231593`) · Module: `Assets/_Project/UI/` · Cập nhật: 29/12/2026 (`v1.1`)

## 1. Phòng học Việt Nam 3D (`LabRoom.prefab`)

100% tự dựng bằng Unity primitives & texture/sprite sinh bằng code trong `Assets/_Project/UI/Editor/ClassroomRoomBuilder.cs` (lệnh `SliceVR → 2. Tạo Prefab Phòng Lab Tự Dựng (S3-14)`), gồm 12 prefab con tại `Assets/_Project/UI/Prefabs/Classroom/`:

| Prefab con | Mô tả & cập nhật `v1.1` |
| --- | --- |
| `Chalkboard.prefab` | Bảng đen mở rộng (`5,60 × 1,80 m`), texture phấn `BlackboardSurface.png` **đã lật ngang trục X** khớp UV mặt `-Z` của Cube để toàn bộ hình phấn nằm gọn 68% bên trái, 32% bên phải sạch nền. Ghi **`Sĩ số / Vắng`** (`34pt Bold`) góc trên phải và **`Thành viên nhóm`** kèm 3 MSSV (`29pt Bold`): `Trương Văn Thái - 20231627`, `Âu Mạnh Hùng - 20231593`, `Đào Khánh Duy - 20231583` (**S3-33**). Kèm bảng đỏ *5 điều Bác Hồ dạy* nhìn giữ mở pop-up 3D + giọng đọc. |
| `TeacherDesk.prefab` | Bàn giáo viên đặt góc trên trái bục giảng, trên mặt bàn có **`Sổ ghi đầu bài`** (`AttendanceBook`, dày thực tế **`1,2 cm`**, khổ dọc `0,28 × 0,392 m`) dán trực tiếp ảnh bìa `AttendanceBookCover.png` / `.mat` (bỏ bảng dựng đứng), lớp phủ phẳng trong suốt hiện viền hover + vòng load xanh dương. Nhìn giữ 1,5s mở pop-up 3D 2 trang (`_openScale = 0,98`) lót nền giấy UI Unlit trắng sáng (`#F7F7F2`) để không bị ngược sáng xám, chữ mực xanh/đen `22–24pt Bold` rõ nét, không giảm âm nền (**S3-34**). |
| `ClassroomWindow.prefab` (×5) | Kính ban ngày `WindowGlassDaylight.mat` (Unlit luôn sáng), rèm đỏ hồng kéo mượt qua `CurtainDrapePivot` (`scaleY: 1,0 ↔ 3,20`). Đã đảo lại góc xoay tường trái `90° → −90°` và tường phải `−90° → +90°` để rèm và bệ cửa sổ quay vào trong phòng (**S3-35**). |
| `ClassroomSwitchPanel.prefab` | Hộp công tắc 2 nút 3D (`ĐÈN TRẦN`, `RÈM CỬA`), nhãn trạng thái & LED đồng bộ với `ClassroomLightingController`. |
| `ModelTable.prefab` | Bàn gỗ khung sắt trưng bày mô hình 3D tại điểm neo `SurfaceMountPoint` `(0, 0.05, 2.55)`. |
| Các prefab phụ khác | `ClassroomDoor` (×2), `CeilingFan` (×4 quay `28°/s`), `FluorescentLight` (×6 phát quang `RealtimeEmissive`), `BackDutyBoard` (phân công trực nhật), `MetalStorageCabinet`, `ClassroomTrashBin`, `StudentDeskSet` (×4). |

### Ánh sáng & âm thanh phòng học
- **Ánh sáng (5 đèn, `LightShadows.None`):** 1 `Directional` (`ClassroomWindowSunlight`) + 4 `Point` (`CeilingFrontRowLight`, `CeilingBackRowLight`, `LeftWindowDaylight`, `ModelTableFocusLight`) khớp đúng giới hạn `4 Additional Lights` của URP Android.
- **Âm thanh (`ClassroomAudioController.cs`):** nhạc nền phòng học `ClassroomAmbience.mp3` hạ xuống **`_ambienceVolume = 0,10`** (giảm từ `0,24`, **S3-36**); tự hạ mượt về `0,02` (`_fadeSpeed = 1,2/s`) khi mở giọng đọc *5 điều Bác Hồ dạy* (`FiveTeachingsVoice.mp3`), không giảm khi mở *Sổ ghi đầu bài* không có giọng đọc; kèm âm click phản hồi `65 ms` và chuông hoàn thành thử thách `220 ms`.

---

## 2. Giao diện Spatial Glass UI (`LabControlRig.prefab`)

Dựng từ `Assets/_Project/UI/Editor/LabUIBuilder.cs` (`SliceVR → 1. Tạo Assets & Prefab UI (S3-12, S3-13)`), đồng bộ tọa độ runtime với `ControlPanelController.cs`.

### Bố cục chống che khuất & tăng độ dễ đọc (`S3-31`)
- **Sprite kính mờ bo góc 1/2** (`LiquidGlassPanel.png`: `cornerRadius = 18`, `LiquidGlassButton.png`: `cornerRadius = 10`).
- **Tăng tương phản nền kính:** panel `alpha = 0,93`, thẻ con `0,84`, hộp thuyết minh & thử thách `0,96`, nút thường `0,92` (`UIConfig.asset`) để không bị bàn gỗ/khẩu hiệu đỏ xuyên qua làm rối chữ. Bỏ in nghiêng ở nhãn nhỏ/dòng trạng thái; xóa 3 ký tự Unicode gây warning (`∈`, `◀`, `▶`) khỏi chuỗi mặc định.
- **Mở rộng góc 2 cánh bảng:**
  - Bảng chọn hàm (trái): `yaw = −57°`, `scale = 0,0019` (vùng `[−69,9°, −44,1°]`) → **không che `Sổ ghi đầu bài`** (`−41,3°..−36,5°`).
  - Bảng thiết diện 2D (phải): `yaw = +58°`, `scale = 0,0019` (vùng `[+43,6°, +72,4°]`) → **không che hộp công tắc tường** (`+33,6°..+40,4°`).
- **Thanh dưới (`ControlBarCanvas`)** chỉ giữ điều khiển đồ thị:
  - Header (tên hàm, `c`, góc xoay) + nút icon bánh răng **`⚙`** (`SettingsGearIcon.png`).
  - Mục `MẶT PHẲNG CẮT & GIÁ TRỊ c`: `Cắt x/y/z = c` (tự thêm `Nhập mặt phẳng` khi có `MainLabBackend`), `c −`, `c +`.
  - Mục `XOAY & HIỂN THỊ MẶT CONG`: 4 nút lớn `Trái 45°`, `Phải 45°`, `Hiện cả mặt`, `Tô màu độ cao`.
- **Bảng Cài đặt độc lập (`SettingsPanelCanvas`)** tại `r = 1,62 m`, `yaw = +21,3°`, `540×600` (`scale = 0,00118`, chữ `20–23pt`, không đè thanh dưới):
  1. `VỊ TRÍ BẢNG` (`2,0 m`): hàng trên `Di chuyển` | `Về chỗ cũ`, hàng dưới `Gần −` | `Xa +`.
  2. `HIỂN THỊ & GÓC NHÌN`: `Căn hướng`, `Stereo` (tự thêm `1 màn hình` khi có `IDisplayLayout`).
  3. `ĐIỀU KHIỂN`: `Kết hợp`, `Nhìn giữ`, `Tay cầm` khi có `IInputModes` (chế độ PC hiện ghi chú ngắn).
  4. `TIỆN ÍCH`: `Âm thanh: BẬT/TẮT`, `Thử thách: BẬT/TẮT`.

### Kéo bảng trong phòng (`S3-32` — `UIPanelMover.cs`)
- Nhìn giữ **`Di chuyển`** → chỉ cụm bảng đi theo hướng nhìn (camera đứng yên theo quy tắc 9, bảng luôn thẳng đứng).
- **Giữ yên đầu 1,5 giây** (lắc đầu > `2,5°` sẽ đếm lại) hoặc bấm **Chọn** (`buttonSouth` / `Space` / `Enter` / chuột trái PC) để đặt xuống; khóa chống bấm nhầm `0,25 s` đầu.
- **`Gần −` / `Xa +`:** bước `0,3 m`, kẹp cứng trong **`[1,2 m; 3,5 m]`** (luôn nằm trong tầm nhìn giữ `4 m` của `GazePointer`).
- **`Về chỗ cũ`:** trả về đúng vị trí, góc xoay và khoảng cách `2,0 m` ban đầu.
- `GazeButton.IsInteractable` tạm khóa tương tác mọi nút trong khi `UIPanelMover.IsAnyPanelMoving == true`.
- `UIAttentionFader` tính góc nhìn tới **tâm thực tế của cụm bảng sau khi kéo** (giữ sáng `100%` khi đang kéo; vùng sáng `_fullVisibleAngle = 74°`, mờ dần tới `_fullDimAngle = 104°`).

### Chế độ thử UI không cần XR
- `HungTest.unity` chạy với `MockLabBackend` + `SandboxGazeTester`, vẫn hiện thêm nút `Nhập hàm khác` và `Nhập mặt phẳng` (chỉ xem giao diện bàn phím ảo).
- `ThaiTest.unity` / `Main.unity` gắn đủ `Rig` XR + `MainLabBackend`, tự nhận đầy đủ giao diện `LabControlRig.prefab`.

---

## 3. Kiểm thử tự động

- Bộ test EditMode `SliceVR.UI.Tests`: **57/57 Passed** (`failed=0`, `skipped=0`), gồm:
  - `ClassroomLightingTests`, `ClassroomNoticeTests` (pop-up im lặng không giảm âm nền, mở pop-up mới tự đóng pop-up cũ).
  - `ControlPanelBindingTests` (gồm mở/đóng `SettingsPanelCanvas` giữ nguyên thanh chính), `ControlPanelStateTests`, `CustomInputTests`.
  - `UIPanelMoverTests` (kẹp khoảng cách `1,2–3,5 m`, đặt bảng sau 1,5s giữ yên hoặc bấm Chọn, reset vị trí), `UIAttentionFaderTests` (hướng nhìn theo vị trí bảng mới).
  - `DiscoveryChallengeTests`, `MockLabBackendTests`, `SlicePlot2DMathTests`, `SlicePlotDataTests`.
- Toàn bộ fileID của `LabControlRig.prefab` (4 ID) và `LabRoom.prefab` (3 ID) mà `Main.unity` tham chiếu được giữ nguyên.
