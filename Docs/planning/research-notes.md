# Nhật ký đo thử XR của Duy · Sprint 02–03

Các ô trống chờ đo trên thiết bị. Không dùng dữ liệu giả lập từ Unity để điền. CSV lưu ở `Builds/DuyTracking` (Editor) hoặc `Application.persistentDataPath/DuyTracking` (Android).

## Sprint 03 · Pixel 4 XL, Main 0.9.3, 27/12/2026

- Máy chạy Android 13, cắm USB, màn hình ngang 3040 × 1440 ở 90 Hz. Bản thử nội bộ `vn.slicevr.main.xrtest`, versionCode 12, ARM64 IL2CPP. Trước khi mở phiên đo lúc 22 giờ 54 (UTC+7), pin 56%, nhiệt độ pin 32,2 °C, trạng thái nhiệt Android 0.
- Main hiển thị hai mắt, IPD ảo 64 mm, FOV dọc 80°, tắt lọc con trỏ, dung sai 0°. Các tệp lấy từ máy được giữ ngoài Git tại `Builds/DuyTracking/Main-0.9.3`.

### Tốc độ hiển thị khi chờ căn hướng

Máy đặt gần nằm ngửa, không thao tác. Cảnh mặc định có mặt yên ngựa, bảng điều khiển và thiết diện 2D. Lấy thời điểm trình khung hình từ cột thứ hai của `dumpsys SurfaceFlinger --latency` trên lớp SurfaceView BLAST của Main. Bỏ mốc trùng và các mốc chưa được trình. Chia 90 giây cuối thành ba khoảng 30 giây liên tiếp. Đây là số khung hình thực sự hiển thị khi cảnh đứng yên, chưa đo khi người dùng quay đầu hoặc đổi hàm.

| Khoảng | Khung hình | FPS | Trung vị Δt (ms) | P95 Δt (ms) | Δt lớn nhất (ms) |
| --- | ---: | ---: | ---: | ---: | ---: |
| 0–30 s | 1343 | 44,77 | 22,33 | 22,39 | 33,52 |
| 30–60 s | 1344 | 44,80 | 22,33 | 33,49 | 33,53 |
| 60–90 s | 1344 | 44,80 | 22,33 | 33,47 | 33,53 |

Trung bình 4031 khung hình / 90 giây = **44,79 FPS**, dưới mục tiêu 60 FPS. Chưa đủ dữ liệu để kết luận nguyên nhân. Lần sau đo đối chứng cùng cảnh ở 60 Hz. Tần số quan sát IMU được tính riêng từ CSV theo vết.

## Đo lại trên giá · Pixel 4 XL, Main 0.9.4, 28/12/2026

Máy dựng ngang, giữ yên và kết nối USB. Android 13, màn hình 90 Hz, hai mắt, IPD ảo 64 mm, FOV dọc 80°, dung sai con trỏ 0°. Dùng bản ARM64 IL2CPP `0.9.4-main`, versionCode 13. Tên tệp dùng UTC, thời điểm trong nhật ký dùng UTC+7. Dữ liệu gốc và mã kiểm tra lưu ngoài Git tại `Builds/DuyTracking/Main-0.9.4`.

### Dao động hướng nhìn trên giá

Ba lượt 30 giây từ 00:54:58 đến 00:56:43. Mỗi lượt có 5 giây chuẩn bị. Giữ mốc chữ thập cố định trong phòng, tạm dừng thao tác với bảng và phím tắt trong lúc đo. Không áp dụng lọc lên con trỏ. One Euro vẫn tính hướng đã lọc song song, với minCutoff 1,5 Hz và beta 4.

| Lượt | Tệp gốc | Giây | Mẫu hợp lệ | Hz | RMS gốc (°) | RMS lọc (°) | P95 gốc (°) | P95 lọc (°) |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | `20261227_175533_266_StationaryJitter.csv` | 30,015 | 1346/1346 | 44,812 | 0,009708 | 0,009381 | 0,015597 | 0,015234 |
| 2 | `20261227_175608_389_StationaryJitter.csv` | 30,013 | 1346/1346 | 44,814 | 0,023166 | 0,023145 | 0,038112 | 0,037858 |
| 3 | `20261227_175643_510_StationaryJitter.csv` | 30,011 | 1346/1346 | 44,816 | 0,018393 | 0,018508 | 0,031062 | 0,030702 |

Trung bình RMS của ba lượt là **0,017089°** với hướng gốc và **0,017011°** với hướng lọc. Trung vị P95 gốc là 0,031062°. RMS tính quanh hướng trung bình nên gồm cả phần trôi chậm. Để kiểm tra thêm, khớp đường thẳng theo thời gian riêng cho yaw và góc nâng rồi tính RMS của phần dư hai góc theo xấp xỉ góc nhỏ. Kết quả ba lượt lần lượt là 0,00776°, 0,00774° và 0,00753°. Mức dao động còn lại gần nhau hơn khi bỏ xu thế tuyến tính.

Đây là số đo đối chứng trên giá. Chưa có dao động đầu người nên chưa dùng các giá trị này để đặt dung sai cho thao tác nhìn giữ trên kính.

### S3-20 · Đo lại độ trôi yaw trong cùng phiên

Mở lại Main sau khi đo rung. Từ 00:56:48 đến 01:03:04, ứng dụng chạy liên tục, không có Recenter hoặc thay đổi Stereo trong ba lượt trôi. Máy chờ 5 giây trước mỗi lượt. Nhiệt độ pin 31,7 °C đầu phiên và 31,3 °C cuối phiên, trạng thái nhiệt Android 0. Cảm biến gia tốc cho giá trị xấp xỉ (9,71, −0,18, 1,19) m/s² lúc kiểm tra tư thế đầu phiên và trong lượt cuối.

| Lượt | Tệp gốc | Giây | Mẫu hợp lệ | Hz | Δ yaw (°) | Trôi (°/phút) | Δt lớn nhất (ms) |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | `20261227_175853_879_Drift.csv` | 120,013 | 5379/5379 | 44,812 | +1,702431 | +0,851120 | 24,156 |
| 2 | `20261227_180059_083_Drift.csv` | 120,004 | 5379/5379 | 44,815 | +0,663638 | +0,331808 | 24,470 |
| 3 | `20261227_180304_272_Drift.csv` | 120,013 | 5380/5380 | 44,820 | +0,088587 | +0,044289 | 24,334 |

Trung bình độ lớn tốc độ trôi **0,409°/phút**, trung vị **0,332°/phút**. Tính từ CSV gốc, góc thay đổi tổng cộng +2,509° từ mẫu đầu tới mẫu cuối, tính cả hai khoảng chờ. Không có bước nhảy vượt 0,005° giữa hai mẫu liên tiếp trong từng lượt. Cả sáu lượt đo rung và trôi có đủ 20.176 mẫu, thời gian tăng liên tục. Tần số quan sát theo khung hình khoảng 44,8 Hz, dưới mục tiêu 60 Hz.

Hướng ước lượng thay đổi nhanh hơn trong hai phút đầu rồi chậm dần. Các lượt có cùng thời lượng nhưng nằm ở các giai đoạn khác nhau sau khi ứng dụng mở. Ở lần đo trước trên Main 0.9.3, lượt bù cũng bắt đầu ngay khi mở lại ứng dụng. Vì vậy hãy báo cáo từng lượt kèm thời gian chờ. Chưa đủ căn cứ quy nguyên nhân cho một cảm biến riêng lẻ. [Tài liệu cảm biến Android](https://source.android.com/docs/core/interaction/sensors/sensor-types#rotation_vector) mô tả cách Rotation Vector dùng gia tốc kế và từ kế để bù trôi con quay. Ứng dụng đo hướng của Rig sau khi xử lý.

### Kích hoạt bài đo rung

Thay `drift` trong lệnh ADB ở mục chạy lại S3-20 bằng `jitter-static` để đo trên giá, hoặc `jitter` cho người đeo kính. Khi đeo kính, nhìn giữ vào ô bắt đầu phía trên, sau đó nhìn tự nhiên vào dấu cộng vàng trong cả ba lượt. Mỗi lượt có 5 giây chuẩn bị. Tệp trên giá mang hậu tố `StationaryJitter`, tệp khi đeo kính mang hậu tố `Jitter`.

## S3-20 · Lần đo trước trên Pixel 4 XL, Main 0.9.3, 28/12/2026

Đo từ 00:37 đến 00:46 (UTC+7), Main 0.9.3, Android 13, cắm USB. Điện thoại dựng ngang theo tư thế đeo kính, giữ yên. Màn hình 90 Hz, hai camera cách nhau 64 mm, FOV dọc 80°, lọc con trỏ tắt, dung sai 0°. Pin 63% cả đầu và cuối, nhiệt độ pin từ 30,7 đến 31,1 °C. Trạng thái nhiệt Android bằng 0 ở hai thời điểm.

| Lượt theo thứ tự ghi | Kết thúc (UTC+7) | Δ yaw (°) | Trôi (°/phút) | Δt lớn nhất (ms) |
| --- | --- | ---: | ---: | ---: |
| 1 | 00:39:51 | −1,827610 | −0,913740 | 25,918 |
| 3 | 00:44:01 | −0,144107 | −0,072045 | 25,132 |
| Bù sau khi mở lại Main | 00:46:21 | +1,947376 | +0,973672 | 25,755 |

**Trung bình độ lớn tốc độ trôi là 0,653°/phút**, trung vị 0,914°/phút. Ba lượt có cả hai chiều trôi, nên lấy trị tuyệt đối từng lượt trước khi tính trung bình. Lượt 1 và lượt bù bắt đầu ngay sau khi mở ứng dụng, còn lượt 3 diễn ra khi máy đã chạy vài phút. Cần đo thêm với cùng thời gian chờ để kiểm tra ảnh hưởng của giai đoạn khởi động.

Đủ 16.139/16.139 mẫu hợp lệ, thời gian tăng liên tục, chênh lệch yaw tính lại từ quaternion so với CSV dưới 0,000001°. Tần số ghi theo khung hình khoảng 44,82 Hz, dưới mục tiêu 60 Hz. Lượt bù có độ lệch cực đại so với hướng trung bình là 1,009° nhưng mức thay đổi giữa hai khung hình liên tiếp không vượt 0,004°, không có Recenter trong lượt này.

Loại lượt 2 (`20261227_174156_306_Drift.csv`) do log ghi nhận Recenter lúc 00:40:56,825 và yaw nhảy 2,247° giữa hai khung hình. Lưu riêng trong `excluded/`. Tệp dừng sớm sau 5,7 giây lúc 00:02 thuộc phiên khác. Thư mục dữ liệu của phiên mới là `Builds/DuyTracking/Main-0.9.3/20261228-0037`. Ngày trong tên CSV là ngày UTC.

### Chạy lại S3-20

Dựng điện thoại theo chiều ngang như khi đeo kính, cạnh dài tựa lên giá, giữ yên. Khi Main không ghi dữ liệu, dùng lệnh sau trên máy tính có ADB để mở lại phiên đo. Thay `DEVICE` bằng mã thiết bị.

```sh
adb -s DEVICE shell am start -S -W -n vn.slicevr.main.xrtest/com.unity3d.player.UnityPlayerGameActivity --es slicevrTrial drift
```

Theo dõi các dòng `[Drift]` của Unity trong logcat. Ứng dụng chờ IMU ổn định ở tư thế ngang rồi ghi ba lượt, mỗi lượt có 5 giây chuẩn bị và 120 giây lấy mẫu. Giữ máy yên đến khi báo hoàn tất cả ba lượt. Lấy các cặp CSV từ `/sdcard/Android/data/vn.slicevr.main.xrtest/files/DuyTracking`. Ghi rõ thời điểm kết thúc theo UTC trong tên tệp. Mở Main bình thường sẽ không kích hoạt quy trình này.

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
| Trôi 1 | `20261227_173951_094_Drift.csv` | 120,009 | 5380/5380 | 44,822 | −0,913740 | — | — | — | Đủ thời lượng, dưới 60 Hz |
| Trôi 3 | `20261227_174401_519_Drift.csv` | 120,015 | 5380/5380 | 44,819 | −0,072045 | — | — | — | Đủ thời lượng, dưới 60 Hz |
| Trôi bù lượt 2 | `20261227_174621_445_Drift.csv` | 120,002 | 5379/5379 | 44,816 | +0,973672 | — | — | — | Mở lại Main, dưới 60 Hz |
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
| Khoảng cách hai camera ảo (mm) | 64 | Main 0.9.3, kiểm tra lúc bật Stereo bằng log trên Pixel. Khi tắt đặt IPD bằng 0. |
| FOV dọc camera (°) | 80 | Cấu hình hai camera Main 0.9.3. Chưa đo FOV hữu dụng qua kính. |
| Dung sai con trỏ (°) | | Thử trung vị của ba `p95_raw_deg` hợp lệ ở bài Rung, so với 0° và kiểm tra nhầm nút. |
| Độ rõ, méo ở rìa và cảm nhận độ sâu | | Quan sát lưới hoặc hệ trục từng mắt và cả hai mắt. |

Số mặc định trong Rig chỉ dùng để dựng thử. Nếu có FOV quảng cáo, kiểm tra đó là góc dọc, ngang hay chéo trước khi dùng. Để ước lượng FOV dọc thực, có thể đối chiếu hai mốc ảo ở biên trên và dưới với hai mốc thật nhìn từ cùng vị trí mắt sau khi tháo kính. Với khoảng cách vuông góc tới bảng là d, độ cao trên và dưới tầm mắt là a và b, góc xấp xỉ atan(a/d) + atan(b/d), đổi sang độ. Lặp lại và ghi độ chênh. Tránh suy ngược FOV vật lý chỉ từ kích thước vật ảo trong Unity.

## S2-15 và S2-18 · Kiểm tra trên kính

| Bản thử | Kích thước và khoảng cách | Đọc được cả hai mắt | Chọn đúng / tổng | Chọn nhầm | Nhận xét |
| --- | --- | --- | --- | --- | --- |
| Duy, chữ nút công cụ 43, Gốc 50 | Canvas 0,001 m/đơn vị, cách theo trục Z 1,8 m | | | | |
| Hùng, nút thường và điều chỉnh liên tục | | | | | |

Thử nút giữa và mép bảng. So sánh số lần mất tiến trình, nhầm nút và khả năng đọc sau khi đổi dung sai. Với stereo, thử riêng một lượt đổi bật → tắt → bật, kiểm tra hai khung hình, chuyển tối, mất và hồi phục độ sâu, cùng chuỗi `1 → 0 → 1` trong CSV. Không dùng lượt này để tính độ trôi hay rung.

## Graphing · Trade-off khi tính mặt cong và thiết diện, 29/12/2026

### Kết luận

- **Trade-off chính là miền vẽ ↔ độ mịn ↔ thời gian tính.** Lưới mặc định luôn có 65 × 65 = 4.225 điểm. Tăng miền vẽ không làm tính lâu hơn mà làm lưới thưa đi. Muốn giữ độ mịn thì phải thêm điểm.
- **Chọn giữ cố định số điểm** để thời gian tính không tăng theo miền vẽ. Hàm tự nhập dùng miền x, y ∈ [−2, 2], |z| ≤ 4.
- **Đã thay NCalc bằng phần tính tự viết (30/12/2026).** Trên Mono của Unity, bước tính điểm nhanh hơn 19–51 lần và không còn cấp phát bộ nhớ tạm.
- **Hàm chỉ được tính lại khi đổi hàm hoặc đổi p.** Đổi c, đổi trục, nhập mặt phẳng cắt và ẩn nửa mặt đều dùng lại lưới đã có.
- **Chưa đo thời gian vẽ mặt cong trên điện thoại.** Các số bên dưới đo trên PC.

### Cách tính hiện tại

1. Chia đều [−range, range] theo x và y thành 64 × 64 ô. `range` và `zLimit` đặt riêng cho từng hàm mẫu.
2. Parser đổi biểu thức thành dãy lệnh hậu tố một lần, ví dụ x² + 1 thành `x, Square, 1, Add`. `CompiledFunction` chạy dãy lệnh đó tại từng điểm lưới trên một mảng `double` dùng lại.
3. Nối mỗi ô thành hai tam giác, tối đa 8.192 tam giác. Bỏ tam giác có đỉnh không xác định hoặc |z| > zLimit.
4. Thiết diện: tính khoảng cách có dấu d từ mỗi đỉnh tới mặt phẳng cắt. Cạnh PQ có hai đầu trái dấu thì bị cắt tại P + t(Q − P), với t = −d_P / (d_Q − d_P). Nối hai giao điểm của mỗi tam giác thành một đoạn.

| Thao tác | Số lần tính f(x, y) | Việc phải làm |
| --- | ---: | --- |
| Đổi hàm, đổi p | 4.225 | Tính lại cả mặt, rồi cắt lại |
| Đổi c, đổi trục, nhập mặt phẳng cắt | 0 | Duyệt tối đa 8.192 tam giác |
| Ẩn nửa mặt | 0 | Chia lại các tam giác bị cắt |
| Quay đầu, xoay mô hình | 0 | Không tính lại mặt hay thiết diện |

### Miền vẽ và độ mịn

Sai số z lớn nhất của z = x² + y² khi thay mặt cong bằng tam giác phẳng. Với hàm này sai số bằng h²/2, h là bước lưới. Hàm khác có sai số khác.

| Miền x, y | 32 × 32 ô | 64 × 64 ô (mặc định) | 128 × 128 ô |
| --- | ---: | ---: | ---: |
| [−2, 2] | 0,0078 | **0,0020** | 0,0005 |
| [−5, 5] | 0,0488 | 0,0122 | 0,0031 |
| [−10, 10] | 0,1953 | 0,0488 | 0,0122 |

Tăng gấp đôi số ô mỗi chiều thì sai số giảm 4 lần, nhưng số điểm và số tam giác tăng khoảng 4 lần.

### So sánh NCalc và phần tính tự viết, 30/12/2026

Máy i5-12450H, Mono đi kèm Unity 6000.6.4f1, chạy ngoài Editor. Lưới 64 × 64 ô, trung vị của 60 lần (NCalc) và 300 lần (tự viết), chỉ gồm bước tính điểm. **Không đại diện cho điện thoại** (APK chạy IL2CPP).

| Hàm | NCalc | Tự viết | Nhanh hơn | NCalc cấp phát | Tự viết cấp phát |
| --- | ---: | ---: | ---: | ---: | ---: |
| xy | 1,79 ms | 0,092 ms | 19 lần | 1,8 MB | 0 |
| x² − y² | 4,26 ms | 0,101 ms | 42 lần | 4,7 MB | 0 |
| √(x² + y²) | 5,17 ms | 0,118 ms | 44 lần | 5,7 MB | 0 |
| sin(x)cos(y) | 3,37 ms | 0,151 ms | 22 lần | 3,9 MB | 0 |
| sin(x²+y²)/(1+x²+y²) | 9,85 ms | 0,195 ms | 51 lần | 12,5 MB | 0 |
| √(4−x²−y²) + sin(3x)cos(3y)e^(−x²) | 13,52 ms | 0,479 ms | 28 lần | 18,7 MB | 0 |
| peaks (3 cụm mũ) | 27,66 ms | 0,668 ms | 41 lần | 39,3 MB | 0 |

- **Độ đúng:** so 20.000 biểu thức ngẫu nhiên, thông báo lỗi giống hệt. Trong khoảng 200.000 giá trị có 666 giá trị lệch: 664 do bản cũ làm tròn π và e còn khoảng 15 chữ số, lộ ra ở chỗ gần chia cho 0; 2 giá trị nằm đúng điểm chia cho 0, cả hai bản đều ra NaN hoặc vô cực.
- **Bộ nhớ tạm của NCalc** tăng theo cả số điểm lẫn độ phức tạp của hàm. Bộ nhớ lưu lưới chỉ phụ thuộc số điểm.

### Thời gian tính điểm trên PC khi còn dùng NCalc

Máy i5-12450H, .NET 10, ngoài Unity. Trung vị của 100 lần, chỉ gồm bước gọi NCalc, chưa gồm dựng Mesh. Dùng để so sánh các hàm với nhau, **không đại diện cho điện thoại**.

| Hàm | 32 × 32 ô | 64 × 64 ô | 128 × 128 ô | Bộ nhớ cấp phát (64 × 64) |
| --- | ---: | ---: | ---: | ---: |
| xy | 0,24 ms | 0,80 ms | 2,49 ms | 1,2 MB |
| sin(x)cos(y) | 0,38 ms | 1,51 ms | 5,77 ms | 2,6 MB |
| x² + y² | 1,09 ms | 2,47 ms | 8,23 ms | 3,4 MB |
| sin(x²+y²)/(1+x²+y²) | 1,11 ms | 4,18 ms | 16,51 ms | 8,0 MB |
| √(4−x²−y²) + sin(3x)cos(3y)e^(−x²) | 1,70 ms | 4,86 ms | 19,17 ms | 10,6 MB |

- Bộ nhớ lưu lưới không phải điểm nghẽn. Phần đáng chú ý là bộ nhớ tạm NCalc cấp phát mỗi lần vẽ, vì dọn bộ nhớ có thể gây khựng hình. Đây là một lý do thay NCalc.
- sin(x)cos(y) viết thẳng bằng C# mất 0,044 ms ở lưới 64 × 64 (lần nhanh nhất, đo riêng), so với 1,30 ms của NCalc trong cùng lần đo. Đây là mức trần khi thay NCalc.

### Ước lượng trên điện thoại khi còn dùng NCalc

Dự án 3d_grapher đo trên Pixel 4 XL (IL2CPP, 06/12/2026): 200 mẫu mất 0,24–0,25 ms, riêng lần đầu mất 3,18 ms. Số này đo với hàm `x`, là hàm đơn giản nhất. Nhân theo số điểm thì 4.225 điểm mất khoảng 5 ms, nên **5 ms là mức ước lượng cho hàm đơn giản nhất**. Hàm phức tạp có thể lâu hơn nhiều lần và vượt ngân sách 16,7 ms của một khung hình ở 60 FPS.

Đo bằng cách nhập hàm trong Main rồi đọc log. Bỏ lần vẽ đầu sau khi mở app, lấy trung vị ít nhất 5 lần.

```sh
adb logcat -s Unity | grep "\[Graph\]"
```

| Hàm | Tính điểm (ms) | Dựng lưới (ms) | Tổng (ms) | Máy, bản APK |
| --- | ---: | ---: | ---: | --- |
| xy | | | | |
| sin(x)cos(y) | | | | |
| sin(x²+y²)/(1+x²+y²) | | | | |

### Các lựa chọn

| Vấn đề | Lựa chọn | Được | Mất | Hướng chọn |
| --- | --- | --- | --- | --- |
| Miền vẽ | Mở rộng, giữ số điểm | Thấy nhiều hơn, thời gian tính không tăng | Lưới thưa, sai số tăng theo bình phương bước lưới | Dùng khi cần thêm hàm mẫu |
| Miền vẽ | Mở rộng, tăng số điểm | Giữ độ mịn | Thời gian tính và số tam giác tăng | Chưa làm |
| Thiết diện | Cắt lưới tam giác có sẵn | Không tính lại hàm, khớp với mặt đang hiện, cắt được mọi hướng | Chính xác theo độ mịn của lưới | **Đang dùng** |
| Thiết diện | Thay c vào hàm rồi lấy mẫu lại | Điểm nằm đúng trên mặt cong | Tính lại hàm mỗi lần đổi c, khó dùng cho z = c và mặt nghiêng | Chỉ còn ở bản demo cũ |
| Nguồn hàm | Danh sách hàm mẫu | Luôn có hình, miền vẽ phù hợp | Ít lựa chọn | **Đang dùng** |
| Nguồn hàm | Nhập tự do bằng nhìn giữ | Thử được nhiều hàm | Mỗi phím 1,5 giây, hàm có thể nằm ngoài miền vẽ | Đã code, chờ kiểm tra |
| Mặt cắt | Nhập phương trình mặt phẳng bất kỳ bằng nhìn giữ | Có thêm dạng thiết diện, ví dụ x + z = 1 cắt paraboloid thành elip | Mỗi phím 1,5 giây, người dùng phải biết phương trình mặt phẳng | Đã code, chờ kiểm tra |

Nhập hàm tự do và cắt bằng mặt phẳng nghiêng trái với phạm vi đã ghi trong `DECISIONS.md` và `y-tuong-du-an.md`. Nhóm cần thống nhất trước khi đưa vào bản nộp.

### Giới hạn

- **Ngoài miền vẽ:** √(x² + y² − 9) không có điểm nào trong [−2, 2]². Trong bản đang chờ kiểm tra, app báo lỗi và giữ mặt cũ.
- **Mép bị răng cưa:** tam giác vượt zLimit bị bỏ cả hình, thấy ở Paraboloid tại |z| = 4.
- **Dao động nhanh:** sin(50x) chỉ có khoảng 2 điểm mỗi chu kỳ nên hình sai.
- **Đỉnh hẹp, đỉnh nhọn, bước nhảy** nằm giữa hai điểm lưới có thể bị mất, bị cùn hoặc bị nối thành dốc.
- **`DomainValidator`** không dùng nguyên trạng được: lớp này chỉ kiểm tra hàm một biến và từ chối cả hàm khi có một điểm không xác định, trong khi mặt cong vẫn vẽ được phần còn lại.

### Thứ tự tối ưu

1. Điền bảng đo trên điện thoại. Tổng dưới khoảng 16 ms thì chưa cần tối ưu.
2. Giữ parser, thay NCalc bằng dãy lệnh tự chạy: **đã làm** ngày 30/12/2026.
3. Nếu vẫn khựng, chia việc tính qua nhiều khung hình rồi mới thay mặt cũ. Tổng thời gian không giảm nhưng hình không bị đứng.
