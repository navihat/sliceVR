# Sprints

Mỗi sprint kéo dài 1 tuần (thứ Hai – Chủ nhật). Ngày cuối thứ Hai 28/12 dành cho nộp bài.

## Nhịp làm việc

| Khi nào | Việc |
| --- | --- |
| CN, họp cuối tuần | Review sprint vừa xong (demo trên kính, đánh dấu trạng thái, retro) → lập sprint mới từ [`_template.md`](_template.md) |
| Giữa tuần (T4) | Cập nhật trạng thái trong file sprint, báo việc bị chặn |

- Tên file: `sprint-NN.md` (ví dụ `sprint-02.md`).
- Mã việc: `S<sprint>-<số>` (ví dụ `S2-07`). Mỗi việc tạo một Issue trên GitHub Projects và ghi số Issue vào cột `Issue`.
- Trạng thái: ⬜ chưa làm · 🔄 đang làm · ✅ xong · ⛔ bị chặn · ➡️ chuyển sprint sau.
- "Xong" theo [`team-contract.md`](../team/team-contract.md): đã merge vào `main`, có test với phần logic, đã chạy trên điện thoại đặt trong kính nếu liên quan hiển thị hoặc tương tác.
- Chỉ lập chi tiết sprint sắp tới; các sprint sau chỉ có mục tiêu ở bảng dưới và được chi tiết hoá ở buổi họp CN trước đó.

## Lộ trình

Dự án AR (3d_grapher) nộp 13h30 thứ Tư 23/12 và được ưu tiên đến lúc đó. Sprint 2 chỉ giao việc vừa sức khi làm song song.

| Sprint | Ngày | Mục tiêu sprint | Gate | File |
| --- | --- | --- | --- | --- |
| 1 | 07–13/12 | Khởi tạo repo và quy ước; hỏi GV về hướng đề tài; Cardboard (hoặc stereo tự dựng) chạy trên máy thật; chép parser từ 3d_grapher | **Gate 0 (13/12):** có cảnh stereo theo vết đầu chạy trên kính | [sprint-01.md](sprint-01.md) |
| 2 | 14–20/12 | Mặt cong và lát cắt x/y/z; con trỏ nhìn giữ (chọn và chạy); bảng world-space; đầu dò điểm, giữ nhiều lát cắt, kéo p, tô màu theo độ cao, bật/tắt stereo; thí nghiệm đo độ trôi và độ rung; nháp phiếu nhiệm vụ và bộ câu hỏi đánh giá | **Gate 1 (20/12):** bản tối thiểu (mặt cong + lát cắt + nhìn giữ) chạy trên kính; công cụ lab không chặn gate | [sprint-02.md](sprint-02.md) |
| 3 | 21–27/12 | 21–23/12: chỉ sửa lỗi nhỏ và việc công cụ lab còn dở từ sprint 2. 24–25/12: tiếp tuyến, bộ lọc One-Euro. 24–27/12: so sánh trước/sau; tầng 3 nếu kịp; đánh giá với 5–10 bạn (SUS, SSQ, pre/post); xử lý số liệu | **Gate 2 (25/12):** đóng băng tính năng, build APK đánh giá | (lập ở họp CN 20/12) |
| — | T2 28/12 | Hoàn thiện báo cáo, slide, video demo; nộp trước 23h59 | | |

Hành động khi trượt gate:

- **Gate 0:** Cardboard XR Plugin không chạy trên Unity 6000.6 → chuyển ngay sang stereo tự dựng, không cố gỡ lỗi plugin.
- **Gate 1:** bản tối thiểu chưa chạy trên kính → bỏ tầng 3, dồn người vào tầng 1 và 2.
- **Gate 2:** tính năng chưa xong thì cắt, theo thứ tự tô màu → tiếp tuyến → kéo p → giữ nhiều lát → đầu dò (bật/tắt stereo giữ lại vì là số liệu Ch.4); không lùi buổi đánh giá, vì chương 9 cần số liệu thật.
