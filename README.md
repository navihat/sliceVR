# SliceVR — Mô phỏng thiết diện hình học 3D

Ứng dụng VR trên Android, dùng với kính VR Shinecon (kính đặt điện thoại). Người dùng xem mặt cong **z = f(x, y)** đặt trên hệ trục Oxyz, rồi cắt mặt bằng các mặt phẳng **x = c, y = c, z = c** để thấy **đường thiết diện** và **đường đồng mức**. Mọi thao tác chỉ cần quay đầu và nhìn giữ.

Môn Thực tại ảo (AC4010) – 20261 · hạn nộp hết ngày 28/12/2026.

Tên đề tài đã đăng ký: *"Mô phỏng thiết diện hình học 3D"*. Phụ đề đề xuất (chờ giảng viên đồng ý): *"Khảo sát mặt cong z = f(x, y) bằng lát cắt trong thực tại ảo"*.

## Bài toán

Khi học hàm hai biến, sinh viên thường phải hình dung mặt cong 3D từ hình vẽ tĩnh. Nhiều bạn không nối được lát cắt 2D với mặt 3D, và hay nhầm điểm yên ngựa với cực trị, vì tại đó đạo hàm riêng cũng bằng 0.

App giúp sinh viên:

- **Đọc hình dạng mặt cong từ các lát cắt.** Ví dụ, z = x² − y² cắt bởi x = 1 cho parabol úp xuống, cắt bởi y = 1 cho parabol ngửa lên.
- **Hiểu đường đồng mức** là giao của mặt với mặt phẳng nằm ngang z = c.
- **Phân biệt cực đại, cực tiểu và điểm yên ngựa** bằng cách so sánh hai lát cắt qua cùng một điểm.
- **Thấy ảnh hưởng của tham số.** Ví dụ, với z = x² + p·y², mặt cong đổi từ bát sang máng rồi sang yên ngựa khi p đổi dấu.

Phần VR mang lại so với màn hình phẳng: cảm nhận chiều sâu bằng hai mắt, quan sát bằng cách quay đầu, và (nếu kịp làm) đứng trên mặt cong như đứng trên địa hình.

Tính năng chia theo 3 tầng và phạm vi tối thiểu: [`Docs/planning/y-tuong-du-an.md`](Docs/planning/y-tuong-du-an.md).

## Tình trạng

| Phần | Đã có | Đang làm |
| --- | --- | --- |
| XR (Duy) | Project Unity trống (URP) | Thử Cardboard XR Plugin trên Unity 6000.6 và máy thật |
| Vẽ đồ thị (Thái) | Parser, đường cong một biến, kiểm tra miền xác định (có sẵn trong 3d_grapher) | Chép sang, mở rộng thành hai biến |
| UI (Hùng) | — | Bố cục bảng world-space, con trỏ nhìn giữ |

Tiến độ theo tuần: [`Docs/sprints/`](Docs/sprints/).

## Công nghệ

- Unity **6000.6.4f1**, URP, C#, Input System
- Google Cardboard XR Plugin for Unity (stereo, chỉnh méo thấu kính, theo vết đầu). Phương án dự phòng: tự dựng hai camera và đọc `AttitudeSensor`
- NCalc (tính biểu thức), kèm bước tiền xử lý cú pháp kiểu sách giáo khoa, lấy từ 3d_grapher
- Android 10+ (API 29), IL2CPP, ARM64
- Kính VR Shinecon, chỉ theo vết hướng đầu (3DoF), không có tay cầm

## Cài đặt

1. Cài **Unity 6000.6.4f1** qua Unity Hub, kèm module **Android Build Support** (gồm OpenJDK và Android SDK & NDK).
2. Cài **Git LFS** (`sudo apt install git-lfs` hoặc tải từ git-lfs.com), rồi chạy `git lfs install` một lần. Ảnh, PDF và DLL đi qua LFS; thiếu bước này thì project mở lên bị lỗi.
3. Clone repo, mở thư mục gốc bằng Unity Hub (*Add project from disk*). Lần mở đầu Unity import khá lâu.
4. VS Code: cài extension **Unity** (kèm C# Dev Kit); trong Unity chọn *Edit → Preferences → External Tools → Visual Studio Code*.

## Chạy

**Trong Editor:** mở `Assets/Scenes/Main.unity` (scene build APK) hoặc scene thử của từng người trong `Assets/Scenes/Sandbox/`.

**Trên Android:**

1. *File → Build Profiles → Android → Switch Platform*.
2. Bật *Developer options* và *USB debugging* trên điện thoại, cắm cáp.
3. *Build And Run*. Scene build là `Main.unity`.
4. Đặt điện thoại vào kính Shinecon. Lần đầu chạy cần chọn hồ sơ kính (xem `Docs/decisions/DECISIONS.md` khi nhóm chốt cách làm).

## Kiểm thử

Test EditMode chạy không cần mở Editor (đóng Unity Editor trước):

```bash
~/Unity/Hub/Editor/6000.6.4f1/Editor/Unity -batchmode -nographics -projectPath . \
  -runTests -testPlatform EditMode -testResults Logs/test-results.xml
```

Thêm `-assemblyNames SliceVR.Graphing.Tests` để chỉ chạy một module. Trong Editor: *Window → General → Test Runner*.

## Cấu trúc thư mục

```
Assets/_Project/     code và asset của nhóm, chia theo module
  Core/              interface chung giữa các module
  XR/                Cardboard, stereo, theo vết đầu, con trỏ nhìn giữ, đo độ trôi và độ rung
  Graphing/          parser, lưới mặt cong, mặt phẳng cắt, thiết diện, đường đồng mức
  UI/                bảng world-space, chọn hàm, thanh trượt, bảng 2D thiết diện
Assets/Scenes/       Main.unity (build APK) và Sandbox/ (scene thử của từng người)
Assets/Plugins/      thư viện ngoài (NCalc.dll)
Docs/                team/, decisions/, planning/, sprints/, weekly_report/
```

Chiều phụ thuộc giữa các module (asmdef): `Core ← XR, Graphing ← UI`. UI chỉ gọi XR và Graphing qua interface trong Core. Kiến trúc và luồng chạy: [`Docs/team/project-overview.md`](Docs/team/project-overview.md).

## Làm việc nhóm

| Thành viên | Phụ trách |
| --- | --- |
| Trương Văn Thái | Vẽ đồ thị và thiết diện (`Graphing/`), quản lý dự án |
| Âu Mạnh Hùng | Giao diện và tương tác (`UI/`), đánh giá với người dùng |
| Đào Khánh Duy | Lớp VR (`XR/`), scene `Main.unity`, build APK |

- Nhánh, commit, PR, review: [`Docs/team/gitflow.md`](Docs/team/gitflow.md). Mỗi PR gắn một Issue; chỉ Duy sửa `Main.unity`.
- Quy ước code: [`Docs/team/coding-conventions.md`](Docs/team/coding-conventions.md). Thông báo hiển thị cho người dùng viết bằng tiếng Việt.
- Làm việc với scene, prefab, file `.meta`: [`Docs/team/unity-workflow.md`](Docs/team/unity-workflow.md).
- Quy tắc cho AI agent: [`AGENTS.md`](AGENTS.md).

## Tài liệu

- Mục lục: [`Docs/README.md`](Docs/README.md)
- Quyết định đã chốt: [`Docs/decisions/DECISIONS.md`](Docs/decisions/DECISIONS.md) (ưu tiên hơn tài liệu planning khi mâu thuẫn)
- Yêu cầu môn học và ý tưởng: [`Docs/planning/`](Docs/planning/)
- Kế hoạch từng tuần: [`Docs/sprints/`](Docs/sprints/)
