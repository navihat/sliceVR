# Tách mã C# của Duy sau bản Main v1.1.1

**Giai đoạn 1 · 30/12/2026.** Đã thực hiện A, B và C1. Giữ nguyên camera Android, xử lý tư thế đầu, chọn bằng ánh nhìn và ghi dữ liệu ở các phần C2, D, E, F.

## Giai đoạn 1.5 · Bố cục thư mục

Đã di chuyển 33 tệp C# và giữ nguyên 33 GUID. Tên lớp, namespace và assembly không đổi. `DuySandbox.cs` vẫn là điểm khởi tạo trực tiếp trong `Assets/Scenes/Sandbox/Duy/`.

| Vị trí | Nhóm tệp |
|---|---|
| [XR/Stereo](../../Assets/_Project/XR/Stereo) | StereoControl, StereoOptics, DisplayPacing, ViewFade |
| [XR/HeadTracking](../../Assets/_Project/XR/HeadTracking) | StereoHeadTracker, DirectionFilter |
| [XR/RoomTracking](../../Assets/_Project/XR/RoomTracking) | RoomTracking, RoomSession, RoomPoseSpace, RoomDiagnostics, RoomPreviewView, RoomTrace |
| [XR/Gaze](../../Assets/_Project/XR/Gaze) | GazePointer, GazeSession |
| [XR/GraphInteraction](../../Assets/_Project/XR/GraphInteraction) | GraphBoxManipulator, GraphBoxManipulatorMath, GraphBoxWireframe |
| [XR/Measurement](../../Assets/_Project/XR/Measurement) | TrackingRecorder, TrackingSeries, TrackingSession, JitterTarget |
| [XR/Controller](../../Assets/_Project/XR/Controller) | VRParkShortcutBridge và các lớp tay cầm hiện có |
| [Duy/Calibration](../../Assets/Scenes/Sandbox/Duy/Calibration) | CalibrationPanel, CalibrationPlot, DuyCalibration |
| [Duy/Room](../../Assets/Scenes/Sandbox/Duy/Room) | DuyRoomBox, DuyRoomStatusView |
| [Duy/Interaction](../../Assets/Scenes/Sandbox/Duy/Interaction) | DoubleTapDetector, GraphRotation, GraphRotationControls |
| [Duy/UI](../../Assets/Scenes/Sandbox/Duy/UI) | DuyLabBackend, ExhibitControls, GraphGazePanel |

[BuildSources.ps1](../../Tools/DuyAndroid/BuildSources.ps1) dùng chung cho Main và Sandbox. Khi xuất bản sao tạm từ HEAD, script loại các tệp C# và metadata tương ứng của Core, XR, UI và Sandbox/Duy rồi chép lại theo đúng cây thư mục hiện tại. Nếu bản sao cũ chứa đường dẫn đã chuyển, tạo bản sao mới bằng cách bỏ tham số `-Staging`.

**Kết quả giai đoạn 1.5** · Hai lượt kiểm thử trước khi dựng Main 3DoF và 6DoF v1.1.3 đều đạt 404/404, cùng danh sách v1.1.2. Kiểm tra Python đạt 19/19. Đối chiếu SHA-256 của 126 tệp C# ghi trong mỗi biên nhận cho thấy nội dung không đổi sau khi cập nhật đường dẫn. Đã kiểm tra chữ ký và quyền camera của hai APK. Chưa thử bản mới trực tiếp trên kính.

## Kết quả giai đoạn 1

| Đợt | Tệp gốc | Trước → sau | Các tệp mới và số dòng |
|---|---|---:|---|
| A | VRControlsSettingsUI.cs | 419 → 281 | [VRControlsDiagnosticsView.cs](../../Assets/_Project/XR/Controller/VRControlsDiagnosticsView.cs) 108, [VRRotationSettingsView.cs](../../Assets/_Project/XR/Controller/VRRotationSettingsView.cs) 53 |
| B | DuySandbox.cs | 555 → 387 | [DuyRoomStatusView.cs](../../Assets/Scenes/Sandbox/Duy/Room/DuyRoomStatusView.cs) 136, [DoubleTapDetector.cs](../../Assets/Scenes/Sandbox/Duy/Interaction/DoubleTapDetector.cs) 41, [DuyRoomBox.cs](../../Assets/Scenes/Sandbox/Duy/Room/DuyRoomBox.cs) 80 |
| C1 | RoomTracking.cs | 558 → 443 | [RoomDiagnostics.cs](../../Assets/_Project/XR/RoomTracking/RoomDiagnostics.cs) 38, [RoomPreviewView.cs](../../Assets/_Project/XR/RoomTracking/RoomPreviewView.cs) 136 |

Ba tệp gốc còn 1.111 dòng. Bảy tệp mới có 592 dòng. Tổng mã chạy tăng 171 dòng, chủ yếu để phân chia trách nhiệm và truyền dữ liệu giữa các lớp. Hai lớp hiển thị dài hơn dự tính vì bao gồm cả khởi tạo giao diện và trạng thái cập nhật.

- **Kiểm thử trước khi tách** đạt 387/387 ca EditMode. Sau khi tách, cả hai lượt chạy trước khi dựng Main 3DoF và 6DoF đều đạt 404/404, gồm đủ 387 ca cũ và 17 ca mới. Bộ phân tích Python đạt 19/19.
- [RoomViewTests.cs](../../Assets/Scenes/Sandbox/Duy/Tests/RoomViewTests.cs) kiểm tra thao tác chạm, hủy khi tạm dừng, khoảng cách đến cả hai mắt, thứ tự các mặt và đóng cài đặt mà không lưu. [RoomSessionTests.cs](../../Assets/_Project/XR/Tests/EditMode/RoomSessionTests.cs) kiểm tra nhịp ghi chẩn đoán, thông báo mất mốc và chuyển giữa hai mắt với một màn hình.
- **Đầu ra** gồm hai APK Main 1.1.2 cho ARM64. Đã đối chiếu mã băm, chữ ký, quyền camera, thư viện ARCore và scene nguồn. Bản dựng chỉ chứa Main. Đã chạy kiểm thử Sandbox/Duy trong Unity, chưa xuất APK Sandbox riêng.
- **Còn cần thử thực tế** trên Pixel 4 XL với kính G10. Chưa có số đo FPS, P95 và GC Alloc của v1.1.2.

## Ước tính ban đầu để đối chiếu

Đếm dòng vật lý trong bản làm việc, gồm dòng trống, chú thích và chỉ thị biên dịch. Khoảng ước tính dựa trên thân hàm sẽ chuyển, cộng khai báo lớp, tham số, trạng thái và lời gọi thay thế. Số dòng của tệp gốc là sau khi hoàn thành cả hàng. Dòng mới của test tính riêng. Tổng số dòng có thể tăng khi chia tệp.

| Đợt | Tệp gốc | Hiện tại | Còn lại dự kiến | Tệp hỗ trợ mới và số dòng dự kiến |
|---|---|---:|---:|---|
| A · Đã tách | [VRControlsSettingsUI.cs](../../Assets/_Project/XR/Controller/VRControlsSettingsUI.cs) | 419 | 285–305 | `VRControlsDiagnosticsView.cs` 105–125, `VRRotationSettingsView.cs` 50–65 |
| B · Đã tách | [DuySandbox.cs](../../Assets/Scenes/Sandbox/Duy/DuySandbox.cs) | 555 | 365–395 | `DuyRoomStatusView.cs` 105–125, `DoubleTapDetector.cs` 40–55, `DuyRoomBox.cs` 75–95 |
| C1 · Đã tách | [RoomTracking.cs](../../Assets/_Project/XR/RoomTracking/RoomTracking.cs) | 558 | 420–445 | `RoomDiagnostics.cs` 40–55, `RoomPreviewView.cs` 105–130 |
| C2 · Sau C1 | `RoomTracking.cs` | 420–445 sau C1 | 345–380 | `AndroidRoomCamera.cs` 90–115 |
| D · Tùy chọn | [StereoHeadTracker.cs](../../Assets/_Project/XR/HeadTracking/StereoHeadTracker.cs) | 348 | 325–335 | `HeadPoseMath.cs` 35–45 |
| E · Tùy chọn | [GazeSession.cs](../../Assets/_Project/XR/Gaze/GazeSession.cs) | 298 | 255–270 | `GazeNavigation.cs` 55–70 |
| F · Tùy chọn | [TrackingRecorder.cs](../../Assets/_Project/XR/Measurement/TrackingRecorder.cs) | 247 | 238–245 | `TrackingTrialOptions.cs` 30–45 |

**Phạm vi ước tính lần đầu** gồm 1.532 dòng hiện tại. Dự kiến còn 1.070–1.145 dòng trong ba tệp gốc, thêm 520–650 dòng trong bảy tệp hỗ trợ. Dự trù thêm 90–150 dòng kiểm thử trong các bộ test hiện có, chủ yếu cho biên thao tác chạm, đặt hộp, trạng thái mất mốc và bố cục hai mắt. Không tách tiếp chỉ để đạt một số dòng cụ thể.

**Lý do để D, E, F sau.** Ba hàm toán hướng đầu chỉ chiếm khoảng 27 dòng và phải giữ chữ ký công khai. Hai hàm điều hướng chiếm khoảng 45 dòng nhưng có trạng thái liên quan tới chọn bằng ánh nhìn. Tách tùy chọn đo chỉ giảm khoảng 2–9 dòng ở tệp gốc. Chỉ nên làm khi cần kiểm thử hoặc tái sử dụng độc lập.

## Mốc so sánh và phạm vi

- Tính số dòng ở bản làm việc hiện tại. Đối chiếu lịch sử Git của `Nhoc-To` với phân công XR và Sandbox/Duy. Các tệp bên dưới nằm trong `Assets/_Project/XR/` trừ khi ghi rõ đường dẫn khác.
- Bản v1.1.1 được dựng từ `8251771` cộng mã Core, XR, UI và công cụ tại máy. Hai lần chạy EditMode đều đạt 387/387. Chỉ checkout commit trên sẽ thiếu thay đổi G10 và Main 6DoF chưa commit. Ghi lại danh sách tệp, diff và các tệp mới, kể cả `.meta` Unity đã sinh, để tạo mốc riêng cho phần của Duy. Không gom thay đổi khác của nhóm vào cùng commit.
- Giữ cặp APK và biên nhận ngoài đường dẫn xuất trước khi thử build lại. Script Main xuất theo phiên bản và thêm thư mục theo mã băm nếu trùng tên. Dùng bản sao dự án riêng, nhánh riêng và thư mục đầu ra khác cho từng đợt. Xem [kiểm kê APK](xr-apk-retention.md).
- Cả hai script build dùng bản sao tạm, lấy scene ở HEAD và đồng bộ các tệp C# trong Core, XR, UI và Sandbox/Duy để tránh thiếu phụ thuộc khi chưa commit.
- Ghi kết quả thực tế trên Pixel cho cả hai bản v1.1.1 theo bảng cuối. Kết quả đo ở Main 0.9.x không đại diện cho bản này.

## Phần việc từng đợt

### A · Giao diện tay cầm

- Chuyển `DrawLiveCheck` và nhóm `DrawTravel` đến `DrawLamp` sang `VRControlsDiagnosticsView` (dòng 296–318 và 338–408). Giữ lấy mẫu, đăng ký Input System và xóa dữ liệu hành trình tại lớp gốc.
- Tách `DrawRotationSettings` (251–295) sang `VRRotationSettingsView` trong lần sửa kế tiếp. Cả hai lớp ở thư mục Controller, dùng chung `VRControlsGui` và bản nháp hiện có. Đóng mà không lưu phải giữ cấu hình cũ. Thử đổi gán nút, chọn chế độ xoay và khôi phục mặc định.

### B · Sandbox của Duy

- Tách tạo nhãn hai mắt trong `EnableRoomView`, định dạng số mặt đã xem và `ShowRoomStatus` (292–351) sang `DuyRoomStatusView`. Giữ nhịp cập nhật 0,2 giây.
- Tách `ReadDoubleTap` và `ResetTouches` (369–402) sang `DoubleTapDetector`. Lớp mới nhận mẫu chạm và thời gian. Lớp gốc quyết định căn hướng và xóa trạng thái khi tạm dừng.
- Tách phần đặt hộp, quan sát các mặt và vẽ dấu chiều sâu (224–289 cùng phần tạo dấu trong `EnableRoomView`) sang `DuyRoomBox`. Giữ kiểm tra khoảng cách tối thiểu 0,7 m với cả hai mắt. Chỉ lớp gốc điều phối lưu lựa chọn và phát sự kiện. Giữ `Register`, `Connect`, vòng đời scene và các hàm được nút gọi ở lớp cũ. Các lớp mới chỉ nằm trong `Assets/Scenes/Sandbox/Duy/`.

### C1 · Trạng thái và hình ảnh 6DoF

- Tách `LossHint` và điều kiện ghi chẩn đoán trong `Poll` sang `RoomDiagnostics`. So đúng thông báo, thứ tự và tần suất ghi khi khung hình hợp lệ, cũ, mất dấu hoặc phục hồi.
- Chuyển phần tạo giao diện trong `Awake`, `Show`, `ShowGrid`, `LayoutPreview` và cập nhật nhãn hai mắt sang `RoomPreviewView`. Tâm ảnh vẫn lấy từ `StereoControl`. Kiểm tra đổi độ phân giải, một màn hình và hai mắt. Giữ texture, bộ đệm, quyền camera, `Poll`, `Center` và `Commit` tại lớp gốc.
- Dừng ở đây để thử trên máy. Tệp gốc còn hơn 400 dòng vì phần thu nhận dữ liệu Android và xử lý phiên vẫn đi cùng nhau.

### C2 · Camera Android, duyệt riêng

Tách phần truy cập Android trong `EnsureSession`, `OpenCamera`, `SuspendCamera` và `CloseCamera` sang `AndroidRoomCamera`. Chỉ một lớp sở hữu và giải phóng tài nguyên JNI. Giữ thứ tự gọi từ `StereoHeadTracker`, giao thức Java, `RoomSession.CameraGate`, `FrameMonitor`, `RoomPoseSpace` và điều kiện `NeedsOrigin`. Thử cả hai thứ tự pause/focus, từ chối quyền, mất và tìm lại mốc. Không tự đưa mô hình về trước mặt khi phục hồi. Nếu không thử được trên Pixel, giữ kết quả C1.

### D, E, F · Chỉ làm khi có nhu cầu riêng

- **D** chuyển `IsLandscapePose`, `TryGetNeutralPose` và `TryGetYawCorrection` sang `HeadPoseMath`. Giữ các hàm công khai cũ làm điểm gọi. Bảo toàn trục, ngưỡng, thứ tự nhân quaternion, thao tác chuyển tối và sự kiện căn hướng.
- **E** gom `Neighbour` và `ReadDirection` (159–203) vào `GazeNavigation`. Giữ `StepInput`, `Step`, ưu tiên nút, bộ đếm nhìn giữ và điều kiện nhả cần ở phiên hiện tại.
- **F** tách riêng việc chọn chế độ và giới hạn tham số trong `CheckTrialRequest`. Lớp gốc vẫn đọc Android Intent, xử lý yêu cầu lặp, điều phối bài đo và gọi `TrackingSeries` để ghi CSV.

## Những tệp để riêng

- `UI/ControlPanelController.cs` dài 944 dòng, trong đó 202 dòng ở HEAD mang tên tác giả Nhoc-To theo Git blame. `UI/GazeButton.cs` có 38/344 dòng. Hùng phụ trách UI. Nếu cùng làm, chỉ xem xét cụm `ChangeMode`, `RefreshModes`, `ToggleLayout` cùng các kiểm thử liên kết XR trong một thay đổi riêng. Để nguyên phần nhập hàm, mặt phẳng và Graphing.
- `RoomSession.cs` (249 dòng) đã có kiểm thử chuyển trạng thái. Giữ nguyên khi tách RoomTracking. `RoomSessionTests.cs` (383 dòng) có thể chia sau thành nhóm vòng đời camera, chất lượng khung hình và phục hồi mốc. Đối chiếu từng ca và mọi tham số trước sau, tránh bỏ sót khi đổi tên bộ test.
- Giữ nguyên cấu hình quang học và mã Editor thử G10 trong đợt này. Kiểm tra APK vẫn không có bảng căn kính. Bảng thử tay cầm và căn hướng trong Sandbox là chức năng riêng.

## Quy tắc bảo toàn dự án

1. Giữ tệp, tên lớp, namespace, GUID và mọi `MonoBehaviour` gắn với scene hoặc prefab. Bảo toàn `SerializeField`, `FormerlySerializedAs`, `MovedFrom`, `DefaultExecutionOrder`, phương thức Unity, sự kiện và chữ ký công khai. Không sửa tay scene, prefab, `.meta`, ProjectSettings hoặc khóa package.
2. Lớp hỗ trợ C# ở cùng module và assembly. Ưu tiên lớp thường, không thêm component phải gán Inspector. Giữ điều kiện `UNITY_ANDROID`, `UNITY_EDITOR` và `SLICEVR_MAIN_ROOM` đúng phạm vi. Unity tự sinh `.meta` cho tệp mới, đưa cùng mã khi commit.
3. Viết test ghi nhận hành vi hiện tại trước, sau đó mới tách. Không kết hợp tách mã với sửa thuật toán, đổi ngưỡng, đổi UI hoặc đổi định dạng CSV. Không thêm tìm kiếm component, LINQ hoặc cấp phát lặp mỗi frame.
4. Mỗi phần tách có commit riêng. Nếu kết quả khác, dừng tích hợp và hoàn tác riêng commit đó trên nhánh thử. Giữ nguyên thư mục làm việc hiện tại và APK đã xác nhận.

## Kiểm tra để chấp nhận từng đợt

| Phạm vi | Điều kiện đạt |
|---|---|
| Tự động | Chạy toàn bộ EditMode trước và sau. Giữ đủ 387 ca nền và các ca mới, không bỏ qua ca lỗi. Đối chiếu các nhóm Tracking, VRControls, GazeSession, StereoOptics, StereoCalibration, OpticalPanel và RoomSession. Với thay đổi ghi dữ liệu chạy cả test Python trong `Tools/DuyAndroid`. |
| Tích hợp | Build hai biến thể bằng `Build-Main.ps1 -Test` và `Build-Main.ps1 -Room -Test` từ bản sao riêng. Không Missing Script hoặc mất tham chiếu. Chỉ Main 6DoF có ARCore và quyền camera. Đợt liên quan Sandbox chạy thêm `Build-Duy.ps1` và `Build-Duy.ps1 -Room` bằng hai thư mục dựng riêng. |
| Pixel 4 XL + G10 | Mở từng bản, thử căn hướng, stereo bật/tắt, đổi một màn hình và hai mắt. Tâm kính 64,5 mm, vùng ảnh 144 mm, lệch X/Y bằng 0. Không còn căn kính trong Cài đặt. Dùng riêng nhìn giữ để chọn hàm, đổi trục cắt, đổi c và xem bảng 2D. Không chọn kép khi đổi chế độ hoặc trở lại sau pause. |
| Riêng 6DoF | Quét phòng, tạo mốc, theo dõi, mất và tìm lại mốc, khóa/mở máy và thử đường lui 3DoF khi camera không dùng được. Ghi log và so sánh vị trí trước sau. Chỉ thử đi lại khi cầm điện thoại và nhìn rõ đường. |
| Hiệu năng | Cùng máy, tần số màn hình, cảnh và thao tác. Đo 3 lượt 30 giây mỗi bản trước và sau, so FPS, P95 thời gian khung hình và GC Alloc mỗi khung. Nếu phát sinh cấp phát thường xuyên hoặc P95 xấu đi lặp lại ngoài dao động nền, đo lại và chưa gộp. |

Chỉ gộp khi các kiểm tra liên quan đạt và người phụ trách xác nhận trên kính. Ghi kết quả, phiên bản, mã băm APK và commit để có thể tái hiện.
