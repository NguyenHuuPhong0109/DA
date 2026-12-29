# Báo Cáo Kết Quả Kiểm Thử Hệ Thống Tự Động (`DACN_HTQL`)

- **Ngày xác minh đóng băng (Feature Freeze):** 29/12/2026
- **Môi trường:** `.NET 11.0` (`ASP.NET Core MVC`) | `Entity Framework Core 11.0.1` | `xUnit 2.9.3` | `Microsoft.AspNetCore.Mvc.Testing 11.0.0`
- **Cơ sở dữ liệu:** Microsoft SQL Server 2022 (`DACN_HTQL` với 10 chuyên khoa, 20 phòng khám, 37 bác sĩ, 75 bệnh nhân)
- **Kết quả Build Solution:** **`0 Error(s), 0 Warning(s)`**
- **Kết quả Unit & Component Tests (`xUnit`):** **`37 / 37 PASSED (100%)`**
- **Kết quả Integration Test (`scripts/test_integration.ps1`):** **`12 / 12 PASSED (100%)`**
- **Đối chiếu 4 KPI SQL thuần (`Verify_KPI_SQL.sql`):** **`4 / 4 KHỚP 100%`**

---

## I. Tổng Hợp Kết Quả Theo Từng Nhóm Kiểm Thử xUnit

| Tệp kiểm thử | Phạm vi nghiệp vụ & kỹ thuật kiểm chứng | Số Test | Pass | Fail | Tỷ lệ |
| :--- | :--- | :---: | :---: | :---: | :---: |
| **`TC01_HappyPathTests.cs`** | Chia khung giờ tỷ lệ `3:1`, luồng đặt lịch $\rightarrow$ check-in $\rightarrow$ gọi số $\rightarrow$ hoàn tất khám `DaKham`, xử lý nhiều ca trực cùng phòng trong ngày không lỗi `ToDictionary` | 3 | 3 | 0 | 100% |
| **`TC02_ConcurrencyTests.cs`** | Tranh chấp đặt cùng 1 slot trống cuối cùng qua 2 tác vụ song song: bảo vệ 3 lớp (`Serializable` + `RowVersion` + Filtered Unique Index + bắt Deadlock 1205) cho phép đúng 1 phiếu hợp lệ | 1 | 1 | 0 | 100% |
| **`TC03_NgoaiLeVaHangDoiTests.cs`** | Quy tắc BR-01/02/03/05/06, hàng đợi 6 bậc ưu tiên (`KhanCap`, `Aging >= 45p`, `A`, `L`, `W`), giới hạn gọi lại 3 lần, hoàn `SoLanVangHen`, lịch sử & khớp số vắng hẹn, hủy lịch thủ công có lý do, lũy đẳng `VangHenService`, chặn lệch chuyên khoa & chồng lấn giờ `CaTrucService` | 19 | 19 | 0 | 100% |
| **`TC04_BaoMatRBACTests.cs`** | Kiểm soát truy cập theo 4 vai trò (`Admin`, `LeTan`, `BacSi`, `BenhNhan`), chặn ẩn danh `POST`, chặn IDOR (`403 Forbidden` khi xem trộm phiếu hẹn, rỗng khi tra cứu bằng mã của bệnh nhân khác) | 8 | 8 | 0 | 100% |
| **`TC05_DoiChieuKpiSqlTests.cs`** | Đối chiếu toán học 4 chỉ số KPI giữa `BaoCaoService.cs` (C# LINQ) và câu lệnh SQL Server thuần (`Verify_KPI_SQL.sql`) | 1 | 1 | 0 | 100% |
| **`TC06_DaBacSiChuyenKhoaTests.cs`** | Xác minh 10 chuyên khoa đều có 3–5 bác sĩ dữ liệu thật duy nhất, đăng nhập BCrypt & vai trò `BacSi`, ca trực 20 phòng không trùng giờ, đặt lịch bác sĩ mới và cô lập dữ liệu theo phòng | 5 | 5 | 0 | 100% |
| **TỔNG CỘNG** | **Toàn bộ hệ thống Backend, Services, Controllers, RBAC & SQL** | **37** | **37** | **0** | **100%** |

---

## II. Kết Quả Đối Chiếu 4 Chỉ Số KPI Giữa C# (`BaoCaoService`) Và SQL Thuần

Đối chiếu trên dữ liệu `--reseed` ngày `29/12/2026` trong khoảng `15/12/2026 – 29/12/2026` (14 ngày gần nhất đến hôm nay):

| Chỉ số KPI | Công thức chuẩn hóa | Kết quả SQL thuần (`Verify_KPI_SQL.sql`) | Khớp `BaoCaoService.cs` (`TC05`) |
| :--- | :--- | :---: | :---: |
| **1. Tỷ lệ vắng hẹn** | `COUNT(VangHen) / COUNT(DaXacNhan + DaCheckIn + DaKham + VangHen) * 100` | **23.0%** (`63` vắng / `274` phiếu) | **Khớp 100%** |
| **2. Tỷ lệ hoàn thành khám** | `COUNT(DaKham) / COUNT(*) * 100` | **50.5%** (`153` khám / `303` phiếu) | **Khớp 100%** |
| **3. Thời gian chờ TB** | `AVG(DATEDIFF(SECOND, ThoiGianCheckIn, ThoiGianGoiSo) / 60.0)` | **16.7 phút** (`2948.0` phút / `177` lượt gọi) | **Khớp 100%** |
| **4. Tỷ lệ lấp đầy khung giờ** | `COUNT(DaDat + TamKhoa hoặc có phiếu) / COUNT(DatHen) * 100` | **33.3%** (`305` slot đặt / `916` khung mở) | **Khớp 100%** |

---

## III. Kiểm Thử Tích Hợp End-to-End (`scripts/test_integration.ps1`)

Kịch bản HTTP end-to-end kiểm chứng trên máy chủ cục bộ `http://localhost:5000` đạt **12 / 12 PASS**:
1. Trang chủ `/` (`HTTP 200`).
2. Trang đăng nhập `/TaiKhoan/DangNhap` (`HTTP 200`).
3. Đăng nhập thành công tài khoản `benhnhan01`.
4. Đăng nhập thành công tài khoản `letan01`.
5. Đăng nhập thành công tài khoản `bacsi01`.
6. Đăng nhập thành công tài khoản `admin`.
7. Phân quyền RBAC: `benhnhan01` bị chặn truy cập `/Admin` và `/BacSi` (chuyển hướng `KhongCoQuyen`).
8. Bệnh nhân: tải `/DatLich` (`200`) và `/DatLich/TraCuu` (`200`).
9. Tài nguyên tĩnh: tải thành công `11/11` file SVG duotone chuyên khoa (`HTTP 200`).
10. Lễ tân: tải trang điều phối & hàng đợi `/LeTan` (`200`).
11. Bác sĩ: tải `/BacSi` (`200`), API JSON hàng đợi và API TTS `audio/mpeg`.
12. Admin: tải BI Dashboard KPI `/Admin` (`200`) và xuất báo cáo `ExportBaoCaoCsv` (`text/csv; charset=utf-8`).
