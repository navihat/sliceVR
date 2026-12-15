# Đề cương AC4010 – Thực tại ảo: yêu cầu và cách dự án đáp ứng

Tóm tắt từ đề cương phiên bản 21/09/2026 (file `AC4010-ED2-2026-09-21-12-04.docx`, không lưu trong repo). Giảng viên phụ trách: Đào Trung Kiên.

## Đánh giá học phần

| Thành phần | Tỉ trọng |
| --- | --- |
| Tham dự trên lớp | 5% |
| **Bài tập lớn và bài tập lập trình (bài tập nhóm)** | **25%**, chấm cả 5 CLO |
| Thi cuối kỳ (viết) | 70% |

Mục tiêu bài tập lớn theo đề cương: *"Xác định bài toán; phân tích yêu cầu, lập trình cài đặt, đánh giá và giải thích về kết quả đạt được"*, xây dựng một ứng dụng VR trong giáo dục bằng Unity (CLO5).

## Chuẩn đầu ra

| CLO | Nội dung |
| --- | --- |
| CLO1 | Giải thích khái niệm, nguyên lý, thành phần của hệ thống VR |
| CLO2 | Phân tích mô hình hình học, biến đổi, ánh sáng, hệ thống quang học |
| CLO3 | Vận dụng nguyên lý cảm nhận thị giác, chuyển động, âm thanh trong thiết kế và đánh giá |
| CLO4 | Áp dụng kỹ thuật theo vết và tương tác để xây dựng thành phần chức năng |
| CLO5 | Dùng công cụ (Unity) để thiết kế, triển khai, trình bày ứng dụng VR, đặc biệt trong giáo dục |

## Ánh xạ chương → phần việc trong SliceVR

| Chương | CLO | Phần việc | Người chính | Tầng |
| --- | --- | --- | --- | --- |
| Ch.1 Tổng quan, VR trong giáo dục | CLO1 | Báo cáo: thành phần hệ thống (điện thoại, kính Shinecon, Unity, Cardboard); lý do bài thiết diện mặt cong hợp với VR; so sánh với GeoGebra, CalcPlot3D, Calcflow | Thái | 2 |
| Ch.2 Mô hình hình học, biến đổi | CLO1, CLO2 | Lưới mặt z = f(x, y); chuỗi biến đổi World → SurfaceRoot → Surface/SlicePlane; mặt phẳng cắt biểu diễn bằng ma trận thuần nhất; xoay mô hình theo yaw/pitch; đầu dò điểm: giao tia nhìn với mặt z = f(x, y) | Thái | 1 |
| Ch.3 Ánh sáng, hệ thống quang học | CLO1, CLO2 | Hiển thị stereo, chỉnh méo thấu kính; hồ sơ kính Shinecon (FOV, khoảng cách thấu kính, hệ số méo k1, k2) | Duy | 2 |
| Ch.4 Cảm nhận thị giác | CLO3 | Cảm nhận độ sâu nhờ stereo (có thể so sánh bật/tắt stereo); tô màu theo độ cao, bảng màu an toàn cho người mù màu | Duy, Thái | 1, 2 |
| Ch.5 Cảm nhận và biểu diễn chuyển động | CLO1, CLO4 | Thiết kế tránh say VR: không di chuyển camera tự động, chuyển cảnh tối màn hình khi đổi chỗ đứng | Duy | 2 |
| Ch.6 Theo vết | CLO1, CLO4, CLO5 | **Cài đặt và thử nghiệm một phương pháp theo vết** (đề cương yêu cầu): ước lượng hướng xoay 3DoF; đo độ trôi yaw khi để yên 2 phút; đo độ rung con trỏ khi nhìn chăm chú; thêm bộ lọc One-Euro và so sánh trước/sau | Duy | 2 |
| Ch.7 Tương tác | CLO1, CLO5 | Con trỏ giữa tầm nhìn, nhìn giữ để chọn, nhìn giữ để chạy (kéo p), đầu dò điểm bằng ánh nhìn; locomotion bằng nhảy giữa các điểm đứng đặt sẵn (nếu làm tầng 3) | Hùng, Duy | 2 |
| Ch.8 Âm thanh | CLO1, CLO4 | Âm thanh không gian: cao độ theo z, âm báo khi lát cắt qua cực trị | Hùng | 3 |
| Ứng dụng và phát triển | CLO5 | Toàn bộ sản phẩm, báo cáo, slide, video demo | Cả nhóm | — |
| Ch.9 Đánh giá | CLO1, CLO5 | Đánh giá với 5–10 người: SUS, SSQ (say VR), bài kiểm tra trước/sau, phiếu nhiệm vụ lab | Hùng, Thái | 2 |

Tầng 1, 2, 3 theo [`y-tuong-du-an.md`](y-tuong-du-an.md). Tầng 2 không lộ thành "tính năng" khi demo nhưng chiếm khoảng nửa báo cáo và nửa số điểm. Nếu thiếu tầng này, sản phẩm chỉ là "GeoGebra đặt vào kính".
