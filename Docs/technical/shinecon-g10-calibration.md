# S3-30 · Căn tâm Shinecon G10 trên SliceVR

Ngày 30/12/2026, sau khi thử cấu hình mặc định của bản 1.1.0 trên Pixel 4 XL, người thử xác nhận hình ảnh phù hợp và chọn giữ cấu hình này. Đây là nhận xét của một người dùng trên một bộ thiết bị. Nhóm chưa đo độ lệch quang học hoặc xác nhận trên các mẫu điện thoại khác.

## Main 1.1.1 đến 1.1.3

Bản 3DoF và 6DoF dùng chung [StereoOptics](../../Assets/_Project/XR/Stereo/StereoOptics.cs) và [StereoControl](../../Assets/_Project/XR/Stereo/StereoControl.cs). Khi khởi động trên Pixel 4 XL, ứng dụng tự áp dụng cấu hình dưới đây và bỏ qua giá trị căn kính lưu từ bản thử. Máy khác giữ phép chiếu gốc. Cài đặt chỉ giữ các điều khiển sử dụng hằng ngày, gồm Căn hướng, Stereo và nút chuyển giữa một màn hình và hai mắt.

| Đại lượng | Giá trị dùng trên Pixel 4 XL | Cơ sở |
| --- | --- | --- |
| Khoảng cách tâm thấu kính L | 64,5 mm | Trung điểm dải 58,5–70,5 mm theo thông tin nhóm cung cấp từ hộp G10 |
| Chiều rộng vùng ảnh W | 144 mm | Ước lượng cho máy đặt ngang, chưa đo bằng thước |
| Dịch chung X và Y | 0 mm | Máy đặt giữa khay |
| Khoảng cách camera ảo | 64 mm khi bật stereo, 0 mm khi tắt | Cấu hình Rig trong Main |
| FOV dọc camera | 80° | Giá trị trong scene, chưa đo FOV hữu dụng qua kính |

## Quy ước tính tâm

Với hai viewport bằng nhau, gọi W là bề rộng toàn vùng ảnh theo mm, gốc ở giữa vùng ảnh, chiều dương sang phải và lên trên. Gọi X, Y là độ lệch của trung điểm hai thấu kính so với gốc. Khoảng cách hai tâm viewport ban đầu là W/2.

- Dịch ảnh trái theo X một lượng `X + (W/2 − L)/2`, ảnh phải `X − (W/2 − L)/2`. Cả hai cùng dịch dọc Y.
- Cấu hình đã chọn có W = 144 mm, L = 64,5 mm và X = Y = 0. Ảnh trái dịch phải 3,75 mm, ảnh phải dịch trái 3,75 mm. Trên vùng ảnh 3040 px, mỗi bên dịch vào khoảng 79 px.
- Nếu viewport lệch, lấy tâm đích từng mắt trừ tâm thực của `pixelRect` trong cùng hệ tọa độ. Độ dịch chuẩn hóa bằng hai lần độ dịch pixel chia cho chiều tương ứng của **viewport từng mắt**. Kiểm tra dấu bằng chiếu một điểm trên trục trước của từng camera ra pixel.
- Luôn tính từ [ma trận chiếu gốc](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Camera-projectionMatrix.html). Tính lại khi đổi bố cục, kích thước, FOV hoặc hồ sơ. Trả ma trận gốc khi chuyển một màn hình hoặc tắt component. Không bỏ qua bước bù L chỉ vì X và Y bằng 0.

## Kiểm tra Main

- Dùng nhìn giữ mở Cài đặt. Không còn nút căn kính, dấu tâm hay lưới thử. Nút **1 màn hình** chiếm cả hàng. Chuyển sang **Hai mắt** để khôi phục bù tâm.
- Tắt stereo khi đang dùng hai mắt vẫn giữ bù tâm. Kiểm tra chập ảnh ở mô hình cách 2,55 m rồi bảng đen khoảng 5,5 m. Kiểm tra con trỏ nhìn giữ sau khi căn hướng, đổi bố cục và khởi động lại.
- Với Main 6DoF, kiểm tra cả lớp phủ camera khi quét phòng và tìm lại mốc. Ảnh xem trước và nhãn trạng thái dùng chung tâm chiếu với hai camera.
- Bù méo thấu kính vẫn nằm ngoài phạm vi phiên bản này theo [quyết định của nhóm](../decisions/DECISIONS.md).

## Build

Chạy trong PowerShell 7 từ thư mục gốc. Script lấy scene và prefab từ commit hiện tại, chép mã C# của Core, XR, UI và Sandbox/Duy vào bản sao tạm để chạy kiểm thử. Chỉ scene Main được đóng gói. APK mới nằm trong `Builds/Android/01-Main/v1.1.3/`. Giữ các bản đối chứng v1.1.1 và v1.1.2 trong thư mục theo phiên bản. Hai gói cài song song và dùng `versionCode` 18 để cập nhật từng bản tương ứng.

```powershell
./Tools/DuyAndroid/Build-Main.ps1 -Test        # SliceVR-Main-v1.1.3-3DoF.apk
./Tools/DuyAndroid/Build-Main.ps1 -Room -Test  # SliceVR-Main-v1.1.3-6DoF.apk
```
