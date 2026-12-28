# SliceVR — Kế hoạch thử nghiệm Room 6DoF trên Pixel 4 XL

Ngày 28/12/2026. Nhánh local `feat/xr-room-6dof` tách từ [main tại 2e766bc](https://github.com/navihat/sliceVR/commit/2e766bc4b97a96f8a4ea5bb1f5599920bc97312c) sau khi hợp nhất [PR #8](https://github.com/navihat/sliceVR/pull/8). Đã cập nhật Room 0.2.1 trong sandbox Duy. Xem [hướng dẫn thử, hiệu chuẩn và trạng thái kiểm chứng](xr-room-runbook.md). Dấu tích P1–P3 thể hiện phần triển khai hoặc kiểm thử tự động. Các số đo trên kính và lộ trình thật vẫn để sau.

## Quyết định đề xuất

Giữ **Main 3DoF** cho buổi thử và bài nộp. Dùng **Room 6DoF** làm ứng dụng nghiên cứu cài song song. Câu hỏi cần trả lời là khi dịch điện thoại 30 cm, đồ thị có giữ đúng mốc phòng, bảng còn dễ chọn và hình có ổn định khi quay tại chỗ hay không.

Theo [quyết định nhóm](../decisions/DECISIONS.md) và [Sprint 3](../sprints/sprint-03.md), ngày 28/12 ưu tiên hoàn thiện Main, 29/12 thử với người dùng, 30/12 làm báo cáo và trình bày. Trước hạn nộp chỉ ưu tiên kiểm tra bản dựng, đo đối chứng Main và lưu kết quả. Khôi phục Room sau mốc này hoặc khi nhóm dành được thời gian riêng. Không đưa Room vào tiêu chí hoàn thành Main.

- **Chọn ARCore** cho Pixel 4 XL vì đã có bản thử chạy được trên máy và [Google liệt kê thiết bị hỗ trợ](https://developers.google.com/ar/devices). Camera sau cần nhìn thấy môi trường. Khi camera bị che, bị từ chối quyền hoặc thiếu dịch vụ AR, cho phép dùng 3DoF với thông báo rõ ràng.
- **Giữ phạm vi nhỏ.** Chưa cần Depth API để đo chuyển động, Vuforia, OpenVINS, ORB-SLAM3, mô hình cổ, dự đoán góc bằng gyro hoặc tích phân gia tốc. Không suy ra bước chân từ ba góc quay.
- **Tách sản phẩm.** Main giữ nguyên giao diện cố định trong phòng, không thêm quyền camera. Room dùng sandbox Duy, gói `vn.slicevr.duy.room`, cờ `SLICEVR_ROOM` và bản sao dựng riêng. Tách cả dữ liệu hiệu chỉnh và kết quả đo theo gói.

## 1. Đối chiếu báo cáo với mã đang có

Tài liệu đầu vào là *Đánh Giá 6DoF Trên Smartphone.docx*, mục 2 và 3. Các số từ mô phỏng chỉ dùng để đặt giả thuyết. Một số trích dẫn trong tài liệu thiếu địa chỉ hoặc trỏ tới tài liệu nội bộ.

| Nội dung cần kiểm tra | Kết quả đối chiếu | Quyết định thực hiện |
| --- | --- | --- |
| Chuyển hệ tọa độ | [RoomTracking cũ](https://github.com/navihat/sliceVR/blob/e9d3344/Assets/_Project/XR/RoomTracking.cs) đã dùng vị trí `(x,y,-z)` và quaternion `(-qx,-qy,qz,qw)`. [Test cũ](https://github.com/navihat/sliceVR/blob/e9d3344/Assets/_Project/XR/Duy/Tests/EditMode/TrackingTests.cs) đã kiểm tra yaw, quét và mẫu lỗi. | Giữ công thức. Thêm kiểm thử xoay ba trục, đổi tư thế lắp và đặt lại gốc. |
| Lệch camera so với mắt | [RoomPose.java](https://github.com/navihat/sliceVR/blob/e9d3344/Tools/DuyAndroid/RoomPose.java) trả tư thế camera tương đối với mốc. Chưa bù tâm mắt. | Đo trên đúng cặp máy và kính. Vector (−5,8, +2,0, +7,0) cm và sai số 6,96 cm tại 45° chỉ là ví dụ hình học. |
| 44,79 FPS trên màn 90 Hz | [StereoHeadTracker](../../Assets/_Project/XR/StereoHeadTracker.cs) yêu cầu 60 FPS. [Unity 6.6](https://docs.unity3d.com/6000.6/Documentation/ScriptReference/Application-targetFrameRate.html) có thể làm tròn xuống 45 FPS. [Android](https://developer.android.com/media/optimize/performance/frame-rate) có thể từ chối đổi tần số quét. | Đối chiếu 60/60, 90/60 và 90/90. Mức trễ 64–70 ms trong báo cáo chưa được đo. |
| Tần số và loại cảm biến | [TrackingRecorder](../../Assets/_Project/XR/TrackingRecorder.cs) lấy hướng Rig trong LateUpdate và kiểm tra AttitudeSensor. CSV chứa một dòng mỗi khung. | Ghi loại cảm biến thực dùng, tách nhịp sự kiện Android, nhịp camera, nhịp cập nhật Rig và nhịp trình hình. |
| Bộ lọc và tay cầm | [DirectionFilter](../../Assets/_Project/XR/DirectionFilter.cs) lọc vectơ đơn vị, dùng độ lớn đạo hàm vectơ theo giây. [VRControlsProfile](../../Assets/_Project/XR/Controller/VRControlsProfile.cs) mặc định nối xung 340 ms, mức tối thiểu 250 ms. | Chưa đổi beta 4 theo đề xuất dành cho độ/giây. So sánh bằng cùng tín hiệu đầu vào. Kiểm tra xung thực của Y1 trước khi đổi cấu hình. |
| Quang học | [Main](../../Assets/Scenes/Main.unity) dùng IPD ảo 64 mm, FOV dọc 80°, chưa bật hồ sơ đo. | Đo quang tâm hai kính, vùng màn hình thực và khoảng mắt–kính. Chênh 7,9 mm trong báo cáo là ước tính khoảng cách hai tâm, không phải giá trị dịch từng mắt. |
| Build | [Scene List trong Git](../../ProjectSettings/EditorBuildSettings.asset) trỏ SampleScene. [Build-Duy](../../Tools/DuyAndroid/Build-Duy.ps1) chỉ dựng sandbox 3DoF. | Xác minh cảnh theo từng APK. Khôi phục chức năng chọn Room có điều kiện, tránh phục hồi nguyên trạng các tệp cũ. |

## 2. Kiểm chứng lại sáu lượt đã ghi

Nguồn là các tệp CSV của Main 0.9.4 trong `Builds/DuyTracking/Main-0.9.4` và thư mục con `Drift`. Đã kiểm tra 20.176 mẫu có tín hiệu, thời gian tăng trong từng lượt, khớp số dòng trong sáu tệp tóm tắt. Máy đứng trên giá, màn hình 90 Hz, cắm USB. Giữ [nhật ký gốc](research-notes.md) để so sánh.

| Lượt trôi 120 giây | Đầu–cuối (°/phút) | Hồi quy theo thời gian (°/phút) | Lệch tuyệt đối lớn nhất so với đầu lượt (°) |
| --- | ---: | ---: | ---: |
| 1 | +0,851120 | +0,940683 | 1,705108 |
| 2 | +0,331808 | +0,318405 | 0,665729 |
| 3 | +0,044289 | +0,034671 | 0,096399 |

Khớp đường thẳng `yaw_deg = a + b × t_s` trên toàn bộ mẫu mỗi lượt, báo cáo `60 × b`. Tổng thay đổi trong ba cửa sổ là +2,454656°. Từ mẫu đầu tới mẫu cuối toàn phiên là +2,508709° khi tính cả các khoảng chờ. Trung bình 0,409°/phút mô tả **ba lượt liên tiếp**, chưa đại diện cho trạng thái ổn định. Chưa tách được ảnh hưởng của nhiệt, USB hay thuật toán hợp nhất cảm biến.

| Lượt rung trên giá 30 giây | RMS gốc sau khử xu hướng (°) | RMS lọc sau khử xu hướng (°) | P95 gốc (°) | P95 lọc (°) | RMS giảm |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1 | 0,007764 | 0,007485 | 0,015211 | 0,014495 | 3,60% |
| 2 | 0,007742 | 0,007525 | 0,014456 | 0,013990 | 2,81% |
| 3 | 0,007525 | 0,007422 | 0,013082 | 0,012943 | 1,37% |

Với từng chuỗi `raw_xyz` và `filtered_xyz`, tính yaw liên tục từ atan2(x,z), góc nâng từ atan2(y,√(x²+z²)), đổi sang độ. Trừ đường hồi quy riêng theo thời gian trên từng góc. Với hướng gần ngang, lấy căn tổng bình phương hai phần dư làm góc lệch gần đúng. Tính RMS và P95 theo hạng làm tròn lên. Cả bốn cột góc trong bảng đều đã khử xu hướng.

**RMS trung bình giảm khoảng 2,61%** từ 0,007677° xuống 0,007477°. Mức 68% trong mô phỏng chưa tái hiện trên tín hiệu này. Không suy ra chất lượng khi đeo kính từ mẫu trên giá hoặc chỉ từ tỉ số P95/RMS. Chưa có kết quả đo vị trí thực cho Room.

## 3. Thứ tự thực hiện trên nhánh riêng

Các mã dưới đây là công việc đề xuất cho Duy, chưa thay đổi phân công Sprint 3. P0 và P1 có thể bắt đầu độc lập. P2 cần APK từ P1 và số đo lắp máy. P3 cần P2. Chỉ chạy nghiệm thu P4 khi P0–P3 đã qua kiểm tra.

### P0 — Chuẩn hóa phép đo Main

Đã thực hiện P0 trên bản thử Main 0.9.5. Xem [kết quả, lệnh dựng và cách chạy lại](xr-p0-pixel.md). P0.1 dùng danh sách cảnh riêng của BuildPipeline, đã xác nhận cảnh đang chạy từ JSON trên Pixel. Cấu hình dùng chung trong Editor vẫn giữ nguyên. P0.2 ghi trạng thái mất tín hiệu tư thế 3DoF. Sự kiện mất mốc ARCore và tần số camera sẽ bổ sung khi triển khai Room ở P1–P3.

- [x] **P0.1, kiểm tra bản dựng.** Trong Unity, Duy mở Build Profiles → Android → Scene List, kiểm tra `Assets/Scenes/Main.unity` là cảnh đầu tiên được bật cho bản Main. Nếu cần đổi cấu hình dùng chung, báo nhóm rồi thực hiện trong Editor và tách commit. Ghi commit, phiên bản, tên gói, cảnh khởi động, kiến trúc, quyền và cấu hình hiển thị thực tế của từng APK.
- [x] **P0.2, ghi dữ liệu.** Giữ nguyên định dạng CSV của [TrackingSeries](../../Assets/_Project/XR/TrackingSeries.cs). Thêm tệp thông tin phiên và luồng sự kiện riêng trong bản đo, ghi loại và tên thiết bị Input System đang dùng, trạng thái cảm biến, thời gian từ khi mở, pin, nhiệt, USB, tần số quét, lúc mất mốc và căn lại. Không lưu ảnh camera, mã máy hay danh tính người dùng.
- [x] **P0.3, cảm biến.** Nếu có, ghi đồng thời Rotation Vector, Game Rotation Vector và gyro chưa hiệu chuẩn. Tính Hz từng loại từ [SensorEvent.timestamp](https://developer.android.com/reference/android/hardware/SensorEvent#timestamp) theo ns. Đo độ lệch đồng hồ với Unity trước khi đối chiếu. Chỉ xem xét [quyền lấy mẫu tần số cao](https://developer.android.com/develop/sensors-and-location/sensors/sensors_overview) khi thực sự cần vượt 200 Hz qua listener trên Android 12+ với target API 31+. Thiếu dữ liệu thì ghi rõ, không tự chuyển nguồn giữa lượt.
- [x] **P0.4, công cụ phân tích.** Tạo lệnh đọc CSV ngoài Unity, xuất bảng ở mục 2, thêm độ lệch chuẩn sai phân bậc một theo trục và khoảng cách thời gian giữa các mẫu. Kiểm thử bằng tín hiệu hằng, dốc đã biết, yaw qua ±180°, dấu thời gian trùng và lượt có Recenter. Tách lượt hỏng, ghi lý do, không thay tệp gốc.

**Hoàn thành khi** có thể tái tạo bảng trên trong sai số làm tròn, phân biệt bốn nhịp đo và chạy Main từ bản dựng sạch mà không cần quyền camera.

### P1 — Tái lập Room ở đúng cấu trúc hiện tại

- [x] Tham chiếu [bản e9d3344](https://github.com/navihat/sliceVR/tree/e9d3344) và [commit gỡ ARCore](https://github.com/navihat/sliceVR/commit/d0eac1e992cf450c9614a5b9449a1a1b8aab5c9e). Chuyển có chọn lọc `RoomPose.java`, `RoomPreview.java`, manifest và phần dựng AAR sang `Tools/DuyAndroid`. Thử lại với thư viện 1.45.0 của bản cũ trước khi cân nhắc nâng phiên bản. Luôn dùng thư mục dựng riêng cho từng biến thể.
- [x] Dùng [DuyDeviceBuild](../../Tools/DuyAndroid/DuyDeviceBuild.cs) với `Assets/Scenes/Sandbox/Duy.unity`. Đặt logic Android và đổi hệ trục trong `SliceVR.XR`, phần bảng thử trong `SliceVR.Sandbox`. Giữ một nơi cập nhật Rig là StereoHeadTracker. Nguồn Room chỉ cung cấp tư thế, thời gian, trạng thái và lý do mất mốc. Không thêm phụ thuộc XR → UI hoặc Graphing.
- [x] Khi mở Room, kiểm tra dịch vụ AR và quyền camera. Khôi phục ảnh quét, đường bao mặt phẳng, một mốc trong phiên và hướng dẫn tiếng Việt. Dùng điều kiện cũ làm đối chứng gồm nhận mặt phẳng ít nhất 2 giây và ổn định 0,6 giây trong 3°. Từ bản 0.2.1, cho phép vào khi camera và anchor theo dõi liên tục 3 giây dù chưa thấy đa giác, vẫn yêu cầu giữ ngang và ổn định. Phân biệt tần số ảnh xem trước tối đa 20 Hz với tốc độ camera.
- [ ] Đọc [danh sách cấu hình ARCore](https://developers.google.com/ar/develop/java/camera-configs) trước khi khởi chạy phiên. Ghi kích thước ảnh, texture, dải FPS, [chế độ lấy nét](https://developers.google.com/ar/reference/java/com/google/ar/core/Config.FocusMode) và thời gian khung camera thực. So cấu hình mặc định với 60 FPS nếu có, giữ cấu hình tương thích khi không có. Chưa giả định Room cũ chạy 30 FPS. Thay từng yếu tố riêng.

**Hoàn thành khi** APK Room và Main cài song song, chỉ Room yêu cầu camera. Duy 3DoF vẫn dựng được. Từ chối quyền, tạm dừng, tiếp tục hoặc máy thiếu ARCore đều có đường quay về 3DoF. Kiểm tra gói bằng `aapt dump badging` và xác nhận cảnh khởi động trên máy.

### P2 — Hiệu chuẩn tâm mắt và kiểm tra hình học

- [ ] Đo vị trí tâm camera đang dùng so với trung điểm hai mắt trong tư thế Landscape Left. Ghi đơn vị mét, chiều trục, vị trí lắp, độ bất định và phiên bản hồ sơ. Ghi riêng khoảng cách hai thấu kính, IPD ảo và tâm chiếu. Dùng lưới kiểm tra nét giữa/rìa từng mắt trước khi thử dịch tâm chiếu hoặc khử méo.
- [x] Với [tư thế camera theo hướng màn hình](https://developers.google.com/ar/reference/java/com/google/ar/core/Camera#getDisplayOrientedPose()), đổi cả vị trí và góc sang Unity. Gọi `r` là vectơ từ tâm mắt tới camera trong trục cục bộ đã quy đổi. Tính `eye(t) = camera(t) − R(t) × r`, rồi `rig(t) = heading × (eye(t) − eye(0))`. Hai mắt được tách theo IPD sau bước này. Khi căn lại Room, lấy lại cả gốc mắt và hướng trong lúc màn hình tối.
- [x] Kiểm thử quay đồng thời ba trục với ma trận đối chiếu `S R S`, `S = diag(1,1,−1)`. So sánh hướng, chấp nhận q và −q. Thử r = 0, camera quay quanh tâm mắt cố định, tịnh tiến thuần, căn lại tại vị trí khác và mẫu không hợp lệ. Kiểm tra sai số tính toán trên dữ liệu tổng hợp trước khi dùng thước.
- [x] Giữ [Duy UI](../../Assets/Scenes/Sandbox/Duy/DuySandbox.cs) theo vị trí tâm mắt, độc lập với góc quay của Rig. Hộp đứng ở mốc phòng, ban đầu cách trước 1,90 m và cao hơn 0,08 m. Chạy lại [RoomViewTests](../../Assets/Scenes/Sandbox/Duy/Tests/RoomViewTests.cs) với dịch chuyển ±0,40 m, kiểm tra hai mắt, ẩn/hiện bảng, chọn bằng gaze và căn lại. Main giữ nguyên hành vi hiện có.

### P3 — Mất mốc, tìm lại mốc và tương tác

- [x] Xây chuỗi trạng thái quét → theo dõi → mất ngắn → tìm lại → xác nhận. Mốc thử ban đầu là 300 ms khung camera không đổi, tối đa 0,5 giây giữ vị trí khi mất ngắn, 0,6 giây tín hiệu ổn định trước khi trở lại. Đây là tham số thử, chưa phải cấu hình nghiệm thu.
- [x] Khi mất mốc, hủy lượt nhìn giữ, khóa lệnh mô hình từ cả gaze và tay cầm, báo dừng di chuyển. Chỉ bù góc bằng IMU nếu đã căn hai hệ tại mẫu hợp lệ cuối và góc liên tục. Nếu không, chuyển tối ngay sang hướng dẫn tìm mốc. Không suy diễn dịch chuyển hay tự kéo camera về vị trí cũ.
- [x] Khi tìm lại, ghi độ nhảy vị trí và góc. Nếu gián đoạn, giữ màn hướng dẫn, để người dùng xác nhận bằng nhìn giữ ở lớp riêng và chuyển tối rồi tiếp tục với gốc cũ khi anchor còn hợp lệ. Xử lý cả mất quyền, chuyển nền và hết phiên. Không tự khởi động lại bộ đếm chọn nút cũ.
- [ ] Kiểm tra chuyển giữa Nhìn giữ, Kết hợp, Tay cầm, ngắt Y1, Tab và cần gạt. Ghi số lần bấm đơn bị lặp, bấm đôi bị gộp, hủy nhìn giữ và chọn nhầm. Mọi chức năng chính phải dùng được khi không nối tay cầm.

**Hoàn thành khi** các test trạng thái, phép đổi trục và hình học đều qua, không phát lệnh khi mất mốc và không xuất hiện chuyển động camera ngoài ý muốn. Chạy lại toàn bộ EditMode từ bản sạch. Mốc 246/246 là kết quả trước thay đổi của PR #8.

## 4. P4 — Kịch bản đo và tiêu chí ra quyết định

**Điều kiện chung.** Ghi ánh sáng, đặc điểm bề mặt, trạng thái nhiệt, nguồn điện và phiên bản ứng dụng. Dùng ADB qua Wi-Fi và rút USB nếu có thể, ghi riêng lượt dùng cáp. Chỉ thử chuyển động thật khi cầm máy, nhìn rõ khu vực trống. Khi đeo Shinecon, ngồi tại chỗ. Không thử đi bộ khi tầm nhìn bị che. Không căn lại giữa một lượt đo vị trí.

### Main và các phép đo dùng chung

| Phép đo | Cách làm | Cách dùng kết quả |
| --- | --- | --- |
| Trôi yaw | Chạy `drift` theo [hướng dẫn ADB](research-notes.md). Hiện lệnh tạo ba lượt liên tiếp, cần thêm tùy chọn một lượt và thời gian chờ. Làm 3 phiên khởi động độc lập ở điều kiện đầu tương đương, mỗi phiên đo 120 giây sau khi mở và 120 giây từ phút thứ 5. | Ghi thời gian thực từ lúc mở, nhiệt độ và nguồn cảm biến. So theo cặp đầu phiên và sau 5 phút, báo cáo cả hồi quy lẫn đầu–cuối. Chờ 5 phút không tự chứng minh đã ổn định nhiệt. |
| Rung và gaze | `jitter-static` trên giá và `jitter` khi ngồi đeo kính, mỗi loại 3 × 30 giây. Thử cùng kịch bản chọn nút ở 0° và dung sai suy ra từ P95 trên kính, có và không lọc. | Giữ thời gian 1,5 giây. So RMS, P95 trước/sau khử xu hướng, độ trễ khi đổi hướng, số hủy và chọn nhầm trên cùng số lần thử. Chỉ đổi mặc định khi không tăng chọn nhầm. |
| Hiển thị | So các cặp Hz/FPS ở mục 1 trên cùng cảnh và độ phân giải. Ghi SurfaceFlinger trong 3 × 30 giây, cả đứng yên và khi đổi hàm. Nếu cần mới thử render scale 0,85 rồi 0,75 trên bản riêng. | Báo cáo trung vị, P95, P99 thời gian khung, số khung trễ và Hz thực. Ưu tiên đạt mục tiêu 60 FPS bền vững, đọc rõ nhãn và hệ trục. |
| Độ trễ chuyển động tới hình ảnh | Dùng máy thứ hai quay đồng thời dấu trên giá xoay và màn hình ở 240 FPS nếu có. Lặp ít nhất 10 lần mỗi cấu hình. Đếm khung từ chuyển động đầu tiên đến phản hồi đầu tiên. | Quy đổi theo tốc độ quay thực, khoảng 4,17 ms/khung ở 240 FPS. Ghi trung vị, khoảng dao động và độ phân giải phép đo. Khi thiếu thiết bị để trạng thái chưa đo. |

### Bốn bài đo riêng cho Room

Mỗi bài hình học lặp ít nhất 3 lần trên cùng lộ trình, ghi rõ sai số đặt mốc. Đối chiếu trước và sau bù camera trên cùng dữ liệu. Các ngưỡng bên dưới là **đề xuất cho nguyên mẫu**, nhóm chưa phê duyệt.

| Bài | Cách thử cầm tay hoặc trên giá | Chỉ số và điều kiện đánh giá |
| --- | --- | --- |
| R1. Quay cố định | Đặt trục quay của giá đi qua tâm mắt mô phỏng. Xoay 0°, ±45°, ±90°, về 0°. Giữ từng góc, ghi vị trí camera và tâm mắt. | Độ dịch tâm mắt lớn nhất so với gốc, mục tiêu ≤ 2 cm. Không dùng cổ người làm trục chuẩn. |
| R2. Dịch theo thước | Giữ hướng cố định, đi qua 0 → 30 → 60 → 30 → 0 cm trên từng trục X/Y/Z. | Sai số tại từng mốc, sai lệch ngang trục và tỉ lệ đo/thực ở mốc khác 0. Mục tiêu sai số vị trí ≤ 2 cm. |
| R3. Vòng kín | Cầm máy theo hình vuông cạnh 1 m, trở về cùng vị trí và hướng. Báo riêng lượt mất mốc. | Sai số khép vòng FDE bằng khoảng cách giữa hai vị trí đầu và cuối. Mục tiêu ≤ 5 cm. Chưa tính sai số toàn quỹ đạo ATE/RPE khi thiếu quỹ đạo chuẩn đồng bộ. |
| R4. Mất mốc và nhiệt | Chạy 10 phút với cảnh nhiều chi tiết, tường trơn, quay nhanh và trở lại vùng cũ. Đánh dấu thời điểm từng tình huống. | Ghi số lần và phần trăm thời gian mất mốc, thời gian tìm lại, lần không khôi phục, độ nhảy, P95/P99 khung hình và nhiệt theo phút. Yêu cầu không có chọn nhầm khi mất mốc và không tự dịch chuyển góc nhìn. |

**Cách kết thúc thử nghiệm.** Lưu CSV, APK và video ngoài Git. Đưa bảng tổng hợp ẩn danh, mã commit và giới hạn đo vào tài liệu nhánh. Nếu thiếu số đo thiết bị, có lỗi gaze, giật khi tìm mốc hoặc chưa đạt tiêu chí, tiếp tục dùng Main và giữ Room ở mức nghiên cứu. Khi đạt, trình nhóm kết quả trước khi đề xuất PR riêng, không tự đổi phạm vi 3DoF của bài nộp.

**Thứ tự commit dự kiến** sau bản kế hoạch này

1. `test(xr): validate drift and detrended jitter metrics`
2. `feat(xr): record sensor sources and frame timing for controlled trials`
3. `feat(xr): restore the isolated Room build for Duy`
4. `feat(xr): calibrate the camera offset from the eye midpoint`
5. `feat(xr): handle tracking loss and explicit room recovery`
6. `docs(xr): record Pixel 4 XL room benchmarks and limitations`
