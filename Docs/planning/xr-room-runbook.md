# SliceVR Room 0.2.0 · kiểm tra 6DoF trên Pixel 4 XL

Phạm vi thử nghiệm của Duy, nhánh `feat/xr-room-6dof`. Xem [kế hoạch và tiêu chí R1–R4](xr-room-6dof.md). Bản học phần vẫn dùng Main 3DoF.

## Kết quả ngày 28/12/2026

| Nội dung | Bằng chứng | Giới hạn |
| --- | --- | --- |
| Nền và mã | Nền 597eae6, mã tới 9b6dcf3, công cụ phân tích 5031ea3. Cả 12 tệp C# thay đổi trong Assets khớp ở hai bản sao. | Không dùng các thay đổi cục bộ trong ProjectSettings hay vật liệu. |
| Tự động | Unity EditMode 262/262, Python 12/12. Cảnh Duy kiểm tra tiến lùi 40 cm, hai chiều vòng tròn theo nấc 30°, hai mắt, trục, ẩn và gọi bảng bằng nhìn giữ. | Tư thế giả lập, chưa đo sai số thiết bị. |
| Android | Pixel 4 XL Android 13 đã cập nhật Room 0.1.5 → 0.2.0. Main 0.9.5-main-p0 vẫn cài. Room arm64-v8a, 31.558.966 byte, 0 lỗi build, 4 cảnh báo. | Log khởi động có ClassNotFoundException cho AssetPackManager. Ứng dụng vẫn vào DuySandbox và mở được camera. |
| Quét | Camera sau ID 0, CPU 640 × 480, texture 1920 × 1080, cấu hình 30–30 FPS, FIXED, không có tùy chọn 60 FPS trong danh sách trả về. Đã nhận ảnh xem trước 640 × 480. | Tần số cấu hình camera chưa phải số đo nhịp thực. |
| Hiển thị | 3040 × 1440, 60 Hz, Unity yêu cầu 60 FPS. Hai mắt FOV dọc 80°, lens shift bằng 0. | Chưa đo FPS trình chiếu Room hoặc độ trễ. |
| Đối chứng | Đã dựng lại Duy 3DoF từ cùng mã. Cả hai bản Duy nhận LabControlRig có 18 nút gaze. Chỉ APK Room khai báo CAMERA trong ba gói đã kiểm tra. | Chỉ cập nhật Room trên điện thoại. APK Main giữ bản P0. |

Trong lần mở thử, Pixel đang ở màn quét, chưa có sự kiện nhận mặt phẳng hoặc vào Live. Đã đưa ứng dụng về nền và mở lại trong cùng tiến trình. Unity nhận PAUSE và RESUME, không thấy lỗi Java mới trong khoảng quan sát. Chưa xác minh giữ mốc sau khi chuyển nền trong lúc đang xem đồ thị.

Chưa đo độ lệch camera, IPD vật lý, R1–R4, vòng 360° trong phòng, mất mốc, điều khiển Y1 và phiên đeo kính. Chưa kiểm chứng trên máy tình huống từ chối quyền hoặc thiếu dịch vụ AR. Không dùng kết quả tự động để kết luận đạt các ngưỡng nghiệm thu này.

SHA-256 của APK Room đã cài là `18dd9c0cd23963a0cadeef147dd347e1e1e0f51ab93fe6d166bb20625669c720`.

## Thử đi vòng ngay, chưa cần số đo kính

1. Cầm điện thoại ngang Landscape Left ở trước mặt, để hở camera sau. Chọn vùng trống, đủ sáng, có bề mặt nhiều chi tiết. Chỉ di chuyển khi nhìn được lối đi. Đeo kính thì ngồi tại chỗ.
2. Mở **SliceVR Room**. Cho phép dùng camera nếu Android hỏi. Lia chậm tới khi thấy đường bao mặt phẳng, sau đó nhìn ngang và giữ yên. Điều kiện vào là đã nhận mặt phẳng từ 2 giây trước và hướng ổn định trong 3° ít nhất 0,6 giây. Ảnh xem trước chỉ dùng khi quét và tìm lại mốc, giới hạn 20 Hz.
3. Hộp đặt ở (0, 0,08, 1,90) m so với gốc lúc vào. Tiến một bước nhỏ rồi lùi lại. Hộp phải lớn lên rồi nhỏ lại, bảng giữ khoảng cách với mắt. Thử đi ngang trước. Nếu không đủ chỗ, dừng ở đây.
4. Chọn **Ẩn bảng** hoặc giữ Tab 1 giây. Đi theo cung tròn, giữ máy hướng về hộp. Sau 90° sẽ thấy cạnh bên, sau 180° thấy phía sau. Đi tiếp tới chỗ ban đầu. Xoay tại chỗ chỉ đổi hướng nhìn. Không yêu cầu người thử đi vòng nếu bị vướng dây USB. Không căn lại giữa lượt.
5. Từ phía sau, ngẩng khoảng 29° và nhìn giữ **Hiện bảng** 1,5 giây. Bảng sẽ đặt lại hướng ngang tại vị trí người xem. Sau đó quay nhìn các nút như bình thường. Thử gán nút, chọn hàm, đổi lát cắt và mở lại bảng. Trục và hộp thuộc mốc phòng. Các nhãn chữ xoay theo hướng đọc.
6. **Căn lại** đặt lại cả gốc vị trí và hướng nhìn khi màn hình tối. Có thể dùng nút trên bảng, nút tay cầm đã gán hoặc chạm đúp trong chế độ Kết hợp. Sau khi căn lại, hộp trở về trước mặt, lượt đo cũ kết thúc.

## Khi mất mốc

- Dừng lại khi xuất hiện màn hướng dẫn. Phiên ARCore dùng một anchor. Khung camera đứng quá 300 ms được xem là mất tín hiệu. Rig dừng cập nhật ngay và tương tác bị khóa. Sau 0,5 giây mất liên tục, trạng thái chuyển từ Hold sang Locate.
- Hướng về vùng đã quét. Nếu mốc trở lại sau ít nhất 0,6 giây ổn định, lệch không quá 5 cm và 5°, ứng dụng giữ gốc cũ. Nhảy đột ngột từ 25 cm hoặc 35° giữa hai mẫu, chuyển nền hoặc lệch lớn khi tìm mốc đều cần xác nhận. Ngẩng 15–35° trong 1,5 giây, sau đó nhìn ngang và giữ yên để đặt gốc mới. Các ngưỡng này đang thử nghiệm.
- Thả các nút và cần gạt. Rời nút gaze trước khi chọn lại. Nếu thiếu dịch vụ AR hoặc quyền camera, nhìn ngang rồi cúi khoảng 60° trong 2 giây trên màn hướng dẫn để chuyển sang 3DoF. Khi báo lỗi dịch vụ, cũng có thể chạm màn hình. Mở lại ứng dụng để bắt đầu phiên 6DoF mới.

## Dựng riêng

Dùng PowerShell 7 tại gốc repo. Yêu cầu Unity 6000.6.4f1 có Android, API 36, JDK đi kèm và Gradle đã lưu ARCore 1.45.0. Mỗi biến thể sử dụng một bản sao tạm riêng. Script lấy nền từ HEAD và chép các script XR cùng Duy hiện tại. Không dùng lại bản sao khi đổi nền, xóa hoặc đổi tên script.

```powershell
./Tools/DuyAndroid/Build-Duy.ps1 -Room
./Tools/DuyAndroid/Build-Duy.ps1
```

Chỉ Room có `SLICEVR_ROOM`, `SLICEVR_P0` và plugin camera. APK Room có tên gói `vn.slicevr.duy.room`, mã 7. Bản Duy đối chứng dùng `vn.slicevr.duy.lab`. Cả hai chạy `Assets/Scenes/Sandbox/Duy.unity` với LabControlRig được gắn trong quá trình dựng. Dùng `adb install -r` với đường dẫn APK Room in ở cuối lệnh, kiểm tra đúng thiết bị và chữ ký trước khi cập nhật.

## Hiệu chuẩn sau

Mặc định chưa có hồ sơ nên vị trí theo tâm camera, r = 0. Khi xoay máy quanh đầu, camera có thể dịch theo cung tròn. Chưa thể dùng kết quả này làm sai số của tâm mắt.

Đo điện thoại đúng tư thế lắp trên Shinecon, ghi lại vị trí kẹp, tâm camera thực sự đang dùng, khoảng cách tâm thấu kính và độ bất định. Tạo tệp ngoài Git `profile.json` theo bảng sau. Số đo theo mm, các trường đều bắt buộc.

| Trường | Nội dung |
| --- | --- |
| version | Số nguyên 1 |
| mount | Chuỗi `Shinecon-LandscapeLeft` |
| eyeToCameraMm | Đối tượng gồm x sang phải, y lên trên, z ra trước, từ trung điểm hai mắt tới camera. Giữ dấu của từng thành phần. |
| lensSpacingMm | Khoảng cách hai tâm thấu kính |
| uncertaintyMm | Độ bất định dương |

```powershell
$folder = '/sdcard/Android/data/vn.slicevr.duy.room/files/Room'
adb shell mkdir -p $folder
adb push ./profile.json "$folder/profile.json"
```

Mở lại Room. Xem log xác nhận đã bù tâm mắt. Vị trí mắt bằng vị trí camera trừ vectơ đã xoay theo máy. Đổi gốc trước khi tách hai mắt theo IPD ảo 64 mm của Duy. Khoảng cách thấu kính chỉ lưu để đối chiếu. Tâm chiếu mặc định ở giữa mỗi khung mắt, chưa khử méo. Thêm `--ei slicevrGrid 1` khi khởi chạy để hiện lưới kiểm tra hai mắt trong 12 giây.

## Ghi một lượt khi sẵn sàng

Mặc định không ghi quỹ đạo. Chỉ bật ghi khi người thử đồng ý. Biến môi trường, sự kiện và tư thế được lưu trên thiết bị, không ghi ảnh. Dùng máy đã kết nối ADB duy nhất. Lệnh sau khởi động lại Room nên lưu công việc đang làm trước.

```powershell
$activity = 'vn.slicevr.duy.room/com.unity3d.player.UnityPlayerGameActivity'
adb shell am start -S -n $activity --ei slicevrRoomTrial 1
adb pull /sdcard/Android/data/vn.slicevr.duy.room/files/Room Builds/Room
$trace = Get-ChildItem Builds/Room -Filter '*.csv' -Recurse | Sort-Object LastWriteTime -Descending | Select-Object -First 1
python -B Tools/DuyAndroid/analyze_room.py $trace.FullName
$output = "Builds/room-fps-$(Get-Date -Format yyyyMMdd-HHmmss).csv"
python -B Tools/DuyAndroid/measure_fps.py $output --room --serial (adb get-serialno)
```

- ADB tùy chọn `--ei slicevrCameraHz 60` yêu cầu camera sau 60 FPS nếu có. Để trống cho cấu hình mặc định. `slicevrHz` và `slicevrFps` điều khiển màn hình và nhịp Unity riêng. Luôn xem cấu hình thực trong tệp txt. Tốc độ suy ra từ khung camera hợp lệ khác nhau có thể bị giới hạn bởi nhịp đọc của Unity.
- Với R1 dùng `max_excursion_cm` và số tương ứng có tiền tố `raw_` trước bù. Với R2 thêm `--axis x --marks 3 5 7 9 11`, thay bằng thời điểm thật theo giây Unity tại 0, 30, 60, 30, 0 cm. R3 dùng `fde_cm` và xác nhận đã trở về đúng hướng. Dùng `--start` và `--end` để chọn riêng từng lượt.
- Kiểm tra đi vòng dùng góc tích lũy từ tọa độ XZ quanh tâm hộp. Cờ `orbit` cần ít nhất 350°, có nhìn về hộp từ phía sau, bán kính tối thiểu 0,5 m, bước góc dưới 45°. Kiểm tra riêng sai số khép vòng. Không ghép hai lượt qua mất mốc hoặc căn lại.
- R4 ghi trạng thái, lý do, độ nhảy, thời gian mất và phục hồi, pin và nhiệt theo phút. Đánh dấu từng tình huống theo thời gian Unity. So số lần bấm thực với dòng input, select và cancel_dwell. Lưu riêng lựa chọn dự định để nhận diện bấm nhầm. Công cụ không tự suy diễn ý định.
- Tệp ghi có chi phí I/O. Đo FPS riêng bằng SurfaceFlinger cả khi tắt ghi. Bài đo đeo kính, mốc thước, nhiệt 10 phút và độ trễ cần thực hiện riêng theo kế hoạch. Dữ liệu thô, APK, hồ sơ đo và video để ngoài Git.
