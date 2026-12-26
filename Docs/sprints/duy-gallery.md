# Duy · Xem đồ thị như vật trưng bày

## Chọn bản thử trên Pixel 4 XL

| Ứng dụng | Mã gói | Cách theo dõi |
| --- | --- | --- |
| sliceVR | `vn.slicevr.duy.lab` | 3DoF. Xoay đầu, không đo dịch chuyển. Không cần camera. |
| SliceVR Room | `vn.slicevr.duy.room` | Bản thử ARCore. Camera sau và IMU ước lượng vị trí và hướng so với một mốc trong phòng. |

Hai ứng dụng lưu cấu hình nút riêng. Mỗi lần mở mặc định **Kết hợp**. Không dùng APK cũ có mã gói Unity mẫu trùng với 3D Grapher AR.

## Ba chế độ và nút ẩn bảng

Trong Duy, ngẩng lên trên đồ thị để thấy thanh chọn chế độ. Nút đang bật có màu xanh lá. Khi tiến, lùi hoặc dịch ngang trong Room, bảng Hùng, thanh chế độ và các bảng của Duy đi cùng vị trí giữa hai mắt. Chúng giữ nguyên hướng để bạn quay đầu nhìn tới các nút. Hộp, đồ thị, hệ trục và lát cắt giữ nguyên vị trí trong phòng. Chỉ các lệnh xoay và thu phóng mới trực tiếp thay đổi góc hoặc tỉ lệ hộp.

| Chế độ | Chọn nút | Căn lại |
| --- | --- | --- |
| Kết hợp | Nhìn giữ 1,5 giây hoặc Tab và Chọn. Cần gạt điều khiển lát cắt và góc xoay. | Nhìn giữ, phím đã gán hoặc chạm nhanh hai lần |
| Tay cầm | Tab chuyển mục, Chọn xác nhận. Quay đầu chỉ đổi góc nhìn. Mất kết nối sẽ trở về Kết hợp. | Phím đã gán hoặc Tab đến Căn IMU rồi Chọn |
| Ánh nhìn | Chỉ nhìn giữ. Các nút tay cầm và cần gạt không điều khiển đồ thị. | Nhìn giữ Căn IMU, nhìn thẳng khi đếm ngược |

Chọn **Ẩn bảng** để chỉ xem mô hình. Nhìn về ngang tầm mắt, sau đó ngẩng lên khoảng 29° và nhìn giữ **Hiện bảng**. Trong chế độ có tay cầm, giữ Tab khoảng một giây để ẩn hoặc hiện bảng. Trước khi dùng Tay cầm, vào **Hiệu chỉnh → Gán nút** để kiểm tra Tab, Chọn và Căn IMU. Khi bảng hiệu chỉnh mở, các nút vật lý có thể được ghi nhận để gán hoặc kiểm tra.

## Thử định vị trong phòng

1. Thử **cầm máy trên tay**, ở khu vực trống, đủ sáng. Khi quét và khi mất mốc, hai mắt dùng chung hình từ camera sau. Hình này không cho biết chính xác khoảng cách tới vật cản. Khi vào VR, hình camera sẽ ẩn. Không đi bộ khi kính che khuất tầm nhìn.
2. Mở SliceVR Room, cấp quyền camera và cầm máy ngang. Dịch máy chậm sang hai bên trước sàn, mặt bàn hoặc tường có chi tiết. Vùng tô xanh có viền là phần mặt phẳng ARCore đã nhận. Khi thấy **Đã nhận mặt phẳng**, hướng máy nhìn thẳng và giữ yên. Ứng dụng chờ ít nhất hai giây kể từ lúc nhận mặt phẳng và kiểm tra hướng máy ổn định trước khi vào VR. Nếu chưa thấy vùng xanh, đổi bề mặt hoặc tăng ánh sáng. Tâm hộp nằm phía trước khoảng 1,9 m, không đặt trực tiếp lên mặt vừa quét.
3. Xem dòng **Cách tâm hộp** trên thanh chế độ. Giữ nguyên hướng và đưa điện thoại về phía đồ thị khoảng 30 cm. Khoảng cách sẽ giảm từ khoảng 190 cm xuống 160 cm. Đồ thị trông lớn hơn, còn các nút giữ nguyên kích thước và vị trí trên màn hình. Lùi về mốc cũ, sau đó dịch sang ngang để quan sát mặt bên. Chọn **Ẩn bảng** nếu các nút che khuất đồ thị. Khi hiện lại, bảng vẫn ở cùng khoảng cách với người dùng. Dòng `[Room] Box distance` trong log Android ghi khoảng cách đến tâm hộp tính bằng cm khi số đo thay đổi.
4. Khi mất định vị, dừng di chuyển và hướng camera về vùng đã quét. Hình camera hiện lại và ứng dụng tạm khóa thao tác đồ thị. Khi tìm lại mốc, ứng dụng tự trở về cảnh cũ. Nếu không khôi phục, mở lại ứng dụng để tạo phiên mới.
5. **Căn IMU** trong Room đặt lại cả vị trí và hướng gốc theo tư thế hiện tại khi hình tối. Chỉ dùng khi muốn đặt lại cả phòng. Mốc không lưu xuyên các lần mở ứng dụng.

Pixel 4 XL có [hỗ trợ ARCore và Depth API](https://developers.google.com/ar/devices). Bản thử dùng [theo dõi chuyển động của ARCore](https://developers.google.com/ar/develop/fundamentals) với một anchor, không dùng Depth API hoặc đếm bước để suy ra tọa độ. [Ảnh camera](https://developers.google.com/ar/reference/java/com/google/ar/core/Frame#acquireCameraImage()) và [đường bao mặt phẳng](https://developers.google.com/ar/reference/java/com/google/ar/core/Plane#getPolygon()) được xử lý trong bộ nhớ trên máy. Ứng dụng không ghi ảnh ra tệp. Chưa hiệu chuẩn khoảng lệch từ camera tới tâm hai mắt. Chưa đo độ trôi, độ trễ và FPS của bản Room trên kính.

## Build riêng trên máy Windows

Trong PowerShell 7 tại gốc dự án, chạy một trong hai lệnh dưới đây. Dùng Unity 6000.6.4f1 với Android SDK 36, NDK và OpenJDK. Bản Room cần gói Maven `com.google.ar:core:1.45.0` có sẵn trong cache Gradle của người dùng.

```powershell
./Tools/DuyAndroid/Build-Duy.ps1
./Tools/DuyAndroid/Build-Duy.ps1 -Room
```

Script tạo bản sao trong thư mục tạm và in đường dẫn APK sau khi build. Chỉ bật `SLICEVR_ROOM` và thêm quyền camera cho bản Room. Bộ xử lý build gán LabControlRig vào bản sao scene trong bộ nhớ. Không lưu thay đổi vào scene, prefab hoặc ProjectSettings gốc. Tham số `-Staging` chỉ dùng để chạy lại trong bản sao cùng biến thể khi không có file đổi tên hoặc xóa.
