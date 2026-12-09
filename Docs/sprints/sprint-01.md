# Sprint 1 — 07/12 – 13/12/2026

> Bản nháp 09/12, sprint bắt đầu muộn (chốt hướng 09/12). Nhóm sửa ở buổi họp và review ở buổi họp CN 13/12.

**Mục tiêu sprint:** repo và quy ước sẵn sàng; hướng đề tài được GV xác nhận; một cảnh stereo có hệ trục Oxyz, theo vết đầu, chạy trên điện thoại đặt trong kính Shinecon

**Gate 0 (13/12):** có cảnh stereo theo vết đầu chạy trên kính. Trượt thì chuyển sang stereo tự dựng ngay (xem [`README.md`](README.md)).

## Việc

### Duy — XR

| # | Việc | Xong khi | Hạn | Issue | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| S1-01 | Thử Google Cardboard XR Plugin trên Unity 6000.6.4f1: cài package, build scene mẫu lên Android | Scene mẫu chạy stereo trên máy thật, xoay đầu thấy cảnh đổi theo; hoặc ghi rõ lỗi và chuyển S1-02 | T6 11/12 | | ⬜ |
| S1-02 | (Chỉ khi S1-01 thất bại) Stereo tự dựng: hai camera lệch nhau theo khoảng cách hai mắt, hướng xoay đọc từ `AttitudeSensor` | Cảnh stereo theo vết đầu chạy trên máy thật | CN 13/12 | | ⬜ |
| S1-03 | Hồ sơ kính Shinecon: đo hoặc tra FOV, khoảng cách hai thấu kính; tạo hồ sơ cho kính không có mã QR | Thông số ghi vào `Docs/planning/research-notes.md`; hình ảnh qua kính không bị méo rõ | CN 13/12 | | ⬜ |
| S1-04 | Tạo `Main.unity` và scene `Sandbox/<Tên>.unity` cho 3 người; thêm `Main.unity` vào build | Scene có trên `main`, mở được trên máy cả nhóm | CN 13/12 | | ⬜ |

### Thái — Vẽ đồ thị và thiết diện

| # | Việc | Xong khi | Hạn | Issue | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| S1-05 | Tạo 4 asmdef `SliceVR.Core`, `SliceVR.XR`, `SliceVR.Graphing`, `SliceVR.UI` theo chiều phụ thuộc trong `AGENTS.md` | Compile không lỗi; commit kèm `.meta` | T6 11/12 | | ⬜ |
| S1-06 | Chép NCalc, `CompiledFunction`, `ExpressionPreprocessor`, `CurveGeometry`, `DomainValidator` cùng test từ 3d_grapher sang `Graphing/`; đổi namespace, ghi nguồn đầu file | Test cũ chạy xanh trong sliceVR | CN 13/12 | | ⬜ |
| S1-07 | Thêm test biểu thức hai biến (`xy`, `x^2 - y^2`, `sin(x)cos(y)`, `x^2 + p*y^2`) | Test có trong `Graphing/Tests/EditMode/`; lỗi tìm được ghi vào Issue | CN 13/12 | | ⬜ |
| S1-08 | Nháp interface `ISurfaceRenderer`, `ISliceRenderer` trong `Core/` | PR mở, cả nhóm góp ý trước họp CN | CN 13/12 | | ⬜ |

### Hùng — UI và đánh giá

| # | Việc | Xong khi | Hạn | Issue | Trạng thái |
| --- | --- | --- | --- | --- | --- |
| S1-09 | Phác bố cục bảng vòng cung: chọn hàm, tham số p, nút cắt x/y/z, thanh trượt c, bảng 2D thiết diện | Ảnh phác (giấy hoặc Figma) đính vào Issue | CN 13/12 | | ⬜ |
| S1-10 | Danh sách 5–6 hàm mẫu kèm miền và ý học được (yên ngựa, paraboloid, máng, sin–cos, mặt nón, z = x² + p·y²) | Bảng trong `Docs/planning/y-tuong-du-an.md` | CN 13/12 | | ⬜ |
| S1-11 | Nháp interface `IGazeTarget`, `IGazePointer` cùng Duy | PR mở, cả nhóm góp ý trước họp CN | CN 13/12 | | ⬜ |

### Cả nhóm

| # | Việc | Người chính | Xong khi | Trạng thái |
| --- | --- | --- | --- | --- |
| S1-12 | Khởi tạo repo GitHub, LFS, tài liệu quy ước | Thái | Repo `navihat/sliceVR` có commit đầu trên `main` | ✅ |
| S1-13 | Hỏi GV 5 câu trong mục "Cần hỏi giảng viên" của `y-tuong-du-an.md` | Thái | Câu trả lời ghi vào `DECISIONS.md` (nguồn `hop-gv`) | ⬜ |
| S1-14 | Đọc `AGENTS.md`, `Docs/team/`; điền và xác nhận `team-contract.md`; bật GitHub Projects, mời thành viên | Cả nhóm | Có tên 3 người trong mục Xác nhận | ⬜ |
| S1-15 | Họp CN 13/12: review Gate 0, chốt interface, lập sprint 2 | Thái | `sprint-02.md` có trên `main` | ⬜ |

## Lịch trong tuần

| Ngày | Việc |
| --- | --- |
| T4 09/12 | Chốt hướng, khởi tạo repo |
| T5 10/12 | Hỏi GV (S1-13) |
| T6 11/12 | Kết quả thử Cardboard (S1-01), asmdef (S1-05) |
| CN 13/12 | Gate 0, họp nhóm, lập sprint 2 |

## Rủi ro

| Rủi ro | Dấu hiệu sớm | Phương án |
| --- | --- | --- |
| Cardboard XR Plugin không tương thích Unity 6000.6 | Lỗi import hoặc build ở S1-01 | Stereo tự dựng (S1-02); không gỡ lỗi plugin quá 1 ngày |
| GV không chấp nhận hướng mặt cong | Trả lời S1-13 | Quay về hướng A (khối đa diện), giữ nguyên lớp VR |
| Dự án AR chiếm hết thời gian | Việc sprint 1 trễ sang T7 | Chỉ giữ S1-01/02, S1-05, S1-13; phần còn lại chuyển sprint 2 |

## Review (điền ở buổi họp CN)

- **Đạt mục tiêu / gate?**
- **Việc chuyển sang sprint sau:**
- **Retro:** giữ … · bỏ … · thử …
