# Coding conventions

> Bản nháp 09/12/2026, lấy từ 3d_grapher. Nhóm review và chốt.

## Ngôn ngữ

- Tên class, biến, hàm, commit message: tiếng Anh.
- Comment và tài liệu: tiếng Việt hoặc tiếng Anh đều được.
- Chuỗi hiển thị cho người dùng (lỗi cú pháp, nhãn nút, gợi ý): tiếng Việt.

## Đặt tên

| Loại | Quy ước | Ví dụ |
| --- | --- | --- |
| Class, struct, enum, method, property | PascalCase | `SurfaceRenderer`, `Rebuild()` |
| Interface | `I` + PascalCase | `ISurfaceRenderer` |
| Field private | `_camelCase` | `_resolution` |
| Field hiện trong Inspector | `[SerializeField] private` | `[SerializeField] private int _resolution = 64;` |
| Biến cục bộ, tham số | camelCase | `vertexCount` |
| Hằng số | PascalCase | `MaxResolution` |

- Một class public mỗi file, tên file trùng tên class.
- Namespace theo module: `SliceVR.Core`, `SliceVR.XR`, `SliceVR.Graphing`, `SliceVR.UI`.

## Unity

- Không dùng field `public` chỉ để hiện trong Inspector; dùng `[SerializeField] private`.
- Không gọi `Find*`, `GetComponent` trong `Update`; lấy một lần ở `Awake`.
- Tránh cấp phát bộ nhớ trong `Update` (new mảng, LINQ, nối chuỗi). Ở chế độ stereo, điện thoại vẽ mỗi khung hình hai lần, nên giật khung hình dễ gây say VR hơn trên màn hình thường.
- Kéo thanh trượt (c, tham số p) chỉ cập nhật vị trí đỉnh của lưới có sẵn, không tạo mesh mới.
- Danh sách hàm mẫu và cấu hình bài để trong ScriptableObject, không viết cứng trong code.

## VR

- Mọi nút, thanh trượt phải chọn được bằng nhìn giữ. Thời gian nhìn giữ để trong một hằng số hoặc ScriptableObject dùng chung, không viết cứng ở từng nút.
- Bảng UI đặt trong không gian (world-space), cách mắt khoảng 1,5–3 m, nằm trong vùng quay đầu thoải mái (khoảng ±60° theo phương ngang).
- Không gắn chuyển động tự động vào camera; xem quy tắc 9 trong `AGENTS.md`.

## Test

- Logic không phụ thuộc Unity (parser, lưới mặt, tính thiết diện, bộ lọc nhiễu) phải có test EditMode trong `<Module>/Tests/EditMode/`.
- Parser: giữ nguyên bộ test lấy từ 3d_grapher, thêm test cho biểu thức hai biến (`xy`, `x^2 - y^2`, `sin(x)cos(y)`), thêm test mỗi khi sửa lỗi.
