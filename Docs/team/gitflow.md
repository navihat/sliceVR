# Git workflow

> Bản nháp 09/12/2026, lấy từ 3d_grapher. Nhóm review và chốt.

Repo: <https://github.com/navihat/sliceVR>. Nhóm 3 người, 3 tuần: dùng **GitHub Flow** (một nhánh `main` + nhánh ngắn cho từng việc).

## Nhánh

- `main` luôn mở được trong Unity và build được APK. Không push thẳng lên `main` (trừ commit khởi tạo repo).
- Nhánh việc: `<loại>/<module>-<mô-tả>`, ví dụ `feat/graphing-surface-mesh`, `fix/xr-gaze-jitter`, `docs/sprint-02`.
- Loại: `feat`, `fix`, `refactor`, `test`, `docs`, `chore`.

## Commit

Dạng Conventional Commits, tiếng Anh: `feat(graphing): add z = c contour slice`.

## Pull Request

1. Mỗi PR gắn với một Issue trên GitHub Projects (`Closes #12`).
2. Cần 1 người review duyệt (CODEOWNERS tự gán theo module).
3. Squash merge, xoá nhánh sau khi merge.
4. PR có thay đổi scene/prefab: ghi rõ trong mô tả đã sửa object nào.
5. PR liên quan hiển thị hoặc tương tác VR: ghi đã thử trên điện thoại nào, có đeo kính không.

## Scene và file Unity

- `Main.unity`: chỉ **Duy** sửa. Người khác cần thay đổi thì làm thành prefab trong scene sandbox của mình rồi nhờ Duy đặt vào.
- Scene sandbox: mỗi người chỉ sửa scene của mình (`Assets/Scenes/Sandbox/<Tên>.unity`).
- Luôn commit file `.meta` cùng với file gốc.
- Cài package (Cardboard XR Plugin...) hoặc đổi Project Settings sẽ sửa `Packages/manifest.json` và `ProjectSettings/`: báo nhóm trước, mỗi lần chỉ một người làm, commit riêng.
- Merge scene/prefab bằng UnityYAMLMerge — thêm vào `.git/config` của máy mình (đổi đường dẫn nếu cài Unity chỗ khác):

```ini
[merge "unityyamlmerge"]
    name = Unity SmartMerge
    driver = ~/Unity/Hub/Editor/6000.6.4f1/Editor/Data/Tools/UnityYAMLMerge merge -p %O %B %A %A
    recursive = binary
```

## Git LFS

Ảnh, PDF, DOCX, DLL, model, video đi qua LFS (xem `.gitattributes`). Phải chạy `git lfs install` trước commit đầu tiên. Video demo và file rất lớn để trên Google Drive, trong repo chỉ để link.

Thêm loại file mới vào LFS: chạy `git lfs track "*.<đuôi>"` **trước** khi `git add` file đó, rồi commit `.gitattributes` cùng file trong cùng PR. Không dùng `git lfs migrate` — lệnh này viết lại lịch sử.

## Không viết lại lịch sử chung

- Không chạy lệnh viết lại các commit đã có trên `main`: `git lfs migrate ... --everything`, `git filter-branch`, `git filter-repo`, `git rebase` qua commit của `main`.
- Không force-push lên `main`. Trên nhánh của mình chỉ dùng `git push --force-with-lease`, sau khi rebase lên `origin/main`.
- Lỡ commit file lớn mà chưa push: báo nhóm trước khi sửa, hoặc chạy `git reset --soft origin/main`, `git lfs track "<mẫu>"`, `git add --renormalize .` rồi commit lại.
