# DACN_HTQL — Hệ Thống Quản Lý Đặt Lịch Hẹn Khám & Điều Phối Hàng Đợi Phòng Khám

> **Đồ án Chuyên ngành (Nhóm HTTT-13)**  
> Website quản lý đặt lịch hẹn khám bệnh trực tuyến, cấp số thứ tự tuần tự, điều phối hàng đợi thông minh 6 bậc ưu tiên, đồng bộ thời gian thực và báo cáo BI tại phòng khám đa khoa.

---

## Công Nghệ & Phiên Bản Sử Dụng

- **Backend:** C# / **.NET 11.0** (`ASP.NET Core MVC`, `ASP.NET Core SignalR`, `IHostedService`).
- **Cơ sở dữ liệu & ORM:** **Microsoft SQL Server 2022 Express (`.\SQLEXPRESS`)** / LocalDB; **Entity Framework Core 11.0.1** (`Microsoft.EntityFrameworkCore.SqlServer`, `Design`, `Tools`).
- **Giao diện (Frontend):** Razor Views (`.cshtml`), **Bootstrap 5**, Light Mode tối giản chuẩn phòng khám, **Chart.js v4 (`4.4.1`)**, **QRCoder `1.10.0`**, **html5-qrcode**, **html2canvas**.
- **Âm thanh gọi số:** Hybrid Text-to-Speech (TTS) 2 tầng (Backend Proxy `/api/tts/speak` MP3 tiếng Việt + Web Speech API dự phòng), hỗ trợ mở khóa phát âm thanh trên di động và loa Bluetooth.
- **Bảo mật & Phân quyền:** Cookie Authentication, **BCrypt.Net-Next `4.2.1`**, Role-based Access Control (RBAC) 4 vai trò (`Admin`, `LeTan`, `BacSi`, `BenhNhan`), chống IDOR (`403 Forbid` theo quyền sở hữu) và Anti-Forgery Token (CSRF).
- **Kiểm thử tự động:** **xUnit `2.9.3`**, `Microsoft.AspNetCore.Mvc.Testing 11.0.0`, `Microsoft.EntityFrameworkCore.InMemory 11.0.0`, đối chiếu SQL Server ADO.NET và PowerShell Integration Test (**37/37 xUnit + 12/12 Integration Test PASS**).

---

## Cấu Trúc Dự Án Thực Tế

```text
DACN_HTQL/
├── DACN_HTQL.slnx                        # Solution cấu hình toàn bộ dự án
├── README.md                             # Tài liệu tổng quan & hướng dẫn cài đặt
├── .gitignore                            # Loại trừ build artifacts, file tạm & gói nộp
│
├── DACN_HTQL/                            # Ứng dụng Web (.NET 11.0 ASP.NET Core MVC)
│   ├── Controllers/                      # Admin, BacSi, DatLich, Home, LeTan, TaiKhoan, Tts
│   ├── Data/                             # ClinicDbContext (3NF), DbInitializer (--reseed)
│   ├── Database/                         # Script CSDL (DACN_HTQL.sql, DACN_HTQL_DuLieuMau.sql,
│   │                                     #   Deploy_Schema_And_Seed.sql, Verify_KPI_SQL.sql, README_DATABASE.md)
│   ├── Helpers/                          # QrCodeHelper.cs, SpecialtyIconHelper.cs
│   ├── Hubs/                             # ClinicRealtimeHub.cs (SignalR đồng bộ thời gian thực)
│   ├── Migrations/                       # EF Core Migrations (InitialCreate + Snapshot)
│   ├── Models/                           # 10 Entities chuẩn 3NF & ViewModels
│   ├── Services/                         # DatLichService, HangDoiService, CaTrucService,
│   │                                     #   VangHenService, VangHenBackgroundService, BaoCaoService
│   ├── Views/                            # Giao diện Razor theo từng vai trò & Shared Layouts
│   ├── wwwroot/                          # CSS (clinic.css, clinic-phase5.css), JS, SVG & Vendor libs
│   ├── appsettings.json                  # Cấu hình kết nối SQL Server mẫu (.\SQLEXPRESS)
│   └── Program.cs                        # Cấu hình DI, Cookie Auth, SignalR, Tunnel HTTP mode
│
├── DACN_HTQL.Tests/                      # Bộ kiểm thử tự động xUnit (37/37 tests PASS)
│   ├── TC01_HappyPathTests.cs            # Khung đệm 3:1, luồng khám hoàn chỉnh, nhiều ca/ngày
│   ├── TC02_ConcurrencyTests.cs          # Chống đặt trùng slot song song (Serializable + RowVersion)
│   ├── TC03_NgoaiLeVaHangDoiTests.cs     # Cửa sổ 30p, hủy lịch, 6 bậc hàng đợi, lũy đẳng, ca trực
│   ├── TC04_BaoMatRBACTests.cs           # Phân quyền RBAC 4 vai trò & chống IDOR xem/tra cứu trộm
│   ├── TC05_DoiChieuKpiSqlTests.cs       # Đối chiếu 4 chỉ số KPI giữa C# và SQL thuần (khớp 100%)
│   ├── TC06_DaBacSiChuyenKhoaTests.cs    # Kiểm chứng 10 chuyên khoa, 20 phòng, 37 bác sĩ & cô lập phòng
│   └── TestDbFixture.cs                  # Fixture khởi tạo & dọn dẹp dữ liệu test cô lập
│
├── docs/                                 # Tài liệu kỹ thuật cốt lõi
│   ├── DEPLOY_GUIDE.md                   # Hướng dẫn triển khai Local, Cloudflare Tunnel & Hosting
│   ├── HUONG_DAN_CHAY_DEMO.md            # Kịch bản thuyết trình & vận hành demo 4 vai trò
│   └── TEST_REPORT.md                    # Báo cáo kết quả kiểm thử (37/37 xUnit, 12/12 Integration, 4 KPI SQL)
│
├── scripts/                              # Kịch bản tự động hóa
│   ├── build_duotone_svgs.ps1            # Tạo bộ SVG duotone y khoa cho 10 chuyên khoa
│   ├── start-demo-tunnel.bat             # Khởi chạy nhanh server + Cloudflare Tunnel
│   └── test_integration.ps1              # Kiểm thử tích hợp 12 hạng mục end-to-end
│
└── tools/launcher/                       # Công cụ điều khiển giao diện Windows (WPF Light Mode)
    ├── DACN_Launcher.ps1                 # Bật/tắt/Hot Reload Web, quản lý Cloudflare Tunnel, Reseed, Log
    └── Chay_Web_DACN.vbs                 # Khởi chạy công cụ điều khiển chỉ bằng nhấp đúp
```

---

## Quy Mô Dữ Liệu & Điểm Nổi Bật (Phiên Bản Hoàn Thiện)

- **Kiến trúc CSDL 10 bảng chuẩn 3NF:** `VaiTro`, `TaiKhoan`, `ChuyenKhoa`, `PhongKham`, `BacSi`, `BenhNhan`, `CaTruc`, `KhungGio`, `PhieuDatHen`, `PhieuSoThuTu`.
- **Quy mô dữ liệu thực tế qua `--reseed`:**
  - **10 chuyên khoa lâm sàng** kèm biểu tượng SVG duotone thống nhất.
  - **20 phòng khám liền kề (`Phòng 1` – `Phòng 20`)**: mỗi chuyên khoa có đúng 2 phòng khám liền kề; sắp xếp số phòng theo giá trị số tự nhiên.
  - **37 bác sĩ (`bacsi01` – `bacsi37`)**: 100% họ tên tiếng Việt thật, mỗi chuyên khoa 3–5 bác sĩ, ràng buộc chặt bác sĩ chỉ trực tại phòng thuộc đúng chuyên khoa và không chồng lấn giờ thực tế.
  - **75 bệnh nhân**: đồng bộ nhất quán giữa `BenhNhan.SoLanVangHen` với lịch sử `PhieuDatHen` có `TrangThaiHen = 'VangHen'` (kèm cột tính toán `CoCanhBao PERSISTED` khi `SoLanVangHen >= 2`).
- **Khóa chống đặt trùng 3 lớp:** Giao dịch cô lập `IsolationLevel.Serializable` + khóa lạc quan `ROWVERSION` (`PhienBanDong`) + Filtered Unique Index `UX_PhieuDatHen_KhungGio_HieuLuc` (`WHERE TrangThaiHen <> N'DaHuy'`) kết hợp bắt an toàn Deadlock SQL `1205`.
- **Điều phối hàng đợi 6 bậc ưu tiên công bằng (giữ ràng buộc `CHECK [MucUuTien] IN (1, 2, 3)`):**
  1. **Khẩn cấp (`KhanCap`):** Bệnh nhân cần hỗ trợ y tế khẩn cấp được gọi đầu tiên.
  2. **Chống đói lượt vãng lai (`Aging >= 45 phút`):** Khách trực tiếp `W` chờ $\ge 45$ phút được nâng ưu tiên lên trước nhóm đặt hẹn thông thường.
  3. **Đặt hẹn đúng giờ (`A`, mức 1):** Trong cửa sổ kích hoạt $\le 15$ phút trước giờ hẹn hoặc trễ $\le 15$ phút.
  4. **Đặt hẹn đi trễ (`L`, mức 2):** Trễ từ `16 – 30` phút.
  5. **Vãng lai / Khôi phục (`W`, mức 3):** Thời gian chờ $< 45$ phút (tính kèm giờ khám dự kiến `HH:mm (dự kiến)`).
  6. **Đặt hẹn đến sớm (`A`, mức 1):** Đến trước cửa sổ kích hoạt ($> 15$ phút).
  - Toàn phòng khám dùng chung chuỗi số thứ tự tuần tự thuần (`1, 2, 3...`).
- **Quản lý vắng hẹn & theo dõi khách hàng:**
  - Bệnh nhân có `CoCanhBao = true` khi đặt lịch tự động lưu trạng thái `DaXacNhan`, đồng thời hiển thị tại mục **"Có khách hàng thường xuyên vắng hẹn đặt hẹn."** trên `/LeTan` để lễ tân xem nhanh lịch sử 6 cột hoặc thực hiện **Hủy lịch thủ công** có xác nhận và ghi nhận lý do ($\ge 3$ ký tự).
  - Tiến trình nền `VangHenBackgroundService` (5 phút/lần) và nút quét tay thực thi quét quá hạn 30 phút có **tính lũy đẳng (idempotent)** trong giao dịch `Serializable`, không cộng trùng `SoLanVangHen` và không ghi đè phiếu đã check-in.
- **Tác nghiệp lâm sàng & BI Dashboard:**
  - **Bệnh nhân:** Đặt lịch 4 bước (tự reset ngày về hôm nay khi đổi chuyên khoa), nhận phiếu QR (`QRCoder`), tải ảnh PNG (`html2canvas`), tra cứu riêng tư và theo dõi tiến độ hàng đợi.
  - **Lễ tân & Bác sĩ:** Quét QR bằng camera (`html5-qrcode`), tiếp nhận vãng lai tự chọn phòng ít chờ nhất, khóa chặt máy trạng thái 5 nút điều phối khám bệnh, loa Bluetooth Hybrid TTS và đồng bộ tức thì **SignalR** giữa các màn hình.
  - **Admin BI Dashboard:** 4 thẻ KPI (Tỷ lệ vắng hẹn, Tỷ lệ hoàn thành khám, Thời gian chờ TB, Lấp đầy khung giờ) đối chiếu khớp 100% SQL thuần, biểu đồ Chart.js v4, xuất báo cáo CSV UTF-8 và quản lý danh mục.

---

## Hướng Dẫn Cài Đặt, Tái Hiện CSDL & Chạy Kiểm Thử

### 1. Yêu cầu môi trường
- **.NET 11.0 SDK** (`dotnet --version`)
- **Microsoft SQL Server 2022 Express (`.\SQLEXPRESS`)** hoặc SQL Server LocalDB (`(localdb)\MSSQLLocalDB`)

### 2. Cấu hình kết nối
Kiểm tra chuỗi kết nối `DefaultConnection` trong `DACN_HTQL/appsettings.json` cho khớp tên SQL Server instance trên máy (mặc định: `Server=.\SQLEXPRESS;Database=DACN_HTQL;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;`).

### 3. Khôi phục gói, tạo CSDL, sinh dữ liệu mẫu & chạy kiểm thử
```bash
dotnet restore DACN_HTQL.slnx
dotnet ef database update --project DACN_HTQL
dotnet run --project DACN_HTQL -- --reseed
dotnet test DACN_HTQL.slnx
dotnet run --project DACN_HTQL
```
> Xem thêm hướng dẫn tái hiện CSDL bằng script SQL thuần tại [DACN_HTQL/Database/README_DATABASE.md](DACN_HTQL/Database/README_DATABASE.md).

### 4. Khởi chạy nhanh trên Windows (WPF Launcher) & Integration Test
- **Chạy Web + Cloudflare Tunnel bằng giao diện đồ họa:** Nhấp đúp `tools/launcher/Chay_Web_DACN.vbs` để bật/tắt server cổng `5000`, Hot Reload (`dotnet watch`), lấy link `https://*.trycloudflare.com`, chạy `--reseed` và xem nhật ký thời gian thực.
- **Chạy kiểm thử tích hợp end-to-end (PowerShell):**
  ```powershell
  .\scripts\test_integration.ps1
  ```
  *(Kiểm chứng 12/12 hạng mục: trang chủ, đăng nhập 4 vai trò, phân quyền RBAC, đặt lịch, tra cứu, 11/11 SVG chuyên khoa, quầy lễ tân, bác sĩ + API TTS MP3 và BI Dashboard + xuất CSV).*

---

## Tài Khoản Demo Nội Bộ

Tài khoản demo cục bộ cho 4 vai trò (`Admin`, `LeTan`, `BacSi`, `BenhNhan`) được khởi tạo tự động khi chạy `dotnet run --project DACN_HTQL -- --reseed` và được cung cấp riêng trong hồ sơ nghiệm thu (`05_MINH_CHUNG/TaiKhoan_Demo_NoiBo.txt`), không công khai mật khẩu trên kho mã nguồn GitHub.

---

## Tài Liệu Tham Khảo

- [Hướng dẫn triển khai & Demo di động](docs/DEPLOY_GUIDE.md)
- [Hướng dẫn chạy Demo & Kịch bản thuyết trình](docs/HUONG_DAN_CHAY_DEMO.md)
- [Báo cáo kết quả kiểm thử hệ thống](docs/TEST_REPORT.md)
- [Hướng dẫn tái hiện Cơ sở dữ liệu](DACN_HTQL/Database/README_DATABASE.md)
