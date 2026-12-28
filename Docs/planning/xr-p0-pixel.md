# Main P0 trên Pixel 4 XL

Bản thử trên nhánh `feat/xr-room-6dof`, theo [kế hoạch P0](xr-room-6dof.md). P0 dùng Main 3DoF. Camera chưa tham gia, vì vậy tần số camera không áp dụng. Bản Room, phép đo dịch chuyển và thử nghiệm trên kính thuộc các bước sau.

## Kết quả trên Pixel 4 XL ngày 28/12/2026

Main `0.9.5-main-p0` chạy trên Android 13, 3040 × 1440, hai mắt, IPD ảo 64 mm. Đã cài cập nhật từ 0.9.4. Mã nguồn P0 tương ứng `27d3a43` và `f73493e`. Bản dựng dùng nền `a98e24e` và mã XR tại thời điểm trước khi commit, đã đối chiếu SHA-256. APK có SHA-256 `5D4614DC387F32CCA00FDAE935B9AC861D6DC88B63589AD9DC54502545709516`.

| Hz thực / FPS yêu cầu | Cửa sổ đo | Khung trình | FPS | Trung vị (ms) | P95 (ms) | P99 (ms) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 60 / 60, mặc định | 30 giây đầu | 1.795 | 59,83 | 16,71 | 16,73 | 16,74 |
| 60 / 60, mặc định | 30 giây giữa | 1.795 | 59,83 | 16,71 | 16,73 | 16,75 |
| 60 / 60, mặc định | 30 giây cuối | 1.796 | 59,87 | 16,71 | 16,73 | 16,76 |
| 90 / 60, đối chứng | 15 giây | 673 | 44,87 | 22,29 | 33,41 | 33,45 |
| 90 / 90, đối chứng | 15 giây | 1.346 | 89,73 | 11,15 | 11,16 | 11,17 |

**Chọn mặc định 60/60.** SurfaceFlinger ghi 5.386 khung trong 90 giây, trung bình 59,84 FPS. Khoảng dài nhất 16,88 ms. Kết quả 90/60 tái hiện nhịp 45 FPS trên cùng APK. Chưa đo sức bền nhiệt 10 phút, kịch bản đổi hàm liên tục, độ trễ chuyển động tới hình ảnh hoặc độ rung khi đeo kính. Log khởi động có lỗi tìm lớp Play Asset Delivery `AssetPackManager`, ứng dụng vẫn vào Main và hoàn tất các lượt đo.

Lượt kiểm tra `20261228_042917_905_Timing` dài 18,015 giây ghi 1.078 mẫu Rig (59,78 Hz). Nguồn Unity là AndroidRotationVector. Cả ba luồng Android đạt khoảng 101,33 Hz. Rotation Vector có 1.825 mẫu, Game Rotation Vector có 1.818 mẫu, gyro chưa hiệu chuẩn có 1.821 mẫu trong cửa sổ đồng bộ. Độ phủ theo thời gian đều trên 99,5%. Hai lần đo độ lệch đồng hồ chênh dưới 0,001 ms. Đây là phép kiểm tra thu dữ liệu. Không dùng lượt này làm số liệu trôi hoặc rung.

Đã chạy 253/253 bài Unity EditMode và 6/6 bài Python. Sáu lượt 0.9.4 cho lại các giá trị trong [bảng P0](xr-room-6dof.md) tới độ chính xác đã công bố. Dữ liệu đo mới nằm ngoài Git ở `Builds/DuyTracking/Main-0.9.5`.

## Dựng APK và chạy lại

Chạy PowerShell 7 ở gốc repo với Unity 6000.6.4f1, Android Build Support, SDK 36, JDK đi kèm, Git LFS và Python 3.9 trở lên. Không cần đóng phiên Unity ở thư mục chính vì script tạo dự án tạm.

```powershell
./Tools/DuyAndroid/Build-Main.ps1 -Test
python -B Tools/DuyAndroid/test_tracking.py
python -B Tools/DuyAndroid/analyze_tracking.py Builds/DuyTracking/Main-0.9.4
```

- Script dùng Assets, Packages và ProjectSettings từ HEAD, chồng mã C# XR hiện có rồi thêm công cụ build và thư viện Java ở bản sao tạm. Muốn thay đổi ngoài XR được đóng gói, trước hết cần có chúng trên commit gốc. Chỉ tái sử dụng `-Staging` từ chính lần dựng P0 cùng commit khi không xóa, đổi tên hoặc chuyển tệp.
- BuildPipeline truyền danh sách chỉ chứa `Assets/Scenes/Main.unity`. Cách này độc lập với danh sách cảnh trong Editor. Khi dựng thủ công, Duy cần kiểm tra Build Profiles → Android → Scene List và đặt Main đầu tiên. Cờ `SLICEVR_P0` cần đi cùng PixelProbe.jar do script tạo. Không bật cờ riêng lẻ trong Editor.
- APK và tệp `.build.txt` nằm trong `Builds/Android`. Tệp ghi commit cơ sở, SHA-256 của mã XR, bộ dựng, plugin và APK, cùng thông tin từ aapt. Giữ nguyên gói thử `vn.slicevr.main.xrtest`, Android ARM64, versionCode 14, không yêu cầu quyền camera.
- Mở bằng biểu tượng ứng dụng để dùng bình thường. Hệ thống chỉ đăng ký luồng IMU đo thêm khi bắt đầu ghi. Mặc định yêu cầu màn 60 Hz riêng cho cửa sổ ứng dụng. Khi Android giữ 90 Hz, Unity yêu cầu 90 FPS để tránh chia xuống 45 FPS. Tần số yêu cầu không thay thế số khung hình được trình thật.

## Đo trên máy

Lệnh dưới đây dùng một thiết bị USB duy nhất. Khi dùng ADB Wi-Fi, thay `-d` bằng `-s` và địa chỉ thiết bị đã ghép. Không dùng `-S` khi đang ghi lượt khác vì nó dừng ứng dụng.

```powershell
$adb = 'C:/Program Files/Unity/Hub/Editor/6000.6.4f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe'
$pkg = 'vn.slicevr.main.xrtest'
$activity = "$pkg/com.unity3d.player.UnityPlayerGameActivity"
$serial = & $adb -d get-serialno
& $adb -d shell am start -S -W -n $activity --es slicevrTrial timing --ei slicevrSeconds 30
```

| Tham số ADB | Ý nghĩa |
| --- | --- |
| `--es slicevrTrial timing` | Kiểm tra nhịp khung và luồng cảm biến khi không thể dựng máy. Không dùng để kết luận trôi/rung. `--ei slicevrSeconds` từ 10 tới 120, mặc định 15. |
| `--es slicevrTrial drift` | Trôi yaw 120 giây. Dựng ngang máy trước mặt trên giá và giữ nguyên. |
| `--es slicevrTrial jitter-static` hoặc `jitter` | Rung trên giá hoặc khi ngồi đeo kính, 30 giây. Bản đeo kính cần nhìn giữ nút bắt đầu rồi nhìn dấu cộng. |
| `--ei slicevrCount 1` | Từ 1 tới 3 lượt. Mặc định 3 cho trôi/rung, 1 cho timing. Mỗi lượt chuẩn bị 5 giây. |
| `--ei slicevrWait 300` | Chờ tới ít nhất giây 300 tính từ lúc Unity khởi động. Ghi thời điểm thực vào unityStart. Với yêu cầu mở phiên riêng, đo mới mở và sau chờ bằng các phiên độc lập. |
| `--ei slicevrHz 90 --ei slicevrFps 60` | Yêu cầu Hz màn và ghim FPS để tái tạo cấu hình cũ. Hai cặp đối chứng là 60/60 và 90/90. Bỏ tham số FPS để chọn tự động. |

Khi ứng dụng đã ổn định, chạy lệnh bắt khung. Lệnh chỉ đọc SurfaceFlinger của Main. Tệp đích phải mới. Mặc định chạy 3 cửa sổ 30 giây. Ghi riêng điều kiện đứng yên và đổi hàm.

```powershell
python -B Tools/DuyAndroid/measure_fps.py Builds/Android/Main-fps.csv --adb $adb --serial $serial
```

Sau khi lượt đo đã báo lưu xong, kéo dữ liệu về thư mục mới. Nếu máy có nhiều phiên, chọn đúng nhóm tệp theo dấu thời gian UTC và phiên bản trước khi tổng hợp.

```powershell
& $adb -d shell ls "/sdcard/Android/data/$pkg/files/DuyTracking"
& $adb -d pull "/sdcard/Android/data/$pkg/files/DuyTracking" Builds/DuyTracking/Pixel-export
python -B Tools/DuyAndroid/analyze_tracking.py Builds/DuyTracking/Pixel-export --json
```

## Cách đọc số liệu

- CSV gốc và `.summary.csv` giữ nguyên các cột cũ. `t_s` là thời gian tương đối trong lượt. `sensor=1` cho biết quaternion hợp lệ ở khung đó, không bảo đảm có sự kiện phần cứng mới. Tần số Rig bằng (n−1) chia thời lượng.
- `.session.json` ghi mã dựng, phiên bản, cảnh, nguồn Input System được giữ cho Rig, chế độ, thời gian, độ phân giải, Hz và FPS yêu cầu. `.events.csv` ghi thời gian Unity, trạng thái cảm biến, căn lại, giờ đồng bộ, pin, nhiệt độ pin theo 0,1 °C, trạng thái nhiệt Android, nguồn sạc và tần số thực. USB cấp điện và đường truyền ADB là hai thông tin độc lập.
- `.sensors.csv` dùng đồng hồ Android theo ns. Mã 11 là Rotation Vector, 15 là Game Rotation Vector, 16 là Gyroscope Uncalibrated. Đọc riêng từng loại theo thứ tự thời gian. Hai loại đầu có x,y,z,w và giá trị phụ nếu thiết bị cung cấp. Gyro dùng rad/s và ba thành phần ước lượng độ lệch. Yêu cầu chu kỳ 10 ms, hệ điều hành quyết định tần số thực. Không xin quyền lấy mẫu trên 200 Hz.
- Đồng bộ đầu và cuối lượt bằng 5 cặp đọc đồng hồ, lấy cặp có thời gian khứ hồi thấp nhất. Quy đổi `t_s ≈ timestamp_ns / 1e9 − android_minus_unity_s − unityStart`. Kiểm tra độ thay đổi offset và độ phủ luồng trước khi đối chiếu. Tách lượt mất cảm biến, căn lại, thiếu mẫu, dừng sớm hoặc thời gian không tăng vào `excluded` trong báo cáo. CSV cũ cần đối chiếu log ngoài.
- Phân tích trôi bằng cả đầu–cuối và hồi quy. Với rung, trừ đường hồi quy riêng trên yaw và góc nâng rồi tính RMS/P95 góc nhỏ, hiệu chỉnh yaw theo cos góc nâng trung bình. JSON kèm độ lệch chuẩn tổng thể của sai phân bậc một từng trục. Độ rung trên giá không đại diện cho đầu người.
- `measure_fps.py` dùng dấu thời gian trình hình ở cột 2, bỏ mốc trùng và mốc rỗng. `late` đếm khoảng trình dài hơn 1,5 chu kỳ màn hình. Nếu đo 45 FPS trên màn 90 Hz, chỉ số này phản ánh nhịp chia đôi, không đủ để kết luận nghẽn GPU. P95 và P99 dùng hạng làm tròn lên.
