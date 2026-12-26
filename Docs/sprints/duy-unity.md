# Duy · Chạy thử GazePointer và VRControls trong Unity

Bản thử cục bộ trên `feat/xr-vr-controls`. Xem [kế hoạch Sprint 02 của Duy](sprint-02-duy.md) và [phiếu đo](../planning/research-notes.md). Các thành phần thử tự gắn lúc Play trong màn hiệu chỉnh và Sandbox Duy. Main chưa nối với các bản thử.

APK cục bộ ngày 18/12 nằm tại `Builds/Android/SliceVR-Duy-Gaze.apk`, dành cho Android ARM64 từ API 26. Gói dùng mã ứng dụng sẵn có `com.UnityTechnologies.com.unity.template.urpblank`. Bản thử đã qua 223 kiểm thử EditMode và ba lượt chạy kiểm tra trong bản sao Unity với đầu vào mô phỏng. Chưa đo trên điện thoại, tay cầm Y1 hoặc kính Shinecon thật.

## Bắt đầu từ màn hiệu chỉnh VR

1. Mở `Assets/_Project/VRControls/Scenes/VR_ControlsSettingsTest.unity` bằng Unity 6000.6.4f1. Đợi biên dịch xong rồi bấm **Play**. Trên điện thoại, giữ máy nằm ngang theo hướng nhìn thẳng khi mở ứng dụng.
2. Màn hình chia đôi cho hai mắt. Dùng đầu để di chuyển tâm ngắm. Trong Game View, giữ chuột phải và kéo thay cho quay đầu. Nhìn giữ 1,5 giây để chọn hoặc dùng Tab và Chọn. Trong Editor, hai phím tương ứng là Tab và Space.
3. Ở **Gán nút**, nhìn giữ **Tab**, thả tay rồi bấm nút muốn gán trong 5 giây. Làm tương tự với **Chọn**. Chọn **Dò hướng lên và phải**, gạt lên, thả về giữa, gạt phải. Trong lúc gán, ứng dụng tạm ngưng phím tắt để tránh kích hoạt nhầm.
4. Ở **Xoay**, thử **Xoay mượt** hoặc **Theo nấc**. Nút xanh là tùy chọn đang bật. Nhìn giữ dấu trừ hoặc cộng để chỉnh tốc độ, thời gian tăng tốc hoặc góc nấc, và vùng chết. Rời nút để dừng. Bấm Chọn chỉ tăng hoặc giảm một bước.
5. Ở **Đo cần**, gạt chậm rồi thả. Quan sát hai ô **D-pad / Hat** và **Stick**. Chấm trắng là vị trí hiện tại, vệt xanh giữ các mức đã đi qua. **Đo lại** xóa vệt thử. Phân tích tín hiệu ở mục 2 bên dưới.
6. **Về 2D** luôn nằm phía dưới bên phải. Nhìn giữ nút đó hoặc chạm màn hình điện thoại một lần, kể cả khi không có cảm biến. Từ giao diện cảm ứng, bấm **MỞ HIỆU CHỈNH VR** ở góc trên phải để quay lại. Trong Editor có thể nhấn **F2** để chuyển qua lại. Các thay đổi đang chỉnh được giữ trong cả hai giao diện.
7. Chọn **LƯU & VÀO VR** trong một trong hai giao diện để lưu cấu hình và mở **Duy**. Khi chỉ muốn đổi cách hiển thị, dùng nút chuyển VR/2D. **Đóng (Không lưu)** ở 2D bỏ các thay đổi chưa lưu.

## 1. Thử nhanh trên máy tính

1. Mở dự án bằng Unity **6000.6.4f1**. Nếu Unity đang mở, dùng **Assets → Refresh**, đợi biên dịch xong và kiểm tra Console. Unity tự sinh file .meta cho các script mới.
2. Chọn **Tools → VR Controls → Open Sandbox Duy**. Trong Hierarchy cần có `Rig` chứa `LeftEye`, `RightEye` và `Graph` riêng ở cấp gốc.
3. Bấm **Play**, nhấp vào Game để nhận phím. Sau khi Play, chọn Rig để xem **Gaze Pointer**, **Gaze Cursor**, **Stereo Control**, **Tracking Recorder**. Bảng **Graph Gaze Panel** xuất hiện phía trên đồ thị. Không cần tự tạo lại bảng, EventSystem hoặc gắn con trỏ lên từng mắt.
4. Giữ chuột phải, kéo để ngẩng lên tới bảng rồi thả chuột. Chấm giữa hai mắt là tâm nhìn. Trỏ vào nút để thấy vòng chạy dần trong 1,5 giây.
5. Thử các thao tác dưới đây. Để thử từ màn hiệu chỉnh, dừng Play rồi mở `Assets/_Project/VRControls/Scenes/VR_ControlsSettingsTest.unity` và bấm Play. Chọn **Xoay mượt (Smooth)** và **LƯU & VÀO VR**.

| Thử | Kết quả cần thấy |
| --- | --- |
| Giữ trên **Gốc** | Sau 1,5 giây, đồ thị về hướng ban đầu đúng một lần. Nhìn ra ngoài rồi quay lại mới kích hoạt tiếp. |
| Giữ trên mũi tên ở Smooth | Chờ đủ 1,5 giây rồi xoay liên tục, tối đa 45°/s. Rời nút thì dừng. Nhìn sang nút khác giữa chừng sẽ đếm lại. |
| Giữ trên mũi tên ở Snap Turn | Xoay đúng một nấc theo góc đã cài. |
| W A S D hoặc joystick | Chỉ đồ thị xoay. Tín hiệu cần ngắt bộ đếm. Nhả cần rồi nhìn vào nút để dùng lại nhìn giữ. |
| Tab rồi Space | Vạch vàng báo nút được chọn. Tab chỉ chuyển mục. Space kích hoạt ngay, mũi tên ở Smooth đi một bước 15°. Giữ đầu yên không gây bấm lần hai. |
| Nhìn vào một nút khác sau Tab | Quyền điều khiển trở lại ánh nhìn. |
| **Stereo bật** | Hình tối khoảng 0,3 giây. Hai khung hình vẫn còn, khoảng cách hai camera về 0. Nhìn ra ngoài rồi chọn lại để khôi phục. |
| **Lọc tắt** | Bật lọc One Euro cho hướng con trỏ. Camera vẫn dùng hướng đầu gốc. |

Thứ tự Tab đi qua **Trái → Lên → Gốc → Xuống → Phải → Bài đo → Ghi CSV → Stereo → Lọc** rồi lặp lại. Khi nhấn nhanh liên tiếp, đợi khoảng 0,35 giây giữa hai lần để bộ lọc xung Y1 phân biệt hai lần bấm.

## 2. Build và thử trên Android

1. Mở **File → Build Profiles**. Chọn hồ sơ Android, nhấn **Switch Profile** nếu chưa kích hoạt. Kiểm tra **Scene List** của hồ sơ đang dùng, kể cả khi có **Override Global Scene List**.
2. Xác nhận chỉ hai cảnh được bật theo thứ tự dưới đây. Cấu hình chung trong dự án đã có đúng thứ tự. Trong Inspector của **VR Controls Settings UI** ở màn hiệu chỉnh, **Next Scene Name** là `Duy`.
   - **0** — `Assets/_Project/VRControls/Scenes/VR_ControlsSettingsTest.unity`
   - **1** — `Assets/Scenes/Sandbox/Duy.unity`
3. Tắt **Build App Bundle**, chọn **Build** để tạo APK trong `Builds/Android` hoặc **Build And Run** khi điện thoại đã kết nối USB và cho phép gỡ lỗi. Kiểm tra ứng dụng cũ trùng mã gói trước khi cài đè. Sao lưu dữ liệu cần giữ trước khi thay bản cũ.
4. Trên VR PARK Y1, gạt sang Android, giữ **@ + C**, ghép Bluetooth. Mở ứng dụng theo chiều ngang. Có thể chỉnh ngay trong kính như phần đầu. Để thử bản cảm ứng theo các bước tiếp theo, chọn **Về 2D**. Nếu chỉ thử ánh nhìn, có thể bỏ qua ghép tay cầm và dùng **LƯU & VÀO VR**.
5. Ở **Gán nút**, chạm dòng **Nút Tab**, thả các phím rồi bấm nút muốn dùng. Lặp lại với **Nút Chọn** bằng nút khác. Kiểm tra hai dòng trong phần kiểm tra trực tiếp. Mặc định Android dùng `buttonNorth` và `buttonSouth`, ưu tiên kết quả máy nhận được khi gán.
6. Chọn **Dò nhanh hướng lên & phải**, làm theo hai bước. Bấm **Đo hành trình**, đẩy cần chậm theo một trục, dừng ở 1/4, 1/2, 3/4 rồi thả. Chấm trắng là vị trí hiện tại, vệt xanh là các mức đã đi qua. Xem cả hai ô **D-pad / Hat** và **Stick**.
7. Nếu chỉ thấy tâm và biên dù đẩy chậm, đường tín hiệu đang thử chỉ cho biết hướng. Smooth có thể làm tốc độ tăng dần theo thời gian. Nó không khôi phục được độ nghiêng trung gian mà thiết bị chưa gửi. Nếu có mức giữa, thử so tốc độ khi giữ nửa cần và hết cần.
8. Bấm **Về kiểm tra nút**, chọn **Xoay mượt (Smooth)** và **LƯU & VÀO VR**. Giữ điện thoại ngang, mặt hướng thẳng lúc vào cảnh để căn hướng. Lắp vào kính, nhìn lên bảng, lặp lại mục 1 bằng đầu, joystick và hai nút đã gán. Ngắt tay cầm và thử lại nhìn giữ.

Unity cảnh báo **Active Input Handling** đang để **Both** khi build Android. Bản thử giữ cấu hình sẵn có. Kiểm tra trực tiếp cảm ứng, theo vết đầu và tay cầm trên máy đích trước khi dùng cho buổi demo.

## 3. Đo và lấy dữ liệu

1. Nút đầu hàng trên hiển thị bài **hiện tại**. Mặc định là **Trôi 120 s**. Nhìn giữ nút đó để đổi sang **Rung 30 s** hoặc ngược lại.
2. Nhìn giữ **Ghi CSV**, đưa mắt về mốc cố định trong 5 giây đếm ngược rồi giữ theo [quy trình đo](../planning/research-notes.md). Khi đủ thời gian, ứng dụng tự lưu. Nếu cần dừng sớm, rời nút rồi nhìn lại **Dừng**. Hủy lúc đếm ngược sẽ không có tệp.
3. Đợi thông báo lưu, xem tần số thực và độ trôi hoặc RMS. **Thiếu cảm biến** thường gặp khi chạy trong Editor. Lượt đo đó chỉ dùng thử thao tác.
4. Editor ghi vào `Builds/DuyTracking` ở gốc dự án. Android ghi vào `Application.persistentDataPath/DuyTracking` của ứng dụng. Mỗi lượt có một tệp dữ liệu gốc và một tệp `.summary.csv`. Tên tệp dùng giờ UTC.
5. Nếu dùng USB, mở PowerShell tại thư mục gốc dự án, kết nối đúng điện thoại và cho phép gỡ lỗi. Có thể lấy cả thư mục bằng adb của Unity. Nếu đổi Package Name, thay mã gói trong lệnh cho khớp.

```powershell
$adb = 'C:\Program Files\Unity\Hub\Editor\6000.6.4f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe'
& $adb devices
New-Item -ItemType Directory -Force -Path '.\Builds\Measurements' | Out-Null
& $adb pull '/sdcard/Android/data/com.UnityTechnologies.com.unity.template.urpblank/files/DuyTracking' '.\Builds\Measurements'
```

6. Điền kết quả thật vào phiếu đo. Nếu đã đo kính, trước khi Play có thể thêm **Stereo Control** lên Rig trong Duy, kéo hai camera vào **Left Eye** và **Right Eye**, bật **Use Measured Profile** rồi nhập **Lens Spacing Mm** và **Vertical Fov**. Trong bản thử, thông số khoảng cách điều khiển độ tách hai camera ảo. Xác nhận lại sự phù hợp với người đeo. Chưa có hiệu chỉnh méo theo thấu kính.
7. Nếu cần thử dung sai, thêm **Gaze Pointer** lên Rig trước khi Play, điền **Tolerance Degrees** theo kết quả bài Rung. Mặc định 0°. Dung sai chỉ giữ nút đang nhìn khi tia vừa ra ngoài. Nếu tia trúng nút khác thì chuyển ngay. Để các thông số này có hiệu lực trên điện thoại, lưu riêng scene Duy trong Editor rồi build lại.

## 4. Thử một nút riêng dùng chung GazePointer

Các bước này tùy chọn. Bản Duy đã có sẵn chín nút. Thử ở Duy và chờ nhóm chốt Core trước khi nối Main.

1. Dừng Play, chọn **Rig → Add Component → Gaze Pointer** nếu chưa có. Đặt **Dwell Seconds** bằng 1,5 và **Max Distance** bằng 4. Trong Duy, **Gaze Cursor** được tự thêm khi Play. Nếu thử ở sandbox trống, gắn cả hai cùng trên đối tượng tâm hai mắt có theo vết đầu.
2. Tạo **GameObject → UI → Canvas**, đặt **Render Mode** là **World Space**. Ví dụ khi Rig hướng +Z, đặt Canvas lệch so với vị trí Rig `(0.8, 0.5, 1.8)` mét, xoay `(0,0,0)`, scale đều `0.001`. Tạo một Button con ở tâm, kích thước khoảng 260 × 150. Để bảng đứng yên trong thế giới.
3. Chọn Button, thêm **Gaze Target**. Khóa Inspector thứ nhất hoặc mở thêm một Inspector để kéo đúng **component Gaze Pointer** từ Rig vào ô **Pointer**. Đặt **Tab Order** bằng 9 hoặc lớn hơn để nối sau chín nút có sẵn. Một vật 3D có Collider cũng dùng được.
4. Để thử **Select**, chọn **Mode → Select**. Tạo một khối nhỏ làm dấu, kéo khối vào **Button → On Click()**, chọn **GameObject → SetActive(bool)** và bỏ chọn ô bool. Play rồi nhìn giữ nút để ẩn khối. Với đối tượng không có Button, dùng **On Select**. Tránh nối cùng hành động ở cả hai nơi vì cả hai được gọi.
5. Để thử **Run**, xem ngay các mũi tên ở Smooth. Nếu tự nối, chọn **Mode → Run** và gắn **On Run (Single)** vào hàm nhận một `float` động. Giá trị là số giây của phần frame sau ngưỡng. Nhân với tốc độ để thay đổi tham số liên tục. **On Progress** nhận giá trị 0–1. Dùng **On Select** để xử lý một bước khi người dùng bấm Chọn. **On Tab** nhận trạng thái để tô sáng nút riêng.
6. Kiểm tra rời giữa chừng, đổi nút, vô hiệu hóa nút, bấm Chọn khi vòng gần đầy và ngắt kết nối tay cầm. Trong sandbox khác, nếu cần Tab và Chọn, dùng một **VR Controls Router** trong scene hoặc router có sẵn từ màn hiệu chỉnh.

## 5. Khi nhóm chốt giao diện chung

- Đối chiếu `XR/Duy/Contracts` với Core của Thái, thống nhất thời gian của sự kiện Run và thứ tự Tab với Hùng. Đổi các tham chiếu thử sang Core trong lần tích hợp chính thức. Giữ chiều phụ thuộc từ UI và XR về Core.
- Kiểm tra một nút chọn và một nút chạy trên bảng của Hùng. Thử chữ, khoảng cách, kích thước vùng chọn trên kính thật. Xác nhận tia nhìn trúng cả hai mắt và điều khiển không cần tay cầm.
- Khi được phép tích hợp Main, dùng Unity Editor gắn thành phần vào Rig và các nút chính thức. Không sao chép bảng đo thử của Duy vào Main. Thử chuỗi chọn hàm → đổi trục cắt → đổi c → xem thiết diện 3D và 2D → khởi động lại. Chỉ chốt S2-16 sau khi chạy APK đó trên kính.
