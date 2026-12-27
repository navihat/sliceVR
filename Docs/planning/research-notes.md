# Nhật ký đo thử XR của Duy · Sprint 02

**Chưa có số đo từ điện thoại hoặc kính thật.** Các ô trống chờ đo trên thiết bị. Không dùng dữ liệu giả lập từ Unity để điền. CSV lưu ở `Builds/DuyTracking` (Editor) hoặc `Application.persistentDataPath/DuyTracking` (Android).

## Điều kiện thử

Ghi cho mỗi đợt đo. Khi thay đổi cấu hình, ghi lại điều kiện bên cạnh từng lượt.

- Ngày giờ, mã bản APK, mẫu điện thoại, bản Android, độ phân giải và tần số màn hình ...
- Mẫu kính Shinecon, vị trí núm chỉnh, hướng lắp ngang Landscape Left, nơi đo, cách cố định máy ...
- Stereo, FOV dọc, khoảng cách hai camera khi bật stereo, dung sai, trạng thái lọc ...
- Mốc nhìn, ánh sáng, nguồn rung, nhiệt độ hoặc dấu hiệu máy giảm tốc ...
- Nếu có người thử, chỉ ghi mã P01, P02… Giữ CSV ngoài Git.

## S2-02 và S2-03 · Quy trình

1. Chờ máy ổn định và ứng dụng căn hướng ban đầu. Giữ nguyên cấu hình trong một lượt. Thử ban đầu với **Lọc tắt**, dung sai 0°. Tránh đổi stereo khi đo.
2. **Trôi 120 s**. Cố định điện thoại theo tư thế đeo kính, nhìn ngang, để yên trên giá. Dùng Tab và Chọn để bắt đầu khi máy đã cố định hoặc dùng nhìn giữ rồi đặt máy vào giá trong 5 giây chuẩn bị. Tránh hướng thẳng lên hoặc xuống vì góc yaw không xác định gần phương thẳng đứng. Giữ nguyên 120 giây. Lặp lại ba lần.
3. **Rung 30 s**. Đeo kính, chọn bài Rung, kích hoạt Ghi CSV. Trong 5 giây chuẩn bị, đưa tâm nhìn vào một điểm cố định trên hệ trục, cách xa nút bấm. Nhìn tự nhiên vào cùng điểm suốt 30 giây. Lặp lại ba lần. Ghi rõ đây là dao động của cả đầu và hệ theo vết. Có thể đo máy trên giá thêm một lượt để đối chiếu.
4. Mỗi lần đợi báo lưu xong. Đối chiếu tệp có cùng tên gốc và đuôi `.summary.csv`. Chỉ dùng lượt đủ thời lượng có `complete=1`, `sensor_samples=samples`, thời gian tăng đều và không có ngắt quãng. Đánh dấu riêng nếu chưa đạt mục tiêu 60 mẫu/giây. Thử lại nếu di chuyển ngoài ý muốn, vào nền hoặc thiếu cảm biến.

| Lượt | Tệp gốc | Giây | Mẫu có cảm biến / tổng | Hz | Trôi °/phút | RMS gốc ° | RMS lọc ° | P95 gốc ° | Điều kiện và nhận xét |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Trôi 1 | | | | | | — | — | — | |
| Trôi 2 | | | | | | — | — | — | |
| Trôi 3 | | | | | | — | — | — | |
| Rung 1 | | | | | — | | | | |
| Rung 2 | | | | | — | | | | |
| Rung 3 | | | | | — | | | | |

### Cách đọc số liệu

- Một hàng CSV ứng với một frame, thời gian `t_s` bắt đầu từ mẫu đầu tiên. `hz = (samples − 1) / seconds`. Đây là tần số quan sát của ứng dụng. Cờ `sensor` cho biết AttitudeSensor có quaternion hợp lệ, không đảm bảo phần cứng gửi giá trị mới ở mỗi frame.
- `qx…qw` là quaternion của Rig sau đổi hệ trục và căn hướng. `yaw_deg` đã nối góc qua biên ±180°. `yaw_deg_min = (yaw cuối − yaw đầu) × 60 / seconds`. Ghi cả dấu, dùng trị tuyệt đối khi so độ lớn.
- `raw_x…z` và `filtered_x…z` là hướng trước và sau bộ lọc One Euro. Bộ lọc vẫn tính để so sánh khi `filter_on=0`. Chỉ con trỏ dùng hướng đã lọc khi bật. `stereo` ghi 0 hoặc 1 trên từng hàng.
- RMS là căn bậc hai của trung bình bình phương góc giữa từng hướng và hướng trung bình đã chuẩn hóa của chuỗi tương ứng. P95 là góc ở vị trí làm tròn lên của 0,95 × số mẫu sau khi xếp tăng dần, đếm từ 1. Hai chỉ số đều tính bằng độ.

## S2-04 · Hồ sơ Shinecon

| Đại lượng | Số đo | Cách đo, sai số và cấu hình |
| --- | --- | --- |
| Khoảng cách tâm hai thấu kính (mm) | | Đo tâm đến tâm ở vị trí núm đang sử dụng. Phân biệt với khoảng cách đồng tử của người đeo. |
| FOV dọc hữu dụng mỗi mắt (°) | | Ghi nguồn thông số hoặc phương pháp đo thực tế, vị trí mắt và khoảng cách tới kính. |
| Khoảng cách hai camera ảo (mm) | | `ipd_on_mm` trong bản tóm tắt là khoảng cách được cấu hình khi bật stereo. |
| FOV dọc camera (°) | | `vertical_fov_deg` là thông số dựng hình. |
| Dung sai con trỏ (°) | | Thử trung vị của ba `p95_raw_deg` hợp lệ ở bài Rung, so với 0° và kiểm tra nhầm nút. |
| Độ rõ, méo ở rìa và cảm nhận độ sâu | | Quan sát lưới hoặc hệ trục từng mắt và cả hai mắt. |

Số mặc định trong Rig chỉ dùng để dựng thử. Nếu có FOV quảng cáo, kiểm tra đó là góc dọc, ngang hay chéo trước khi dùng. Để ước lượng FOV dọc thực, có thể đối chiếu hai mốc ảo ở biên trên và dưới với hai mốc thật nhìn từ cùng vị trí mắt sau khi tháo kính. Với khoảng cách vuông góc tới bảng là d, độ cao trên và dưới tầm mắt là a và b, góc xấp xỉ atan(a/d) + atan(b/d), đổi sang độ. Lặp lại và ghi độ chênh. Tránh suy ngược FOV vật lý chỉ từ kích thước vật ảo trong Unity.

## S2-15 và S2-18 · Kiểm tra trên kính

| Bản thử | Kích thước và khoảng cách | Đọc được cả hai mắt | Chọn đúng / tổng | Chọn nhầm | Nhận xét |
| --- | --- | --- | --- | --- | --- |
| Duy, chữ nút công cụ 43, Gốc 50 | Canvas 0,001 m/đơn vị, cách theo trục Z 1,8 m | | | | |
| Hùng, nút thường và điều chỉnh liên tục | | | | | |

Thử nút giữa và mép bảng. So sánh số lần mất tiến trình, nhầm nút và khả năng đọc sau khi đổi dung sai. Với stereo, thử riêng một lượt đổi bật → tắt → bật, kiểm tra hai khung hình, chuyển tối, mất và hồi phục độ sâu, cùng chuỗi `1 → 0 → 1` trong CSV. Không dùng lượt này để tính độ trôi hay rung.
