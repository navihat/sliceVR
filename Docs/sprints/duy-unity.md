# Duy · Chạy thử GazePointer và VRControls trong Unity

Xem [ba chế độ điều khiển, ẩn bảng và bản thử ARCore riêng](duy-gallery.md).

Trên nhánh `feat/xr-vr-controls`, mở `Assets/Scenes/Sandbox/Duy.unity` rồi bấm **Play** để thử bảng Hùng, đồ thị và hiệu chỉnh. Các thành phần thử tự gắn khi chạy. Main chưa nối với các bản thử. Xem [kế hoạch Sprint 02 của Duy](sprint-02-duy.md), [phiếu đo](../planning/research-notes.md) và [phạm vi tích hợp đồ thị](duy-graphbox.md).

Để thử trên Android, dùng [script build Duy](duy-gallery.md#build-riêng-trên-máy-windows). Gallery và Room có mã gói riêng. APK cũ ngày 18/12 dùng mã gói Unity mẫu có thể trùng ứng dụng khác. Không dùng bản đó để cài đè.

## Bắt đầu từ màn hiệu chỉnh VR

1. Mở `Assets/_Project/VRControls/Scenes/VR_ControlsSettingsTest.unity` bằng Unity 6000.6.4f1. Đợi biên dịch xong rồi bấm **Play**. Trên điện thoại, giữ máy nằm ngang theo hướng nhìn thẳng khi mở ứng dụng.
2. Màn hình chia đôi cho hai mắt. Dùng đầu để di chuyển tâm ngắm. Trong Game View, giữ chuột phải và kéo thay cho quay đầu. Nhìn giữ 1,5 giây để chọn hoặc dùng Tab và Chọn. Trong Editor, hai phím tương ứng là Tab và Space.
3. Ở **Gán nút**, nhìn giữ **Tab**, thả tay rồi bấm nút muốn gán trong 5 giây. Làm tương tự với **Chọn**. Chọn **Dò hướng lên và phải**, gạt lên, thả về giữa, gạt phải. Trong lúc gán, ứng dụng tạm ngưng phím tắt để tránh kích hoạt nhầm.
4. Ở **Xoay**, thử **Xoay mượt** hoặc **Theo nấc**. Nút xanh là tùy chọn đang bật. Nhìn giữ dấu trừ hoặc cộng để chỉnh tốc độ, thời gian tăng tốc hoặc góc nấc, và vùng chết. Rời nút để dừng. Bấm Chọn chỉ tăng hoặc giảm một bước.
5. Ở **Đo cần**, gạt chậm rồi thả. Quan sát hai ô **D-pad / Hat** và **Stick**. Chấm trắng là vị trí hiện tại, vệt xanh giữ các mức đã đi qua. **Đo lại** xóa vệt thử. Phân tích tín hiệu ở mục 2 bên dưới.
6. **Về 2D** luôn nằm phía dưới bên phải. Nhìn giữ nút đó hoặc chạm màn hình điện thoại một lần, kể cả khi không có cảm biến. Từ giao diện cảm ứng, bấm **MỞ HIỆU CHỈNH VR** ở góc trên phải để quay lại. Trong Editor có thể nhấn **F2** để chuyển qua lại. Các thay đổi đang chỉnh được giữ trong cả hai giao diện.
7. Chọn **LƯU & VÀO VR** trong một trong hai giao diện để lưu cấu hình và mở **Duy**. Khi chỉ muốn đổi cách hiển thị, dùng nút chuyển VR/2D. **Đóng (Không lưu)** ở 2D bỏ các thay đổi chưa lưu.

## Căn IMU khi nhìn lệch trong Duy

1. Cầm máy ngang trước mắt và nhìn thẳng, giữ yên khoảng 0,5 giây khi mở Duy. App chờ tới khi máy rời mặt bàn và hướng đủ ổn định. Mốc chỉ dùng trong phiên hiện tại.
2. Nếu tâm bị lệch, nhìn thẳng rồi bấm một lần nút đã gán cho **Căn IMU**. Cũng có thể **chạm nhanh hai lần** trong 0,4 giây ở màn đồ thị.
3. Khi đeo kính, nhìn giữ **Căn IMU** hoặc **Đặt lại hướng nhìn**. Nếu quay xa đến mức mất bảng, một nút **Nhìn giữ để căn IMU** xuất hiện ngay dưới tâm. Trong 2 giây đếm ngược, quay đầu về tư thế tự nhiên và giữ yên. Ứng dụng lấy mốc khi cả hai mắt cùng tối.
4. Kiểm tra bằng cách quay nhẹ trái, phải rồi trở về giữa. Đồ thị phải ở trước mặt, các góc xoay hộp và lát cắt không đổi. Tạm khóa căn IMU trong khi đo, lưu CSV hoặc chỉnh tay cầm. Bản Main vẫn căn riêng hướng ngang.

## Mở lại bảng hiệu chỉnh từ Duy

1. Nhìn giữ **Hiệu chỉnh** 1,5 giây ở bên phải **Căn IMU** trên bảng của Duy. Khi có bảng Hùng, nhìn xuống dưới thanh điều khiển. Khi chỉ có công cụ Duy, nhìn lên trên đồ thị. Trong lúc đếm ngược, ghi hoặc lưu CSV, nút này tạm khóa.
2. Nhìn thẳng về phía trước. Trong **Gán nút**, nhìn giữ dòng **Căn IMU** 1,5 giây, thả các nút rồi bấm nút muốn gán trong 5 giây. Kiểm tra tên nút và bộ đếm bên phải. Khi bảng đang mở, bấm thử chỉ tăng bộ đếm. Nếu nút đã dùng cho Tab hoặc Chọn, ứng dụng hoán đổi hai nút khi có thể. Nếu Căn IMU đang trống, hãy chọn nút còn trống trước.
3. Nhìn giữ **LƯU & VÀO VR** để áp dụng cấu hình ngay. Duy giữ nguyên hàm, lát cắt và tư thế hộp. Ở 2D, chọn **LƯU CÀI ĐẶT** hoặc **Đóng (Không lưu)** để quay lại. Mở lại **Hiệu chỉnh** để kiểm tra nút đã lưu.

## 1. Thử nhanh trên máy tính

1. Mở dự án bằng Unity **6000.6.4f1**. Nếu Unity đang mở, dùng **Assets → Refresh**, đợi biên dịch xong và kiểm tra Console. Unity tự sinh file .meta cho các script mới.
2. Chọn **Tools → VR Controls → Open Sandbox Duy**. Trong Hierarchy cần có `Rig` chứa `LeftEye`, `RightEye` và `Graph` riêng ở cấp gốc.
3. Bấm **Play**, nhấp vào Game để nhận phím. Sau khi Play, chọn Rig để xem **Gaze Pointer**, **Gaze Cursor**, **Stereo Control**, **Tracking Recorder**. Khi có bảng Hùng, **Graph Gaze Panel** nằm dưới thanh điều khiển. Trong chế độ Tools Only, bảng nằm phía trên đồ thị. Không cần tự tạo lại bảng, EventSystem hoặc gắn con trỏ lên từng mắt.
4. Giữ chuột phải, kéo để nhìn tới bảng rồi thả chuột. Chấm giữa hai mắt là tâm nhìn. Trỏ vào nút để thấy vòng chạy dần trong 1,5 giây.
5. Thử các thao tác dưới đây. Để thử từ màn hiệu chỉnh, dừng Play rồi mở `Assets/_Project/VRControls/Scenes/VR_ControlsSettingsTest.unity` và bấm Play. Chọn **Xoay mượt (Smooth)** và **LƯU & VÀO VR**.

| Thử | Kết quả cần thấy |
| --- | --- |
| Giữ trên **Gốc** | Sau 1,5 giây, đồ thị về hướng ban đầu đúng một lần. Nhìn ra ngoài rồi quay lại mới kích hoạt tiếp. |
| Giữ trên mũi tên ở Smooth | Chờ đủ 1,5 giây rồi xoay liên tục, tối đa 45°/s. Rời nút thì dừng. Nhìn sang nút khác giữa chừng sẽ đếm lại. |
| Giữ trên mũi tên ở Snap Turn | Xoay một nấc 45° của GraphBoxManipulator. |
| W A S D hoặc joystick | Ở bản lab, A/D đổi c, W/S xoay 45°. Ở Box Mode, cần gạt điều khiển hộp. Đẩy cần hủy đếm nhìn giữ. Nhả cần rồi nhìn vào nút để dùng lại nhìn giữ. |
| Tab rồi Space | Vạch vàng báo nút được chọn. Tab chỉ chuyển mục. Space kích hoạt ngay, bấm mũi tên xoay một bước 45°. Giữ đầu yên không gây bấm lần hai. |
| Nhìn vào một nút khác sau Tab | Quyền điều khiển trở lại ánh nhìn. |
| **Căn IMU** | Nhìn giữ 1,5 giây, sau đó nhìn thẳng trong 2 giây đếm ngược. Hình tối khoảng 0,3 giây. Tab rồi Chọn căn ngay tại tư thế hiện tại. |
| **Stereo bật** | Hình tối khoảng 0,3 giây. Hai khung hình vẫn còn, khoảng cách hai camera về 0. Nhìn ra ngoài rồi chọn lại để khôi phục. |
| **Lọc tắt** | Bật lọc One Euro cho hướng con trỏ. Camera vẫn dùng hướng đầu gốc. |

Khi nhìn về đồ thị, Tab đi qua **Trái → Lên → Gốc → Xuống → Phải → Bài đo → Ghi CSV → Stereo → Lọc → Căn IMU → Thu nhỏ → Phóng to → Hiệu chỉnh** rồi đến các nút đang bật của bảng Hùng nếu có. Khi nhấn nhanh liên tiếp, đợi khoảng 0,35 giây giữa hai lần để bộ lọc xung Y1 phân biệt hai lần bấm.

## 2. Build và thử trên Android

**Bản một scene dùng để review.** Từ thư mục gốc chạy `./Tools/DuyAndroid/Build-Duy.ps1` cho Gallery hoặc thêm `-Room` để thử ARCore. Script gắn bảng Hùng vào bản sao trong bộ nhớ. Vào **Hiệu chỉnh** ngay trong Duy để thử các bước 4–8 bên dưới.

**Bản hai scene tùy chọn.** Chỉ dùng quy trình thủ công sau nếu cần thử chuyển từ màn hiệu chỉnh riêng vào Duy.

1. Mở **File → Build Profiles**. Chọn hồ sơ Android, nhấn **Switch Profile** nếu chưa kích hoạt. Kiểm tra **Scene List** của hồ sơ đang dùng, kể cả khi có **Override Global Scene List**.
2. Xác nhận chỉ hai cảnh được bật theo thứ tự dưới đây. Kiểm tra lại ở mỗi máy vì cấu hình thử này chưa được commit. Để có bảng Hùng trên APK, gắn DuySandbox lên Rig trong scene Duy rồi kéo prefab LabControlRig vào Lab Prefab trước khi build. Trong Inspector của **VR Controls Settings UI** ở màn hiệu chỉnh, **Next Scene Name** là `Duy`.
   - **0** — `Assets/_Project/VRControls/Scenes/VR_ControlsSettingsTest.unity`
   - **1** — `Assets/Scenes/Sandbox/Duy.unity`
3. Tắt **Build App Bundle**, chọn **Build** để tạo APK trong `Builds/Android` hoặc **Build And Run** khi điện thoại đã kết nối USB và cho phép gỡ lỗi. Kiểm tra ứng dụng cũ trùng mã gói trước khi cài đè. Sao lưu dữ liệu cần giữ trước khi thay bản cũ.
4. Trên VR PARK Y1, gạt sang Android, giữ **@ + C**, ghép Bluetooth. Mở ứng dụng theo chiều ngang. Có thể chỉnh ngay trong kính như phần đầu. Để thử bản cảm ứng theo các bước tiếp theo, chọn **Về 2D**. Nếu chỉ thử ánh nhìn, có thể bỏ qua ghép tay cầm và dùng **LƯU & VÀO VR**.
5. Ở **Gán nút**, chạm dòng **Tab**, thả các phím rồi bấm nút muốn dùng. Lặp lại với **Chọn** và **Căn IMU** bằng các nút khác nhau. Kiểm tra ba bộ đếm trong phần kiểm tra trực tiếp. Mặc định Android dùng `buttonNorth`, `buttonSouth` và `buttonEast`. Hồ sơ cũ giữ Tab và Chọn, kể cả khi một trong hai đã dùng `buttonEast`.
6. Chọn **Dò nhanh hướng lên & phải**, làm theo hai bước. Bấm **Đo hành trình**, đẩy cần chậm theo một trục, dừng ở 1/4, 1/2, 3/4 rồi thả. Chấm trắng là vị trí hiện tại, vệt xanh là các mức đã đi qua. Xem cả hai ô **D-pad / Hat** và **Stick**.
7. Nếu chỉ thấy tâm và biên dù đẩy chậm, đường tín hiệu đang thử chỉ cho biết hướng. Smooth có thể làm tốc độ tăng dần theo thời gian. Nó không khôi phục được độ nghiêng trung gian mà thiết bị chưa gửi. Nếu có mức giữa, thử so tốc độ khi giữ nửa cần và hết cần.
8. Bấm **Về kiểm tra nút**, chọn **Xoay mượt (Smooth)** và **LƯU & VÀO VR**. Giữ điện thoại ngang, mặt hướng thẳng lúc vào cảnh để căn hướng. Lắp vào kính, nhìn lên bảng, lặp lại mục 1 bằng đầu, joystick và hai nút đã gán. Ngắt tay cầm và thử lại nhìn giữ.

Cấu hình trong Git dùng **Input System Package (New)**. Chế độ **Both** trên máy thử của Duy phục vụ đối chiếu với đầu vào cũ của Input Probe. Người review không cần đổi Project Settings để thử điều khiển bằng ánh nhìn và tay cầm qua Input System.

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

Các bước này tùy chọn. Bản Duy đã có sẵn 12 nút. Thử ở Duy trước khi nối Main.

1. Dừng Play, chọn **Rig → Add Component → Gaze Pointer** nếu chưa có. Đặt **Dwell Seconds** bằng 1,5 và **Max Distance** bằng 4. Trong Duy, **Gaze Cursor** được tự thêm khi Play. Nếu thử ở sandbox trống, gắn cả hai cùng trên đối tượng tâm hai mắt có theo vết đầu.
2. Tạo **GameObject → UI → Canvas**, đặt **Render Mode** là **World Space**. Ví dụ khi Rig hướng +Z, đặt Canvas lệch so với vị trí Rig `(0.8, 0.5, 1.8)` mét, xoay `(0,0,0)`, scale đều `0.001`. Tạo một Button con ở tâm, kích thước khoảng 260 × 150. Để bảng đứng yên trong thế giới.
3. Chọn Button, thêm **Gaze Target**. Khóa Inspector thứ nhất hoặc mở thêm một Inspector để kéo đúng **component Gaze Pointer** từ Rig vào ô **Pointer**. Đặt **Tab Order** bằng 100 hoặc lớn hơn để nối sau cả hai cụm nút. Một vật 3D có Collider cũng dùng được.
4. Để thử **Select**, chọn **Mode → Select**. Tạo một khối nhỏ làm dấu, kéo khối vào **Button → On Click()**, chọn **GameObject → SetActive(bool)** và bỏ chọn ô bool. Play rồi nhìn giữ nút để ẩn khối. Với đối tượng không có Button, dùng **On Select**. Tránh nối cùng hành động ở cả hai nơi vì cả hai được gọi.
5. Để thử **Run**, xem ngay các mũi tên ở Smooth. Nếu tự nối, chọn **Mode → Run** và gắn **On Run (Single)** vào hàm nhận một `float` động. Giá trị là số giây của phần frame sau ngưỡng. Nhân với tốc độ để thay đổi tham số liên tục. **On Progress** nhận giá trị 0–1. Dùng **On Select** để xử lý một bước khi người dùng bấm Chọn. **On Tab** nhận trạng thái để tô sáng nút riêng.
6. Kiểm tra rời giữa chừng, đổi nút, vô hiệu hóa nút, bấm Chọn khi vòng gần đầy và ngắt kết nối tay cầm. Trong sandbox khác, nếu cần Tab và Chọn, dùng một **VR Controls Router** trong scene hoặc router có sẵn từ màn hiệu chỉnh.

## 5. Nối bảng của Hùng với XR trong Main

APK 18/12 chưa có nút **Căn hướng**. Dùng Play hoặc build lại để thử mã hiện tại.

1. Mở `Assets/Scenes/Main.unity`. Thêm **Gaze Pointer** và **Gaze Cursor** trên **Rig** đã có **Stereo Head Tracker**. Giữ nhãn MainCamera ở LeftEye. Không thêm Sandbox Gaze Tester lên camera VR.
2. Kéo `Assets/_Project/UI/Prefabs/LabControlRig.prefab` vào scene, đặt gốc prefab trùng vị trí Rig và hướng ban đầu về +Z cùng phía với Graph. Giữ bảng độc lập với Rig. Kiểm tra mô hình không che nút.
3. Trên Control Panel Controller, kiểm tra View Follower và Recenter Button đã được gán. Các nút Gaze Button có BoxCollider tự đăng ký với Gaze Pointer. Tránh gắn thêm Gaze Target lên cùng nút. Tắt Follow Enabled nếu muốn bảng cố định.
4. Tắt tay cầm. Xoay đầu, nhìn giữ nút đặt lại 1,5 giây. Khi hình tối, Rig căn lại yaw về +Z và bảng trở về tư thế ban đầu. Kiểm tra góc cúi/ngẩng, độ nghiêng đầu, vị trí đứng, góc xoay mô hình và giá trị c được giữ nguyên. Rời nút rồi nhìn lại mới kích hoạt lần nữa.
5. Nếu khởi chạy Main trực tiếp và cần phím tắt, thêm VR Controls Router vào một đối tượng gốc riêng. Tab chuyển mục, Select kích hoạt. Sandbox Duy vẫn có hiệu chỉnh, gán nút và xoay bằng cần gạt. Trong Main, nối VRParkShortcutBridge theo [hướng dẫn GraphBox](duy-graphbox.md).
6. Chọn Main làm scene khởi động trong Build Profiles cho bản tích hợp. Thử APK trên kính, kiểm tra cả hai mắt cùng tối và mỗi lần nhìn chỉ kích hoạt một lần. Danh sách scene ở mục 2 dành cho APK thử riêng.

### Interface để tích hợp

| Thành phần | Cách dùng |
| --- | --- |
| `SliceVR.Core.IGazePointer` | XR cung cấp tia nhìn, mục tiêu, tiến độ và sự kiện chọn. UI đăng ký và hủy đăng ký mục tiêu theo vòng đời của nút. |
| `SliceVR.Core.IGazeTarget` | GazeButton và GazeTarget dùng chung GazeSession. Select kích hoạt một lần. Run trả số giây sau khi đủ ngưỡng và dừng khi rời. |
| `SliceVR.Core.IViewRecenter` | StereoHeadTracker nhận `TryRecenter(onCentered)`. Callback chạy lúc hình tối để UI ResetToInitialPose. Lệnh trả false khi chưa sẵn sàng. Đường XR không gọi thêm RecenterView của backend. |
| `SliceVR.Core.IStereoControl` | StereoControl đổi IPD. Dùng chung ViewFade với Recenter để tránh hai chuyển đổi chồng nhau. |
| `VRControls.IVRControlsSource` | GazePointer.BindInput nhận nguồn input tùy chọn. Mặc định dùng router đang có. Khi không có router, vẫn nhìn giữ được. |

Khi ghép với S3-06 của Thái, giữ một assembly Core chung. MockLabBackend có thể hiển thị dữ liệu mẫu. Chọn hàm, đổi c, xoay mô hình và stereo trên bảng chung còn cần backend thật. Chỉ chốt Gate 2 sau khi thử với đồ thị thật trên kính.
