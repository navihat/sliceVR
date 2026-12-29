# Kho APK thử và đối chứng

**Đã dọn ngày 30/12/2026.** Chuyển 16 APK vào 5 nhóm, giữ 7 biên nhận, xóa đúng 10 bản cũ. Dung lượng APK giảm từ 828.105.977 xuống 515.053.538 byte, giải phóng 313.052.439 byte trước khi build bản mới. Không thay đổi ứng dụng trên Pixel.

## Tìm bản cần dùng

Tất cả đường dẫn dưới đây tính từ `Builds/Android/`. Mỗi APK chỉ có một nơi lưu. Các bản 3DoF và 6DoF cùng đợt đặt cạnh nhau, giữ tên gốc. Sau khi xuất hai bản Main v1.1.3, kho có 20 APK (648,6 MB) và 11 tệp `.build.txt` đi kèm. Tra đường dẫn và mã băm đầy đủ trong `Builds/Android/Danh-sach-APK.csv`.

| Thư mục | APK | Dùng khi nào |
|---|---:|---|
| `01-Main/v1.1.3/` | 2 | Bản sau khi gom thư mục giai đoạn 1.5. SHA-256 bắt đầu bằng `F117E648` cho 3DoF và `286638F0` cho 6DoF. Kết quả so với v1.1.2 ở `EditMode.csv` cùng thư mục |
| `01-Main/v1.1.2/` | 2 | Bản sau khi tách mã giai đoạn 1. SHA-256 bắt đầu bằng `84C99E79` cho 3DoF và `4AACE400` cho 6DoF. Bảng kiểm thử ở `EditMode.csv` cùng thư mục |
| `01-Main/v1.1.1/` | 2 | Cài lại hai bản đã chốt thông số kính trên Pixel |
| `02-Doi-chung-G10/v1.1.0/` | 2 | So hình ảnh trước và sau khi bỏ giao diện chỉnh kính, ghép từng bản với đúng chế độ 3DoF hoặc 6DoF của v1.1.1 |
| `03-Doi-chung-Main/` | 5 | Xem lại phép đo hướng đầu, FPS và bản tích hợp trước G10. Mỗi phiên bản một thư mục, tách tiếp theo commit nếu cùng phiên bản |
| `04-Do-Room/` | 5 | Đối chiếu từng bản Room v0.2.2 đến v0.2.6 với thư mục đo cùng phiên bản trong `Builds/Room/` |
| `05-Sandbox/` | 2 | Cài lại Gallery và Room v0.2.7 đúng bản đang có trên Pixel. Dùng bản Room ở đây để đối chiếu số đo v0.2.7 |

**Cách chọn bản đối chứng.** Để so Main 3DoF và 6DoF trước G10, dùng cặp trong `03-Doi-chung-Main/v0.9.5/0be5fa10/`. Hai bản 3DoF v0.9.5-P0 trùng tên nhưng khác nội dung. Chưa xác định chắc bản nào dùng đo FPS nên giữ cả hai, đối chiếu với `Builds/DuyTracking/` và [nhật ký đo](../planning/research-notes.md). Kết quả Room nằm trong [tài liệu 6DoF](xr-room-6dof.md).

## 16 APK đã chuyển

| Đường dẫn trước khi dọn | Thư mục đích | 8 ký tự đầu SHA-256 |
|---|---|---|
| `SliceVR-Main-v1.1.1-3DoF.apk` | `01-Main/v1.1.1/` | `5E930A8C` |
| `SliceVR-Main-v1.1.1-6DoF.apk` | `01-Main/v1.1.1/` | `D95CF773` |
| `SliceVR-Main-G10-3DoF.apk` | `02-Doi-chung-G10/v1.1.0/` | `88E379F2` |
| `SliceVR-Main-G10-6DoF.apk` | `02-Doi-chung-G10/v1.1.0/` | `77D618CE` |
| `SliceVR-Main-v0.9.3-3DoF.apk` | `03-Doi-chung-Main/v0.9.3/` | `6B075AF8` |
| `SliceVR-Main-v0.9.4-3DoF.apk` | `03-Doi-chung-Main/v0.9.4/` | `C494E252` |
| `SliceVR-Main-6DoF.apk` | `03-Doi-chung-Main/v0.9.5/0be5fa10/` | `BD1790F5` |
| `Main-0be5fa1/SliceVR-Main-v0.9.5-P0.apk` | `03-Doi-chung-Main/v0.9.5/0be5fa10/` | `F61A8CF5` |
| `SliceVR-Main-v0.9.5-P0.apk` | `03-Doi-chung-Main/v0.9.5/a98e24e2/` | `5D4614DC` |
| `SliceVR-Room-v0.2.2.apk` | `04-Do-Room/v0.2.2/` | `8AEC279F` |
| `SliceVR-Room-v0.2.3.apk` | `04-Do-Room/v0.2.3/` | `46720267` |
| `SliceVR-Room-v0.2.4.apk` | `04-Do-Room/v0.2.4/` | `BB47BD72` |
| `SliceVR-Room-v0.2.5.apk` | `04-Do-Room/v0.2.5/` | `69D640B5` |
| `SliceVR-Room-v0.2.6.apk` | `04-Do-Room/v0.2.6/` | `AEDA4524` |
| `SliceVR-Duy-Gallery.apk` | `05-Sandbox/Gallery-v0.1.3/` | `E0EEEA8C` |
| `SliceVR-Room-v0.2.7.apk` | `05-Sandbox/Room-v0.2.7/` | `D89C54E5` |

## 10 APK đã xóa

Ba bản Main đời đầu và ba bản Room đời đầu nằm ngoài các lần đo đã xác định. Bốn bản Duy cũ đã có Gallery thay thế cho việc thử hiện tại. Không có hai APK trùng SHA-256. Danh sách này dựa vào mục đích sử dụng và dữ liệu đối chứng.

| Đường dẫn trước khi xóa | Phiên bản trong APK | 8 ký tự đầu SHA-256 |
|---|---|---|
| `SliceVR-Duy-3DoF-5515481.apk` | 0.1.3-gallery | `092B7212` |
| `SliceVR-Duy-Gaze.apk` | 0.1.0 | `F0FB4A8D` |
| `SliceVR-Duy-IMU.apk` | 0.1.1-duy-imu | `1AA0EC36` |
| `SliceVR-Duy-Lab-Y1.apk` | 0.1.0-duy-y1 | `C332278F` |
| `SliceVR-Main-v0.9-3DoF.apk` | 0.9.0-main | `20297BC9` |
| `SliceVR-Main-v0.9.1-3DoF.apk` | 0.9.1-main | `9A5E23CB` |
| `SliceVR-Main-v0.9.2-3DoF.apk` | 0.9.2-main | `A63BF2CC` |
| `SliceVR-Room-v0.2.0.apk` | 0.2.0-room | `18DD9C0C` |
| `SliceVR-Room-v0.2.1.apk` | 0.2.1-room | `DBC0DE56` |
| `SliceVR-Room.apk` | 0.1.5-room | `F366E99A` |

**Hai trường hợp cần lưu ý.** Main v0.9 từng là mốc nghiệm thu nội bộ. Bản Duy 5515481 và Gallery đều có versionCode 4 nhưng chỉ Gallery khớp SHA-256 của bản trên Pixel.

## Kiểm tra sau khi dọn

- Đã đối chiếu đường dẫn, kích thước và SHA-256 đầy đủ theo `Builds/SliceVR-APK-20261230.csv`. Tệp này ghi lại đường dẫn **trước khi dọn**. Chỉ dùng đường dẫn mới để lấy APK.
- Cả bốn bản trùng mã băm với các ứng dụng trên Pixel tại lần kiểm tra ngày 30/12 đều được giữ lại. Dữ liệu đo, báo cáo và video được giữ nguyên.
- Các lần dựng Main tiếp theo dùng thư mục phiên bản. Nếu tên đã tồn tại, script tách bản dựng vào thư mục con theo 8 ký tự đầu SHA-256.

## Bốn APK khớp với bản cài trên Pixel 4 XL khi kiểm kê

| Tệp | Mã gói | versionCode | Thao tác ngày 30/12 |
|---|---|---:|---|
| `SliceVR-Main-v1.1.1-3DoF.apk` | `vn.slicevr.main.xrtest` | 16 | Cập nhật từ 15 |
| `SliceVR-Main-v1.1.1-6DoF.apk` | `vn.slicevr.main.room` | 16 | Cập nhật từ 15 |
| `SliceVR-Duy-Gallery.apk` | `vn.slicevr.duy.lab` | 4 | Giữ nguyên |
| `SliceVR-Room-v0.2.7.apk` | `vn.slicevr.duy.room` | 14 | Giữ nguyên |

Main v1.1.3 dùng versionCode 18, v1.1.2 dùng 17. Cả hai phiên bản giữ chữ ký của v1.1.1. Chỉ bản 6DoF có thư viện ARCore và quyền camera. Chưa thử v1.1.3 trên kính. Hai bản `SliceVR-Main-G10-3DoF.apk` và `SliceVR-Main-G10-6DoF.apk` có versionCode 15. Nếu cần chạy lại mã cũ, ưu tiên dựng một bản có mã gói thử riêng. Tránh gỡ ứng dụng đang dùng hoặc hạ phiên bản làm mất dữ liệu.
