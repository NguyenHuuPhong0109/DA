# Hướng Dẫn Khởi Chạy & Kịch Bản Thuyết Trình Demo (`DACN_HTQL`)

**Đối tượng sử dụng:** Sinh viên báo cáo hội đồng, Giảng viên hướng dẫn kiểm thử, Tester.

---

## 1. Kiểm Tra Môi Trường Trước Giờ Demo

- **Nền tảng:** `.NET 11.0 SDK` (`dotnet --version`).
- **Cơ sở dữ liệu:** Microsoft SQL Server 2022 Express (`.\SQLEXPRESS`) hoặc `(localdb)\MSSQLLocalDB` đang ở trạng thái `Running`, cấu hình đúng trong `DACN_HTQL/appsettings.json`.
- **Trình duyệt:** Google Chrome hoặc Microsoft Edge (nên mở các vai trò ở từng profile hoặc cửa sổ Ẩn danh riêng để kiểm chứng đồng bộ **SignalR** theo thời gian thực).
- **Âm thanh:** Loa laptop hoặc loa Bluetooth bật sẵn âm lượng để trình diễn gọi số bằng giọng nói tiếng Việt.

---

## 2. Làm Mới Dữ Liệu & Khởi Chạy Nhanh

```powershell
# Nạp lại dữ liệu mẫu sạch theo đúng ngày hiện tại (20 phòng khám, 37 bác sĩ, 75 bệnh nhân)
dotnet run --project DACN_HTQL -- --reseed
```

### Chế độ A — Giao diện điều khiển WPF (Khuyên dùng)
- Nhấp đúp `tools/launcher/Chay_Web_DACN.vbs` $\rightarrow$ bấm **`Bật hệ thống`**.
- Tự động khởi chạy Web Server tại **`http://localhost:5000`** và Cloudflare Tunnel **`https://*.trycloudflare.com`** để quét QR và mở demo trên điện thoại.

### Chế độ B — Chạy trực tiếp bằng dòng lệnh
```powershell
dotnet run --project DACN_HTQL --no-launch-profile --urls http://localhost:5000
```
Truy cập trình duyệt tại `http://localhost:5000`.

---

## 3. Tài Khoản Demo Sử Dụng Khi Trình Chiếu

- **Quản trị viên (`Admin`):** `admin`
- **Lễ tân (`LeTan`):** `letan01`
- **Bác sĩ (`BacSi`):** `bacsi01` (**BS.CKI Nguyễn Minh Khôi** — `Phòng 1`, Nội tổng quát) hoặc `bacsi02` – `bacsi37`
- **Bệnh nhân (`BenhNhan`):** `benhnhan01` (`Lê Tuấn Anh`) – `benhnhan03`

> Mật khẩu cục bộ sử dụng danh sách nội bộ trong `05_MINH_CHUNG/TaiKhoan_Demo_NoiBo.txt` (không lưu công khai trong tài liệu Git).

---

## 4. Kịch Bản Demo 4 Chặng (Thời Lượng 5–7 Phút)

### Chặng 1: Bệnh nhân đặt lịch & nhận QR (`benhnhan01`)
1. Đăng nhập `benhnhan01` $\rightarrow$ vào **`Đặt lịch khám`** (`/DatLich`).
2. Chọn chuyên khoa (**Nội tổng quát**) $\rightarrow$ chứng minh bước chọn ngày tự reset về **hôm nay** nếu quay lại đổi chuyên khoa; chọn bác sĩ (hiển thị 3–5 bác sĩ thực tế mỗi khoa) và khung giờ còn trống (các khung giờ đã đặt/quá giờ/tạm khóa làm mờ đồng nhất `disabled`).
3. Xác nhận đặt lịch $\rightarrow$ hệ thống sinh mã hẹn `BKyyMMdd-NNNN` cùng **mã QR** và nút tải ảnh PNG phiếu hẹn (`html2canvas`).
4. Vào **`Tra cứu lịch hẹn`** (`/DatLich/TraCuu`) để kiểm tra chỉ xem được phiếu thuộc tài khoản mình (chặn IDOR `403 Forbid` nếu truy cập phiếu người khác).

### Chặng 2: Lễ tân tiếp nhận, quét QR & theo dõi vắng hẹn (`letan01`)
1. Đăng nhập `letan01` $\rightarrow$ vào **`/LeTan`** hiển thị lưới **20 phòng khám (`Phòng 1` – `Phòng 20`)** xếp liền kề theo từng chuyên khoa (2 phòng/khoa).
2. Bấm nút biểu tượng **QR code** để quét mã phiếu hẹn vừa đặt (hoặc tra cứu nhanh SĐT/mã hẹn) và **Check-in**: hệ thống cấp số thứ tự tuần tự chung toàn phòng khám (`1, 2, 3...`), phân nhóm ưu tiên tự động theo độ trễ ($\le 15$p đúng giờ, `16–30`p trễ hẹn, $> 30$p vắng hẹn).
3. Bấm **`Tiếp nhận vãng lai`** ngay trên trang chính: nhập họ tên + SĐT, hệ thống tự chọn sẵn phòng đang ít người chờ hơn trong chuyên khoa; có tùy chọn checkbox **`Ưu tiên khẩn cấp (cần hỗ trợ y tế ngay)`** để xử lý ngoại lệ cấp cứu (gọi đầu tiên) hoặc để mặc định nhận giờ khám dự kiến `HH:mm (dự kiến)`.
4. Tại tiêu đề **`Tổng quan hàng đợi phòng khám`**, bấm **`Xem danh sách (X)`** ở dòng **`Có khách hàng thường xuyên vắng hẹn đặt hẹn.`**: xem danh sách thẻ 3 dòng và mở chi tiết **lịch sử 6 cột** (dòng hôm nay tô xanh lá nhạt kèm `(hôm nay)`, dòng `VangHen` tô đỏ nhạt, số liệu thẻ thống kê khớp 100%). Thử bấm **`Hủy lịch`** nhập lý do hủy để trả slot ngay.

### Chặng 3: Bác sĩ điều phối phòng khám & loa Bluetooth (`bacsi01`)
1. Mở cửa sổ ẩn danh khác, đăng nhập `bacsi01` $\rightarrow$ vào **`/BacSi`** (`Phòng 1 — Nội tổng quát`).
2. Quan sát hàng đợi tự cập nhật qua **SignalR** (không cần `F5`), sắp xếp theo 6 bậc: **Khẩn cấp $\rightarrow$ Vãng lai chờ $\ge 45$p (Aging) $\rightarrow$ Hẹn đúng giờ (cửa sổ 15p) $\rightarrow$ Trễ hẹn $\rightarrow$ Vãng lai $< 45$p $\rightarrow$ Hẹn đến sớm**.
3. Bấm **`Gọi số tiếp theo`**: loa phát âm thanh tiếng Việt (*"Xin mời bệnh nhân mã số ..."*); các nút còn lại tự khóa theo máy trạng thái (nút `Gọi lại` có đếm ngược 5 giây, tối đa 3 lần; bấm `Qua lượt` mở hộp thoại xác nhận).
4. Bấm **`Bắt đầu khám`** $\rightarrow$ **`Hoàn tất khám`**, mở mục **`Lịch sử ca trực`** trên thanh điều hướng trái để xem bảng tách theo từng ngày.

### Chặng 4: Quản trị viên giám sát BI Dashboard & danh mục (`admin`)
1. Đăng nhập `admin` $\rightarrow$ vào **`/Admin`** xem 4 thẻ KPI (Tỷ lệ vắng hẹn, Tỷ lệ hoàn thành khám, Thời gian chờ TB, Lấp đầy khung giờ), biểu đồ Chart.js v4 theo 3 tab và bảng hiệu suất.
2. Bấm **`Quét quá hạn ngay`** để chạy trình quét vắng hẹn 30 phút (banner xanh tự động trượt ẩn mượt mà sau 10 giây); bấm **`Xuất CSV`** tải file báo cáo UTF-8.
3. Mở mục **`Lịch làm việc`** $\rightarrow$ **`Tạo lịch làm việc`**: chứng minh hệ thống chặn gán bác sĩ khác chuyên khoa với phòng khám và chặn chồng lấn giờ thực tế.

---

## 5. Xử Lý Nhanh Sự Cố Khi Trình Chiếu

| Sự cố | Cách xử lý nhanh |
| :--- | :--- |
| Dữ liệu test bị lộn xộn sau nhiều lần thử | Chạy `dotnet run --project DACN_HTQL -- --reseed` (hoặc bấm `Reseed DB` trên WPF Launcher). |
| Loa chưa tự phát tiếng gọi số | Nhấp chuột 1 lần lên trang web (kích hoạt `unlockAudio()`) hoặc bấm `Gọi lại`; hệ thống tự fallback Web Speech API nếu mất Internet. |
| Tiến trình cũ giữ cổng `5000` | Bấm `Tắt tất cả` trên WPF Launcher hoặc chạy `Stop-Process -Name "DACN_HTQL" -Force`. |
