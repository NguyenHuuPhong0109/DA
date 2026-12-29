# Hướng Dẫn Triển Khai & Demo Hệ Thống (`DACN_HTQL`)

Tài liệu hướng dẫn triển khai hệ thống **DACN_HTQL** (.NET 11.0 ASP.NET Core MVC + SQL Server 2022) trên môi trường cục bộ, kết nối Cloudflare Tunnel để demo di động và triển khai lên Shared Hosting.

---

## 1. Tài Khoản Demo Cục Bộ

Khi chạy lệnh khởi tạo dữ liệu mẫu (`dotnet run --project DACN_HTQL -- --reseed`), hệ thống sinh sẵn tài khoản cho 4 vai trò:
- **Quản trị viên (`Admin`):** `admin`
- **Lễ tân (`LeTan`):** `letan01`
- **Bác sĩ (`BacSi`):** `bacsi01` – `bacsi37` (phân bổ đều trên 10 chuyên khoa, 20 phòng khám `Phòng 1`–`Phòng 20`)
- **Bệnh nhân (`BenhNhan`):** `benhnhan01` – `benhnhan03`

> Thông tin mật khẩu demo nội bộ được lưu riêng trong hồ sơ nghiệm thu (`05_MINH_CHUNG/TaiKhoan_Demo_NoiBo.txt`) và khối nút **"Tài khoản kiểm thử nhanh"** ở chế độ phát triển cục bộ.

---

## 2. Cách 1: Chạy Cục Bộ & Demo Điện Thoại Qua Cloudflare Tunnel

> **Ưu điểm:** Cấp tên miền **HTTPS** hợp lệ để điện thoại iOS/Android dùng trực tiếp **Camera quét QR (`html5-qrcode`)**, **Web Audio / Hybrid TTS phát loa Bluetooth** và **SignalR thời gian thực**.

### Lựa chọn A — Dùng giao diện điều khiển Windows WPF (Khuyên dùng)
1. Nhấp đúp tệp `tools/launcher/Chay_Web_DACN.vbs`.
2. Bấm **`Bật hệ thống`** để khởi chạy song song Web Server (`http://0.0.0.0:5000`, tắt ép chuyển hướng HTTPS để tránh vòng lặp `ERR_TOO_MANY_REDIRECTS` khi đi qua tunnel) và Cloudflare Tunnel (`--protocol http2`).
3. Copy đường dẫn `https://*.trycloudflare.com` xuất hiện tự động trên giao diện launcher và mở trên điện thoại.
4. Có thể bấm **`Hot Reload`** để cập nhật code web mà giữ nguyên link tunnel đang mở, hoặc **`Reseed DB`** ngay trên cửa sổ.

### Lựa chọn B — Dùng Command Line / Batch Script
```powershell
# Chạy bằng script tự động
.\scripts\start-demo-tunnel.bat

# Hoặc chạy thủ công Web Server ở chế độ Tunnel:
$env:TUNNEL_MODE = "1"
$env:DisableHttpsRedirection = "true"
dotnet run --project DACN_HTQL --no-launch-profile --urls http://0.0.0.0:5000
```

---

## 3. Cách 2: Triển Khai Lên Hosting (IIS / MonsterASP.NET)

### Bước 1: Xuất bản gói ứng dụng (Publish Release)
```powershell
dotnet publish DACN_HTQL/DACN_HTQL.csproj -c Release -o ./publish
```

### Bước 2: Khởi tạo CSDL trên Hosting SQL Server
1. Mở SQL Query Console trên Hosting (hoặc SSMS kết nối vào SQL Server Hosting).
2. Thực thi tệp `DACN_HTQL/Database/Deploy_Schema_And_Seed.sql` (đã loại bỏ `CREATE DATABASE`/`USE` để chạy trực tiếp trên DB trống của shared hosting, bao gồm đủ 10 bảng 3NF, ràng buộc, 10 chuyên khoa, 20 phòng khám `Phòng 1`–`Phòng 20`, 37 bác sĩ và 42 tài khoản mẫu).
3. *(Tùy chọn)* Nếu muốn nạp toàn bộ lịch trực 14 ngày quá khứ + 4 ngày tới và 75 bệnh nhân, dùng `DACN_HTQL/Database/DACN_HTQL.sql` kết hợp `DACN_HTQL/Database/DACN_HTQL_DuLieuMau.sql`, hoặc chạy `dotnet run --project DACN_HTQL -- --reseed` trỏ tới DB hosting.

### Bước 3: Cấu hình chuỗi kết nối Production
Trong thư mục `./publish`, sao chép `appsettings.Production.template.json` thành `appsettings.Production.json` và điền thông tin SQL Server Hosting:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_HOSTING_SQL_SERVER;Database=DACN_HTQL;User Id=YOUR_DB_USERNAME;Password=YOUR_DB_PASSWORD;TrustServerCertificate=True;MultipleActiveResultSets=True;"
  },
  "DisableHttpsRedirection": true,
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```
*(Không commit `appsettings.Production.json` lên Git — tệp này đã được loại trừ trong `.gitignore`).*

### Bước 4: Đẩy lên thư mục gốc Hosting
Tải toàn bộ nội dung bên trong `./publish` vào `site/wwwroot/` qua File Manager hoặc FTP để hoàn tất.

---

## 4. Điểm Tối Ưu Vận Hành Trên Thiết Bị Di Động

1. **Hybrid TTS 2 tầng + Mở khóa Audio:** Tầng 1 ưu tiên API Proxy `/api/tts/speak?text=...` (MP3 tiếng Việt chuẩn), tầng 2 dự phòng Web Speech API. Cơ chế `unlockAudio()` gắn theo cử chỉ chạm nút để vượt qua chính sách chặn autoplay trên iOS Safari / Android Chrome.
2. **Camera Quét QR (`html5-qrcode`):** Quầy lễ tân hỗ trợ mở camera điện thoại/laptop quét trực tiếp mã QR từ màn hình phiếu hẹn của bệnh nhân để đối chiếu và check-in tức thì.
3. **Đồng bộ thời gian thực SignalR (`ClinicRealtimeHub`):** Cập nhật tức thì lưới 20 phòng khám, hàng đợi thực tế, ca trực bác sĩ và danh sách theo dõi khách thường xuyên vắng hẹn mà không cần tải lại trang.
