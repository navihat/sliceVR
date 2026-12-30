# Sprint 3 — 25/12 – 30/12/2026 (sprint cuối)

> Lập ngày 25/12, thay cho kế hoạch sprint 3 cũ (21–27/12). Dựa trên các quyết định ngày 25/12 trong [`DECISIONS.md`](../decisions/DECISIONS.md) và [bảng tiêu chí chấm điểm](../planning/tieu-chi-cham-diem.md). Lịch từ 27/12 đã chốt lại ngày 27/12.

**Mục tiêu sprint:** nộp trong ngày 30/12 một APK chạy trên kính, trong đó người dùng đứng ở phòng lab tự dựng, chọn hàm, cắt mặt cong theo x/y/z, ẩn nửa mặt và đọc thiết diện trên bảng 2D; kèm kết quả phỏng vấn ít nhất 5 người dùng thử, báo cáo, slide và video.

**Hiện trạng `main` ngày 25/12:** đã có mặt cong, hệ trục, lát x/y tự chạy (chạm để đổi trục), stereo tự dựng và theo vết đầu. Chưa có `Core/`, `UI/`, nhìn giữ, lát z = c, bảng 2D. Ai còn code trên máy thì push ngay trong ngày 25/12.

**Hiện trạng ngày 27/12:** bảng điều khiển, bảng 2D và phòng lab (Hùng), nhìn giữ, đặt lại hướng nhìn, tay cầm, bật/tắt stereo và công cụ đo (Duy) đã có code, mới chạy trong scene sandbox. Chưa ghép vào `Main.unity`, chưa xác nhận trên kính. Lát cắt trong sandbox còn dùng dữ liệu giả (`MockLabBackend`), chờ S3-07 và S3-08.

## Gate

| Gate             | Hạn           | Điều kiện                                                                                                           | Nếu trượt                                                                 |
| ---------------- | -------------- | ---------------------------------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------- |
| **Gate 2** | T7 26/12, 21h  | APK trên kính: chọn hàm và đổi c bằng nhìn giữ                                                               | Bỏ toàn bộ việc ◇ và tay cầm; cả nhóm dồn vào việc ★            |
| **Gate 3** | CN 27/12, 21h  | **Nghiệm thu nội bộ**: APK `v0.9` build từ `Main.unity`, có danh sách lỗi và việc còn thiếu       | Nghiệm thu phần đã chạy được; cắt việc theo thứ tự bên dưới   |
| **Gate 4** | T2 28/12, 21h  | **Sản phẩm hoàn thiện** `v1.0`: chạy hết kịch bản trên kính từ đầu đến cuối, không lỗi chặn | Cắt phần chưa xong để có bản chạy trọn vẹn; không lùi buổi thử |
| **Gate 5** | T3 29/12, tối | APK nộp `v1.1`: đã sửa theo góp ý người dùng, đã thử lại trên kính                                    | Nộp `v1.0`, ghi góp ý chưa làm vào phần hạn chế của báo cáo    |

Việc ★ chưa xong khi nghiệm thu ngày 27/12 thì chuyển hạn sang T2 28/12.

**Thứ tự cắt:** bàn tay ảo → đổi p → bật/tắt stereo → tay cầm → ẩn nửa mặt cong → công thức trên bảng 2D (giữ lại đường vẽ).

## Việc

★ = bắt buộc · ◇ = chỉ làm khi việc ★ của mình đã xong. Công tính theo ngày-người, là ước lượng.

### Duy — XR, tích hợp

| #        | Việc                                                                                 | Xong khi                                                                                            | Công | Hạn           | Trạng thái |
| -------- | ------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------- | ----- | -------------- | ------------ |
| S3-01 ★ | `GazePointer`: tia nhìn theo head tracker, chấm con trỏ, vòng đếm 1,5 giây   | Nhìn đủ thì kích hoạt đúng một lần, rời giữa chừng thì đặt lại; có test bộ đếm | 1     | T7 26/12 trưa | ✅           |
| S3-02 ★ | Hàm đặt lại hướng nhìn, gọi được từ nút trên bảng                      | Sau khi bấm, bảng và mô hình nằm trước mặt; tối màn hình ngắn khi chuyển              | 0,25  | T7 26/12       | ✅           |
| S3-03 ★ | Tích hợp prefab vào `Main.unity`, build và thử trên kính **mỗi tối** | Có APK tối 27/12 và tối 28/12                                                                   | 0,75  | T2 28/12       | ⬜           |
| S3-04    | Tay cầm Bluetooth VR Park (điều kiện ở mục "Tay cầm")                          | Nút A chọn mục đang nhìn, cần gạt trượt c; tắt tay cầm thì app vẫn dùng được       | 0,5   | CN 27/12 trưa | 🔄           |
| S3-05 ◇ | Bật/tắt stereo (IPD = 0)                                                            | Chuyển qua tối màn hình ngắn, không giật hình                                               | 0,25  | CN 27/12       | 🔄           |

### Thái — Mặt cong và thiết diện

| #        | Việc                                                                                                                                                              | Xong khi                                                                   | Công | Hạn           | Trạng thái |
| -------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------ | -------------------------------------------------------------------------- | ----- | -------------- | ------------ |
| S3-06 ★ | Asmdef `Core` và interface dùng chung; API đổi hàm, trục, c, xoay mô hình từng nấc 45°; tắt lát cắt tự chạy                                      | Hùng và Duy gọi được từ script; compile không lỗi                 | 0,75  | T6 25/12 tối  | ✅           |
| S3-07 ★ | Lát z = c (đường đồng mức, marching squares)                                                                                                                | Test: z = x² + y², c = 1 ra đường tròn bán kính 1, sai số < 0,05  | 1     | T7 26/12       | ✅           |
| S3-08 ★ | Dữ liệu bảng 2D: danh sách điểm và chuỗi công thức (ví dụ x = 1 → z = 1 − y²)                                                                       | Test công thức cho các hàm mẫu × 3 trục                             | 0,25  | T7 26/12       | ✅           |
| S3-09 ★ | Tô màu theo độ cao, bảng màu an toàn cho người mù màu                                                                                                   | Trên kính vẫn thấy rõ đường thiết diện                           | 0,5   | CN 27/12 trưa | ✅           |
| S3-10    | **Điểm nhấn:** ẩn nửa mặt cong ở một phía lát cắt (chia lại lưới trong C#; nút chọn vòng: hiện cả mặt → ẩn phía > c → ẩn phía < c) | Bật/tắt được với cả 3 trục, mép cắt trùng đường thiết diện | 0,5   | CN 27/12       | ✅           |
| S3-11 ◇ | Đổi p từng nấc cho z = x² + p·y²                                                                                                                            | Thấy bát → máng → yên ngựa                                          | 0,5   | CN 27/12       | ✅           |

### Hùng — UI, cảnh, kịch bản thử

| #        | Việc                                                                                                                                              | Xong khi                                                                                    | Công | Hạn           | Trạng thái |
| -------- | -------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------- | ----- | -------------- | ------------ |
| S3-12 ★ | Asmdef `UI`; bảng điều khiển: 4–5 hàm mẫu, trục x/y/z, ◀ ▶ đổi c, xoay mô hình, đặt lại hướng nhìn, ẩn nửa mặt            | Mọi nút dùng được chỉ bằng nhìn giữ; chữ đọc được qua kính                 | 1     | T7 26/12       | 🔄           |
| S3-13 ★ | Bảng 2D thiết diện: trục, đường vẽ, công thức                                                                                            | Đổi c hoặc trục thì đường và công thức đổi theo                                | 0,75  | CN 27/12 trưa | ✅           |
| S3-14 ★ | Phòng lab tự dựng (prefab): sàn, tường, bệ đặt mô hình, ánh sáng, vật liệu                                                          | Đặt vào `Main.unity` không làm giật hình trên kính; ghi lại phần nào tự làm | 0,75  | CN 27/12       | 🔄           |
| S3-15 ★ | Kịch bản thử `Docs/planning/danh-gia.md`: 3–4 nhiệm vụ trên kính, bộ câu hỏi phỏng vấn (gồm câu hỏi về chóng mặt, khó chịu) | Cả nhóm chạy thử một lượt dưới 15 phút                                            | 0,5   | T2 28/12       | ✅           |
| S3-16 ◇ | Bàn tay ảo cầm tay cầm, đặt cố định                                                                                                       | Chỉ làm nếu S3-04 đã chạy                                                             | 0,5   | CN 27/12       | ⬜           |

### Cả nhóm — thử nghiệm, rebuild, báo cáo

| #        | Việc                                                                                                                  | Người chính        | Xong khi                                                                       | Hạn          | Trạng thái |
| -------- | ---------------------------------------------------------------------------------------------------------------------- | --------------------- | ------------------------------------------------------------------------------ | ------------- | ------------ |
| S3-18 ★ | Hẹn ít nhất 5 người thử cho ngày 29/12                                                                          | Hùng                 | Có khung giờ của từng người                                              | T2 28/12      | ✅           |
| S3-27 ★ | Nghiệm thu nội bộ `v0.9` theo mục tiêu sprint                                                                   | Cả nhóm             | Có danh sách lỗi và việc còn thiếu, mỗi mục có người nhận         | CN 27/12      | ✅           |
| S3-28 ★ | Hoàn thiện sản phẩm theo kết quả nghiệm thu, build `v1.0`                                                     | Cả nhóm (Duy build) | Đạt Gate 4                                                                   | T2 28/12      | ✅           |
| S3-19 ★ | Thử nghiệm với người dùng thực tế bằng `v1.0`, phỏng vấn sau khi thử                                     | Hùng                 | Ít nhất 5 phiếu phỏng vấn, chỉ dùng mã P01, P02…                      | T3 29/12      | ⬜           |
| S3-20 ★ | Đo độ trôi yaw khi để yên: 2 phút × 3 lần                                                                    | Duy                   | Bảng số liệu và điều kiện đo trong `Docs/planning/research-notes.md` | T2 28/12      | ✅           |
| S3-21 ★ | Tổng hợp phỏng vấn: ý kiến lặp lại, việc nên sửa; viết bình luận kết quả                               | Thái                 | Có danh sách sửa cho S3-22 và bảng tổng hợp cho báo cáo               | T3 29/12      | ⬜           |
| S3-22 ★ | Sửa lỗi và một vài tính năng nhỏ theo góp ý người dùng, cùng S3-29 đến S3-36, **rebuild** `v1.1`, thử lại trên kính | Cả nhóm (Duy build) | Chạy hết kịch bản không lỗi chặn                                        | T3 29/12 tối | ⬜           |
| S3-23 ★ | Báo cáo (dàn ý bên dưới)                                                                                        | Thái                 | Đủ mục theo dàn ý, đã rà theo bảng tiêu chí                         | T4 30/12      | ⬜           |
| S3-24 ★ | Slide và video demo quay bằng bản nộp                                                                              | Hùng                 | Slide đủ mục; có video dự phòng khi demo lỗi                            | T4 30/12      | ⬜           |
| S3-25 ★ | Tập thuyết trình và hỏi đáp                                                                                     | Cả nhóm             | Mỗi người giải thích được phần của hai người còn lại             | T4 30/12      | ⬜           |
| S3-26 ★ | Rà soát và **nộp**                                                                                           | Thái                 | Đã nộp trước 18h, tải lại file để kiểm tra                           | T4 30/12, 18h | ⬜           |

### Việc từ buổi họp 29/12

Nguồn: quyết định ngày 29/12 trong [`DECISIONS.md`](../decisions/DECISIONS.md). Hạn chung: T3 29/12, vào `v1.1` (S3-22). Người nhận và cách làm là **đề xuất**, nhóm xác nhận trước khi làm. Nguyên nhân dưới đây rút ra từ đọc code và prefab, chưa kiểm tra lại trên kính.

| # | Việc | Người | Xong khi | Trạng thái |
| --- | --- | --- | --- | --- |
| S3-29 ★ | Màu đồ thị đậm, phân hóa rõ hơn | Thái | Trên kính phân biệt được vùng thấp, giữa, cao ở cả 5 hàm mẫu; vẫn thấy rõ đường thiết diện | ⬜ |
| S3-30 ★ | Sửa tâm hai mắt | Duy | Trên kính, hai ảnh chập thành một khi nhìn bảng đen (khoảng 5,5 m) và mô hình (2,55 m), không phải cố điều tiết | ⬜ |
| S3-31 ★ | Thiết kế lại bảng tương tác | Hùng | Mọi chức năng cũ vẫn chọn được chỉ bằng nhìn giữ; vị trí mặc định không che hộp công tắc, cuốn sổ và mô hình | ✅ |
| S3-32 ★ | Kéo bảng trong phòng | Hùng, Duy | Chỉ bằng nhìn giữ: cầm được bảng, đặt chỗ khác, trả về chỗ cũ | ✅ |
| S3-33 ★ | MSSV trên bảng đen | Hùng | Đủ ba MSSV đúng người, đọc được qua kính | ✅ |
| S3-34 ★ | Sổ chi tiết đề tài | Hùng | Nhìn giữ cuốn sổ thì sổ mở ra, đọc được nội dung, có nút Đóng | ✅ |
| S3-35 ★ | Sửa công tắc rèm cửa | Hùng | Bấm công tắc thì thấy rèm ở cả 5 cửa sổ buông xuống hoặc kéo lên; nhãn khớp trạng thái | ✅ |
| S3-36 ★ | Giảm âm nền | Hùng | Trên điện thoại, âm nền không át tiếng bấm nút và lời đọc | ✅ |

**Cách làm đề xuất**

- **S3-29** (`SurfaceRenderer`). Bảng màu hiện tại nhạt dần về vàng nhạt ở giữa, và thang màu cố định theo `[-ZLimit, ZLimit]` nên hàm chỉ có z ≥ 0 (paraboloid) dùng nửa bảng màu. Thay các màu nhạt ở giữa bằng màu đậm, giữ yêu cầu an toàn cho người mù màu (S3-09), và lấy thang theo z nhỏ nhất, lớn nhất của mặt đang vẽ. Đánh đổi: cùng một màu ở hai hàm khác nhau không còn ứng với cùng độ cao.
- **S3-30** (`StereoControl`). Mỗi mắt đang được vẽ với tâm ở giữa nửa màn hình. Trên Pixel 4 XL (khoảng 537 ppi), hai tâm ảnh cách nhau khoảng 72 mm, trong khi khoảng cách hai mắt đang đặt là 64 mm, nên mỗi ảnh lệch ra ngoài khoảng 4 mm. Dời tâm chiếu của từng mắt vào trong bằng ma trận chiếu lệch tâm, tính từ `Screen.dpi` và khoảng cách hai thấu kính. Cần đo khoảng cách thấu kính của kính Shinecon; thêm chỉnh tay từng mm vì `Screen.dpi` có thể sai. Không dời tâm ở chế độ 1 màn hình.
- **S3-31** (`LabUIBuilder`, `ControlPanelController`). Bảng 2D bên phải che hộp công tắc (hướng khoảng 37°), bảng chọn hàm bên trái che cuốn sổ (khoảng 39°). Gom nút theo việc: chọn hàm, cắt, hiển thị, cài đặt; việc ít dùng (stereo, âm thanh, chế độ nhập) đưa vào nhóm cài đặt để nút chính to hơn. `ControlPanelController` còn dời nút lúc chạy (`SetupMainControls`, `SetupCustomPlane`, `SetupCustomFunction`), phải sửa cùng builder để hai bên không lệch nhau.
- **S3-32.** Nhìn giữ nút **Di chuyển** thì bảng đi theo hướng nhìn; giữ yên đầu 1,5 giây hoặc bấm Chọn thì đặt xuống. Thêm nút Gần, Xa và Về chỗ cũ. Giới hạn 1,2–3,5 m vì `GazePointer` chỉ nhận nút trong 4 m. Chỉ bảng di chuyển, camera đứng yên (quy tắc 9). `UIAttentionFader` đang làm mờ bảng theo hướng ban đầu nên phải tính theo vị trí mới.
- **S3-33** (`ClassroomRoomBuilder`). Thêm MSSV vào `GroupMembersText`, nới khung chữ cho vừa một dòng mỗi người.
- **S3-34** (`ClassroomRoomBuilder`). Dùng `AttendanceBook` trên bàn giáo viên, mở pop-up hai trang theo cách của bảng 5 điều Bác Hồ dạy (`ClassroomNoticeInteractable`, bỏ giọng đọc). Trang trái: tên đề tài, học phần AC4010, nhóm. Trang phải: mục tiêu, chức năng chính, công nghệ. Phụ đề đề tài vẫn **chưa chốt** (xem quyết định 09/12), nhóm cần chốt câu chữ. Phụ thuộc S3-31 vì sổ đang bị bảng trái che.
- **S3-35** (`ClassroomRoomBuilder`). Năm cửa sổ bị xoay ngược 180°, nên rèm nằm chìm trong tường: bấm công tắc chỉ thấy ánh sáng đổi. Đổi góc xoay tường trái từ 90° sang −90°, tường phải từ −90° sang 90°. Hộp công tắc còn bị bảng 2D che, giải quyết ở S3-31.
- **S3-36.** Giảm `_ambienceVolume` từ 0,24 xuống khoảng 0,10 rồi nghe thử. Giá trị đang dùng lưu trong `LabRoom.prefab`; chỉ đổi mặc định trong code thì không có tác dụng.

**Thứ tự:** S3-29 và S3-30 làm song song, không đụng prefab. S3-33, S3-35, S3-36 gộp một lần dựng phòng. S3-31 → S3-32 và S3-34. Cuối cùng là S3-22.

**Dựng lại prefab** (người làm, trong Unity Editor): sau khi sửa code, chạy **SliceVR → 1. Tạo Assets & Prefab UI** và **SliceVR → 2. Tạo Prefab Phòng Lab**. Mở `Main.unity` kiểm tra `SurfaceMountPoint/GraphBoxContainer/Graph`, các tham chiếu của `LabControlRig` và phím tắt trên `Rig` còn nguyên, rồi mới commit. Chạy test EditMode trước khi build.

**Cần nhóm trả lời**

- [x] MSSV của Thái (20231627), Hùng (20231593), Duy (20231583) (S3-33)
- [ ] Khoảng cách hai thấu kính của kính Shinecon, đo bằng mm (S3-30)
- [ ] Tên và phụ đề đề tài ghi trong sổ (S3-34)

## Lịch theo ngày

| Ngày              | Duy                          | Thái               | Hùng                                       | Cuối ngày                                    |
| ------------------ | ---------------------------- | ------------------- | ------------------------------------------- | ---------------------------------------------- |
| **T6 25/12** | S3-01                        | S3-06               | S3-12                                       | Chốt interface, push hết code                |
| **T7 26/12** | S3-01, S3-02, build          | S3-07, S3-08        | S3-12, S3-13, S3-18                         | **Gate 2**                               |
| **CN 27/12** | S3-04, S3-03, build `v0.9` | S3-06, S3-07, S3-08 | S3-13, S3-14                                | **Gate 3**: nghiệm thu nội bộ (S3-27) |
| **T2 28/12** | S3-28, S3-20, build `v1.0` | S3-28, S3-09, S3-10 | S3-28, S3-15, S3-18                         | **Gate 4**: sản phẩm hoàn thiện      |
| **T3 29/12** | Hỗ trợ S3-19; tối S3-22   | S3-21; tối S3-22   | S3-19; tối S3-22                           | **Gate 5**: APK nộp                     |
| **T4 30/12** | S3-23 (phần XR), S3-25      | S3-23, S3-25, S3-26 | S3-24, S3-23 (phần UI, đánh giá), S3-25 | Nộp trước 18h                               |

## Ghép vào `Main.unity` (S3-03)

1. Duy dừng Play, thoát Prefab Mode và chỉ mở `Assets/Scenes/Main.unity`. Chờ Unity biên dịch xong, chọn **Tools → SliceVR → Main → Ghép phòng lab và XR** một lần trên Main gốc. Lệnh chỉ ghép trong Editor, không tự lưu. Khi cảnh đã có thành phần tích hợp, lệnh dừng để tránh gắn trùng.
2. Kiểm tra `Rig` có `StereoHeadTracker`, `GazePointer`, `GazeCursor`, `StereoControl` và `VRParkShortcutBridge`. Tracker và Stereo Control cùng trỏ tới LeftEye, RightEye. Chỉ LeftEye có tag MainCamera. Router tay cầm nằm riêng ở gốc.
3. Kiểm tra `LabRoom/SurfaceMountPoint/GraphBoxContainer/Graph`. Đèn Directional cũ và Animate của SliceRenderer đã tắt. `LabControlRig` ngang cấp Rig, tắt Follow Enabled, Follow Position và Allow Mock Backend. Chỉ giữ các thay đổi trên instance trong Main, không Apply về prefab.
4. Bấm **Play**, giữ chuột phải và kéo để nhìn quanh. Main 0.9.3 tự nối `MainLabBackend` qua `IModelYaw` và `IGraphSection` trên mô hình nếu để trống **Backend Behaviour**. Nếu thấy thông báo thử XR và mất bảng 2D, kiểm tra **Preview Model** trỏ đúng GraphBoxManipulator và có SliceRenderer bên dưới. Khi có adapter khác, gán component cài `ILabBackend` hoặc gọi `BindBackend(...)`. Không gắn `DuyLabBackend` từ sandbox.
5. Nhìn giữ 1,5 giây để chọn lần lượt năm hàm. Kiểm tra cả ba trục, đổi c, kiểm tra p trên họ hàm tham số. Chọn Paraboloid và z = 1, đối chiếu đường tròn bán kính 1 trên bảng phải với giao tuyến trên lưới. Thử **Nhìn giữ**, **Kết hợp** và **Tay cầm**. Khi ngắt tay cầm, chế độ thuần tay cầm phải tự trở về Kết hợp. Stereo thay đổi khoảng cách hai mắt 64 ↔ 0 mm. Nút **1 màn hình** chuyển sang xem bằng điện thoại, **Hai mắt** khôi phục bố cục kính. Trong Kết hợp, chạm đúp để căn cả góc nghiêng. Nút Căn hướng chỉ căn trục ngang. Dừng Play. Dùng **Ctrl+Z** nếu muốn hoàn tác bước ghép, hoặc **Ctrl+S** để lưu khi đã kiểm tra.
6. Trong **File → Build Profiles → Android → Scene List**, kiểm tra Main là cảnh đầu tiên được bật. Thử trên kính và ghi lỗi trước khi nghiệm thu. Script Build-Duy bên dưới chỉ build sandbox.

Thử nhanh trong Editor: mở `Sandbox/Duy.unity`, bấm Play, giữ chuột phải để nhìn quanh. Build APK sandbox (Windows): `./Tools/DuyAndroid/Build-Duy.ps1`.

Sau khi kéo phần XR mới, kiểm tra **File → Build Profiles → Scene List** nếu build thủ công. Để thử luồng hiệu chỉnh riêng, đặt `Assets/Scenes/Sandbox/VR_ControlsSettingsTest.unity` trước `Assets/Scenes/Sandbox/Duy.unity`. Khi build bản nộp, kiểm tra cảnh khởi động là `Assets/Scenes/Main.unity`. Script build sandbox ở trên tự chọn Duy và gắn bảng điều khiển trong bộ nhớ.

## Tay cầm VR Park

Tay cầm là **đường tắt**, không thay nhìn giữ: đầu để chỉ, tay để bấm. Theo hiểu biết hiện tại, loại này chỉ gửi nút và cần gạt, không cho biết vị trí tay; cần xác nhận khi thử.

**Điều kiện làm:** có tay cầm trong tay chậm nhất tối 26/12 và Gate 2 đã đạt. Thử 30 phút bằng Input Debugger trên đúng điện thoại demo; quá nửa ngày chưa ổn thì bỏ.

Phím theo code hiện tại, gán lại được trong màn **Hiệu chỉnh** (trừ phím đổi trục):

| Điều khiển                           | Chức năng                                                                          |
| --------------------------------------- | ------------------------------------------------------------------------------------ |
| Chọn (`buttonSouth`)                 | Chọn mục đang nhìn                                                               |
| Tab (`buttonNorth`)                   | Đang nhìn đồ thị vẫn chuyển được sang nút khả dụng kế tiếp            |
| C (`buttonWest`)                      | Đổi trục x → y → z                                                              |
| D (`buttonEast`)                      | Đặt lại hướng nhìn                                                             |
| Cần gạt trên bảng                   | Di chuyển tiêu điểm theo bốn hướng, bỏ qua nút khóa. Chọn để xác nhận |
| Cần gạt trái/phải khi xem đồ thị | Giảm/tăng c khi đã có backend                                                   |
| Cần gạt lên/xuống khi xem đồ thị | Xoay mô hình từng nấc 45°                                                       |

Trong chế độ kết hợp, nhìn vào nút rồi gạt cần hoặc bấm Tab để bắt đầu chọn. Trong bảng hiệu chỉnh VR có thể gạt ngay. Giữ cần 0,45 giây để bắt đầu lặp, sau đó mỗi 0,22 giây đi một nút. Gạt đến mép thì dừng. Bấm Chọn, nhả cần về giữa rồi nhìn về đồ thị để dùng lại phím tắt. Chế độ Ánh nhìn bỏ qua cần. Tab giữ 1 giây để ẩn/hiện chỉ có ở Duy.

Thử trong Editor bằng **Tab**, **W/A/S/D** và **Space**. Trong Main chưa nối backend, nhìn thẳng vào đồ thị, bấm Tab → D → Space. Nút Phải được tô cam trước khi xác nhận, hộp xoay đúng 45° sau khi xác nhận. Nhả phím, bấm S để xoay ngược lại. Thử lại không dùng bàn phím bằng cách nhìn giữ.

## Dàn ý báo cáo

| Mục                                  | Nội dung                                                                                                                                       | Người viết |
| ------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------- | ------------- |
| 1. Bài toán                         | Lý do dùng VR, người dùng, phạm vi                                                                                                        | Thái         |
| 2. Thiết kế                         | Kiến trúc, cảnh 3D, kịch bản sử dụng                                                                                                     | Hùng         |
| 3. Cài đặt                         | Mặt cong và lát cắt (Thái); stereo, theo vết đầu, nhìn giữ, tránh say VR (Duy); bảng điều khiển và bảng 2D (Hùng)             | Cả nhóm     |
| 4. Phần kế thừa và phần tự làm | Kế thừa từ 3d_grapher: parser, `CurveGeometry`, `DomainValidator`. Tự làm: phần tính giá trị biểu thức (thay NCalc), mặt cong, lát cắt, hệ trục, cảnh, tương tác | Thái         |
| 5. Thử nghiệm và đánh giá       | Kịch bản, kết quả phỏng vấn, độ trôi, bình luận                                                                                      | Hùng, Duy    |
| 6. Hạn chế và hướng phát triển | Chưa chỉnh méo thấu kính; các tính năng đã hoãn                                                                                      | Duy           |

## Rủi ro

| Rủi ro                                                             | Dấu hiệu sớm                            | Phương án                                                                                           |
| ------------------------------------------------------------------- | ------------------------------------------ | ------------------------------------------------------------------------------------------------------ |
| Duy quá tải                                                       | S3-01 chưa xong trưa 26/12               | Thái nhận S3-02; bỏ S3-04                                                                           |
| Chờ interface nên Hùng không làm được                       | S3-06 chưa xong tối 25/12                | Hùng làm giao diện với dữ liệu giả                                                              |
| Giật hình trên kính vì thêm cảnh và tô màu                | Thấy giật ở bản build buổi tối       | Giảm bóng đổ, giảm độ phân giải lưới                                                        |
| Người tham gia say VR                                             | Than chóng mặt                           | Dừng lượt thử ngay, ghi vào phiếu; mỗi lượt đeo kính ngắn                                  |
| Báo cáo, slide và tập thuyết trình dồn vào ngày nộp 30/12 | Trưa 30/12 chưa có bản nháp đủ mục | Chụp màn hình và ghi số liệu ngay trong 28–29/12; mỗi người viết phần của mình song song |
| Sửa theo góp ý tối 29/12 làm hỏng bản đang chạy tốt       | `v1.1` lỗi khi chạy lại kịch bản    | Giữ APK `v1.0`; chỉ nhận góp ý sửa xong trong tối                                             |

## Review (điền ngày 30/12)

- **Đạt mục tiêu / gate?**
- **Retro:** giữ … · bỏ … · thử …
