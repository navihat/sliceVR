# XR trên Pixel 4 XL: đo Main 3DoF và thử nghiệm Room 6DoF

Phụ trách: Duy. Số liệu ngày 28/12/2026, Android 13. Đây là bản rút gọn từ ba tài liệu của [PR #9](https://github.com/navihat/sliceVR/pull/9); bản đầy đủ: [kế hoạch](https://github.com/navihat/sliceVR/blob/88547b7/Docs/planning/xr-room-6dof.md), [kết quả P0](https://github.com/navihat/sliceVR/blob/88547b7/Docs/planning/xr-p0-pixel.md), [hướng dẫn Room](https://github.com/navihat/sliceVR/blob/88547b7/Docs/planning/xr-room-runbook.md).

## Kết luận

- **Bài nộp dùng Main 3DoF.** Room 6DoF (ARCore) là ứng dụng nghiên cứu cài song song, chỉ Room cần quyền camera.
- **Main mặc định 60 Hz / 60 FPS**, đo được trung bình 59,84 FPS trong 90 giây.
- **Bộ lọc hướng nhìn giảm rung rất ít trên giá đỡ** (khoảng 2,61% RMS). Chưa đo khi đeo kính.
- **Room chạy được và tự tìm lại mốc**, nhưng chưa có số đo sai số vị trí và chưa có dữ liệu xác nhận đi đủ vòng 360°.

## Kết quả đo Main

### Tốc độ khung hình (Main 0.9.5, SurfaceFlinger)

| Hz thực / FPS yêu cầu | Thời lượng | FPS | Trung vị (ms) | P95 (ms) | P99 (ms) |
| --- | ---: | ---: | ---: | ---: | ---: |
| 60 / 60, mặc định | 3 × 30 giây | 59,83–59,87 | 16,71 | 16,73 | 16,74–16,76 |
| 90 / 60 | 15 giây | 44,87 | 22,29 | 33,41 | 33,45 |
| 90 / 90 | 15 giây | 89,73 | 11,15 | 11,16 | 11,17 |

Yêu cầu 60 FPS trên màn 90 Hz bị chia xuống 45 FPS, nên ứng dụng yêu cầu màn 60 Hz. Nếu Android giữ 90 Hz thì chuyển sang 90 FPS.

### Độ trôi và độ rung (Main 0.9.4, máy trên giá, cắm USB)

| Trôi yaw, 120 giây | Đầu–cuối (°/phút) | Hồi quy (°/phút) | Lệch lớn nhất (°) |
| --- | ---: | ---: | ---: |
| Lượt 1 | +0,851 | +0,941 | 1,705 |
| Lượt 2 | +0,332 | +0,318 | 0,666 |
| Lượt 3 | +0,044 | +0,035 | 0,096 |

| Rung sau khử xu hướng, 30 giây | RMS gốc (°) | RMS lọc (°) | P95 gốc (°) | P95 lọc (°) | RMS giảm |
| --- | ---: | ---: | ---: | ---: | ---: |
| Lượt 1 | 0,00776 | 0,00749 | 0,01521 | 0,01450 | 3,60% |
| Lượt 2 | 0,00774 | 0,00753 | 0,01446 | 0,01399 | 2,81% |
| Lượt 3 | 0,00753 | 0,00742 | 0,01308 | 0,01294 | 1,37% |

Trôi trung bình 0,409°/phút (đầu–cuối) là của ba lượt liên tiếp, chưa phải trạng thái ổn định. Chưa tách được ảnh hưởng của nhiệt, USB và thuật toán hợp nhất cảm biến. Nhật ký gốc: [research-notes.md](../planning/research-notes.md).

## Room 6DoF

### Cách hoạt động

- ARCore đặt một mốc trong phòng. Tư thế camera được đổi sang hệ trục Unity rồi đưa vào `StereoHeadTracker`. Mã chính: [RoomTracking.cs](../../Assets/_Project/XR/RoomTracking/RoomTracking.cs), [RoomSession.cs](../../Assets/_Project/XR/RoomTracking/RoomSession.cs), [RoomPoseSpace.cs](../../Assets/_Project/XR/RoomTracking/RoomPoseSpace.cs).
- Hộp đồ thị đứng yên trong phòng, cách gốc 0,8–1,9 m (mặc định 1,9 m).
- Khi mất mốc: khóa tương tác, hiện hướng dẫn, chờ ổn định 0,6 giây rồi trở lại qua chuyển tối với gốc cũ. Chỉ **Căn lại** mới đổi gốc giữa phiên.
- Thiếu quyền camera hoặc dịch vụ AR: có đường chuyển về 3DoF, chưa kiểm chứng trên máy.

### Kết quả thử

| Nội dung | Kết quả |
| --- | --- |
| Test tự động (0.2.7) | 279 bài Unity, 19 bài Python |
| Đi vòng quanh đồ thị (0.2.4) | Người thử xác nhận xem đủ vòng, không có CSV của lượt đó. Các lượt có dữ liệu ở 0.2.2 và 0.2.6: cung liên tục dài nhất 77,25° |
| Tự tìm lại mốc | 5,18 giây (0.2.4); một lần 10,34 giây do thiếu chi tiết (0.2.6). Có lượt chưa phục hồi được |
| Tắt rồi bật màn hình | 0.2.4 bị crash khi truy vấn camera. 0.2.6 mở lại được camera, không thấy crash sau hơn 60 giây, nhưng chưa lấy lại được mốc sau khóa dài |

### Chưa đo

- Độ lệch camera so với mắt, nên vị trí đang tính theo camera chứ chưa theo tâm mắt.
- Sai số vị trí, vòng kín, chạy 10 phút và nhiệt, độ trễ chuyển động tới hình ảnh.
- Phiên đeo kính và tay cầm Y1 thật.

Mục tiêu đề xuất, nhóm chưa duyệt: dịch tâm mắt khi quay tại chỗ ≤ 2 cm, sai số dịch theo thước ≤ 2 cm, sai số khép vòng 1 m ≤ 5 cm, không chọn nhầm khi mất mốc.

## Thử Main 6DoF (29/12)

Chạy `./Tools/DuyAndroid/Build-Main.ps1 -Room -Test` để tạo `Builds/Android/01-Main/v1.1.3/SliceVR-Main-v1.1.3-6DoF.apk`. Gói `vn.slicevr.main.room` cài song song với Main 3DoF và Room sandbox. Script lấy scene và prefab từ commit hiện tại, chép mã C# của Core, XR, UI và Sandbox/Duy đang có trên máy vào bản sao tạm và chỉ đóng gói `Assets/Scenes/Main.unity`. Biến biên dịch `SLICEVR_MAIN_ROOM` bật `RoomTracking` trên Rig ngay khi khởi động. Mặc định bản này tắt ghi CSV. Xem [căn kính G10](shinecon-g10-calibration.md).

1. Cầm điện thoại ngang, mở **SliceVR G10 6DoF**, cho phép camera. Cần máy hỗ trợ ARCore và đã cài Dịch vụ Google Play cho AR.
2. Hướng camera sau về vùng đủ sáng có nhiều chi tiết. Dịch máy chậm sang hai bên, sau đó giữ ngang và yên đến khi thấy lớp học.
3. Giữ nguyên hướng máy, dịch ngang khoảng 20 cm. Kiểm tra hộp đồ thị dịch tương đối so với bảng đen ở xa. Chỉ xoay máy chưa đủ để xác nhận 6DoF.
4. Thử nhìn giữ chọn hàm, đổi lát cắt và căn hướng. Khi mất mốc, dừng lại và hướng camera về vùng đã quét. Khi tìm lại mốc, ứng dụng giữ gốc cũ. Nếu camera hoặc dịch vụ AR không dùng được, làm theo hướng dẫn trên màn hình để chuyển sang 3DoF.

Các số đo Room ở trên thuộc sandbox. Cần đo lại trên Main với phòng học và UI đầy đủ.

## Dựng và đo lại

Cần PowerShell 7, Unity 6000.6.4f1 có Android, SDK 36, Git LFS và Python 3.9 trở lên. Bản Room cần thêm ARCore 1.45.0 đã lưu trong Gradle.

```powershell
./Tools/DuyAndroid/Build-Main.ps1 -Test      # Main 3DoF
./Tools/DuyAndroid/Build-Duy.ps1 -Room       # Room 6DoF trong sandbox Duy

# Đo Main: timing | drift | jitter-static | jitter
adb shell am start -S -W -n vn.slicevr.main.xrtest/com.unity3d.player.UnityPlayerGameActivity --es slicevrTrial drift
python -B Tools/DuyAndroid/measure_fps.py Builds/Android/Main-fps.csv --adb adb --serial (adb get-serialno)
adb pull /sdcard/Android/data/vn.slicevr.main.xrtest/files/DuyTracking Builds/DuyTracking/Pixel-export
python -B Tools/DuyAndroid/analyze_tracking.py Builds/DuyTracking/Pixel-export

# Room sandbox tự ghi CSV mỗi phiên
adb pull /sdcard/Android/data/vn.slicevr.duy.room/files/Room Builds/Room
python -B Tools/DuyAndroid/analyze_room.py <file.csv>
```

**An toàn:** chỉ đi lại khi cầm máy và nhìn rõ lối đi. Khi đeo kính thì ngồi tại chỗ. CSV, APK và video để ngoài Git.
