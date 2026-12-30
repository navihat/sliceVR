# Ý tưởng dự án: SliceVR

> Tổng hợp từ các buổi trao đổi 08–09/12/2026. Mục "Cần hỏi giảng viên" chưa có câu trả lời; khi có, ghi vào [`DECISIONS.md`](../decisions/DECISIONS.md).
> Cập nhật 15/12: chuyển sang hình thức **lab khám phá tự do**; thêm đầu dò điểm, giữ nhiều lát cắt, kéo p liên tục, tiếp tuyến; bỏ điểm tới hạn tự động và nhập hàm tùy ý. Cùng ngày thêm tô màu theo độ cao và bật/tắt stereo.

## Đề tài

- **Đã đăng ký:** "Mô phỏng thiết diện hình học 3D".
- **Phụ đề đề xuất:** "Khảo sát mặt cong z = f(x, y) bằng lát cắt trong thực tại ảo". Nếu không được thêm phụ đề, giữ tên gốc và đưa ý này vào mục "Phạm vi đề tài" của báo cáo.
- **Tên sản phẩm:** SliceVR.

## Quá trình chọn hướng

| Hướng | Nội dung | Lý do không chọn |
| --- | --- | --- |
| A | Thiết diện khối đa diện (Toán 11): đặt M, N, P bằng ánh nhìn, tách khối thành hai nửa | Gần như viết mới toàn bộ, không dùng lại được phần toán của 3d_grapher |
| B | Mặt cắt khối tròn xoay, chuyển 3d_grapher sang VR | Trùng nội dung dự án AR; khớp lỏng với tên đề tài |
| **Đã chọn** | **Mặt cong z = f(x, y) và lát cắt**, theo mẫu ứng dụng VR vẽ mặt cong có hệ trục và bảng thông tin xếp vòng cung | — |

Hướng đã chọn dùng lại được parser và đường cong một biến của 3d_grapher. Thiết diện của mặt cong bởi x = c là hàm một biến z = f(c, y), nên vẽ lại được bằng code cũ.

## Người dùng và điều họ học được

**Người dùng (chờ giảng viên xác nhận):** sinh viên năm 1–2 học giải tích hàm nhiều biến, kể cả các bạn cùng lớp.

1. **Đọc hình dạng mặt cong từ các lát cắt** (kỹ năng cốt lõi).
2. **Hiểu đường đồng mức** là giao của mặt với mặt phẳng z = c; đọc được bản đồ đồng mức.
3. **Phân biệt cực đại, cực tiểu và điểm yên ngựa** qua hai lát cắt vuông góc.
4. **Thấy ảnh hưởng của tham số**, ví dụ z = x² + p·y²: bát → máng → yên ngựa.

Phần VR mang lại so với màn hình: cảm nhận chiều sâu bằng stereo, quan sát bằng quay đầu, đứng trên mặt cong như đứng trên địa hình.

**Hình thức:** lab khám phá tự do, không dẫn từng bước. Người dùng tự đặt giả thuyết ("p bao nhiêu thì thành yên ngựa?"), thao tác, đo và quan sát. App không có câu hỏi hay chấm điểm bên trong; nhiệm vụ gợi mở nằm trên phiếu giấy trong lượt đánh giá (xem mục Đánh giá).

## Một lượt dùng mẫu (z = x² − y²)

1. Người dùng đeo kính, thấy mặt yên ngựa có hệ trục Oxyz và vạch chia.
2. Nhìn giữ nút **"Cắt theo x"**: một tấm phẳng trong suốt vuông góc với Ox xuyên qua mặt cong.
3. Đường giao hiện màu đỏ sáng. Đó là thiết diện.
4. Nhìn giữ thanh trượt **c** để kéo: tấm phẳng trượt dọc Ox, đường đỏ đổi theo.
5. Bảng 2D bên cạnh vẽ lại đường đỏ kèm công thức, ví dụ x = 1 → z = 1 − y².
6. Đổi sang **"Cắt theo y"** thì thấy parabol ngửa lên. Người dùng nhận ra gốc tọa độ là điểm yên ngựa.
7. **"Cắt theo z"** cho đường đồng mức.
8. **"Giữ lát cắt"** để lưu đường hiện tại với màu riêng (tối đa 5 lát), rồi đổi c hoặc đổi trục để so sánh; bảng 2D chồng các lát cùng trục.
9. Nhìn vào một điểm trên mặt hoặc trên đường thiết diện: **đầu dò** hiện (x, y, z), nhìn giữ để ghim (tối đa 3 điểm). Nhìn giữ một điểm trên đường thiết diện thì hiện **tiếp tuyến** và độ dốc m.
10. Với z = x² + p·y², nhìn giữ nút ▶ để **p tăng liên tục**: mặt chuyển từ bát sang máng rồi yên ngựa.
11. Bật **tô màu theo độ cao** để thấy vùng cao thấp (xanh dương = thấp, đỏ = cao); **tắt stereo** để so sánh cảm nhận độ sâu giữa hai chế độ.

```
  [Chọn hàm]   [Tham số p]   [Mô hình 3D]   [Bảng 2D thiết diện]   [Cắt x | y | z]
                              ● con trỏ giữa tầm nhìn, nhìn giữ để chọn
```

## Tính năng theo 3 tầng

### Tầng 1: Lõi toán và công cụ lab (bắt buộc)

1. **Dựng mặt cong z = f(x, y)** từ danh sách hàm mẫu (yên ngựa, paraboloid, sin–cos, mặt nón...); có hệ trục và vạch chia.
2. **Cắt mặt bằng mặt phẳng x = c, y = c, z = c**: hiện đường thiết diện trên mô hình 3D và vẽ lại trên bảng 2D. Lát z = c là đường đồng mức.

3. **Đầu dò điểm (probe):** nhìn vào mặt hoặc đường thiết diện thì hiện (x, y, z); nhìn giữ để ghim, tối đa 3 điểm. Tính giao tia nhìn với mặt bằng cách bước dọc tia rồi chia đôi, không dùng `MeshCollider` vì mesh đổi liên tục khi kéo p.
4. **Giữ nhiều lát cắt:** tối đa 5 lát, mỗi lát một màu (bảng Okabe-Ito, an toàn cho người mù màu), đóng băng cùng giá trị p lúc giữ và ghi p trong nhãn. Bảng 2D chồng các lát cùng trục; khác trục thì chuyển tab, vì x = c, y = c, z = c nằm trên ba hệ trục 2D khác nhau.
5. **Kéo p liên tục:** chế độ "nhìn giữ để chạy" (còn nhìn thì p còn đổi), khác với "nhìn giữ để chọn". Chỉ mặt cong đổi, camera không đổi nên không vi phạm quy tắc 9. Khoảng p cố định, `ZLimit` cố định để mặt không tràn khung.
6. **Tiếp tuyến của đường thiết diện:** độ dốc tại điểm được chọn là đạo hàm riêng (lát x = c cho ∂f/∂y, lát y = c cho ∂f/∂x), tính bằng sai phân trung tâm. Tại điểm không khả vi (đỉnh mặt nón) hiện "không có tiếp tuyến". Không áp dụng cho lát z = c.

7. **Tô màu theo độ cao:** bản đồ nhiệt theo z, thang từ điểm thấp nhất đến cao nhất của mặt đang vẽ: xanh dương = thấp, vàng = giữa, đỏ = cao (dải màu đậm, xanh và đỏ vẫn phân biệt được với người mù màu). Đổi hàm hoặc đổi p thì thang màu đổi theo mặt mới. Chưa có thanh chú giải. Mặc định bật; tắt bằng nút "Tô màu độ cao". Đường thiết diện trên mô hình màu đen để nổi rõ cả khi bật và tắt màu.

Thứ tự ưu tiên: 3 → 4 → 5 → 6 → 7. Nếu trượt tiến độ thì cắt từ cuối lên.

**Chỉ chọn hàm từ danh sách mẫu.** Nhập hàm tùy ý bị bỏ (15/12): bàn phím trong VR bằng nhìn giữ rất chậm, còn nhập ở màn hình 2D trước khi vào VR tốn công cho một tính năng ngoài trọng tâm chấm điểm.

### Tầng 2: Lớp VR (bắt buộc)

| Phần | Chương |
| --- | --- |
| Hiển thị stereo, chỉnh méo thấu kính theo kính Shinecon | Ch.3 |
| **Bật/tắt stereo** để so sánh cảm nhận độ sâu: khi tắt, hai mắt cùng nhìn một ảnh (IPD = 0), vẫn chia đôi màn hình và theo vết đầu; chuyển bằng tối màn hình ngắn. Số liệu đưa vào phiếu đánh giá | Ch.4 |
| Theo vết hướng đầu, thí nghiệm đo độ trôi và độ rung, bộ lọc One-Euro | Ch.6 |
| Tương tác bằng ánh nhìn: con trỏ, nhìn giữ để chọn, thanh trượt | Ch.7 |
| Thiết kế tránh say VR | Ch.5 |
| Đánh giá với người dùng: SUS, SSQ, kiểm tra trước/sau | Ch.9 |

### Tầng 3: Tăng trải nghiệm (chỉ làm khi bản tối thiểu đã chạy ổn trên kính thật)

Theo thứ tự ưu tiên:

1. **Đứng trên mặt cong** (chế độ địa hình): phóng to mặt cong, người dùng nhảy giữa 3–4 điểm đứng đặt sẵn, có chuyển cảnh tối màn hình. Đây là lý do mạnh nhất để làm bằng VR.
2. Âm thanh không gian: cao độ theo z tại điểm đang nhìn, âm báo khi lát cắt qua cực trị.
3. Viên bi lăn theo hướng dốc nhất, dừng ở cực tiểu.

**Thứ tự làm:** tầng 1 và tầng 2 chạy song song từ đầu; hai tầng này đủ để nộp đạt yêu cầu.

### Không làm

- **Điểm tới hạn tự động** (quét lưới, Newton, phân loại cực trị): tốn 2–3 ngày, ngoài khả năng của hai sprint còn lại. Người dùng tự tìm cực trị bằng lát cắt và đầu dò.
- **Nhập hàm tùy ý.**
- **Câu hỏi "đoán trước, kiểm tra sau" trong app:** lab không dẫn từng bước; việc này chuyển thành phiếu nhiệm vụ giấy.
- **Mặt phẳng cắt nghiêng hoặc xoay tự do:** cần điều khiển nhiều bậc tự do chỉ bằng nhìn giữ.

## Phần dùng lại từ 3d_grapher

| Thành phần | Dùng cho | Cần sửa |
| --- | --- | --- |
| `CompiledFunction`, `ExpressionPreprocessor` (NCalc, đã thay bằng phần tính tự viết ngày 30/12) | Tính z = f(x, y) | Khai báo `y` là tham số (`TryCompile(..., "y")`), gọi `SetParameter("y", ...)` cho mỗi hàng lưới; thêm test nhân ngầm `xy` |
| `CurveGeometry` | Đường thiết diện x = c, y = c | Không |
| `DomainValidator` | Bỏ điểm ngoài tập xác định (√, ln, chia 0) | Mở rộng sang hai biến |
| Cách tổ chức `GraphRenderer` | Khung cho `SurfaceRenderer` | Viết mới phần lưới mặt |
| Số đo NCalc trên máy thật (`research-notes.md`) | 200 mẫu ≈ 0,25 ms → lưới 64×64 ≈ 5 ms | Đo lại khi chạy stereo |
| Tracking (Vuforia) | Không dùng | Thay bằng Cardboard |
| Quy trình nhóm, cách viết test EditMode, cách đánh giá SUS và pre/post | Giữ nguyên | — |

Ước tính khoảng 40–50% lõi toán đã có sẵn và đã có test.

## Phần cứng và rủi ro

- Kính **VR Shinecon**: chỉ theo vết hướng đầu (3DoF), có thể không có nút bấm → tương tác bằng nhìn giữ khoảng 1,5 giây. Tay cầm Bluetooth (50–100k) là phương án phụ, Unity nhận như gamepad.
- **Cardboard XR Plugin trên Unity 6000.6 chưa được thử.** Mốc dừng an toàn CN 13/12 (Gate 0): nếu không chạy thì chuyển ngay sang phương án tự dựng stereo (hai camera lệch nhau một khoảng bằng khoảng cách hai mắt, hướng xoay đọc từ `AttitudeSensor` của Input System, bỏ phần chỉnh méo).
- **Trùng lịch dự án AR (hạn 13h30 23/12).** Thực tế nhóm chỉ dồn sức cho VR từ 23/12 đến hết 28/12.

## Đánh giá (Ch.9)

| Mục tiêu | Câu hỏi kiểm tra trước/sau |
| --- | --- |
| Đọc lát cắt | Cho z = f(x, y) và x = c, chọn đường cong đúng trong 4 hình |
| Đường đồng mức | Cho bản đồ đồng mức, chọn mặt 3D tương ứng |
| Điểm yên ngựa | "Tại (0, 0), z = x² − y² có cực trị không? Vì sao?" |
| Trải nghiệm | SUS, SSQ, và câu "VR có giúp hình dung tốt hơn màn hình không?" |

5–10 bạn cùng lớp, mã ẩn danh P01, P02…; không đưa dữ liệu cá nhân vào repo.

Vì app là lab nên người tham gia cần **3–4 phiếu nhiệm vụ gợi mở** trên giấy, ví dụ: "tìm giá trị p để z = x² + p·y² thành yên ngựa", "so sánh hai lát x = 0 và x = 1 của z = x² − y²", "tại (1, 0), đường cắt y = 0 dốc bao nhiêu?". Một phiếu cho người tham gia xem cùng một mặt với stereo bật rồi tắt và chấm độ sâu cảm nhận 1–5 mỗi chế độ (dữ liệu cho Ch.4). Phiếu xếp giữa bài kiểm tra trước và sau. Thời gian một lượt vẫn khoảng 15 phút.

## Cần hỏi giảng viên

1. Người học là ai? Đề xuất: sinh viên năm 1–2 học giải tích nhiều biến.
2. Mặt cong hàm số có được tính là "thiết diện hình học 3D" theo đề tài đã đăng ký không, hay phải là khối đa diện?
3. Dùng lại code từ môn AR có được chấp nhận không, và cần ghi rõ ở đâu?
4. Tên đề tài có được thêm phụ đề không?
5. App theo dạng lab khám phá tự do (kèm phiếu nhiệm vụ giấy, không dẫn từng bước) có đủ không, hay cần phần thiết kế bài học (learning design) đầy đủ như môn AR?

Câu tóm tắt để trình bày: *"Mô phỏng thiết diện của mặt cong z = f(x, y) trong VR. Người dùng tự khám phá như trong phòng thí nghiệm: cắt mặt bằng các mặt phẳng, giữ nhiều lát cắt để so sánh, đo điểm bằng đầu dò, xem tiếp tuyến, kéo tham số p để thấy mặt biến dạng, và (nếu kịp) đứng trên mặt cong để quan sát cực trị và điểm yên ngựa. Chạy trên kính Cardboard."*

## Từ khoá tham khảo

- Tính năng cốt lõi: `CalcPlot3D traces`, `CalcPlot3D level curves`, `GeoGebra 3D surface intersect plane`, `traces of a surface multivariable calculus`, `saddle surface cross sections`, `level curves contour plot 3D surface`
- Ứng dụng VR tương tự: `VR-Mathe-Modul MINT VR Labs`, `Calcflow VR multivariable calculus`, `virtual reality 3D function plotter`
- Tương tác trên Cardboard: `gaze dwell selection VR`, `gaze reticle cardboard`, `Cardboard XR Plugin Unity hello cardboard`, `world space UI VR menu`, `curved UI VR menu`
