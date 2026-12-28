# Tương tác trong phòng học & Thử thách VR — SliceVR

> Người thực hiện: Âu Mạnh Hùng · Cập nhật: 28/12/2026  
> Module phụ trách: `Assets/_Project/UI/` (namespace `SliceVR.UI`)  
> Prefab UI: `Assets/_Project/UI/Prefabs/LabControlRig.prefab` (GUID: `4453a014d60c728429e6b4347d777754`)  
> Tham chiếu lý thuyết: Học phần AC4010 — **Tương tác chủ động (Active)** vs **Tương tác thụ động (Passive)** & định hướng **Thử thách khám phá (Guided Discovery)**

---

## 1. Kiến trúc tương tác cho kính VR 3DoF (Shinecon)

Do kính Shinecon là hệ **3DoF** (chỉ theo dõi hướng xoay đầu, không có tay cầm 6DoF), toàn bộ tương tác dùng cơ chế **nhìn giữ (Head-Gaze Dwell, `1,5 giây`)** kết hợp con trỏ giữa tầm nhìn:

- **Tương thích kép:** Các phần tử tương tác (`GazeButton`, `ClassroomNoticeInteractable`, `ClassroomWallSwitch`) cài đồng thời 2 interface:
  - `IGazeSelectable`: phục vụ kiểm thử trực tiếp không cần kính trong `HungTest.unity` qua `SandboxGazeTester` (giữ chuột phải xoay đầu, tâm ngắm hình mắt).
  - `IGazeTarget` (`SliceVR.Core`): tự động đăng ký với `GazePointer` của Duy khi chạy trong `Main.unity` / build Android.
- **Tương tác vật thể tường xa:** `ClassroomNoticeInteractable` và `ClassroomWallSwitch` dùng `_minRaycastDistance = 10,5 m` và kẹp khoảng cách trả về dưới `maxDistance` của `GazeSession` để người dùng đứng ở giữa phòng (`z = 0`) vẫn nhìn trúng bảng đỏ và công tắc trên tường (`~6–7 m`), đồng thời vẫn nhường ưu tiên cho mọi nút UI gần hơn (`1,45–2,0 m`).

---

## 2. Tương tác chủ động (Active Interaction)

Tương tác chủ động là các hành động người dùng **chủ động kích hoạt và nhận biết rõ ràng** bằng nhìn giữ 1,5 giây (đều kèm vòng load `Radial360`, viền/phóng nhẹ phản hồi và tiếng click êm `65 ms`):

### 2.1. Cụm bảng điều khiển Spatial Frosted Glass (`LabControlRig.prefab`)

Gồm **5 WorldSpace Canvas** đặt theo cung tròn mở thoáng vùng giữa, mỗi canvas có `CanvasGroup` riêng:

| Canvas | Vị trí / Góc | Kích thước | Chức năng chính |
| --- | --- | --- | --- |
| `FunctionPanelCanvas` | Cánh trái `-48°`, `r = 2,0 m` | `480 × 650` | 5 nút chọn mặt bậc 2 (`Yên ngựa`, `Paraboloid`, `Sóng sin–cos`, `Mặt nón`, `Họ tham số p`) + thẻ `ParamSectionCard` (`Giảm p`, `Tăng p`). |
| `ControlBarCanvas` | Dưới giữa `(0 ; -0,56 ; 1,45)`, nghiêng `22°` | `860 × 368` | Dải `HeaderStrip` (tên hàm, `x/y/z = c`, góc xoay); Hàng 1: `Cắt x/y/z = c`, `c −`, `c +`; Hàng 2: `Trái 45°`, `Phải 45°`, `Ẩn nửa mặt`, `Tô màu cao độ`; Hàng 3: `Đặt lại góc`, `Stereo`, `Âm thanh`, `Thử thách`; thanh `StatusFooter` ở đáy. |
| `SlicePlot2DCanvas` | Cánh phải `+48°`, `r = 2,0 m` | `540 × 650` | Hiển thị đồ thị thiết diện 2D sắc nét (`SlicePlot2DGraphic` — lưới xanh băng, trục trắng băng, đường thiết diện cam san hô), pill công thức và khoảng giới hạn. |
| `TooltipBannerCanvas` | Cao phía trên `(0 ; 0,86 ; 2,0)`, nghiêng `-12°` | `880 × 106` | Box thuyết minh kiểu **typing xuất hiện dần trong 1 giây** (`TooltipBoxController`); giữ nguyên nội dung để người dùng ngước đọc, chỉ xóa & đổi khi di sang nút khác. |
| `ChallengeBannerCanvas` | Ngay dưới Tooltip `(0 ; 0,59 ; 2,0)`, nghiêng `-8°` | `880 × 154` | Thẻ **Thử thách thao tác** bật/tắt tùy chọn (`DiscoveryChallengePanel`) kèm 2 nút `Trước` / `Tiếp`. |

- **Phản hồi nút (`GazeButton.cs`):** chuyển màu mượt và phóng nhẹ **`1,035×`** khi hover; **tự lặp mỗi `0,65 s`** khi giữ mắt trên 4 nút điều chỉnh bước (`c −`, `c +`, `Giảm p`, `Tăng p`); tự làm mờ chữ khi nút bị khóa.
- **Đặt lại góc nhìn (`Recenter`):** gọi `UIViewFollower.ResetToInitialPose()` và `SandboxGazeTester.ResetViewToInitial()` (trong `HungTest`) hoặc `IViewRecenter.TryRecenter` (trong `Main.unity`).

### 2.2. Bảng đỏ *"5 điều Bác Hồ dạy"* (`ClassroomNoticeInteractable.cs`)

- Trên tường cạnh bảng đen chỉ hiển thị vắn tắt 5 điều + gợi ý `[Nhìn giữ để xem đầy đủ]`.
- Nhìn giữ `1,5 s` sẽ bật lên **pop-up mô hình 3D thu nhỏ** (`NoticeBoard3DPopup`, thân đỏ + khung vàng nổi 4 cạnh) đứng yên trong world-space cách mắt `1,26 m` (`scale 0,78`, gần hơn `ControlBar` để không cắt xuyên).
- Tự phát giọng đọc `FiveTeachingsVoice.mp3` khi mở pop-up và **tắt ngay khi bấm `Đóng`** hoặc disable.
- Bật **khóa modal (`IsAnyPopupOpen`)**: tạm khóa các nút bảng điều khiển nền và công tắc tường, chỉ cho phép nhìn giữ nút **`Đóng`** trên pop-up.

### 2.3. Hộp công tắc ánh sáng tường 3D (`ClassroomWallSwitch.cs`, `ClassroomLightingController.cs`)

- Đặt tại `(4,15 ; 0,62 ; 5,47)` bên phải bảng đen mở rộng, gồm đúng **2 công tắc vật lý**:
  1. **`ĐÈN TRẦN` (`SÁNG` / `TẮT`):** gạt phím 3D `±16°`, đổi LED xanh lá ↔ cam, giảm/tăng mượt 2 nguồn sáng trần thật (`3,4` & `2,8` ↔ `0`, tắt `.enabled`) và đổi emission 12 ống đèn tuýp qua `MaterialPropertyBlock`.
  2. **`RÈM CỬA` (`MỞ` / `ĐÓNG`):** kéo mượt đồng loạt 5 rèm đỏ hồng (`CurtainDrapePivot.localScale.y` từ `1,0` → `3,20`) che vật lý mặt kính, đồng thời giảm nắng `ClassroomWindowSunlight` (`0,85` → `0,06`) và `LeftWindowDaylight` (`1,80` → `0,10`). **Ô kính cửa sổ luôn sáng Unlit**, không bị công tắc ảnh hưởng.

### 2.4. Điều khiển âm thanh (`ClassroomAudioController.cs`)

- Nút **`Âm thanh: BẬT / TẮT`** trên `ControlBar` quản lý dùng chung cho:
  - Nhạc nền phòng học phát lặp liên tục (`ClassroomAmbience.mp3`).
  - Lời đọc *5 điều Bác Hồ dạy* (`FiveTeachingsVoice.mp3`).
  - Âm click UI `65 ms` (`CreateSoftClickClip`) và chuông hoàn thành thử thách `220 ms` (`CreateSuccessChimeClip`) tự tổng hợp bằng `AudioClip.Create`.
- Tự gắn `AudioListener` vào `Camera.main` nếu scene chưa có.

---

## 3. Tương tác thụ động (Passive Interaction)

Theo bài giảng AC4010, **tương tác thụ động** tạo cảm giác chân thật (*presence*) qua các phản ứng nhỏ, mượt mà, **người dùng không cần ý thức hay bấm nút**, và không được tranh quyền điều khiển:

| # | Tương tác thụ động | Script | Cơ chế hoạt động |
| --- | --- | --- | --- |
| 1 | **Tự làm dịu UI khi quay đầu ngắm phòng** *(Attention-aware UI Fade)* | `UIAttentionFader.cs` | Trong vùng `0° → 62°` (bao trọn 2 cánh `±48°`) giữ `alpha = 1,0`. Khi quay đầu sang cửa sổ hoặc quay ra sau xem bảng trực nhật/bàn ghế (`62° → 92°`), `CanvasGroup.alpha` của cả 5 bảng tự hạ mượt bằng `SmoothStep` xuống **`0,25`** (tốc độ `3,2/s`). Đồng thời **tự dịu UI nền về `0,25`** khi đang mở pop-up 3D *5 điều Bác Hồ dạy*. |
| 2 | **Tự hạ âm nền khi có giọng đọc** *(Audio Ducking)* | `ClassroomAudioController.cs`<br>`ClassroomNoticeInteractable.cs` | Khi giọng đọc *5 điều Bác Hồ dạy* bắt đầu phát, âm nền phòng học tự fade mượt (`_fadeSpeed = 1,2/s`) từ **`0,24`** xuống **`0,02`**. Khi giọng đọc tự hết (kể cả khi pop-up còn mở) hoặc khi đóng pop-up, âm nền tự tăng mượt trở lại `0,24`. |
| 3 | **Đèn bàn mô hình tự nhấn sáng** | `ClassroomLightingController.cs` | Khi người dùng tắt đèn trần hoặc đóng rèm, `ModelTableFocusLight` (`0 → 1,45`) và dải viền xanh `TableAccentTop` tự sáng dịu lên để giữ mô hình 3D `z = f(x, y)` làm tâm điểm. |
| 4 | **Quạt trần quay chậm liên tục** | `CeilingFanSpinner.cs` | 4 quạt trần quay đều ở tốc độ dịu `28°/s` tạo cảm giác không gian lớp học sống động nhưng không gây mỏi mắt VR. |
| 5 | **Tự nhận diện hoàn thành thử thách** | `DiscoveryChallengeTracker.cs` | Người dùng tự thao tác cắt mặt hoặc kéo `p`; hệ thống tự kiểm tra điều kiện mà không cần nút *"Nộp bài"*, phản hồi ngay khi đạt. |

---

## 4. Hệ thống 5 Thử thách thao tác khám phá VR

Thay vì bài trắc nghiệm chấm điểm gây áp lực và làm mất cảm giác tự khám phá, SliceVR áp dụng mô hình **nhiệm vụ khám phá bằng thao tác (*Guided Discovery*)**:

- **Không khóa chế độ tự do:** Bật/tắt tùy ý qua nút **`Thử thách: BẬT / TẮT`** ở Hàng 3 của `ControlBar`.
- **Phản hồi tích cực khi đạt:** Thẻ `ChallengeBannerCanvas` chuyển viền & nền từ xanh cyan sang **xanh ngọc lục bảo**, phát **chuông 2 nốt êm (`220 ms`)**, hiển thị lời giải thích toán học trực quan và tăng bộ đếm **`Đã khám phá: K/5`**.

| # | Tên thử thách | Mặt cần chọn | Yêu cầu thao tác hiển thị | Điều kiện tự nhận diện (`ControlPanelState`) | Giải thích hiển thị khi hoàn thành |
| --- | --- | --- | --- | --- | --- |
| 1 | **Hai đường thẳng cắt nhau** | Yên ngựa (`z = x² − y²`) | Cắt mặt Yên ngựa để thấy thiết diện là 2 đường thẳng cắt nhau. | `SliceAxis == Z` & `\|SliceValue\| ≤ 0,05` | Tại `z = 0`, `x² − y² = 0` cho hai đường `y = ±x` cắt nhau tại điểm yên ngựa. |
| 2 | **Điểm cực tiểu duy nhất** | Paraboloid (`z = x² + y²`) | Cắt ngang `z = c` để thiết diện thu gọn thành đúng 1 điểm. | `SliceAxis == Z` & `\|SliceValue\| ≤ 0,05` | Tại `z = 0`, `x² + y² = 0` chỉ có nghiệm duy nhất `(0, 0)` — đáy cực tiểu của bát. |
| 3 | **Thiết diện rỗng** | Paraboloid (`z = x² + y²`) | Dịch mặt cắt ngang `z = c` để mặt phẳng không giao mặt cong. | `SliceAxis == Z` & `SliceValue ≤ -0,20` | Vì `z = x² + y² ≥ 0` nên với mọi `c < 0`, mặt phẳng nằm hoàn toàn bên dưới mặt cong. |
| 4 | **Hình chữ V qua đỉnh nón** | Mặt nón (`z = √(x² + y²)`) | Cắt thẳng đứng qua đỉnh để tạo thiết diện hình chữ V. | `(SliceAxis == X \|\| Y)` & `\|SliceValue\| ≤ 0,05` | Lát đứng `x = 0` hoặc `y = 0` đi qua đỉnh `(0, 0)` tạo đường `z = \|y\|` hoặc `z = \|x\|`. |
| 5 | **Biến bát thành yên ngựa** | Họ tham số `p` (`z = x² + p·y²`) | Kéo giảm `p` để biến chiếc bát cong thành mặt yên ngựa. | `HasParameterP` & `ParameterP ≤ -0,45` | Khi `p` đổi dấu từ dương sang âm (`p < 0`), hai trục cong ngược chiều tạo mặt yên ngựa. |

---

## 5. Chống say VR & Kiểm thử tự động

### Nguyên tắc tránh say VR (Ch.5)
- `UIViewFollower` mặc định **`_followEnabled = false`** (bảng đứng yên trong không gian, không tự chạy theo đầu gây chóng mặt).
- Không có di chuyển camera tự động hay hiệu ứng rung lắc.
- Mọi hiệu ứng trong `Update()` (xoay quạt, fade UI, fade âm nền, lerp hover nút, kéo rèm, gạt công tắc) đều **zero GC allocation**.

### Kết quả kiểm thử tự động (`SliceVR.UI.Tests` — EditMode)

Tổng cộng **23/23 unit tests Passed** (`Failed = 0`, `Skipped = 0`) trên 6 file test trong `Assets/_Project/UI/Tests/EditMode/`:
- `ControlPanelStateTests.cs` — chọn hàm, kẹp `c`, xoay `45°`, tham số `p`, bật/tắt cờ.
- `MockLabBackendTests.cs` — đồng bộ backend giả lập & phát sự kiện thiết diện.
- `SlicePlot2DMathTests.cs` — ánh xạ tọa độ đồ thị 2D & kiểm tra số hữu hạn.
- `ClassroomLightingTests.cs` — 2 đèn trần thật, kéo rèm/giảm nắng, bật tắt đèn nhấn bàn.
- `DiscoveryChallengeTests.cs` — nhận diện đúng 5 thử thách thao tác, không đếm lặp, xoay vòng `Trước`/`Tiếp`.
- `UIAttentionFaderTests.cs` — vùng giữ sáng `0°–62°`, vùng dịu `92°–180°`, nội suy `SmoothStep`, cập nhật đồng loạt `CanvasGroup`.
