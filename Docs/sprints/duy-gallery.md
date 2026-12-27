# Duy · Xem đồ thị như vật trưng bày

Bản thử có mã gói `vn.slicevr.duy.lab`, theo dõi 3DoF: xoay đầu, không đo dịch chuyển, không cần camera. Không dùng APK cũ có mã gói Unity mẫu trùng với 3D Grapher AR.

Bản thử ARCore (Room, 6DoF) đã gỡ vì dự án chỉ dùng 3DoF, xem [`DECISIONS.md`](../decisions/DECISIONS.md). Mã cũ còn ở commit `e9d3344`.

## Ba chế độ và nút ẩn bảng

Trong Duy, ngẩng lên trên đồ thị để thấy thanh chọn chế độ. Nút đang bật có màu xanh lá. Các bảng giữ nguyên hướng để bạn quay đầu nhìn tới các nút. Chỉ các lệnh xoay và thu phóng mới trực tiếp thay đổi góc hoặc tỉ lệ hộp.

| Chế độ | Chọn nút | Căn lại |
| --- | --- | --- |
| Kết hợp | Nhìn giữ 1,5 giây hoặc Tab và Chọn. Cần gạt điều khiển lát cắt và góc xoay. | Nhìn giữ, phím đã gán hoặc chạm nhanh hai lần |
| Tay cầm | Tab chuyển mục, Chọn xác nhận. Quay đầu chỉ đổi góc nhìn. Mất kết nối sẽ trở về Kết hợp. | Phím đã gán hoặc Tab đến Căn IMU rồi Chọn |
| Ánh nhìn | Chỉ nhìn giữ. Các nút tay cầm và cần gạt không điều khiển đồ thị. | Nhìn giữ Căn IMU, nhìn thẳng khi đếm ngược |

Chọn **Ẩn bảng** để chỉ xem mô hình. Nhìn về ngang tầm mắt, sau đó ngẩng lên khoảng 29° và nhìn giữ **Hiện bảng**. Trong chế độ có tay cầm, giữ Tab khoảng một giây để ẩn hoặc hiện bảng. Trước khi dùng Tay cầm, vào **Hiệu chỉnh → Gán nút** để kiểm tra Tab, Chọn và Căn IMU. Khi bảng hiệu chỉnh mở, các nút vật lý có thể được ghi nhận để gán hoặc kiểm tra.

## Build riêng trên máy Windows

Trong PowerShell 7 tại gốc dự án, chạy lệnh dưới đây. Dùng Unity 6000.6.4f1 với Android SDK 36, NDK và OpenJDK.

```powershell
./Tools/DuyAndroid/Build-Duy.ps1
```

Script tạo bản sao trong thư mục tạm và in đường dẫn APK sau khi build. Bộ xử lý build gán LabControlRig vào bản sao scene trong bộ nhớ. Không lưu thay đổi vào scene, prefab hoặc ProjectSettings gốc. Tham số `-Staging` chỉ dùng để chạy lại trong bản sao khi không có file đổi tên hoặc xóa.
