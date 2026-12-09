# Project overview

> Bản nháp 09/12/2026. Interface ở mục dưới là **đề xuất**, nhóm chốt ở buổi họp CN 13/12.

## Mục tiêu

Sinh viên đeo kính VR Shinecon, thấy mặt cong z = f(x, y) có hệ trục Oxyz trước mặt. Họ cắt mặt bằng mặt phẳng x = c, y = c hoặc z = c, xem đường thiết diện trên mô hình 3D và trên một bảng 2D bên cạnh. Mọi thao tác chỉ bằng quay đầu và nhìn giữ. Chi tiết tính năng và phạm vi: `Docs/planning/y-tuong-du-an.md`.

## Kiến trúc

```
            ┌──────────┐
            │   Core   │  interface chung
            └────┬─────┘
         ┌───────┴───────┐
   ┌─────▼─────┐   ┌─────▼─────┐
   │    XR     │   │ Graphing  │   không tham chiếu lẫn nhau
   │    Duy    │   │   Thái    │
   └─────┬─────┘   └─────┬─────┘
         └───────┬───────┘
          ┌──────▼───────┐
          │      UI      │  gọi cả hai qua interface
          │     Hùng     │
          └──────────────┘
```

Mỗi module có một assembly definition (`SliceVR.Core`, `SliceVR.XR`, `SliceVR.Graphing`, `SliceVR.UI`).

## Interface giữa các module (đề xuất)

| Interface | Ai cung cấp | Ai dùng | Ý nghĩa |
| --- | --- | --- | --- |
| `ISurfaceRenderer` | Graphing | UI | Vẽ z = f(x, y) trên miền [a, b] × [c, d] dưới SurfaceRoot; đặt tham số không tạo mesh mới; trả lỗi tiếng Việt |
| `ISliceRenderer` | Graphing | UI | Đặt mặt phẳng cắt (trục x/y/z, giá trị c); trả đường thiết diện dạng danh sách điểm 2D cho bảng 2D; giữ lại lát z = c thành chồng đường đồng mức |
| `IGazeTarget` | UI (nút, thanh trượt) | XR | Vật thể nhận ánh nhìn: vào, ra, tiến độ nhìn giữ, chọn |
| `IGazePointer` | XR | UI | Tia nhìn hiện tại, thời gian nhìn giữ, sự kiện chọn; bật/tắt bộ lọc làm mượt |

UI chỉ tham chiếu `SliceVR.Core`, không gọi thẳng XR hay Graphing.

Mô hình là con của SurfaceRoot (`World → SurfaceRoot → Surface, SlicePlane, Axes`). Xoay hoặc phóng to mô hình chỉ đổi transform của SurfaceRoot, theo chuỗi biến đổi ở chương 2 của đề cương.

## Luồng chạy

1. Cardboard đọc cảm biến xoay của điện thoại, cập nhật hướng camera, rồi vẽ hai ảnh cho hai mắt có chỉnh méo thấu kính.
2. XR bắn tia từ giữa tầm nhìn, tìm `IGazeTarget`, đếm thời gian nhìn giữ rồi phát sự kiện chọn.
3. UI nhận sự kiện: đổi hàm, đổi trục cắt, kéo thanh trượt c hoặc p.
4. Graphing biên dịch biểu thức một lần, sinh lưới mặt. Kéo thanh trượt chỉ tính lại vị trí đỉnh hoặc đường thiết diện.
5. Đường thiết diện được vẽ trên mô hình 3D và vẽ lại trên bảng 2D.

## Scene

- `Scenes/Main.unity` — scene build APK, chỉ Duy sửa (xem `gitflow.md`).
- `Scenes/Sandbox/<Tên>.unity` — mỗi người một scene thử nghiệm riêng.
