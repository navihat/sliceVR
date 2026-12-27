# Sprint 3 — 25/12 – 30/12/2026 (sprint cuối)

> Lập ngày 25/12, thay cho kế hoạch sprint 3 cũ (21–27/12). Dựa trên các quyết định ngày 25/12 trong [`DECISIONS.md`](../decisions/DECISIONS.md) và bảng tiêu chí chấm điểm.

**Mục tiêu sprint:** nộp trong ngày 30/12 một APK chạy trên kính, trong đó người dùng đứng ở phòng lab tự dựng, chọn hàm, cắt mặt cong theo x/y/z, ẩn nửa mặt và đọc thiết diện trên bảng 2D; kèm kết quả thử với ít nhất 5 người, báo cáo, slide và video.

**Hiện trạng `main` ngày 25/12:** đã có mặt cong, hệ trục, lát x/y tự chạy (chạm để đổi trục), stereo tự dựng và theo vết đầu. Chưa có `Core/`, `UI/`, nhìn giữ, lát z = c, bảng 2D. Ai còn code trên máy thì push ngay trong ngày 25/12.

**Hiện trạng ngày 27/12:** bảng điều khiển, bảng 2D và phòng lab (Hùng), nhìn giữ, đặt lại hướng nhìn, tay cầm, bật/tắt stereo và công cụ đo (Duy) đã có code, mới chạy trong scene sandbox. Chưa ghép vào `Main.unity`, chưa xác nhận trên kính. Lát cắt trong sandbox còn dùng dữ liệu giả (`MockLabBackend`), chờ S3-07 và S3-08.

## Gate

| Gate | Hạn | Điều kiện | Nếu trượt |
| --- | --- | --- | --- |
| **Gate 2** | T7 26/12, 21h | APK trên kính: chọn hàm và đổi c bằng nhìn giữ | Bỏ toàn bộ việc ◇ và tay cầm; cả nhóm dồn vào việc ★ |
| **Gate 3** | CN 27/12, 21h | **Đóng băng tính năng**, có APK thử nghiệm (`v0.9`) | Việc chưa xong thì cắt theo thứ tự bên dưới; không lùi buổi thử |
| **Gate 4** | T3 29/12, 12h | Rebuild xong APK nộp (`v1.0`), đã thử lại trên kính | Nộp bản `v0.9`, ghi lỗi còn lại vào phần hạn chế của báo cáo |

**Thứ tự cắt:** bàn tay ảo → đổi p → bật/tắt stereo → tay cầm → ẩn nửa mặt cong → công thức trên bảng 2D (giữ lại đường vẽ).

## Việc

★ = bắt buộc · ◇ = chỉ làm khi việc ★ của mình đã xong. Công tính theo ngày-người, là ước lượng.

### Duy — XR, tích hợp

| # | Việc | Xong khi | Công | Hạn | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| S3-01 ★ | `GazePointer`: tia nhìn theo head tracker, chấm con trỏ, vòng đếm 1,5 giây | Nhìn đủ thì kích hoạt đúng một lần, rời giữa chừng thì đặt lại; có test bộ đếm | 1 | T7 26/12 trưa | 🔄 |
| S3-02 ★ | Hàm đặt lại hướng nhìn, gọi được từ nút trên bảng | Sau khi bấm, bảng và mô hình nằm trước mặt; tối màn hình ngắn khi chuyển | 0,25 | T7 26/12 | 🔄 |
| S3-03 ★ | Tích hợp prefab vào `Main.unity`, build và thử trên kính **mỗi tối** | Có APK tối 26/12 và tối 27/12 | 0,75 | CN 27/12 | ⬜ |
| S3-04 | Tay cầm Bluetooth VR Park (điều kiện ở mục "Tay cầm") | Nút A chọn mục đang nhìn, cần gạt trượt c; tắt tay cầm thì app vẫn dùng được | 0,5 | CN 27/12 trưa | 🔄 |
| S3-05 ◇ | Bật/tắt stereo (IPD = 0) | Chuyển qua tối màn hình ngắn, không giật hình | 0,25 | CN 27/12 | 🔄 |

### Thái — Mặt cong và thiết diện

| # | Việc | Xong khi | Công | Hạn | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| S3-06 ★ | Asmdef `Core` và interface dùng chung; API đổi hàm, trục, c, xoay mô hình từng nấc 45°; tắt lát cắt tự chạy | Hùng và Duy gọi được từ script; compile không lỗi | 0,75 | T6 25/12 tối | 🔄 |
| S3-07 ★ | Lát z = c (đường đồng mức, marching squares) | Test: z = x² + y², c = 1 ra đường tròn bán kính 1, sai số < 0,05 | 1 | T7 26/12 | ⬜ |
| S3-08 ★ | Dữ liệu bảng 2D: danh sách điểm và chuỗi công thức (ví dụ x = 1 → z = 1 − y²) | Test công thức cho các hàm mẫu × 3 trục | 0,25 | T7 26/12 | ⬜ |
| S3-09 ★ | Tô màu theo độ cao, bảng màu an toàn cho người mù màu | Trên kính vẫn thấy rõ đường thiết diện | 0,5 | CN 27/12 trưa | ⬜ |
| S3-10 | **Điểm nhấn:** ẩn nửa mặt cong ở một phía lát cắt (cắt trong shader) | Bật/tắt được với cả 3 trục, mép cắt trùng đường thiết diện | 0,5 | CN 27/12 | ⬜ |
| S3-11 ◇ | Đổi p từng nấc cho z = x² + p·y² | Thấy bát → máng → yên ngựa | 0,5 | CN 27/12 | ⬜ |

### Hùng — UI, cảnh, kịch bản thử

| # | Việc | Xong khi | Công | Hạn | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| S3-12 ★ | Asmdef `UI`; bảng điều khiển: 4–5 hàm mẫu, trục x/y/z, ◀ ▶ đổi c, xoay mô hình, đặt lại hướng nhìn, ẩn nửa mặt | Mọi nút dùng được chỉ bằng nhìn giữ; chữ đọc được qua kính | 1 | T7 26/12 | 🔄 |
| S3-13 ★ | Bảng 2D thiết diện: trục, đường vẽ, công thức | Đổi c hoặc trục thì đường và công thức đổi theo | 0,75 | CN 27/12 trưa | 🔄 |
| S3-14 ★ | Phòng lab tự dựng (prefab): sàn, tường, bệ đặt mô hình, ánh sáng, vật liệu | Đặt vào `Main.unity` không làm giật hình trên kính; ghi lại phần nào tự làm | 0,75 | CN 27/12 | 🔄 |
| S3-15 ★ | Kịch bản thử `Docs/planning/danh-gia.md`: 3–4 nhiệm vụ, câu hỏi trước/sau, SUS, SSQ | Cả nhóm chạy thử một lượt dưới 15 phút | 0,5 | CN 27/12 | ⬜ |
| S3-16 ◇ | Bàn tay ảo cầm tay cầm, đặt cố định | Chỉ làm nếu S3-04 đã chạy | 0,5 | CN 27/12 | ⬜ |

### Cả nhóm — thử nghiệm, rebuild, báo cáo

| # | Việc | Người chính | Xong khi | Hạn | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| S3-17 ★ | Hỏi GV: (1) hướng mặt cong z = f(x, y); (2) dùng lại code 3d_grapher tính là "tự thiết kế" hay "kế thừa" | Thái | Câu trả lời ghi vào `DECISIONS.md` | T6 25/12 | ⬜ |
| S3-18 ★ | Hẹn ít nhất 5 người thử cho ngày 28/12 | Hùng | Có khung giờ của từng người | T7 26/12 | ⬜ |
| S3-19 ★ | Buổi thử với người dùng bằng APK `v0.9` | Hùng | Ít nhất 5 phiếu, chỉ dùng mã P01, P02… | T2 28/12 | ⬜ |
| S3-20 ★ | Đo độ trôi yaw khi để yên: 2 phút × 3 lần | Duy | Bảng số liệu và điều kiện đo trong `Docs/planning/research-notes.md` | T2 28/12 | ⬜ |
| S3-21 ★ | Xử lý số liệu SUS, SSQ, trước/sau; viết bình luận kết quả | Thái | Bảng hoặc biểu đồ đưa được vào báo cáo | T2 28/12 tối | ⬜ |
| S3-22 ★ | Sửa lỗi thấy ở buổi thử, **rebuild** APK `v1.0`, thử lại trên kính | Duy | Chạy hết kịch bản không lỗi chặn; không thêm tính năng | T3 29/12, 12h | ⬜ |
| S3-23 ★ | Báo cáo (dàn ý bên dưới) | Thái | Nháp chương 1–3 tối 27/12; bản đủ tối 29/12 | T3 29/12 | ⬜ |
| S3-24 ★ | Slide và video demo quay bằng `v1.0` | Hùng | Slide đủ mục; có video dự phòng khi demo lỗi | T3 29/12 | ⬜ |
| S3-25 ★ | Tập trình bày và hỏi đáp | Cả nhóm | Mỗi người giải thích được phần của hai người còn lại | T4 30/12 sáng | ⬜ |
| S3-26 ★ | Rà soát và **nộp** | Thái | Đã nộp trước 18h, tải lại file để kiểm tra | T4 30/12, 18h | ⬜ |

## Lịch theo ngày

| Ngày | Duy | Thái | Hùng | Cuối ngày |
| --- | --- | --- | --- | --- |
| **T6 25/12** | S3-01 | S3-06, S3-17 | S3-12 | Chốt interface, push hết code |
| **T7 26/12** | S3-01, S3-02, build | S3-07, S3-08 | S3-12, S3-13, S3-18 | **Gate 2** |
| **CN 27/12** | S3-04, S3-03, build | S3-09, S3-10, nháp báo cáo | S3-13, S3-14, S3-15 | **Gate 3**, APK `v0.9` |
| **T2 28/12** | S3-20, sửa lỗi | S3-21, S3-23 | S3-19 | Có số liệu và danh sách lỗi |
| **T3 29/12** | S3-22, viết phần XR | S3-23 | S3-24, viết phần UI và đánh giá | **Gate 4** lúc 12h; xong báo cáo, slide, video |
| **T4 30/12** | S3-25 | S3-25, S3-26 | S3-25 | Nộp trước 18h; phần còn lại là dự phòng |

## Ghép vào `Main.unity` (S3-03)

1. **Rig:** giữ `StereoHeadTracker`; thêm `GazePointer`, `GazeCursor`, `StereoControl` và gán hai camera. `LeftEye` giữ tag MainCamera.
2. **Cảnh:** đặt `LabRoom`, đưa `Graph` về `SurfaceMountPoint`; bỏ đèn Directional cũ vì phòng lab đã có đèn.
3. **Bảng:** đặt `LabControlRig` cùng vị trí Rig nhưng không làm con của Rig; tắt Follow Enabled.
4. **Dữ liệu:** gọi `ControlPanelController.BindBackend(...)` với backend thật. Không gọi thì bảng chạy bằng dữ liệu giả mà không báo lỗi.
5. **Thử trên kính, tắt tay cầm:** chọn hàm, đổi trục, đổi c, đặt lại hướng nhìn; mỗi lần nhìn chỉ kích hoạt một lần.

Thử nhanh trong Editor: mở `Sandbox/Duy.unity`, bấm Play, giữ chuột phải để nhìn quanh. Build APK sandbox (Windows): `./Tools/DuyAndroid/Build-Duy.ps1`.

Sau khi kéo phần XR mới, kiểm tra **File → Build Profiles → Scene List** nếu build thủ công. Để thử luồng hiệu chỉnh riêng, đặt `Assets/Scenes/Sandbox/VR_ControlsSettingsTest.unity` trước `Assets/Scenes/Sandbox/Duy.unity`. Khi build bản nộp, kiểm tra cảnh khởi động là `Assets/Scenes/Main.unity`. Script build sandbox ở trên tự chọn Duy và gắn bảng điều khiển trong bộ nhớ.

## Tay cầm VR Park

Tay cầm là **đường tắt**, không thay nhìn giữ: đầu để chỉ, tay để bấm. Theo hiểu biết hiện tại, loại này chỉ gửi nút và cần gạt, không cho biết vị trí tay; cần xác nhận khi thử.

**Điều kiện làm:** có tay cầm trong tay chậm nhất tối 26/12 và Gate 2 đã đạt. Thử 30 phút bằng Input Debugger trên đúng điện thoại demo; quá nửa ngày chưa ổn thì bỏ.

Phím theo code hiện tại, gán lại được trong màn **Hiệu chỉnh** (trừ phím đổi trục):

| Điều khiển | Chức năng |
| --- | --- |
| Chọn (`buttonSouth`) | Chọn mục đang nhìn |
| Tab (`buttonNorth`) | Chuyển sang mục kế tiếp |
| C (`buttonWest`) | Đổi trục x → y → z |
| D (`buttonEast`) | Đặt lại hướng nhìn |
| Cần gạt trái/phải | Giảm/tăng c |
| Cần gạt lên/xuống | Xoay mô hình từng nấc 45° |

## Dàn ý báo cáo

| Mục | Nội dung | Người viết |
| --- | --- | --- |
| 1. Bài toán | Lý do dùng VR, người dùng, phạm vi | Thái |
| 2. Thiết kế | Kiến trúc, cảnh 3D, kịch bản sử dụng | Hùng |
| 3. Cài đặt | Mặt cong và lát cắt (Thái); stereo, theo vết đầu, nhìn giữ, tránh say VR (Duy); bảng điều khiển và bảng 2D (Hùng) | Cả nhóm |
| 4. Phần kế thừa và phần tự làm | Kế thừa từ 3d_grapher: NCalc, parser, `CurveGeometry`, `DomainValidator`. Tự làm: mặt cong, lát cắt, hệ trục, cảnh, tương tác | Thái |
| 5. Thử nghiệm và đánh giá | Kịch bản, số liệu người dùng, độ trôi, bình luận | Hùng, Duy |
| 6. Hạn chế và hướng phát triển | Chưa chỉnh méo thấu kính; các tính năng đã hoãn | Duy |

## Rủi ro

| Rủi ro | Dấu hiệu sớm | Phương án |
| --- | --- | --- |
| GV không đồng ý hướng mặt cong | Câu trả lời S3-17 | Họp ngay trong ngày để chỉnh phạm vi |
| Duy quá tải | S3-01 chưa xong trưa 26/12 | Thái nhận S3-02; bỏ S3-04 |
| Chờ interface nên Hùng không làm được | S3-06 chưa xong tối 25/12 | Hùng làm giao diện với dữ liệu giả |
| Giật hình trên kính vì thêm cảnh và tô màu | Thấy giật ở bản build buổi tối | Giảm bóng đổ, giảm độ phân giải lưới |
| Người tham gia say VR | Than chóng mặt | Dừng lượt thử ngay, ghi vào phiếu; mỗi lượt đeo kính ngắn |
| Dồn báo cáo vào ngày cuối | Chưa có nháp tối 27/12 | Hùng và Duy viết phần của mình từ 28/12 |

## Review (điền ngày 30/12)

- **Đạt mục tiêu / gate?**
- **Retro:** giữ … · bỏ … · thử …
