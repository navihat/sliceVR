# Duy · Thử bảng Hùng với hộp đồ thị ngày 26/12

**Mở Assets/Scenes/Sandbox/Duy.unity và bấm Play.** Trong Editor, DuySandbox nạp LabControlRig từ prefab của Hùng rồi lắp hộp và hai bảng vào bộ nhớ. Dừng Play sẽ trả scene về trạng thái ban đầu. Chưa có thay đổi lưu vào Main, prefab hay cấu hình build.

## Phạm vi đã chọn

Nguồn đối chiếu gồm [Sprint 3](sprint-03.md), bản mô tả XR, workbook v2 (6 sheet, 26 dòng BTN ở bảng 3) và CSV v3 (chỉ có bảng 5 về rủi ro). V2 mô tả thêm bài học khối tròn xoay, POE và buồng lái. Với bài mặt cong của nhóm, ưu tiên nhìn giữ 1,5 giây, lọc xung 0,34 giây, chuyển tối 0,3 giây. Hoãn chuyển chế độ bằng nhấn đúp, tổ hợp giữ, dịch chuyển, bài tập và buồng lái. Mọi thao tác chính có đường nhìn giữ.

| Thao tác | Nhìn giữ | Tay cầm Y1 ở @+C hoặc Editor |
| --- | --- | --- |
| Chọn | Nhìn 1,5 giây, rời nút trước khi chọn lại | Cò trên hoặc Space. Cò dưới hoặc Tab chỉ chuyển tiêu điểm |
| Hàm và trục | Bảng hàm bên trái và X/Y/Z dưới mô hình | C đổi trục lần lượt. Tab rồi chọn được mọi nút đang bật |
| Đổi c | c − hoặc c +, mỗi lần 0,25 | Trái/phải hoặc A/D, lặp sau 0,4 giây |
| Xoay mô hình | Trái/phải 45° của Hùng, bốn mũi tên của Duy cho yaw và pitch | Lên/xuống hoặc W/S xoay theo nấc. Box Mode chuyển cần sang yaw và pitch |
| Xoay liên tục | Bốn mũi tên ở Smooth, dừng khi rời | Box Mode và Smooth dùng tốc độ đã hiệu chỉnh |
| Zoom và reset | − hoặc + đổi 10% tỉ lệ gốc. Gốc trả cả tỉ lệ và góc ban đầu | Tab và Chọn |
| Căn IMU | Nút của Hùng hoặc Căn IMU của Duy. Đưa đầu về tư thế thẳng trong 2 giây đếm ngược | Nút đã gán trong Hiệu chỉnh → Gán nút → Căn IMU hoặc chạm nhanh hai lần. Khóa lúc đo |
| Hiệu chỉnh | Bên phải Căn IMU. Gán nút rồi nhìn giữ LƯU & VÀO VR để tiếp tục với cùng đồ thị | Tab và Chọn. Khóa lúc đo và lưu CSV |
| Stereo | Nút Stereo ở một trong hai bảng | Tab và Chọn |

Phím C đổi trục chỉ khi chưa được gán cho Tab, Chọn hoặc Căn IMU. GazePointer xử lý Tab và Chọn. VRParkShortcutBridge dùng sự kiện OnD cho phím Căn IMU đã lưu, mặc định là buttonEast trên Android.

## Bố trí và giới hạn

- GraphBoxContainer ở trước Rig 1,90 m, cao hơn tâm mắt 0,08 m. Graph, ba trục, mặt cắt và đường cắt cùng nằm trong hộp. Tỉ lệ Graph là 0,098, kích thước hộp 0,70 × 1,00 × 0,70 m. Bảng trái và phải lệch khoảng 34°. Bảng Duy nằm phía dưới để tránh đè lên các nút cắt.
- GraphBoxManipulator chỉ thay đổi localRotation và localScale của gốc hộp. Yaw quay vòng, pitch giới hạn ±75°, zoom từ 0,65 đến 1,35 lần. Tính bán kính qua các đỉnh sau biến đổi, lấy mắt gần hơn và giới hạn sao cho khoảng hở ít nhất 0,5 m. Nếu thiếu chỗ thì ưu tiên khoảng hở. Cần đặt tâm hộp xa hơn 0,5 m ngay từ đầu. Không gắn lên Rig.
- GraphBoxWireframe tạo một mesh 12 thanh, 144 tam giác, không collider, layer Ignore Raycast. Viền đổi từ xanh sang vàng khi thao tác. Không dựng lại mesh mỗi frame. Chưa đo FPS hay GC trên Android.
- DuyLabBackend nằm riêng ở Sandbox. SurfaceRenderer vẽ mặt bằng NCalc trên miền của từng hàm. Tắt SliceRenderer tự chạy ở bản lab, dùng các đoạn từ MockLabBackend của Hùng cho cả hình 2D và đường 3D. Đây là phép thử nối UI, đặc biệt đường đồng mức dùng lưới 32 × 32 của bản thử. Cần đối chiếu các mức suy biến và thay bằng dữ liệu của Thái tại S3-07/08. Hai nút ẩn nửa mặt và tô độ cao khóa cho đến khi có shader thật.

## Từ thử nghiệm tới bản nộp

1. **Thử Duy trên máy.** Dùng chuột phải nhìn giữ Paraboloid → Z → c + bốn lần. Kiểm tra đường tròn bán kính 1, quay, thu phóng, Gốc, Căn hướng, Stereo. Đẩy cần khi gần đầy vòng để thử hủy thao tác. Tab chuyển hết 13 nút Duy trước khi tới bảng Hùng.
2. **APK thử Duy.** Trước khi Play, gắn DuySandbox lên Rig một lần trong Editor. Kéo prefab `Assets/_Project/UI/Prefabs/LabControlRig.prefab` vào Lab Prefab, bỏ chọn Tools Only và lưu scene Duy. Không đặt thêm bản sao prefab trong Hierarchy. APK không có AssetDatabase. Nếu bỏ trống ô này thì chỉ có công cụ Duy. Xem [cấu hình build thử](duy-unity.md#2-build-và-thử-trên-android).
3. **Main trong Unity Editor.** Tạo GraphBoxContainer ở vị trí trên, đưa Graph thành con, localPosition bằng 0 và đặt tỉ lệ đồng đều. Gắn GraphBoxWireframe và GraphBoxManipulator lên container. Gán Target Root là container, Eye và Other Eye là hai camera. Có thể dùng Line.mat cho viền. Không gắn thêm GraphRotationControls đồng thời.
4. **Rig trong Main.** Giữ StereoHeadTracker, thêm GazePointer, GazeCursor và StereoControl. Gán LeftEye và RightEye. ViewFade được tạo tự động. LeftEye giữ tag MainCamera. Bỏ SandboxGazeTester khỏi camera thật.
5. **UI trong Main.** Đặt LabControlRig tại gốc Rig nhưng độc lập với Rig. Giữ các BoxCollider trên GazeButton. Nối backend chính thức của nhóm qua BindBackend và đưa góc yaw từ SetModelRotationYaw sang hộp đúng một lần. Đồng bộ góc về SyncModelYaw. Không để cả backend và một UnityEvent cùng xoay một lần bấm. DuyLabBackend chỉ dùng thử trong Duy.
6. **Phím tắt tùy chọn.** Gắn VRControlsRouter trên đối tượng riêng và VRParkShortcutBridge lên Rig. Gán Box, nối On Slice Step và On Model Rotate Step dạng int động tới OnSliceStepped và OnRotateStepped của ControlPanelController. Nối On C tới CycleAxis, On D tới OnRecenterClicked. Nút độc lập có thể nối StepYaw, StepPitch, AdjustScale, ResetTransform hoặc RunLeft/Right/Up/Down với số giây động.
7. **Gate 2, 26/12 lúc 21h.** Thử trên điện thoại trong kính khi tắt Bluetooth trước. Chọn hàm, đổi trục, đổi c, đối chiếu hai bảng, xác nhận hai mắt cùng tối khi căn hướng. Bật tay cầm, thử trong 30 phút, kiểm tra nhấn giữ không lặp, tắt Bluetooth giữa chừng. Nếu trễ, ưu tiên gaze và cắt phím tắt.
8. **Gate 3 và 4.** Đóng băng v0.9 tối 27/12. Ngày 28/12 đo trôi 3 × 120 giây, ghi điều kiện đo và thử tối thiểu 5 người bằng mã ẩn danh. Rebuild và thử lại trước 12h ngày 29/12. Chỉ xác nhận đạt sau khi thử phần cứng.

## Ba mô hình GLB

Đếm theo các primitive được tham chiếu trong scene mặc định. Kích thước xấp xỉ tính từ hộp bao accessor sau biến đổi node, thứ tự X × Y × Z, đơn vị gốc. Texture là ảnh nhúng. Ước tính bộ nhớ dùng RGBA8 chưa nén, chưa mipmap.

| Mô hình | Tam giác / primitive | Kích thước | Vật liệu / texture | Đề xuất |
| --- | --- | --- | --- | --- |
| [Room Blank, Denkon](https://sketchfab.com/3d-models/room-blank-4a3b97905f9549218525e14c49403e28) | 3.132 / 9 | 7,96 × 2,54 × 8,82 | 7 / 16 ảnh 1K, 64 MiB | Thử riêng nếu cần phòng trống. Hạ ảnh phụ còn 512, kiểm tra kính cửa sổ và vật liệu phát sáng |
| [Realistic Blackboard, ali98hussain](https://sketchfab.com/3d-models/realistic-blackboard-1fcaf45adf91486c94988080742ebdc5) | 1.754 / 5 | 3,63 × 1,63 × 0,06 | 5 / 3 ảnh 1K, 12 MiB | Ưu tiên làm nền tường sau mô hình. Không đặt sát bảng chữ, bỏ collider và kiểm tra phản xạ |
| [Class Room, MR EXPERT](https://sketchfab.com/3d-models/class-room-indian-classes-cool-classroom-00efbe288b1548dd831c86b19b0da3b3) | 59.253 / 80 | 3,98 × 0,84 × 3,85 | 31 / 0 | Nhiều cụm vẽ. Kiểm tra tỉ lệ cửa và chiều cao bàn trước khi thử. Hoãn tới sau bản ổn định |

Metadata của phòng trống và bảng đen ghi Sketchfab Standard, lớp học ghi CC BY 4.0. Giữ nguồn, tác giả và thông tin thay đổi nếu sử dụng. Repo chưa khai báo bộ nhập glTF. Chưa thêm GLB hay package. Ưu tiên LabRoom do nhóm dựng theo quyết định 25/12. Nếu thử trang trí, dùng bản sao riêng, chuyển đổi sang FBX và texture ngoài repo hoặc thống nhất bộ nhập glTF với nhóm. Kiểm tra URP, tắt bóng nhỏ, so FPS và bộ nhớ trên cùng điện thoại trước và sau mỗi lần thêm tài sản.

## Các tệp liên quan

Tính từ `Assets/_Project/`, trừ hai tài liệu ở `Docs/sprints/`. File mới có metadata do Unity sinh.

| Vị trí | Tệp và thay đổi |
| --- | --- |
| XR | GraphBoxManipulator.cs, GraphBoxManipulatorMath.cs, GraphBoxWireframe.cs — thao tác, giới hạn, khung |
| XR/Duy | VRParkShortcutBridge.cs, GazePointer.cs, GazeSession.cs — phím tắt và hủy tiến độ khi chuyển tối |
| XR/Duy/Tests/EditMode | GraphBoxManipulatorMathTests.cs, GazeSessionTests.cs — góc, cự ly, cooldown, chốt chọn |
| VRControls/Hardware | VRControlsRouter.cs — dùng chung trạng thái khóa đầu vào |
| Sandbox/Duy | DuySandbox.cs, DuyLabBackend.cs, GraphGazePanel.cs, SliceVR.Sandbox.Duy.asmdef — ghép scene lúc chạy, thêm zoom |
| Graphing | SurfaceRenderer.cs — overload Draw nhận miền và giới hạn độ cao |
| UI | ControlPanelController.cs, ControlPanelState.cs, SlicePlot2DPanel.cs — đồng bộ góc và phím tắt, thay ký tự thiếu trong font |
| Docs/sprints | duy-graphbox.md, duy-unity.md — kế hoạch và cách chạy |
