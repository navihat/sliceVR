# Kịch bản thử nghiệm và đánh giá người dùng — SliceVR (`S3-15 ★`)

> Phụ trách: Âu Mạnh Hùng (`20231593`) · Cập nhật: 29/12/2026 (khớp quyết định ngày 27/12 trong [`DECISIONS.md`](../decisions/DECISIONS.md): **đánh giá bằng phỏng vấn sau khi thử trên kính**, thay cho bộ SUS, SSQ và Pre/Post cũ).
> Áp dụng cho buổi thử nghiệm ngày 29/12 trên APK `v1.0` (kính VR Shinecon + điện thoại Android).
> **Quy tắc ẩn danh:** không ghi họ tên hay thông tin cá nhân vào repo; chỉ dùng mã **P01, P02, …, P05+**.

## 1. Mục tiêu và quy mô

- **Đối tượng:** ít nhất **5 sinh viên** (ưu tiên năm 1–2 đã hoặc đang học giải tích nhiều biến).
- **Thời lượng mỗi lượt:** dưới **15 phút** (đeo kính liên tục tối đa **7–8 phút**, nghỉ/dừng ngay nếu thấy khó chịu).
- **Mục tiêu thu thập:**
  1. Người thử có hoàn thành được 4 thao tác chính chỉ bằng **nhìn giữ 1,5 s** hay không, vướng ở nút/màn nào.
  2. Độ dễ đọc của chữ (bảng chọn hàm, bảng 2D, bảng Cài đặt, bảng đen, Sổ ghi đầu bài) qua kính Shinecon.
  3. Cảm nhận chiều sâu 3D, độ thoải mái (mỏi mắt, chóng mặt, đau đầu).
  4. Danh sách lỗi và góp ý cụ thể để sửa nhanh trong `v1.1` (S3-22).

---

## 2. Quy trình một lượt thử (12–15 phút)

| Bước | Thời gian | Nội dung | Lưu ý an toàn VR |
| --- | --- | --- | --- |
| 1. Giới thiệu & gán mã | 1 phút | Gán mã `P0x`, nói rõ đang thử app (không chấm điểm người thử), có thể dừng bất cứ lúc nào nếu chóng mặt. | Hỏi người thử có đeo kính cận / dễ say xe không. |
| 2. Làm quen kính | 2 phút | Đeo kính Shinecon (ngồi ghế xoay hoặc đứng yên), chỉnh dây đeo và tiêu cự cho rõ chữ; tập nhìn giữ `1,5 s` vào một nút. | Bắt đầu ở tư thế nhìn thẳng về mô hình. |
| 3. Thực hiện 4 nhiệm vụ trên kính | 6–7 phút | Điều phối viên đọc lần lượt 4 nhiệm vụ bên dưới; người thử tự làm bằng nhìn giữ và nói thành tiếng điều mình thấy. | Ghi thời gian, chỗ lúng túng/bấm nhầm; dừng ngay nếu than chóng mặt. |
| 4. Phỏng vấn sau khi thử | 4–5 phút | Tháo kính, hỏi nhanh bộ câu hỏi mục 4 và ghi lại nguyên văn ý kiến chính. | Ghi mã `P0x`, không ghi tên thật. |

---

## 3. Bốn nhiệm vụ trên kính

Điều phối viên đánh dấu **Hoàn thành (Đ/S)**, **Thời gian (giây)** và **Vướng mắc quan sát được**:

1. **Nhiệm vụ 1 — Chọn hàm & cắt theo x/y (`z = x² − y²`):**
   - Chọn mặt **Yên ngựa** ở bảng bên trái.
   - Chọn **Cắt x = c**, nhìn giữ **`c +`** tới `x = 1.00`, đọc hình dạng đường trên bảng 2D bên phải.
   - Đổi sang **Cắt y = c** (`y = 1.00`): mô tả sự khác nhau giữa hai đường thiết diện.
2. **Nhiệm vụ 2 — Đường đồng mức & ẩn nửa mặt (`z = x² + y²`):**
   - Chọn **Paraboloid**, chọn **Cắt z = c**, tăng `c` lên `1.00` rồi `2.00`.
   - Bấm nút **Hiện cả mặt** (chuyển sang ẩn phía `> c` / `< c`) và xoay mô hình **`45°`** để nhìn rõ đường giao.
3. **Nhiệm vụ 3 — Khám phá phòng học & Sổ ghi đầu bài:**
   - Quay sang phải nhìn giữ hộp công tắc tường để **tắt đèn trần** hoặc **kéo rèm cửa sổ**.
   - Quay sang trái nhìn giữ **`Sổ ghi đầu bài`** trên bàn giáo viên để mở xem thông tin đề tài, rồi nhìn giữ **`Đóng`**.
4. **Nhiệm vụ 4 — Bảng Cài đặt & kéo bảng (`v1.1` / kiểm tra cảm nhận Stereo):**
   - Nhìn giữ icon bánh răng **`⚙`** ở thanh dưới để mở bảng **Cài đặt**.
   - Thử tắt/bật **Stereo** để so sánh cảm nhận độ sâu 3D.
   - *(Nếu thử trên `v1.1`)* Thử **`Di chuyển`**, **`Gần −` / `Xa +`** và **`Về chỗ cũ`**.

---

## 4. Bộ câu hỏi phỏng vấn sau khi thử

### A. Cảm giác khi đeo kính & tránh say VR (bắt buộc)
1. Trong lúc đeo kính bạn có thấy **chóng mặt, buồn nôn, nhức đầu hay mỏi mắt** không? Xuất hiện ở thao tác nào? (Mức độ: Không / Nhẹ / Rõ)
2. Hình ảnh nhìn qua kính có bị **chập đôi, mờ chữ, hoặc phải cố căng mắt** để gom ảnh không? Chữ ở chỗ nào khó đọc nhất (thanh dưới, bảng 2D, bảng Cài đặt, bảng đen, Sổ ghi đầu bài)?
3. Âm nền phòng học và tiếng bấm nút có vừa tai không, có át lời đọc không?

### B. Tương tác & bố cục phòng học
4. Thao tác **nhìn giữ `1,5 s`** có dễ dùng và vừa tốc độ không? Bạn có hay bị chọn nhầm nút không?
5. Cách gom các nút ít dùng vào icon **`⚙` Cài đặt** có giúp thanh dưới dễ hiểu hơn không? Bạn có tìm thấy nút cần dùng ngay không?
6. Trong phòng học, **vị trí mặc định của 2 cánh bảng UI** có che mất đồ vật bạn muốn nhìn (công tắc, Sổ ghi đầu bài, mô hình 3D) không?
7. Tính năng **kéo bảng / chỉnh Gần–Xa** *(nếu có trong bản thử)* có dễ hiểu và giữ bảng ổn định khi đọc không?

### C. Hiểu bài & đề xuất
8. Sau khi xoay và cắt mặt cong trong VR (kết hợp **ẩn nửa mặt**, **tô màu độ cao**, **bảng 2D**), bạn thấy phần nào giúp dễ hiểu nhất?
9. Khi **bật vs tắt Stereo**, cảm nhận chiều sâu 3D của mặt cong khác nhau rõ không?
10. Nếu chỉ được sửa **1 điểm** để app tốt hơn trước khi nộp, bạn muốn sửa gì nhất?

---

## 5. Bảng ghi nhận kết quả (chỉ dùng mã ẩn danh)

| Mã | Ngày | Thiết bị / phiên bản | NV1 | NV2 | NV3 | NV4 | Khó chịu / chóng mặt | Chỗ mờ / khó đọc | Góp ý chính |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| P01 | | | | | | | | | |
| P02 | | | | | | | | | |
| P03 | | | | | | | | | |
| P04 | | | | | | | | | |
| P05 | | | | | | | | | |
