# SliceVR Room 0.2.7 · kiểm tra 6DoF trên Pixel 4 XL

Phạm vi thử nghiệm của Duy, nhánh `feat/xr-room-6dof`. Xem [kế hoạch và tiêu chí R1–R4](xr-room-6dof.md). Bản học phần vẫn dùng Main 3DoF.

## Phòng nhỏ và tiến độ xem · 0.2.7

- Đứng ở gốc, ngẩng lên thanh chọn chế độ. Hàng ngay dưới có **−10 cm**, **0,8 m**, **1,2 m**, **1,9 m**, **+10 cm**. Nhìn giữ 1,5 giây hoặc dùng Tab, gạt cần đến nút rồi bấm Chọn. Rời mắt rồi nhìn lại để chọn thêm một nấc. Giữ Tab 1 giây để ẩn hoặc hiện bảng.
- Khoảng đặt là chiều sâu từ gốc vừa căn, giới hạn 0,8–1,9 m. Máy nhớ mức đã chọn khi mở lại Room. Khoảng cách trên dòng 6DoF là khoảng cách thực giữa Rig và tâm hộp tại thời điểm đó. Khi đi lại, hộp đứng yên. Khi đặt hộp, ứng dụng tính lại kích thước để giữ khoảng hở cho mắt. Nếu vị trí mới cách một mắt dưới 0,7 m, quay lại gần gốc rồi chọn lại.
- **Đã xem** liệt kê bốn hướng Trước, Phải, Sau, Trái trong hệ phòng. Mỗi hướng được ghi khi vị trí cách trục tâm ít nhất 0,50 m và tia nhìn hướng về tâm (tích vô hướng chuẩn hóa trên 0,8). Tiến độ được giữ khi ẩn bảng, đi sát tâm, mất mốc, căn lại hoặc đổi khoảng đặt. Khởi động phiên mới sẽ xóa tiến độ cũ trên màn hình.
- **Vòng** chỉ tính góc đi liên tục tại một vị trí đặt. Xem đủ bốn hướng chưa chứng minh đã đi trọn vòng. Khi đổi khoảng đặt, bộ đếm vòng bắt đầu lại. Tệp TXT ghi các sự kiện `box_cm` và `viewed`. CSV thêm `box_cm` theo từng mẫu. Dùng `--start` và `--end` để chọn đoạn có cùng gốc và khoảng đặt. Với tệp cũ chưa có cột này, công cụ dùng 190 cm.
- Kiểm tra tự động gồm 279 bài Unity và 19 bài Python. Cảnh Duy kiểm tra nhìn giữ chọn 0,8 m, mô phỏng Tab và cần gạt để chọn 1,2 m, hai nút tinh chỉnh, trở về 1,9 m và ẩn hiện bảng. Cần kiểm tra riêng bằng tay cầm thật.

**Kiểm tra trên Pixel 4 XL, Android 13, ngày 28/12/2026.** Đã cài bản 14, mở từ launcher và kiểm tra log khởi động, chưa đeo kính. Ứng dụng vào Live và tự ghi CSV cùng TXT. Cả hai tệp đều xác nhận khoảng đặt 190 cm và mặt trước. SHA-256 của APK là `d89c54e53227ed2591ca7f36ef79890976a971e8c2a2e97a686f15de03830317`. Chưa xác nhận một vòng 360° liên tục bằng CSV.

Lượt chính trên 0.2.6 trước khi thêm các nút cho phòng nhỏ ghi nhận mặt trước, phải và sau. Bộ đếm góc đặt lại 5 lần khi máy vào vùng bán kính dưới 0,50 m. Cung liên tục hợp lệ lớn nhất đạt 77,25°. Một lần mất mốc do thiếu chi tiết kéo dài 10,34 giây rồi ứng dụng tự tiếp tục với cùng gốc. Lượt ngắn trước đó mất mốc và chưa phục hồi khi tạm dừng.

## Kiểm tra tắt và bật màn hình từ 0.2.5

Từ 0.2.6, `camera_open` chỉ cho biết lệnh mở phiên đã thành công. Cần chờ dữ liệu mới hơn khung cuối trước khi tạm dừng. Room cho camera tối đa 2 giây để thoát trạng thái tạm thời chưa có thiết bị, sau đó mới thử mở lại. Khoảng chờ tăng từ 0,5 lên 1, 2 rồi 4 giây. Chỉ mẫu tư thế hợp lệ mới đưa nhịp thử lại về mức đầu trong cùng lần mở màn hình. Đọc log ứng dụng và tệp sự kiện khi đo.

1. Mở Room bằng biểu tượng và giữ ngang tới khi vào 6DoF. Kiểm tra nhãn **Đang ghi**. Tắt màn hình khi đứng yên.
2. Bật lại, mở khóa và hướng về vùng đã quét. Kiểm tra sự kiện `pause`, `foreground`, `camera_open`, sau đó `resume` và `Live` khi ARCore đã định vị lại. So sánh `epoch` trước và sau. Không chuyển động trong khi tìm lại mốc.
3. Kiểm tra cả khi mở khóa chậm. Room chỉ thử mở camera sau khi có cả focus và tín hiệu tiếp tục, màn hình đã bật, khóa đã mở và Camera2 đọc được thiết bị. Nếu camera tạm bận, ứng dụng ghi `camera_wait` hoặc `camera_unavailable` rồi thử lại sau 0,5 đến 4 giây. Nếu mốc cũ hết hiệu lực, ứng dụng yêu cầu quét mới.
4. Thử đi vòng trong một đoạn Live riêng. Không tính khoảng khóa màn hình vào góc hay quãng đường. Khởi động mới sẽ tạo tệp mới và gốc mới.

**Room 0.2.6 trên Pixel 4 XL ngày 28/12/2026.** Hai lần khởi động bằng launcher không có tham số đo đều sinh CSV và TXT riêng, đều vào Live. Lần đầu tạm dừng lúc 17:05:52 và tiếp tục lúc 17:06:56. Camera mở lại, cùng tiến trình và cùng tệp. Sau hơn 60 giây chưa thấy crash hay lặp mở camera, nhưng ARCore vẫn báo `ANCHOR_PAUSED`. Chưa xác minh lấy lại được gốc sau khóa dài. Lượt khởi động tiếp theo dùng gốc mới. Unity EditMode đạt 275/275 và Python đạt 15/15. Bản 13 có SHA-256 `aeda45246e8b63512a9b49ac06017c5a2c4742efc708424a148013b37f2591bf`.

**Room 0.2.5 trên Pixel 4 XL ngày 28/12/2026.** Mở bằng intent launcher không có tham số đo. Tệp CSV và TXT xuất hiện tự động. Camera ngắt lúc 17:00:17 và kết nối lại lúc 17:00:30. Sau khi bật màn hình, từ lần đọc `Locate` đầu tiên tới `Live` mất 2,55 giây. Cùng tiến trình, cùng tệp và cùng gốc 1. Chênh giữa hai mẫu hai bên khoảng gián đoạn theo log là 0,005 m và 0,4°. Sau đó thiết bị báo camera không khả dụng. Bản 0.2.5 liên tục gọi mở lại cách nhau 0,5 giây. Tiến trình cung cấp camera của Android có thời điểm khởi động trùng với lúc gián đoạn, gần lúc đọc chẩn đoán camera hệ thống. Chưa xác định nguyên nhân.

Unity EditMode đạt 274/274, Python đạt 15/15. Gói 0.2.5-room mã 12 dùng cùng chữ ký với 0.2.4. SHA-256 của APK là `69d640b53cd0e5f8ec3f9f6d3847d0f8f84775a42ec2390c67bcd3b685113820`.

## Kết quả thử trên Pixel 4 XL ngày 28/12/2026 · Room 0.2.4

- **Đi vòng 360°**. Người thử xác nhận đã đi vòng quanh đồ thị và quan sát được đủ vòng trên máy. Đây là xác nhận chức năng qua trải nghiệm. Tệp tọa độ thuộc phiên trước, kết thúc lúc 16:45:46. Phiên mở lại lúc 16:45:52 không có CSV nên chưa tính được góc liên tục, sai số khép vòng hoặc độ trôi của lượt này.
- **Tự phục hồi**. Lúc 16:48:13,952 ứng dụng báo `Locate OK`. Đến 16:48:19,129 ứng dụng báo `Live OK` và giữ gốc cũ. Khoảng 5,18 giây tính từ lúc báo tìm lại mốc đến lúc tiếp tục. Chênh lệch 0,540 m và 99,7° so với mẫu trước gián đoạn không phải góc đi quanh hộp.
- **Tắt rồi bật màn hình**. Android ghi nhận nút nguồn lúc 16:48:43,628 và tạm dừng Room vì `sleep`. Màn hình bật lại lúc 16:50:01,756 và Room tiếp tục lúc 16:50:02,680. Sau đó xuất hiện `CAMERA_UNAVAILABLE` lúc 16:50:45,249 và Android ghi nhận `APP CRASH(EXCEPTION)` lúc 16:50:50,028 khi truy vấn camera 0. Cần kiểm tra riêng vòng đời camera sau mở khóa. Chưa xác định nguyên nhân gốc.

## Tự phục hồi và chỉ báo trên 0.2.4

- Xanh **Ổn định** khi camera và mốc đang theo dõi, không có cảnh báo. Vàng **Ít chi tiết** khi số điểm gần đây dưới 15, hết cảnh báo từ 30 điểm. Kiểm tra mỗi 0,25 giây. Cần ba lần đo hợp lệ liên tiếp vượt cùng ngưỡng để đổi trạng thái. Bỏ qua dữ liệu cũ quá 0,5 giây, xóa cảnh báo điểm sau bốn lần đọc thiếu liên tiếp.
- Vàng **Ảnh chậm** nếu chậm khung trên 100 ms và **Quay chậm lại** nếu xoay trên 120°/s. Giữ cảnh báo 0,8 giây để dễ đọc. Đây là chỉ báo thử nghiệm, chưa đo được độ chính xác tuyệt đối của vị trí.
- Đỏ khi mất mốc. Dừng lại, hướng camera về vùng đã quét và làm theo gợi ý. Màu vàng báo đã tìm lại mốc. Khi ổn định, cảnh tự trở lại qua chuyển tối. Màn hình không yêu cầu ngẩng đầu xác nhận.
- Khi ghi thử, đối chiếu các dòng `signal`, `Hold`, `Locate`, `resume` và `Live`. Sau `resume`, kiểm tra cùng `epoch` và đếm lại cung liên tục. Không nối đường đi qua khoảng mất mốc.

## Kiểm tra vòng 360° trên 0.2.2

Đã thử 0.2.2 trên Pixel. Hai lượt có cung liên tục lớn nhất 26,2° và 70,4°. Lượt sau mất mốc do thiếu chi tiết ở giây 52,72. Tại giây 60,17, ứng dụng tìm lại mốc với chênh lệch 1,237 m và 99,7° so với mẫu cuối, sau đó chờ xác nhận. Chưa có bằng chứng đi đủ 360°.

Bản dựng 0.2.2-room, mã 9 tại fb2be32. APK `Builds/Android/SliceVR-Room-v0.2.2.apk` có 31.568.038 byte, arm64-v8a, cùng chữ ký với Room cũ. SHA-256 là `8aec279f807a3fee616f7d0ed972a7835e0fe6c3b16fb553c5cc1c67f89df581`. Unity báo 0 lỗi và 4 cảnh báo. Manifest sau khi ghép còn CAMERA, INTERNET và quyền nội bộ của ứng dụng. Đã loại quyền đọc trạng thái điện thoại và đọc/ghi bộ nhớ ngoài. Script dựng sẽ báo lỗi nếu ba quyền này xuất hiện trở lại.

**Cách đọc màn hình**. Ngang, Cao, Tiến là ba thành phần vị trí Rig theo cm so với gốc lúc bắt đầu hoặc căn lại, theo thứ tự phải, lên, trước. Trước, Phải, Sau, Trái xác định phía đứng so với tâm hộp theo hệ phòng. Vòng là độ lớn góc tích lũy từ vị trí trên mặt phẳng XZ, đi ngược lại sẽ trừ góc. Góc xoay trên bảng của Hùng là góc xoay do người dùng chỉnh cho mô hình.

| Thao tác cầm tay | Dấu hiệu mong đợi | Nếu kết quả khác |
| --- | --- | --- |
| Đặt máy ngang, nhìn rõ vật có chi tiết. Khi vào 6DoF, ẩn bảng và giữ hướng cố định, dịch máy sang phải 30 cm. | Ngang gần +30 cm. Hộp lệch trái ở cả hai mắt. Khoảng cách chỉ tăng khoảng 2 cm từ mốc ban đầu. | Nếu Ngang đứng yên, xem trạng thái ARCore và dữ liệu X. Nếu Ngang tăng, đối chiếu cả góc máy và tâm ảnh trong log. |
| Giữ nguyên hướng, nâng máy lên 30 cm. | Cao gần +30 cm. Đồ thị lệch xuống. | Đối chiếu trục Y. |
| Đi theo cung, luôn chĩa máy về tâm hộp. | Tâm có thể ở giữa ảnh. Hai vạch trên mép trên thay đổi vị trí tương đối. Nhìn từ phía trước, cam gần hơn. Tới cạnh bên hai vạch tách ngang, tới phía sau xanh gần hơn. | Chọn hàm Sóng sin–cos hoặc dịch mặt cắt khỏi 0 để dễ phân biệt trước và sau. Mặt yên ngựa mặc định có đối xứng 180°. |
| Giữ máy ở nguyên một vị trí rồi chỉ xoay hướng. | Hộp ra khỏi tầm nhìn và Vòng không tăng đáng kể. | Kiểm tra dịch chuyển tâm camera, độ trôi và số lần đổi gốc. |

Không cần đi hết vòng nếu thiếu khoảng trống. Ở bán kính ban đầu 1,90 m, đường tròn đủ vòng có đường kính 3,80 m. Nếu mất theo dõi, căn lại, đi sát trục giữa dưới 0,50 m hoặc nhảy góc từ 45° trong một mẫu, bộ đếm không nối góc qua chỗ gián đoạn. Mất theo dõi không tự đặt lại vị trí hộp. Khi ARCore báo mốc dừng vĩnh viễn, mở lại Room để quét mới.

**Kết quả tự động** gồm 268/268 bài Unity và 15/15 bài Python. Hai lượt mô phỏng 721 mẫu mỗi lượt, bước 0,5° ở 30 Hz, kiểm tra cả hai chiều qua mốc ±180°. Kiểm tra cảnh Duy dùng gốc lệch 76°, chiếu hai mắt ở bước 30°, kiểm tra cả đỉnh lưới, hai mốc trên khung và vị trí bảng. Mô phỏng đi qua bước đổi hệ và tính tư thế, đặt tư thế tổng hợp vào Rig.

Kiểm tra riêng trên JVM dùng `Pose` của ARCore 1.45.0 với 1.442 mẫu, mốc tịnh tiến và xoay sẵn, đệm trực tiếp 7 số float. Sai số số học vị trí lớn nhất khoảng 0,000000715 m. Đây là kiểm tra phép ghép, nghịch đảo và thứ tự các thành phần trên dữ liệu tổng hợp. Chưa kiểm tra phiên camera thật, truyền mẫu qua JNI sang Unity hoặc linh kiện quang học trên 0.2.2.

**Bằng chứng cần đọc trước khi khởi động lại ứng dụng**. Log mặc định ghi lần vượt ±15 cm đầu tiên trên từng trục sau mỗi lần đặt gốc, góc yaw, tâm ảnh tính theo tỉ lệ mỗi mắt, độ sâu, trạng thái hộp có giữ mốc hay không và lệnh căn lại. Đọc bằng `adb logcat -d -s Unity | Select-String '\[Room\]'`. Từ 0.2.5, CSV được ghi mặc định trong Room.

## Sửa lỗi 0.2.1

Sau cập nhật, Pixel mở camera từ 12:46:11 đến khi đưa ứng dụng về nền lúc 12:48:40. Phiên này báo `INSUFFICIENT_LIGHT`, chưa vào Live. Cần thử lại với camera sau để hở trong vùng đủ sáng. Chưa dùng lượt này để kết luận về tiến/lùi hoặc đi vòng thật.

Mã e0c09f4 trên nhánh thử, không có xung đột khi ghép thử với origin/main tại 2e766bc. Đã cài bản 8 lên Pixel 4 XL, giữ Main 0.9.5-main-p0. Unity EditMode đạt 265/265, Python 12/12. Kiểm tra hình chiếu dùng tư thế tổng hợp qua bước đổi hệ trục và bù gốc, gọi bảng bằng gaze ở phía sau với cả bảng đang mở và bảng đã ẩn. Kết quả này tách riêng với kiểm tra di chuyển trên thiết bị.

SHA-256 của APK 0.2.1 là `dbc0de56b2e35d432581c4e6543ab0215cef49b7d4d5b34c9a75965afe3f12b2`.

Trong lượt thử bản 0.2.0 lúc 12:38, Room mở camera lúc 12:38:07 và ngắt lúc 12:38:44. Unity vẫn ở trước màn hình, chưa có sự kiện Live. Bản đó gán cử chỉ cúi 60° trong lúc quét cho lệnh thoát sang 3DoF. Log cũ không ghi trực tiếp cử chỉ.

- Khi camera hoạt động, cúi quét sàn hay tìm lại mốc không thể kích hoạt 3DoF. Màu xanh trên mỗi mắt hiển thị **6DoF**, khoảng cách thật từ Rig tới tâm hộp và bên đang đứng. Màu cam **3DoF** báo chỉ theo dõi góc. Nếu nhìn thấy 3DoF, mở lại Room sau khi kiểm tra quyền camera và dịch vụ AR.
- Tâm hộp mặc định nằm trước gốc 1,90 m và cao hơn 0,08 m. Khi đưa điện thoại tiến 40 cm theo hướng ban đầu, khoảng cách hiển thị dự kiến giảm từ 1,90 m xuống khoảng 1,50 m. Giữ hướng về tâm hộp khi đi vòng. Khoảng cách gần như không đổi trên đường tròn là bình thường. Chỉ báo **Sau** xuất hiện khi đi qua phía bên kia của tâm hộp theo trục Z.
- Log mặc định đánh dấu một lần khi Rig đã cách gốc hơn 15 cm và khi đã nhìn về hộp từ phía sau. Đây là hai kiểm tra hoạt động. Để kết luận đủ một vòng cần phân tích lộ trình riêng.

## Đối chứng 0.2.0 ngày 28/12/2026

| Nội dung | Bằng chứng | Giới hạn |
| --- | --- | --- |
| Nền và mã | Nền 597eae6, mã tới 9b6dcf3, công cụ phân tích 5031ea3. Cả 12 tệp C# thay đổi trong Assets khớp ở hai bản sao. | Không dùng các thay đổi cục bộ trong ProjectSettings hay vật liệu. |
| Tự động | Unity EditMode 262/262, Python 12/12. Cảnh Duy kiểm tra tiến lùi 40 cm, hai chiều vòng tròn theo nấc 30°, hai mắt, trục, ẩn và gọi bảng bằng nhìn giữ. | Tư thế giả lập, chưa đo sai số thiết bị. |
| Android | Pixel 4 XL Android 13 đã cập nhật Room 0.1.5 → 0.2.0. Main 0.9.5-main-p0 vẫn cài. Room arm64-v8a, 31.558.966 byte, 0 lỗi build, 4 cảnh báo. | Log khởi động có ClassNotFoundException cho AssetPackManager. Ứng dụng vẫn vào DuySandbox và mở được camera. |
| Quét | Camera sau ID 0, CPU 640 × 480, texture 1920 × 1080, cấu hình 30–30 FPS, FIXED, không có tùy chọn 60 FPS trong danh sách trả về. Đã nhận ảnh xem trước 640 × 480. | Tần số cấu hình camera chưa phải số đo nhịp thực. |
| Hiển thị | 3040 × 1440, 60 Hz, Unity yêu cầu 60 FPS. Hai mắt FOV dọc 80°, lens shift bằng 0. | Chưa đo FPS trình chiếu Room hoặc độ trễ. |
| Đối chứng | Đã dựng lại Duy 3DoF từ cùng mã. Cả hai bản Duy nhận LabControlRig có 18 nút gaze. Chỉ APK Room khai báo CAMERA trong ba gói đã kiểm tra. | Chỉ cập nhật Room trên điện thoại. APK Main giữ bản P0. |

Trong lần mở thử, Pixel đang ở màn quét, chưa có sự kiện nhận mặt phẳng hoặc vào Live. Đã đưa ứng dụng về nền và mở lại trong cùng tiến trình. Unity nhận PAUSE và RESUME, không thấy lỗi Java mới trong khoảng quan sát. Chưa xác minh giữ mốc sau khi chuyển nền trong lúc đang xem đồ thị.

Chưa đo độ lệch camera, IPD vật lý, R1–R4, vòng 360° trong phòng, mất mốc, điều khiển Y1 và phiên đeo kính. Chưa kiểm chứng trên máy tình huống từ chối quyền hoặc thiếu dịch vụ AR. Không dùng kết quả tự động để kết luận đạt các ngưỡng nghiệm thu này.

SHA-256 của APK Room đã cài là `18dd9c0cd23963a0cadeef147dd347e1e1e0f51ab93fe6d166bb20625669c720`.

## Thử đi vòng ngay, chưa cần số đo kính

1. Cầm điện thoại ngang Landscape Left ở trước mặt, để hở camera sau. Chọn vùng trống, đủ sáng, có bề mặt nhiều chi tiết. Chỉ di chuyển khi nhìn được lối đi. Đeo kính thì ngồi tại chỗ.
2. Mở **SliceVR Room**. Cho phép dùng camera nếu Android hỏi. Dịch máy sang hai bên hướng về vật có chi tiết, rồi dựng máy ngang và giữ yên. Nếu thấy đường bao mặt phẳng, chờ 2 giây tính từ khi nhận. Nếu chưa thấy đường bao, chỉ vào khi ARCore theo dõi cả camera và anchor liên tục ít nhất 3 giây. Cả hai đường đều cần máy gần ngang, hướng ổn định trong 3° và vị trí trong 4 cm ít nhất 0,6 giây. Ảnh xem trước chỉ dùng khi quét và tìm lại mốc, giới hạn 20 Hz.
3. Hộp đặt trước gốc theo khoảng cách đã chọn, cao hơn 0,08 m. Tiến một bước nhỏ rồi lùi lại. Hộp phải lớn lên rồi nhỏ lại, bảng giữ khoảng cách với mắt. Thử đi ngang trước. Nếu không đủ chỗ, dừng ở đây.
4. Chọn **Ẩn bảng** hoặc giữ Tab 1 giây. Đi theo cung tròn, giữ máy hướng về hộp. Sau 90° hai vạch nằm hai bên, sau 180° vạch xanh gần hơn vạch cam. Đi tiếp tới chỗ ban đầu. Xoay tại chỗ chỉ đổi hướng nhìn. Không yêu cầu người thử đi vòng nếu bị vướng dây USB. Không căn lại giữa lượt.
5. Từ phía sau, ngẩng khoảng 29° và nhìn giữ **Hiện bảng** 1,5 giây. Bảng sẽ đặt lại hướng ngang tại vị trí người xem. Sau đó quay nhìn các nút như bình thường. Thử gán nút, chọn hàm, đổi lát cắt và mở lại bảng. Trục và hộp thuộc mốc phòng. Các nhãn chữ xoay theo hướng đọc.
6. **Căn lại** đặt lại cả gốc vị trí và hướng nhìn khi màn hình tối. Có thể dùng nút trên bảng, nút tay cầm đã gán hoặc chạm đúp trong chế độ Kết hợp. Sau khi căn lại, hộp trở về trước mặt, lượt đo cũ kết thúc.

## Khi mất mốc

- Dừng lại khi xuất hiện màn hướng dẫn. Phiên ARCore dùng một anchor. Khung camera đứng quá 300 ms được xem là mất tín hiệu. Rig dừng cập nhật ngay và tương tác bị khóa. Sau 0,5 giây mất liên tục, trạng thái chuyển từ Hold sang Locate.
- Nhảy từ 25 cm hoặc 35° giữa hai mẫu, ngắt khung trên 300 ms hay chuyển nền đều cần tìm lại mốc. Giữ máy ổn định ít nhất 0,6 giây trong khoảng 3 cm và 3° so với mẫu bắt đầu ổn định. Ứng dụng tự trở lại với cùng mốc, kể cả khi đã di chuyển xa. Nếu mất mốc lần nữa, thời gian ổn định tính lại từ đầu. Chỉ **Căn lại** mới đổi gốc giữa phiên.
- Thả các nút và cần gạt. Rời nút gaze trước khi chọn lại. Nếu thiếu dịch vụ AR hoặc quyền camera, nhìn ngang rồi cúi khoảng 60° trong 2 giây trên màn hướng dẫn để chuyển sang 3DoF. Khi báo lỗi dịch vụ, cũng có thể chạm màn hình. Mở lại ứng dụng để bắt đầu phiên 6DoF mới.

## Dựng riêng

Dùng PowerShell 7 tại gốc repo. Yêu cầu Unity 6000.6.4f1 có Android, API 36, JDK đi kèm và Gradle đã lưu ARCore 1.45.0. Mỗi biến thể sử dụng một bản sao tạm riêng. Script lấy nền từ HEAD và chép các script XR cùng Duy hiện tại. Không dùng lại bản sao khi đổi nền, xóa hoặc đổi tên script.

```powershell
./Tools/DuyAndroid/Build-Duy.ps1 -Room
./Tools/DuyAndroid/Build-Duy.ps1
```

Trong hai bản Duy, chỉ Room có `SLICEVR_ROOM`, `SLICEVR_P0` và plugin camera. APK Room có tên gói `vn.slicevr.duy.room`, mã 14. Bản Duy đối chứng dùng `vn.slicevr.duy.lab`. Cả hai chạy `Assets/Scenes/Sandbox/Duy.unity` với LabControlRig được gắn trong quá trình dựng. Dùng `adb install -r` với đường dẫn APK Room in ở cuối lệnh, kiểm tra đúng thiết bị và chữ ký trước khi cập nhật.

## Hiệu chuẩn sau

Mặc định chưa có hồ sơ nên vị trí theo tâm camera, r = 0. Khi xoay máy quanh đầu, camera có thể dịch theo cung tròn. Chưa thể dùng kết quả này làm sai số của tâm mắt.

Đo điện thoại đúng tư thế lắp trên Shinecon, ghi lại vị trí kẹp, tâm camera thực sự đang dùng, khoảng cách tâm thấu kính và độ bất định. Tạo tệp ngoài Git `profile.json` theo bảng sau. Số đo theo mm, các trường đều bắt buộc.

| Trường | Nội dung |
| --- | --- |
| version | Số nguyên 1 |
| mount | Chuỗi `Shinecon-LandscapeLeft` |
| eyeToCameraMm | Đối tượng gồm x sang phải, y lên trên, z ra trước, từ trung điểm hai mắt tới camera. Giữ dấu của từng thành phần. |
| lensSpacingMm | Khoảng cách hai tâm thấu kính |
| uncertaintyMm | Độ bất định dương |

```powershell
$folder = '/sdcard/Android/data/vn.slicevr.duy.room/files/Room'
adb shell mkdir -p $folder
adb push ./profile.json "$folder/profile.json"
```

Mở lại Room. Xem log xác nhận đã bù tâm mắt. Vị trí mắt bằng vị trí camera trừ vectơ đã xoay theo máy. Đổi gốc trước khi tách hai mắt theo IPD ảo 64 mm của Duy. Khoảng cách thấu kính chỉ lưu để đối chiếu. Tâm chiếu mặc định ở giữa mỗi khung mắt, chưa khử méo. Thêm `--ei slicevrGrid 1` khi khởi chạy để hiện lưới kiểm tra hai mắt trong 12 giây.

## Ghi một lượt khi sẵn sàng

Từ 0.2.5, Room tự ghi mỗi lần khởi động, kể cả khi mở từ biểu tượng. Chỉ dùng khi người thử đồng ý. Mỗi phiên tạo một cặp CSV và TXT theo giờ UTC trong thư mục Room của ứng dụng, không lưu ảnh camera. Nhãn **Đang ghi** xác nhận đã mở được cả hai tệp. Tắt màn hình sẽ lưu nốt các mẫu đang đệm. Khi quay lại cùng tiến trình, sự kiện pause và foreground đánh dấu khoảng tạm dừng trong cùng tệp. Dùng ADB với một thiết bị để lấy kết quả.

```powershell
$activity = 'vn.slicevr.duy.room/com.unity3d.player.UnityPlayerGameActivity'
# Mở Room, thực hiện một lượt, sau đó lấy dữ liệu.
adb pull /sdcard/Android/data/vn.slicevr.duy.room/files/Room Builds/Room
$trace = Get-ChildItem Builds/Room -Filter '*.csv' -Recurse | Sort-Object LastWriteTime -Descending | Select-Object -First 1
python -B Tools/DuyAndroid/analyze_room.py $trace.FullName
# Tùy chọn đo FPS riêng, khởi động lại sau khi đã lưu lượt trên.
adb shell am start -S -n $activity --ei slicevrRoomTrial 0
$output = "Builds/room-fps-$(Get-Date -Format yyyyMMdd-HHmmss).csv"
python -B Tools/DuyAndroid/measure_fps.py $output --room --serial (adb get-serialno)
```

- ADB tùy chọn `--ei slicevrCameraHz 60` yêu cầu camera sau 60 FPS nếu có. Để trống cho cấu hình mặc định. `slicevrHz` và `slicevrFps` điều khiển màn hình và nhịp Unity riêng. Luôn xem cấu hình thực trong tệp txt. Tốc độ suy ra từ khung camera hợp lệ khác nhau có thể bị giới hạn bởi nhịp đọc của Unity.
- Với R1 dùng `max_excursion_cm` và số tương ứng có tiền tố `raw_` trước bù. Với R2 thêm `--axis x --marks 3 5 7 9 11`, thay bằng thời điểm thật theo giây Unity tại 0, 30, 60, 30, 0 cm. R3 dùng `fde_cm` và xác nhận đã trở về đúng hướng. Dùng `--start` và `--end` để chọn riêng từng lượt.
- Kiểm tra đi vòng dùng góc tích lũy từ tọa độ XZ quanh tâm hộp. Cờ `orbit` cần ít nhất 350°, nhìn về hộp từ cả bốn phía, có mẫu hướng về hộp trong vùng phía sau, bán kính tối thiểu 0,5 m, bước góc dưới 45°. Kiểm tra riêng sai số khép vòng. Không ghép hai lượt qua mất mốc hoặc căn lại.
- R4 ghi trạng thái, lý do, độ nhảy, thời gian mất và phục hồi, pin và nhiệt theo phút. Đánh dấu từng tình huống theo thời gian Unity. So số lần bấm thực với dòng input, select và cancel_dwell. Lưu riêng lựa chọn dự định để nhận diện bấm nhầm. Công cụ không tự suy diễn ý định.
- Tệp ghi có chi phí I/O. Đo FPS riêng bằng SurfaceFlinger cả khi tắt ghi. Bài đo đeo kính, mốc thước, nhiệt 10 phút và độ trễ cần thực hiện riêng theo kế hoạch. Dữ liệu thô, APK, hồ sơ đo và video để ngoài Git.
