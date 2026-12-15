# Sprint 2 — 14/12 – 20/12/2026

> Bản nháp 15/12, dựng từ lộ trình trong [`README.md`](README.md), quyết định hướng lab ngày 15/12 trong [`DECISIONS.md`](../decisions/DECISIONS.md) và trạng thái repo ngày 15/12. Nhóm sửa ở buổi họp và review ở buổi họp CN 20/12. Trạng thái việc của sprint 1 cần nhóm xác nhận lại (xem mục "Việc chuyển từ sprint 1").

**Mục tiêu sprint:** đeo kính vào, chọn hàm, chọn trục cắt x/y/z, đổi c chỉ bằng nhìn giữ, thấy đường thiết diện trên mô hình 3D và bảng 2D; có đầu dò điểm, giữ nhiều lát cắt, kéo p liên tục, tô màu theo độ cao và bật/tắt stereo; có số đo độ trôi và độ rung đầu tiên; có bản nháp phiếu nhiệm vụ và bộ câu hỏi đánh giá.

**Gate 1 (20/12):** bản tối thiểu (mặt cong + lát cắt x/y/z + bảng 2D + nhìn giữ) chạy trên kính. Các công cụ lab (đầu dò, nhiều lát cắt, kéo p, tô màu, bật/tắt stereo) được làm trong sprint này nhưng **không chặn gate**. Trượt gate thì bỏ tầng 3, dồn người vào tầng 1 và 2 (xem [`README.md`](README.md)).

**Ràng buộc:** dự án AR nộp 13h30 thứ Tư 23/12 nên sprint này chỉ giao việc vừa sức khi làm song song. Việc **bắt buộc cho Gate 1** đánh dấu ★ ở cột Việc; việc không có ★ là công cụ lab hoặc đo đạc, chuyển sang sprint 3 nếu trễ. Tiếp tuyến (S3) không làm trong sprint này.

## Việc chuyển từ sprint 1

Kiểm tra repo ngày 15/12 cho thấy: stereo tự dựng (`StereoHeadTracker`), `Main.unity`, parser và renderer mặt cong đã commit; `Core/` và `UI/` **chưa có thư mục** (S1-05 mới xong một phần), interface S1-08 và S1-11 chưa thấy. Nhóm xác nhận ở họp rồi đánh dấu; việc nào còn thiếu gộp vào các việc bên dưới:

| Việc cũ | Gộp vào |
| --- | --- |
| S1-05 asmdef `Core`, `UI` | S2-05 (Core), S2-10 (UI) |
| S1-08, S1-11 interface | S2-05 |
| S1-03 hồ sơ kính Shinecon | S2-04 |
| S1-13 hỏi GV 5 câu | S2-17; thêm câu về hướng lab (xem `DECISIONS.md` 15/12) |

## Việc

### Duy — XR

| # | Việc | Xong khi | Hạn | Issue | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| S2-01 ★ | `GazePointer`: tia từ tâm hai mắt, chấm con trỏ, vòng tiến trình; hai chế độ: **chọn** (nhìn giữ 1,5 s rồi kích hoạt một lần) và **chạy** (còn nhìn thì còn phát sự kiện "đang nhìn", dùng cho kéo p) | Nhìn giữ một nút thử thì kích hoạt đúng một lần, rời giữa chừng thì đặt lại; nút chạy ngừng ngay khi rời; test bộ đếm xanh | T5 17/12 | | ⬜ |
| S2-02 | `TrackingRecorder`: ghi CSV hướng đầu, bật/tắt bằng nhìn giữ | Có file CSV từ điện thoại với 60 mẫu/giây trong 2 phút | T6 18/12 | | ⬜ |
| S2-03 | Đo độ trôi (2 phút × 3 lần) và độ rung (30 s × 3 lần), tính số liệu | Bảng số trôi (độ/phút) và rung (độ) kèm điều kiện đo trong `research-notes.md` | T7 19/12 | | ⬜ |
| S2-04 | Hồ sơ kính Shinecon: FOV, khoảng cách hai thấu kính, bán kính dung sai con trỏ theo số đo rung (◇ chỉnh méo thấu kính nếu còn thời gian) | Thông số ghi vào `research-notes.md`; hình qua kính không méo rõ | T7 19/12 | | ⬜ |
| S2-18 | Bật/tắt stereo (`IStereoControl`): `StereoHeadTracker` đặt IPD = 0 khi tắt (vẫn chia đôi màn hình và theo vết đầu); chuyển qua tối màn hình ~0,3 s để không nhảy hình; ghi trạng thái stereo vào CSV của S2-02 | Gọi từ script thì độ sâu mất khi tắt, trở lại khi bật; không giật hình khi chuyển; test hàm tính lệch mắt theo IPD | CN 20/12 | | ⬜ |

### Thái — Vẽ đồ thị và thiết diện

| # | Việc | Xong khi | Hạn | Issue | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| S2-05 ★ | Chốt interface trong `Core/` (`ISurfaceRenderer` kèm giao tia và bật/tắt tô màu, `IStereoControl`, `ISliceRenderer` kèm giữ lát và tiếp tuyến, `IGazeTarget` kèm "đang nhìn", `IGazePointer`) và tạo asmdef `Core` | PR được cả nhóm duyệt, compile không lỗi, commit kèm `.meta`; phương thức tiếp tuyến chỉ khai báo, chưa cài | T3 15/12 | | ⬜ |
| S2-06 ★ | API điều khiển: đổi hàm, tham số p (có khoảng min–max), trục cắt, c; tắt chuyển động tự động của mặt phẳng; giữ lát cắt (tối đa 5, đóng băng cùng p lúc giữ, mỗi lát một màu Okabe-Ito) và xóa lát | Gọi API từ script thì mô hình đổi đúng; test cho p, trục, giới hạn 5 lát, màu không trùng | T5 17/12 | | ⬜ |
| S2-07 ★ | Đường đồng mức z = c (marching squares) và thiết diện x = c, y = c dùng `CurveGeometry` | Test: z = x² + y², c = 1 ra đường tròn bán kính 1 (sai số < 0,05); điểm ngoài miền được bỏ | T6 18/12 | | ⬜ |
| S2-08 ★ | Dữ liệu cho bảng 2D: danh sách điểm (hai trục của lát cắt), chuỗi công thức ("x = 1 → z = 1 − y²"), thêm nhãn p của từng lát đã giữ | Test chuỗi công thức cho 3 hàm mẫu × 3 trục | T6 18/12 | | ⬜ |
| S2-19 | Tô màu theo độ cao: ánh xạ z → màu (bảng liên tục an toàn cho người mù màu, chuẩn hóa theo `ZLimit`), màu đỉnh trên mesh, mặc định tắt; cung cấp khoảng z_min–z_max cho thanh chú giải | Test: đầu mút ra đúng màu đầu mút, đơn điệu, z ngoài khoảng hoặc NaN không gây lỗi; trên kính, bật thì đường thiết diện vẫn nhìn rõ | CN 20/12 | | ⬜ |
| S2-09 | Đầu dò điểm: giao tia nhìn với mặt (bước dọc tia rồi chia đôi) và kéo về điểm gần nhất trên đường thiết diện | Test: tia thẳng xuống z = x² + y² tại (1, 1) ra z = 2; điểm ngoài miền hoặc ngoài `ZLimit` bị bỏ; nhiều giao điểm thì lấy điểm gần mắt nhất | T7 19/12 | | ⬜ |

### Hùng — UI và đánh giá

| # | Việc | Xong khi | Hạn | Issue | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| S2-10 ★ | Asmdef `UI`; bảng world-space vòng cung đứng yên; nút chọn hàm, cắt x/y/z, ◀ ▶ đổi c (nút cài `IGazeTarget`) | Trên kính, người chưa biết app đổi hàm và c được trong 1 phút | T6 18/12 | | ⬜ |
| S2-11 ★ | Bảng 2D thiết diện: vẽ đường từ S2-08 kèm công thức | Đổi c thì bảng 2D đổi theo, chữ đọc được qua kính | T7 19/12 | | ⬜ |
| S2-12 | Nút "Giữ lát cắt", "Xóa lát", nút ▶ ◀ chạy p (chế độ nhìn giữ để chạy); bảng 2D chồng các lát cùng trục, tab cho trục khác | Giữ 3 lát và so sánh trên bảng 2D; nhìn giữ ▶ thì p tăng liên tục và dừng ngay khi rời mắt | CN 20/12 | | ⬜ |
| S2-13 | Giao diện đầu dò: chấm và nhãn (x, y, z) đặt cạnh điểm (không bám đầu), ghim tối đa 3 điểm, chấm tương ứng trên bảng 2D | Ghim được 3 điểm trên kính mà không kích hoạt nhầm | CN 20/12 | | ⬜ |
| S2-20 | Nút "Tô màu" và "Stereo" trên bảng, thanh chú giải màu z_min–z_max | Bật/tắt từng nút bằng nhìn giữ trên kính; chú giải đọc được | CN 20/12 | | ⬜ |
| S2-14 | Bộ câu hỏi trước/sau (2 phiên bản A/B), 3–4 phiếu nhiệm vụ lab trên giấy (kèm một phiếu so sánh độ sâu stereo bật/tắt), SUS và SSQ tiếng Việt, quy trình một lượt đánh giá | `Docs/planning/danh-gia.md` có trên `main`; cả nhóm đã làm thử các phiếu nhiệm vụ | CN 20/12 | | ⬜ |

### Cả nhóm

| # | Việc | Người chính | Xong khi | Trạng thái |
| --- | --- | --- | --- | --- |
| S2-15 ★ | Thử chữ và nút world-space trên kính thật sớm (cỡ chữ, khoảng cách, độ phân giải Canvas) | Hùng cùng Duy | Chốt thông số trước T5 17/12 | ⬜ |
| S2-16 ★ | Tích hợp vào `Main.unity`; build APK; sửa lỗi thấy khi chạy trên kính | Duy | APK chạy được chuỗi chọn hàm → cắt → đổi c bằng nhìn giữ | ⬜ |
| S2-17 | Họp CN 20/12: review Gate 1 (demo trên kính), hỏi GV (5 câu cũ, câu 5 đã sửa theo hướng lab), lập sprint 3 | Thái | `sprint-03.md` có trên `main` | ⬜ |

## Lịch trong tuần

| Ngày | Việc |
| --- | --- |
| T2 14/12 | Sprint 2 bắt đầu (bản nháp 15/12) |
| T3 15/12 | Họp nhanh xác nhận trạng thái sprint 1; chốt interface (S2-05) |
| T4 16/12 | Giữa tuần: cập nhật trạng thái, báo việc bị chặn; thử chữ world-space (S2-15) |
| T5 17/12 | `GazePointer` hai chế độ (S2-01), API điều khiển và giữ lát (S2-06) |
| T6 18/12 | Đường đồng mức, dữ liệu bảng 2D, bảng world-space, CSV (S2-02, S2-07, S2-08, S2-10); **tích hợp lần 1** |
| T7 19/12 | Bảng 2D, đầu dò (lõi), đo độ trôi và độ rung, hồ sơ kính (S2-03, S2-04, S2-09, S2-11) |
| CN 20/12 | Gate 1, demo trên kính; hoàn thiện S2-12, S2-13, S2-14 nếu kịp; họp nhóm, lập sprint 3 |
| T4 23/12 | 13h30 nộp dự án AR; sau đó mới dồn sức sang sprint 3 |

## Chuyển sang sprint 3

| Việc | Ghi chú |
| --- | --- |
| Tiếp tuyến của đường thiết diện (lõi: sai phân trung tâm, phát hiện điểm không khả vi; UI: đoạn thẳng và độ dốc m) | Làm 24/12, cắt đầu tiên nếu 25/12 chưa xong (Gate 2) |
| Bộ lọc One-Euro và so sánh trước/sau với số đo S2-03 | Duy, 24–25/12 |
| S2-02 đến S2-04, S2-12, S2-13, S2-14, S2-18 đến S2-20 nếu chưa xong | Ưu tiên S2-12, S2-13 và S2-18 (stereo, số liệu Ch.4); tô màu (S2-19, S2-20) làm sau cùng |
| ◇ Thanh trượt c bằng nhìn giữ | Bỏ khỏi sprint 2; nút ◀ ▶ đủ dùng |

## Rủi ro

| Rủi ro | Dấu hiệu sớm | Phương án |
| --- | --- | --- |
| Dự án AR chiếm hết thời gian đến 23/12 | Việc T5 chưa có PR đến T6 | Chỉ giữ việc ★ (S2-01, S2-05, S2-06, S2-07, S2-08, S2-10, S2-11, S2-15, S2-16); các việc còn lại sang sprint 3 |
| Sprint 3 chật: Gate 2 đóng băng ngày 25/12 nhưng 21–23/12 chủ yếu cho AR | Việc không-★ của sprint 2 còn nhiều ở CN 20/12 | Cắt công cụ lab theo thứ tự tô màu → tiếp tuyến → kéo p → nhiều lát → đầu dò (giữ bật/tắt stereo); không lùi buổi đánh giá |
| Đường đồng mức z = c khó hơn dự kiến | Chưa ra đường đúng đến T6 | Làm z = c trên lưới thô 32×32 rồi nội suy; nếu vẫn trượt thì chỉ cắt x và y ở Gate 1, z = c đưa sang sprint 3 |
| Nhìn giữ kích hoạt nhầm hoặc khó trúng nút, nhất là khi có thêm đầu dò | Người thử phải nhìn lại nhiều lần | Tăng kích thước nút và dwell time; dùng số đo rung (S2-03) làm căn cứ chứ không đoán; đầu dò kéo về điểm gần nhất trên đường |
| Kéo p làm dựng lại mesh mỗi khung hình, giật khi chạy trên kính | FPS dưới 50 khi đang kéo | Dựng lại tối đa 30 lần/giây và dùng lưới thô lúc đang kéo; chỉ dựng lưới đầy đủ khi dừng |
| Tia chạm mặt nhiều lần làm đầu dò nhảy | Điểm dò nhảy giữa hai lớp ở mặt gập | Lấy giao điểm đầu tiên tính từ mắt (đã ghi trong S2-09) |
| Tô màu làm đường thiết diện khó thấy (màu lát trùng màu mặt) | Thử trên kính ở S2-19 | Mặc định tắt tô màu; làm đường dày hơn và thêm viền tối; đổi màu lát nếu cần |
| Chuyển stereo bật/tắt gây khó chịu hoặc nhảy hình | Người thử than chóng mặt khi bấm | Tối màn hình ngắn khi chuyển; không chuyển khi đang kéo p; thử với SSQ ở sprint 3 |
| Chữ world-space mờ qua kính | Thử S2-15 thấy khó đọc | Tăng cỡ chữ và độ phân giải Canvas, giảm lượng chữ trên bảng |
| Interface đổi muộn làm hỏng việc của người khác | PR interface chưa merge đến T4 | Chốt S2-05 ngay T3; sau đó chỉ thêm phương thức, không đổi chữ ký |
| Chưa hỏi GV về hướng mặt cong và hướng lab | S1-13 vẫn ⬜ | Hỏi trước hoặc ngay họp CN 20/12; hướng quay lại khối đa diện là phương án cuối nên không làm gì thêm ở sprint này |

## Review (điền ở buổi họp CN)

- **Đạt mục tiêu / gate?**
- **Việc chuyển sang sprint sau:**
- **Retro:** giữ … · bỏ … · thử …
