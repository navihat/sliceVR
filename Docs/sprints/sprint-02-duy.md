# Sprint 02 của Duy · Kế hoạch thực hiện từ 18/12/2026

Dựa trên [phân công Sprint 02](sprint-02.md) và [kiến trúc nhóm](../team/project-overview.md). Mốc chốt là Gate 1 ngày 20/12. Kế hoạch này không thay đổi phân công của nhóm.

[Chạy bản thử trong Unity và trên điện thoại](duy-unity.md) · [Nhật ký và quy trình đo](../planning/research-notes.md)

| Thời điểm | Việc | Điều kiện kiểm tra |
| --- | --- | --- |
| 18/12, trước tích hợp | **S2-01** Tách GazePointer khỏi năm nút sandbox, tái dùng vòng tiến trình và bộ đếm. Cùng Thái rà soát phần nhìn giữ của S2-05. | Chọn một lần sau 1,5 giây. Chạy chỉ tính thời gian sau ngưỡng, dừng ngay khi rời. Đổi nút phải đếm lại. Thử cả khi tắt tay cầm. |
| 18/12, lần tích hợp đầu | **S2-15** Cùng Hùng thử chữ, khoảng cách và vùng chọn trên kính. Thử một nút thường và một nút điều chỉnh liên tục của UI. | Ghi kích thước đọc được, số lần chọn nhầm, nhận xét về khoảng cách và độ ổn định. Thống nhất tên assembly UI trước khi gộp code. |
| 18/12 | **S2-02** TrackingRecorder, bật/tắt bằng một nút Chọn. | Đo trên điện thoại 120 giây, mục tiêu 60 mẫu/giây. Ghi thời điểm, hướng đầu và trạng thái stereo, kiểm tra tần số thực, không ghi danh tính. |
| 19/12 | **S2-03, S2-04** Đo độ trôi 3 lần × 120 giây, rung 3 lần × 30 giây. Đo FOV và khoảng cách hai thấu kính Shinecon. | Ghi điều kiện, độ/phút, độ rung, FOV và thông số kính trong research-notes.md. Chọn dung sai theo số đo. |
| 19–20/12 | **S2-16** Cùng Thái và Hùng nối đồ thị, bảng 2D và nhìn giữ trong Main bằng Unity Editor. Build APK và thử trên kính. | Không cần joystick vẫn chọn hàm, đổi trục x/y/z, chỉnh c và xem thiết diện 3D, 2D. Thử lại sau khi khởi động ứng dụng. |
| 20/12 nếu đủ thời gian | **S2-18** Bật/tắt stereo qua IStereoControl. | Giữ hai khung hình, đổi IPD qua màn tối khoảng 0,3 giây, ghi trạng thái vào CSV. |

## Thứ tự ưu tiên

Khi thiếu thời gian, bảo vệ S2-01, S2-15 và S2-16. Chuyển phần đo hoặc stereo còn dở sang Sprint 03 theo kế hoạch chung. Bộ lọc One-Euro và so sánh số liệu thuộc mốc 24–25/12. Không tự đánh dấu đạt Gate 1 từ kết quả chạy thử trong Editor.

## Phạm vi lần này

- Chỉ thử trên nhánh cục bộ feat/xr-vr-controls. Giữ các interface tạm trong XR/Duy/Contracts. Chờ Thái chốt Core rồi mới chuyển sang interface chung và tích hợp Main. Không đẩy lên remote.
- XR quản lý tia nhìn từ Rig, thời gian giữ và sự kiện. UI cung cấp vùng nhận và hành động.
- Duy dùng lại năm nút hiện có. Gốc là Chọn, mũi tên Smooth là Chạy và mũi tên Snap là Chọn. Joystick ngắt đếm, Tab chỉ đổi mục, Chọn kích hoạt ngay một lần.
- Mở màn hiệu chỉnh ở VR, cho chuyển qua lại với 2D và dùng chung cấu hình chưa lưu. Kiểm tra chọn bằng ánh nhìn, gán phím, đo hành trình, giữ tăng giảm và chuyển tới Duy.
- Làm thử trong Duy cả con trỏ, CSV, đo trôi và rung, cấu hình kính, bật/tắt stereo và kiểm tra tích hợp. Giữ nguyên các tệp scene. Số đo, thử chữ trên kính và duyệt bản tích hợp do nhóm xác nhận sau.
