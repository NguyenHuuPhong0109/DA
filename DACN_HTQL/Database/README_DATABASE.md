# Hướng Dẫn Tái Hiện Cơ Sở Dữ Liệu (`DACN_HTQL`)

Cơ sở dữ liệu SQL Server của dự án gồm **10 bảng chuẩn 3NF**, đầy đủ khóa chính, khóa ngoại, các ràng buộc `CHECK`, cột tính toán `CoCanhBao PERSISTED`, cột khóa lạc quan `PhienBanDong ROWVERSION` và 2 Filtered Unique Indexes (`UX_PhieuDatHen_KhungGio_HieuLuc`, `UX_PhieuSTT_MaPhieuHen`).

---

## Cách 1: Dùng EF Core Migrations + `--reseed` (Khuyến nghị)

Cách này tự động khởi tạo lược đồ bảng mới nhất và sinh **dữ liệu động theo đúng ngày chấm bài hiện tại** (14 ngày lịch sử quá khứ + hôm nay + 4 ngày tới với 10 chuyên khoa, 20 phòng khám `Phòng 1`–`Phòng 20`, 37 bác sĩ và 75 bệnh nhân đã đồng bộ số lần vắng hẹn):

```powershell
# 1. Cập nhật cấu hình Server trong DACN_HTQL/appsettings.json (ví dụ .\SQLEXPRESS hoặc (localdb)\MSSQLLocalDB)
# 2. Tạo CSDL & bảng theo Migration
dotnet ef database update --project DACN_HTQL

# 3. Sinh sạch dữ liệu mẫu theo thời gian thực hiện tại
dotnet run --project DACN_HTQL -- --reseed
```

---

## Cách 2: Chạy Script SQL Thuần (SSMS / `sqlcmd`)

Thứ tự thực thi khi khôi phục thủ công trên Microsoft SQL Server 2022+:

1. Tạo database trống `DACN_HTQL` (nếu chưa có):
   ```sql
   CREATE DATABASE [DACN_HTQL];
   GO
   USE [DACN_HTQL];
   GO
   ```
2. Chạy [DACN_HTQL.sql](DACN_HTQL.sql) (script Idempotent sinh từ EF Core Migrations `InitialCreate`, tạo toàn bộ 10 bảng, ràng buộc `CHECK`, Index và ghi nhận `__EFMigrationsHistory`).
3. Chạy [DACN_HTQL_DuLieuMau.sql](DACN_HTQL_DuLieuMau.sql) để nạp đầy đủ 10 chuyên khoa, 20 phòng khám, 37 bác sĩ, 75 bệnh nhân cùng lịch trực và phiếu hẹn/hàng đợi mẫu.
   - *(Lưu ý: Nếu triển khai lên Shared Hosting chỉ cần schema + danh mục cơ bản mà không tạo sẵn `CREATE DATABASE` hay `USE`, chạy 1 lần [Deploy_Schema_And_Seed.sql](Deploy_Schema_And_Seed.sql)).*
4. Chạy [Verify_KPI_SQL.sql](Verify_KPI_SQL.sql) để đối chiếu trực tiếp 4 chỉ số KPI bằng SQL thuần với `BaoCaoService.cs` trên giao diện Admin Dashboard.
