# HƯỚNG DẪN KHỞI CHẠY VÀ KỊCH BẢN THUYẾT TRÌNH DEMO HỆ THỐNG
**Dự án:** Hệ thống Quản lý và Điều phối Khám bệnh Thông minh (`DACN_HTQL`)  
**Tài liệu dành cho:** Người thuyết trình, Báo cáo viên Hội đồng chấm thi, Tester

---

## 1. Yêu cầu Môi trường & Kiểm tra Trước Giờ Demo

Trước khi bắt đầu buổi thuyết trình, hãy kiểm tra nhanh danh sách sau:
- **Hệ điều hành:** Windows 10/11 (khuyến nghị chạy trên Terminal / PowerShell).
- **Cơ sở dữ liệu:** SQL Server (LocalDB `(localdb)\mssqllocaldb` hoặc SQL Server Express đang bật service, DB `DACN_HTQL`).
- **Nền tảng:** .NET 11.0 SDK (kiểm tra bằng lệnh `dotnet --version`).
- **Trình duyệt web:** Google Chrome hoặc Microsoft Edge (khuyên dùng chế độ Khách / Tab ẩn danh để tránh cache).
- **Âm thanh (Phát giọng nói):** Loa laptop hoặc Loa Bluetooth kết nối sẵn để trình diễn chức năng Bác sĩ gọi số tự động (Text-to-Speech).

---

## 2. Cách Khởi Chạy Hệ Thống (02 Chế Độ)

> [!TIP]
> **Bước khuyến nghị bắt buộc trước giờ G:** Chạy lệnh làm mới dữ liệu để đưa hệ thống về trạng thái chuẩn sạch nhất:
> ```powershell
> dotnet run --project DACN_HTQL -- --reseed
> ```
> *(Lệnh chỉ mất 5–10 giây, tự động dọn sạch dữ liệu cũ và nạp mới 10 chuyên khoa, 10 phòng khám, 10 bác sĩ, lịch trực 4 ngày và các chỉ số KPI BI).*

### Chế độ A: Chạy cục bộ trên máy tính (`localhost:5072`)
Phù hợp nhất khi chiếu slide và thao tác trực tiếp trên màn hình máy tính:
```powershell
dotnet run --project DACN_HTQL
```
- Mở trình duyệt và truy cập: [http://localhost:5072](http://localhost:5072)
- Cổng HTTPS dự phòng: `https://localhost:7258`

### Chế độ B: Chạy công khai cho Điện thoại & Máy Hội đồng (Cloudflare Tunnel)
Phù hợp khi muốn mời Thầy/Cô hội đồng quét mã QR hoặc mở link đặt lịch trực tiếp trên điện thoại di động:
1. Nhấp đúp chuột vào file: `scripts\start-demo-tunnel.bat`
2. Đợi cửa sổ hiển thị dòng liên kết có định dạng:
   ```text
   Your quick Tunnel has been created! Visit it at:
   https://xxxx-xxxx-xxxx.trycloudflare.com
   ```
3. Copy link HTTPS trên để mở trên điện thoại (4G / Wi-Fi) hoặc tạo mã QR dán lên slide thuyết trình.

---

## 3. Bảng Tài Khoản Demo Nhanh

Toàn bộ tài khoản mẫu đều dùng chung mật khẩu: **`123456`**

| Vai trò | Tên tài khoản | Mật khẩu | Vị trí / Phân công thực tế |
| :--- | :--- | :--- | :--- |
| **Quản trị viên** | `admin` | `123456` | Toàn quyền quản trị hệ thống, BI Dashboard, Phân quyền |
| **Lễ tân** | `letan01` | `123456` | Quầy tiếp nhận, Điều phối hàng đợi, Check-in, Cấp số STT |
| **Bác sĩ CKI** | `bacsi01` | `123456` | BS.CKI Nguyễn Văn An — **Phòng 101** (Khoa Nội tổng quát) |
| **Bác sĩ ThS** | `bacsi02` | `123456` | ThS.BS Trần Thị Bình — **Phòng 102** (Khoa Tai Mũi Họng) |
| **Bác sĩ CKI** | `bacsi03` | `123456` | BS.CKI Lê Hoàng Cường — **Phòng 103** (Khoa Da liễu) |
| **Bác sĩ ThS** | `bacsi04` | `123456` | ThS.BS Phạm Minh Đức — **Phòng 104** (Khoa Nhi) |
| **Bác sĩ CKII** | `bacsi05` | `123456` | BS.CKII Võ Quốc Hưng — **Phòng 105** (Khoa Tim mạch) |
| **Bác sĩ ThS** | `bacsi06` | `123456` | ThS.BS Đặng Thùy Linh — **Phòng 106** (Khoa Cơ xương khớp) |
| **Bác sĩ CKI** | `bacsi07` | `123456` | BS.CKI Hoàng Tuấn Kiệt — **Phòng 107** (Khoa Tiêu hóa - Gan mật) |
| **Bác sĩ CKII** | `bacsi08` | `123456` | BS.CKII Nguyễn Mai Phương — **Phòng 108** (Khoa Sản phụ khoa) |
| **Bác sĩ ThS** | `bacsi09` | `123456` | ThS.BS Bùi Quang Huy — **Phòng 109** (Khoa Mắt) |
| **Bác sĩ CKI** | `bacsi10` | `123456` | BS.CKI Đỗ Thanh Thảo — **Phòng 110** (Khoa Răng Hàm Mặt) |
| **Bệnh nhân mẫu** | `benhnhan01` | `123456` | Nguyễn Văn Nam (SĐT: `0912345671`, Lịch sử 0 lần vắng) |

---

## 4. Kịch Bản Demo Từng Bước (Thời lượng 5–7 Phút)

Kịch bản được thiết kế mô phỏng luồng chuyển động thực tế của một bệnh nhân: **Đặt lịch trực tuyến -> Đến quầy Check-in -> Vào phòng Bác sĩ gọi tên -> Quản trị viên giám sát vận hành**.

```mermaid
flowchart LR
    A["1. Bệnh nhân<br/>Đặt lịch & QR"] --> B["2. Lễ tân<br/>Check-in cấp STT"]
    B --> C["3. Bác sĩ<br/>Gọi số phát loa"]
    C --> D["4. Quản trị viên<br/>BI Dashboard"]
```

### Chặng 1: Bệnh nhân Đặt lịch khám & Nhận Phiếu hẹn QR (1.5 phút)
1. **Màn hình:** Mở trình duyệt ẩn danh vào `http://localhost:5072/`
   - *Điểm nhấn chỉ cho Hội đồng:* Giao diện chuẩn Light Mode tối giản, thanh điều hướng tinh gọn, khối tìm kiếm với thẻ mẫu `XXXXX-XXX`, chân trang cố định sát đáy.
2. **Thao tác:** Bấm nút **Đặt lịch khám** (hoặc truy cập `/DatLich`).
   - **Bước 1 — Chọn chuyên khoa:** Chọn **Nội tổng quát**. Chỉ cho Hội đồng xem lưới thẻ chuyên khoa có **biểu tượng SVG duotone xanh lá y khoa chuẩn**. Thử bấm nút **Quay lại** để chứng minh thẻ chuyên khoa không bị dính trạng thái chọn màu xanh.
   - **Bước 2 — Chọn Bác sĩ & Ngày:** Chọn **BS.CKI Nguyễn Văn An** và chọn ngày khám hôm nay (hoặc ngày gần nhất có chấm xanh).
   - **Bước 3 — Chọn Khung giờ:** Chọn một khung giờ đang còn trống (màu trắng viền xanh, ví dụ `08:00 - 08:15`).
   - **Bước 4 — Xác nhận thông tin:** Nhập Họ tên (`Trần Khang`), Số điện thoại (`0909112233`), Lý do khám (`Tái khám dạ dày`) -> Bấm **Xác nhận đặt lịch**.
3. **Kết quả:** Hệ thống sinh mã đặt hẹn dạng `BKyyMMdd-xxx` kèm **mã QR động** hiển thị trên Phiếu hẹn điện tử.
4. **Tra cứu & Hủy hẹn (nếu cần):** Vào mục **Tra cứu lịch hẹn**, nhập mã vừa tạo và SĐT để xem lại phiếu hẹn hoặc thử hủy hẹn hợp lệ.

---

### Chặng 2: Lễ tân Tiếp nhận & Check-in phân loại STT (1.5 phút)
1. **Màn hình:** Đăng nhập tài khoản `letan01` / `123456` -> Màn hình tự động vào `/LeTan` (**Hàng đợi hôm nay**).
2. **Thao tác 1 — Check-in khách đặt trước:**
   - Tại cột bên phải mục **Chờ xác nhận**, tìm phiếu hẹn vừa đặt ở Chặng 1 (hoặc gõ tìm SĐT vào ô tìm kiếm).
   - Bấm nút **Check-in** vào **Phòng 101**.
   - *Điểm nhấn chỉ cho Hội đồng:* Hệ thống tự động phân loại thông minh theo mốc thời gian:
     * Đến đúng giờ hoặc trễ ≤ 15 phút: Cấp số có tiền tố **`A-xxx`** (Ưu tiên mức 1).
     * Đi trễ 16–30 phút: Hạ ưu tiên xuống mức 2, cấp số **`L-xxx`** (xếp sau `A-xxx` nhưng vẫn trước khách vãng lai `W-xxx`).
     * Quá 30 phút chưa đến: Tự động chuyển trạng thái **Vắng hẹn** (`VangHen`).
3. **Thao tác 2 — Tiếp nhận khách vãng lai (Walk-in):**
   - Tại khối **Tiếp nhận vãng lai**, nhập SĐT khách vãng lai -> Chọn **Phòng 101** -> Bấm **Check-in Walk-in**.
   - *Điểm nhấn chỉ cho Hội đồng:* Khách vãng lai nhận số **`W-xxx`** (Ưu tiên mức 3, phục vụ sau nhóm đúng hẹn `A-xxx` và nhóm đi trễ `L-xxx`).

---

### Chặng 3: Bác sĩ Khám bệnh & Gọi số phát loa Bluetooth (1.5 phút)
1. **Màn hình:** Mở cửa sổ mới, đăng nhập `bacsi01` / `123456` -> Vào `/BacSi` (**Màn hình Khám bệnh** của BS.CKI Nguyễn Văn An tại **Phòng 101**).
2. **Thao tác 1 — Thứ tự hàng đợi:**
   - Chỉ cho Hội đồng thấy danh sách bệnh nhân đang chờ tại phòng 101 được sắp xếp tự động theo quy tắc: **`A-xxx` -> `L-xxx` -> `W-xxx`**.
3. **Thao tác 2 — Gọi bệnh nhân & Phát âm thanh:**
   - Bấm nút **Gọi số tiếp theo**.
   - *Điểm nhấn chỉ cho Hội đồng:* Hệ thống gọi API `/api/tts/speak`, loa máy tính/loa Bluetooth phát rõ giọng nói tiếng Việt chuẩn:  
     *🔊 "Mời bệnh nhân [Tên], số thứ tự A 001 vào Phòng 101"*
   - Trạng thái phiếu chuyển sang **Đang gọi**. Nếu bệnh nhân chưa vào, bấm nút **Gọi lại** để phát lại âm thanh.
4. **Thao tác 3 — Khám bệnh & Hoàn tất:**
   - Bấm **Bắt đầu khám** (chuyển sang `DangKham`).
   - Nhập chẩn đoán sơ bộ -> Bấm **Hoàn thành khám** (chuyển sang `HoanTat`).
   - Bấm vào mục **Lịch sử ca** trên Sidebar để xem bảng lưu vết đầy đủ bệnh nhân đã khám trong ca trực.

---

### Chặng 4: Quản trị viên giám sát BI Dashboard & Quản lý danh mục (1.5 phút)
1. **Màn hình:** Mở cửa sổ mới, đăng nhập `admin` / `123456` -> Màn hình vào `/Admin` (**Tổng quan**).
2. **Thao tác 1 — BI Dashboard & Hiệu ứng chuyển động:**
   - Chỉ cho Hội đồng xem **4 thẻ KPI cốt lõi** trên hàng ngang: *Tỷ lệ vắng hẹn, Hoàn tất khám, Thời gian chờ TB, Lấp đầy khung hẹn*.
   - Tab 1 **Biểu đồ & Xu hướng**: Biểu đồ cột lưu lượng theo khung giờ có nhãn trục X nằm ngang rút gọn (`7h`, `8h`, `9h`...), chuyển động mượt mà; Biểu đồ tròn cơ cấu trạng thái xoay nhẹ khi nạp.
   - Tab 2 **Hiệu suất Bác sĩ & Chuyên khoa**: Biểu đồ cột ngang tỷ lệ vắng hẹn có hiệu ứng các thanh đẩy dần từ trái sang phải (`0%` sang phải).
   - Tab 3 **Cảnh báo vắng hẹn**: Danh sách các bệnh nhân có nguy cơ vắng hẹn cao (đã từng vắng ≥ 2 lần).
3. **Thao tác 2 — Drawer Bộ lọc mượt mà:**
   - Bấm nút **Bộ lọc** ở góc phải -> Khối bộ lọc trượt xuống êm ái bằng công nghệ CSS Grid. Bấm lại nút này để đóng gọn lại.
4. **Thao tác 3 — Xuất báo cáo CSV & Quét quá hạn:**
   - Bấm **Xuất CSV** -> Trình duyệt tải ngay file `BaoCao_KPI_PhongKham_...csv` định dạng chuẩn UTF-8 có dấu, mở ngay bằng Excel tiếng Việt.
   - Bấm **Quét quá hạn** -> Hệ thống quét toàn bộ lịch hẹn trễ > 30 phút để cập nhật vắng hẹn và gửi nhắc lịch tự động.
5. **Thao tác 4 — Cấu trúc Menu Sidebar tinh gọn:**
   - Chỉ cho Hội đồng xem nhóm **Hệ thống** có duy nhất mục **Quản lý tài khoản** (gộp gọn gàng, bên trong có 3 tab: `Bác sĩ & Lễ tân`, `Bệnh nhân`, `Tất cả`).
   - Nhóm **Vận hành** chỉ ghi ngắn gọn **Tổng quan** (không bị thừa chữ Dashboard).

---

## 5. Xử Lý Nhanh Sự Cố Khi Đang Demo

| Tình huống phát sinh | Nguyên nhân | Cách xử lý tức thì trong 5 giây |
| :--- | :--- | :--- |
| **Loa không tự phát tiếng gọi số** | Trình duyệt Chrome/Edge chặn âm thanh tự động (Autoplay Policy) khi chưa có tương tác chuột. | Nhấp chuột vào bất kỳ vị trí nào trên trang web trước khi bấm Gọi số, hoặc bấm nút **Gọi lại** một lần nữa. Hệ thống có sẵn tầng dự phòng Web Speech API nếu máy mất mạng. |
| **Không mở được link Tunnel trên điện thoại** | Mạng Wi-Fi trường/hội trường chặn cổng hoặc cloudflared bị ngắt kết nối. | Mở điểm phát sóng 4G Hotspot trên điện thoại cho laptop kết nối chung, hoặc dùng chế độ chiếu màn hình laptop trực tiếp lên máy chiếu. |
| **Dữ liệu bị lộn xộn do test thử quá nhiều trước đó** | Bác sĩ đã gọi hết số hoặc các khung giờ trong ngày đã bị đặt kín. | Mở Terminal/PowerShell gõ ngay: `dotnet run --project DACN_HTQL -- --reseed`. Trong 10 giây toàn bộ dữ liệu mẫu sạch sẽ được phục hồi mới 100%. |
| **Báo lỗi cổng 5072 / 5000 đang bị chiếm dụng** | Một tiến trình `dotnet run` cũ đang chạy ngầm trong máy. | Mở PowerShell gõ lệnh: `Stop-Process -Name "DACN_HTQL" -Force` rồi khởi động lại. |
