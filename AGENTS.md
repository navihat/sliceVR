# AGENTS.md — SliceVR: Mô phỏng thiết diện hình học 3D

App VR trên Android chạy với kính VR Shinecon (kính đặt điện thoại, giống Google Cardboard). Người dùng xem mặt cong z = f(x, y) có hệ trục, rồi cắt mặt bằng mặt phẳng x = c, y = c, z = c để thấy đường thiết diện và đường đồng mức. Học phần AC4010 – Thực tại ảo. Nhóm 3 người, hạn nộp **hết ngày 30/12/2026**.

**Trọng tâm chấm điểm gồm phần toán và phần kỹ thuật VR** theo đề cương: stereo và hồ sơ thấu kính (Ch.3), thiết kế tránh say VR (Ch.5), theo vết hướng đầu và thí nghiệm đo (Ch.6), tương tác bằng ánh nhìn (Ch.7), đánh giá với người dùng (Ch.9). Chỉ vẽ được đồ thị thì chưa đủ.

## Stack

- Unity 6000.6.4f1, URP, C#, Input System; Google Cardboard XR Plugin (chưa cài, xem `Docs/decisions/DECISIONS.md`)
- Parser biểu thức lấy lại từ 3d_grapher; phần tính giá trị tự viết (`CompiledFunction`), thay cho NCalc
- Android, chỉ theo vết hướng đầu (3DoF), không có tay cầm: chọn bằng **nhìn giữ** (gaze dwell)
- Code viết trong VS Code; scene, prefab, build làm trong Unity Editor
- Asset Serialization = Force Text: `.unity`, `.prefab`, `.asset`, `.meta` là YAML đọc được

## Cấu trúc

```
Assets/_Project/   code và asset của nhóm, chia theo module (xem bảng dưới)
Assets/Scenes/     Main.unity (build APK) và Sandbox/<Tên>.unity; script chỉ dùng cho sandbox để ở Sandbox/<Tên>/
Docs/team/         quy ước nhóm — đọc trước khi làm việc
Docs/decisions/    quyết định đã thống nhất với nhóm/giảng viên — DECISIONS.md là bản tóm tắt
Docs/planning/     đề cương, ý tưởng, phạm vi (chỉ cấp dự án, không để kế hoạch của task nhỏ)
Docs/technical/    thử nghiệm, kết quả đo, hướng dẫn kỹ thuật; mỗi chủ đề một file
Docs/sprints/      lộ trình và kế hoạch từng tuần
```

| Module (`Assets/_Project/`) | Phụ trách | Nội dung |
| --- | --- | --- |
| `Core/` | cả nhóm | interface chung giữa các module |
| `XR/` | Duy | Cardboard, stereo, hồ sơ kính, theo vết đầu, con trỏ nhìn giữ, đo độ trôi và độ rung; tay cầm Bluetooth (`XR/Controller/`) |
| `Graphing/` | Thái | parser, lưới mặt z = f(x, y), mặt phẳng cắt, đường thiết diện, đường đồng mức |
| `UI/` | Hùng | bảng world-space, chọn hàm, thanh trượt c và tham số, bảng 2D thiết diện |

Chiều phụ thuộc (asmdef): `Core ← XR, Graphing ← UI`. Không thêm tham chiếu ngược chiều. Namespace: `SliceVR.<Module>`.

## Quy tắc bắt buộc

1. **Được đọc, không được sửa** `.unity`, `.prefab`, `.meta`, `ProjectSettings/*`, `Packages/packages-lock.json`. Cần thay đổi scene/prefab thì mô tả các bước để người làm trong Unity Editor.
2. **File mới** (`.cs`, `.asmdef`...) được tạo; Unity tự sinh `.meta` khi mở Editor; commit file cùng `.meta` của nó. **Di chuyển / đổi tên / xoá** file trong `Assets/` phải xử lý cả file `.meta` đi kèm (dùng `git mv` cho cả hai), nếu không scene sẽ báo "Missing Script".
3. Không tạo thư mục rỗng trong `Assets/`.
4. Không đụng `Library/`, `Temp/`, `Logs/`, `UserSettings/` (Unity tự sinh, không commit).
5. Code đặt đúng module và namespace `SliceVR.<Module>`; xem `Docs/team/coding-conventions.md`.
6. Không đưa dữ liệu cá nhân của người tham gia đánh giá vào repo; chỉ dùng mã ẩn danh P01, P02…
7. Thông báo lỗi hiển thị cho người dùng viết bằng tiếng Việt.
8. Mọi tương tác phải dùng được **chỉ bằng nhìn giữ**. Tay cầm Bluetooth (nếu có) chỉ là đường tắt, không bắt buộc.
9. Không di chuyển camera theo cách người dùng không chủ động (trượt mượt, rung, xoay cảnh). Đổi vị trí đứng thì dùng chuyển cảnh tối màn hình. Lý do: tránh say VR (Ch.5).
10. Code lấy từ 3d_grapher phải ghi nguồn ở đầu file (`// Lấy từ 3d_grapher: <đường dẫn gốc>`), để báo cáo nêu rõ phần nào là mới.

## Đọc file Unity để hỗ trợ dev

- Tìm GameObject đang dùng một script: lấy `guid` trong `X.cs.meta`, rồi `grep` guid đó trong `Assets/**/*.unity` và `*.prefab`.
- Xem giá trị field `[SerializeField]` đã lưu: tìm block `MonoBehaviour` có `m_Script: {guid: ...}` trong scene/prefab.
- Tham chiếu dạng `{fileID: 0}` ở field bắt buộc thường là chưa gán trong Inspector.

## Lệnh

Chạy test EditMode không cần mở Editor (đóng Unity Editor trước):

```bash
~/Unity/Hub/Editor/6000.6.4f1/Editor/Unity -batchmode -nographics -projectPath . \
  -runTests -testPlatform EditMode -testResults Logs/test-results.xml
```

## Tài liệu chi tiết

- `Docs/README.md` — mục lục tài liệu, sprint đang chạy
- `Docs/team/project-overview.md` — kiến trúc, luồng chạy, interface giữa các module
- `Docs/team/coding-conventions.md` — quy ước code C#
- `Docs/team/gitflow.md` — nhánh, commit, PR, review
- `Docs/team/unity-workflow.md` — cách làm việc với Unity (GUID, scene, prefab)
- `Docs/team/team-contract.md` — cam kết nhóm
- `Docs/planning/de-cuong-AC4010.md` — yêu cầu môn học, ánh xạ CLO và chương sang tính năng
- `Docs/planning/tieu-chi-cham-diem.md` — bảng tiêu chí chấm điểm project
- `Docs/planning/y-tuong-du-an.md` — tính năng theo 3 tầng, phạm vi, phần dùng lại từ 3d_grapher
- `Docs/technical/xr-room-6dof.md` — đo Main 3DoF và thử nghiệm Room 6DoF trên Pixel 4 XL
- `Docs/decisions/DECISIONS.md` — quyết định đã chốt; ưu tiên hơn tài liệu planning khi mâu thuẫn
