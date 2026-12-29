-- ============================================================================
-- SCRIPT DEPLOY DATABASE CHO PRODUCTION / HOSTING (MONSTERASP.NET / SQL SERVER)
-- Lưu ý: Script không chứa lệnh CREATE DATABASE hay USE [Database]
--        Chạy trực tiếp 01 lần duy nhất trên cơ sở dữ liệu trống của hosting.
-- ============================================================================

-- 1. BẢNG THEO DÕI MIGRATION EF CORE
IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

-- 2. TẠO CÁC BẢNG DỮ LIỆU CỐT LÕI (3NF)
IF OBJECT_ID(N'[BenhNhan]') IS NULL
BEGIN
    CREATE TABLE [BenhNhan] (
        [MaBenhNhan] int NOT NULL IDENTITY,
        [TenBenhNhan] nvarchar(100) NOT NULL,
        [SoDienThoai] nvarchar(15) NOT NULL,
        [NamSinh] int NULL,
        [GioiTinh] nvarchar(10) NULL,
        [Email] nvarchar(100) NULL,
        [SoLanVangHen] int NOT NULL CONSTRAINT [DF_BenhNhan_SoLanVangHen] DEFAULT 0,
        [CoCanhBao] AS CAST(CASE WHEN [SoLanVangHen] >= 2 THEN 1 ELSE 0 END AS BIT) PERSISTED,
        CONSTRAINT [PK_BenhNhan] PRIMARY KEY ([MaBenhNhan]),
        CONSTRAINT [CK_BenhNhan_SoLanVangHen] CHECK ([SoLanVangHen] >= 0)
    );
END;
GO

IF OBJECT_ID(N'[ChuyenKhoa]') IS NULL
BEGIN
    CREATE TABLE [ChuyenKhoa] (
        [MaChuyenKhoa] int NOT NULL IDENTITY,
        [TenChuyenKhoa] nvarchar(100) NOT NULL,
        [MoTa] nvarchar(500) NULL,
        [TrangThai] nvarchar(20) NOT NULL CONSTRAINT [DF_ChuyenKhoa_TrangThai] DEFAULT N'HoatDong',
        CONSTRAINT [PK_ChuyenKhoa] PRIMARY KEY ([MaChuyenKhoa])
    );
END;
GO

IF OBJECT_ID(N'[VaiTro]') IS NULL
BEGIN
    CREATE TABLE [VaiTro] (
        [MaVaiTro] int NOT NULL IDENTITY,
        [TenVaiTro] nvarchar(50) NOT NULL,
        [MoTa] nvarchar(500) NULL,
        CONSTRAINT [PK_VaiTro] PRIMARY KEY ([MaVaiTro])
    );
END;
GO

IF OBJECT_ID(N'[PhongKham]') IS NULL
BEGIN
    CREATE TABLE [PhongKham] (
        [MaPhong] int NOT NULL IDENTITY,
        [TenPhong] nvarchar(100) NOT NULL,
        [ViTri] nvarchar(200) NULL,
        [MaChuyenKhoa] int NOT NULL,
        [TrangThai] nvarchar(20) NOT NULL CONSTRAINT [DF_PhongKham_TrangThai] DEFAULT N'HoatDong',
        CONSTRAINT [PK_PhongKham] PRIMARY KEY ([MaPhong]),
        CONSTRAINT [FK_PhongKham_ChuyenKhoa_MaChuyenKhoa] FOREIGN KEY ([MaChuyenKhoa]) REFERENCES [ChuyenKhoa] ([MaChuyenKhoa]) ON DELETE NO ACTION
    );
END;
GO

IF OBJECT_ID(N'[TaiKhoan]') IS NULL
BEGIN
    CREATE TABLE [TaiKhoan] (
        [MaTaiKhoan] int NOT NULL IDENTITY,
        [TenTaiKhoan] nvarchar(100) NOT NULL,
        [MatKhau] nvarchar(255) NOT NULL,
        [SoDienThoai] nvarchar(15) NULL,
        [TrangThai] nvarchar(20) NOT NULL CONSTRAINT [DF_TaiKhoan_TrangThai] DEFAULT N'HoatDong',
        [MaVaiTro] int NOT NULL,
        CONSTRAINT [PK_TaiKhoan] PRIMARY KEY ([MaTaiKhoan]),
        CONSTRAINT [FK_TaiKhoan_VaiTro_MaVaiTro] FOREIGN KEY ([MaVaiTro]) REFERENCES [VaiTro] ([MaVaiTro]) ON DELETE NO ACTION
    );
END;
GO

IF OBJECT_ID(N'[BacSi]') IS NULL
BEGIN
    CREATE TABLE [BacSi] (
        [MaBacSi] int NOT NULL IDENTITY,
        [HoTenBacSi] nvarchar(100) NOT NULL,
        [HocVi] nvarchar(50) NULL,
        [SoDienThoai] nvarchar(15) NULL,
        [MaChuyenKhoa] int NOT NULL,
        [MaTaiKhoan] int NOT NULL,
        [TrangThai] nvarchar(20) NOT NULL CONSTRAINT [DF_BacSi_TrangThai] DEFAULT N'HoatDong',
        CONSTRAINT [PK_BacSi] PRIMARY KEY ([MaBacSi]),
        CONSTRAINT [FK_BacSi_ChuyenKhoa_MaChuyenKhoa] FOREIGN KEY ([MaChuyenKhoa]) REFERENCES [ChuyenKhoa] ([MaChuyenKhoa]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BacSi_TaiKhoan_MaTaiKhoan] FOREIGN KEY ([MaTaiKhoan]) REFERENCES [TaiKhoan] ([MaTaiKhoan]) ON DELETE NO ACTION
    );
END;
GO

IF OBJECT_ID(N'[CaTruc]') IS NULL
BEGIN
    CREATE TABLE [CaTruc] (
        [MaCa] int NOT NULL IDENTITY,
        [MaBacSi] int NOT NULL,
        [MaPhong] int NOT NULL,
        [NgayTruc] date NOT NULL,
        [CaLamViec] nvarchar(20) NOT NULL,
        [GioBatDauCa] time NOT NULL,
        [GioKetThucCa] time NOT NULL,
        [ThoiLuongMoiKhungGio] int NOT NULL,
        [TrangThaiCa] nvarchar(20) NOT NULL CONSTRAINT [DF_CaTruc_TrangThaiCa] DEFAULT N'Mo',
        CONSTRAINT [PK_CaTruc] PRIMARY KEY ([MaCa]),
        CONSTRAINT [CK_CaTruc_GioHopLe] CHECK ([GioBatDauCa] < [GioKetThucCa]),
        CONSTRAINT [FK_CaTruc_BacSi_MaBacSi] FOREIGN KEY ([MaBacSi]) REFERENCES [BacSi] ([MaBacSi]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CaTruc_PhongKham_MaPhong] FOREIGN KEY ([MaPhong]) REFERENCES [PhongKham] ([MaPhong]) ON DELETE NO ACTION
    );
END;
GO

IF OBJECT_ID(N'[KhungGio]') IS NULL
BEGIN
    CREATE TABLE [KhungGio] (
        [MaKhungGio] int NOT NULL IDENTITY,
        [MaCa] int NOT NULL,
        [GioBatDau] time NOT NULL,
        [GioKetThuc] time NOT NULL,
        [LoaiKhungGio] nvarchar(20) NOT NULL,
        [TrangThai] nvarchar(20) NOT NULL CONSTRAINT [DF_KhungGio_TrangThai] DEFAULT N'ConTrong',
        [PhienBanDong] rowversion NULL,
        CONSTRAINT [PK_KhungGio] PRIMARY KEY ([MaKhungGio]),
        CONSTRAINT [CK_KhungGio_Loai] CHECK ([LoaiKhungGio] IN (N'DatHen', N'KhungDem')),
        CONSTRAINT [CK_KhungGio_TrangThai] CHECK ([TrangThai] IN (N'ConTrong', N'DaDat', N'TamKhoa')),
        CONSTRAINT [FK_KhungGio_CaTruc_MaCa] FOREIGN KEY ([MaCa]) REFERENCES [CaTruc] ([MaCa]) ON DELETE CASCADE
    );
END;
GO

IF OBJECT_ID(N'[PhieuDatHen]') IS NULL
BEGIN
    CREATE TABLE [PhieuDatHen] (
        [MaPhieuHen] int NOT NULL IDENTITY,
        [MaDatHen] nvarchar(20) NOT NULL,
        [KenhDatLich] nvarchar(30) NOT NULL,
        [LyDoKhamSoBo] nvarchar(500) NULL,
        [ThoiGianTaoPhieu] datetime2 NOT NULL,
        [GuiNhacLich] bit NOT NULL CONSTRAINT [DF_PhieuDatHen_GuiNhacLich] DEFAULT 0,
        [TrangThaiHen] nvarchar(20) NOT NULL,
        [MaBenhNhan] int NOT NULL,
        [MaNguoiTao] int NOT NULL,
        [MaKhungGio] int NOT NULL,
        CONSTRAINT [PK_PhieuDatHen] PRIMARY KEY ([MaPhieuHen]),
        CONSTRAINT [CK_PhieuDatHen_TrangThai] CHECK ([TrangThaiHen] IN (N'ChoXacNhan', N'DaXacNhan', N'DaCheckIn', N'DaKham', N'DaHuy', N'VangHen')),
        CONSTRAINT [FK_PhieuDatHen_BenhNhan_MaBenhNhan] FOREIGN KEY ([MaBenhNhan]) REFERENCES [BenhNhan] ([MaBenhNhan]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PhieuDatHen_KhungGio_MaKhungGio] FOREIGN KEY ([MaKhungGio]) REFERENCES [KhungGio] ([MaKhungGio]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PhieuDatHen_TaiKhoan_MaNguoiTao] FOREIGN KEY ([MaNguoiTao]) REFERENCES [TaiKhoan] ([MaTaiKhoan]) ON DELETE NO ACTION
    );
END;
GO

IF OBJECT_ID(N'[PhieuSoThuTu]') IS NULL
BEGIN
    CREATE TABLE [PhieuSoThuTu] (
        [MaPhieu] int NOT NULL IDENTITY,
        [SoThuTu] int NOT NULL,
        [NgayCapSo] date NOT NULL,
        [LoaiKhach] nvarchar(20) NOT NULL,
        [MucUuTien] int NOT NULL,
        [GioHen] time NULL,
        [ThoiGianCheckIn] datetime2 NOT NULL,
        [ThoiGianGoiSo] datetime2 NULL,
        [ThoiGianBatDauKham] datetime2 NULL,
        [ThoiGianHoanTat] datetime2 NULL,
        [SoLanGoi] int NOT NULL CONSTRAINT [DF_PhieuSTT_SoLanGoi] DEFAULT 0,
        [TrangThaiPhieu] nvarchar(20) NOT NULL,
        [MaPhong] int NOT NULL,
        [MaBenhNhan] int NOT NULL,
        [MaPhieuHen] int NULL,
        CONSTRAINT [PK_PhieuSoThuTu] PRIMARY KEY ([MaPhieu]),
        CONSTRAINT [CK_PhieuSTT_MucUuTien] CHECK ([MucUuTien] IN (1, 2, 3)),
        CONSTRAINT [CK_PhieuSTT_SoLanGoi] CHECK ([SoLanGoi] BETWEEN 0 AND 3),
        CONSTRAINT [CK_PhieuSTT_TrangThai] CHECK ([TrangThaiPhieu] IN (N'DangCho', N'DangGoi', N'DangKham', N'QuaLuot', N'HoanTat')),
        CONSTRAINT [FK_PhieuSoThuTu_BenhNhan_MaBenhNhan] FOREIGN KEY ([MaBenhNhan]) REFERENCES [BenhNhan] ([MaBenhNhan]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PhieuSoThuTu_PhieuDatHen_MaPhieuHen] FOREIGN KEY ([MaPhieuHen]) REFERENCES [PhieuDatHen] ([MaPhieuHen]) ON DELETE SET NULL,
        CONSTRAINT [FK_PhieuSoThuTu_PhongKham_MaPhong] FOREIGN KEY ([MaPhong]) REFERENCES [PhongKham] ([MaPhong]) ON DELETE NO ACTION
    );
END;
GO

-- 3. TẠO INDEX VÀ UNIQUE FILTERED INDEXES
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'UX_BenhNhan_SoDienThoai')
    CREATE UNIQUE INDEX [UX_BenhNhan_SoDienThoai] ON [BenhNhan] ([SoDienThoai]);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'UX_ChuyenKhoa_TenChuyenKhoa')
    CREATE UNIQUE INDEX [UX_ChuyenKhoa_TenChuyenKhoa] ON [ChuyenKhoa] ([TenChuyenKhoa]);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'UX_VaiTro_TenVaiTro')
    CREATE UNIQUE INDEX [UX_VaiTro_TenVaiTro] ON [VaiTro] ([TenVaiTro]);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'IX_PhongKham_MaChuyenKhoa')
    CREATE INDEX [IX_PhongKham_MaChuyenKhoa] ON [PhongKham] ([MaChuyenKhoa]);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'UX_PhongKham_TenPhong')
    CREATE UNIQUE INDEX [UX_PhongKham_TenPhong] ON [PhongKham] ([TenPhong]);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'IX_TaiKhoan_MaVaiTro')
    CREATE INDEX [IX_TaiKhoan_MaVaiTro] ON [TaiKhoan] ([MaVaiTro]);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'UX_TaiKhoan_TenTaiKhoan')
    CREATE UNIQUE INDEX [UX_TaiKhoan_TenTaiKhoan] ON [TaiKhoan] ([TenTaiKhoan]);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'IX_BacSi_MaChuyenKhoa')
    CREATE INDEX [IX_BacSi_MaChuyenKhoa] ON [BacSi] ([MaChuyenKhoa]);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'UX_BacSi_MaTaiKhoan')
    CREATE UNIQUE INDEX [UX_BacSi_MaTaiKhoan] ON [BacSi] ([MaTaiKhoan]);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'UX_CaTruc_BacSi_Ngay_Ca')
    CREATE UNIQUE INDEX [UX_CaTruc_BacSi_Ngay_Ca] ON [CaTruc] ([MaBacSi], [NgayTruc], [CaLamViec]);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'UX_CaTruc_Phong_Ngay_Ca')
    CREATE UNIQUE INDEX [UX_CaTruc_Phong_Ngay_Ca] ON [CaTruc] ([MaPhong], [NgayTruc], [CaLamViec]);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'UX_KhungGio_Ca_GioBatDau')
    CREATE UNIQUE INDEX [UX_KhungGio_Ca_GioBatDau] ON [KhungGio] ([MaCa], [GioBatDau]);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'IX_PhieuDatHen_MaBenhNhan')
    CREATE INDEX [IX_PhieuDatHen_MaBenhNhan] ON [PhieuDatHen] ([MaBenhNhan]);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'IX_PhieuDatHen_MaNguoiTao')
    CREATE INDEX [IX_PhieuDatHen_MaNguoiTao] ON [PhieuDatHen] ([MaNguoiTao]);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'UX_PhieuDatHen_KhungGio_HieuLuc')
    CREATE UNIQUE INDEX [UX_PhieuDatHen_KhungGio_HieuLuc] ON [PhieuDatHen] ([MaKhungGio]) WHERE [TrangThaiHen] <> N'DaHuy';

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'UX_PhieuDatHen_MaDatHen')
    CREATE UNIQUE INDEX [UX_PhieuDatHen_MaDatHen] ON [PhieuDatHen] ([MaDatHen]);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'IX_PhieuSoThuTu_MaBenhNhan')
    CREATE INDEX [IX_PhieuSoThuTu_MaBenhNhan] ON [PhieuSoThuTu] ([MaBenhNhan]);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'IX_PhieuSoThuTu_MaPhong')
    CREATE INDEX [IX_PhieuSoThuTu_MaPhong] ON [PhieuSoThuTu] ([MaPhong]);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = N'UX_PhieuSTT_MaPhieuHen')
    CREATE UNIQUE INDEX [UX_PhieuSTT_MaPhieuHen] ON [PhieuSoThuTu] ([MaPhieuHen]) WHERE [MaPhieuHen] IS NOT NULL;
GO

-- 4. GHI NHẬN MIGRATION HISTORY CHO EF CORE
IF NOT EXISTS (SELECT * FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261119104438_InitialCreate')
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119104438_InitialCreate', N'11.0.1');
END;
GO

-- 5. NẠP DỮ LIỆU DANH MỤC CƠ BẢN (10 chuyên khoa, 20 phòng khám, 37 bác sĩ; chỉ nạp nếu VaiTro rỗng)
IF NOT EXISTS (SELECT 1 FROM [VaiTro])
BEGIN
    -- A. Vai trò
    SET IDENTITY_INSERT [VaiTro] ON;
    INSERT INTO [VaiTro] ([MaVaiTro], [TenVaiTro], [MoTa]) VALUES
    (1, N'Admin', N'Vai trò Admin'),
    (2, N'LeTan', N'Vai trò LeTan'),
    (3, N'BacSi', N'Vai trò BacSi'),
    (4, N'BenhNhan', N'Vai trò BenhNhan');
    SET IDENTITY_INSERT [VaiTro] OFF;

    -- B. Tài khoản mẫu nội bộ (42 tài khoản: admin, letan01, bacsi01..bacsi37, benhnhan01..benhnhan03 - băm BCrypt)
    SET IDENTITY_INSERT [TaiKhoan] ON;
    INSERT INTO [TaiKhoan] ([MaTaiKhoan], [TenTaiKhoan], [MatKhau], [SoDienThoai], [TrangThai], [MaVaiTro]) VALUES
    (1, N'admin', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0900000001', N'HoatDong', 1),
    (2, N'letan01', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0900000002', N'HoatDong', 2),
    (3, N'bacsi01', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0901234561', N'HoatDong', 3),
    (4, N'bacsi02', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0901234562', N'HoatDong', 3),
    (5, N'bacsi03', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0901234563', N'HoatDong', 3),
    (6, N'bacsi04', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0901234564', N'HoatDong', 3),
    (7, N'bacsi05', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0901234565', N'HoatDong', 3),
    (8, N'bacsi06', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0901234566', N'HoatDong', 3),
    (9, N'bacsi07', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0901234567', N'HoatDong', 3),
    (10, N'bacsi08', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0901234568', N'HoatDong', 3),
    (11, N'bacsi09', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0901234569', N'HoatDong', 3),
    (12, N'bacsi10', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0901234570', N'HoatDong', 3),
    (13, N'benhnhan01', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0912345671', N'HoatDong', 4),
    (14, N'benhnhan02', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0912345672', N'HoatDong', 4),
    (15, N'benhnhan03', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0912345673', N'HoatDong', 4),
    (16, N'bacsi11', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100011', N'HoatDong', 3),
    (17, N'bacsi12', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100012', N'HoatDong', 3),
    (18, N'bacsi13', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100013', N'HoatDong', 3),
    (19, N'bacsi14', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100014', N'HoatDong', 3),
    (20, N'bacsi15', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100015', N'HoatDong', 3),
    (21, N'bacsi16', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100016', N'HoatDong', 3),
    (22, N'bacsi17', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100017', N'HoatDong', 3),
    (23, N'bacsi18', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100018', N'HoatDong', 3),
    (24, N'bacsi19', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100019', N'HoatDong', 3),
    (25, N'bacsi20', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100020', N'HoatDong', 3),
    (26, N'bacsi21', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100021', N'HoatDong', 3),
    (27, N'bacsi22', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100022', N'HoatDong', 3),
    (28, N'bacsi23', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100023', N'HoatDong', 3),
    (29, N'bacsi24', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100024', N'HoatDong', 3),
    (30, N'bacsi25', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100025', N'HoatDong', 3),
    (31, N'bacsi26', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100026', N'HoatDong', 3),
    (32, N'bacsi27', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100027', N'HoatDong', 3),
    (33, N'bacsi28', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100028', N'HoatDong', 3),
    (34, N'bacsi29', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100029', N'HoatDong', 3),
    (35, N'bacsi30', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100030', N'HoatDong', 3),
    (36, N'bacsi31', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100031', N'HoatDong', 3),
    (37, N'bacsi32', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100032', N'HoatDong', 3),
    (38, N'bacsi33', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100033', N'HoatDong', 3),
    (39, N'bacsi34', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100034', N'HoatDong', 3),
    (40, N'bacsi35', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100035', N'HoatDong', 3),
    (41, N'bacsi36', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100036', N'HoatDong', 3),
    (42, N'bacsi37', N'$2a$11$VGBjrP9jy39XE7oxmVPW0uc.EGf6ZKSTY0cFeHmyZc9JfLhVtafma', N'0935100037', N'HoatDong', 3);
    SET IDENTITY_INSERT [TaiKhoan] OFF;

    -- C. Chuyên khoa (10 chuyên khoa)
    SET IDENTITY_INSERT [ChuyenKhoa] ON;
    INSERT INTO [ChuyenKhoa] ([MaChuyenKhoa], [TenChuyenKhoa], [MoTa], [TrangThai]) VALUES
    (1, N'Nội tổng quát',      N'Khám và điều trị các bệnh lý nội khoa người lớn, tim mạch, tiêu hóa, hô hấp', N'HoatDong'),
    (2, N'Tai Mũi Họng',       N'Khám, nội soi và điều trị các bệnh lý tai mũi họng người lớn và trẻ em', N'HoatDong'),
    (3, N'Da liễu',            N'Điều trị các bệnh ngoài da, dị ứng, viêm da cơ địa và thẩm mỹ y khoa', N'HoatDong'),
    (4, N'Nhi khoa',           N'Khám, tư vấn dinh dưỡng và điều trị bệnh lý chuyên sâu cho trẻ sơ sinh và trẻ nhỏ', N'HoatDong'),
    (5, N'Tim mạch',           N'Khám, chẩn đoán và điều trị chuyên sâu bệnh lý mạch vành, tăng huyết áp, suy tim và loạn nhịp', N'HoatDong'),
    (6, N'Cơ xương khớp',      N'Thăm khám và phục hồi chức năng các bệnh thoái hóa khớp, thoát vị đĩa đệm, loãng xương', N'HoatDong'),
    (7, N'Tiêu hóa - Gan mật', N'Nội soi tiêu hóa, tầm soát và điều trị các bệnh viêm loét dạ dày, trào ngược, viêm gan', N'HoatDong'),
    (8, N'Sản phụ khoa',       N'Khám thai định kỳ, theo dõi sức khỏe mẹ & bé, tầm soát ung thư phụ khoa định kỳ', N'HoatDong'),
    (9, N'Mắt',                N'Đo khúc xạ, khám và điều trị các tật về mắt, viêm kết mạc, đục thủy tinh thể người lớn', N'HoatDong'),
    (10, N'Răng Hàm Mặt',      N'Khám nha khoa tổng quát, điều trị tủy, nhổ răng khôn, phục hình răng sứ và niềng răng', N'HoatDong');
    SET IDENTITY_INSERT [ChuyenKhoa] OFF;

    -- D. Phòng khám (20 phòng liền kề: mỗi chuyên khoa 2 phòng)
    SET IDENTITY_INSERT [PhongKham] ON;
    INSERT INTO [PhongKham] ([MaPhong], [TenPhong], [ViTri], [MaChuyenKhoa], [TrangThai]) VALUES
    (1,  N'Phòng 1',  N'Tầng 1 - Khu A', 1,  N'HoatDong'),
    (2,  N'Phòng 2',  N'Tầng 1 - Khu A', 1,  N'HoatDong'),
    (3,  N'Phòng 3',  N'Tầng 1 - Khu A', 2,  N'HoatDong'),
    (4,  N'Phòng 4',  N'Tầng 1 - Khu A', 2,  N'HoatDong'),
    (5,  N'Phòng 5',  N'Tầng 1 - Khu A', 3,  N'HoatDong'),
    (6,  N'Phòng 6',  N'Tầng 1 - Khu A', 3,  N'HoatDong'),
    (7,  N'Phòng 7',  N'Tầng 2 - Khu B', 4,  N'HoatDong'),
    (8,  N'Phòng 8',  N'Tầng 2 - Khu B', 4,  N'HoatDong'),
    (9,  N'Phòng 9',  N'Tầng 2 - Khu B', 5,  N'HoatDong'),
    (10, N'Phòng 10', N'Tầng 2 - Khu B', 5,  N'HoatDong'),
    (11, N'Phòng 11', N'Tầng 2 - Khu B', 6,  N'HoatDong'),
    (12, N'Phòng 12', N'Tầng 2 - Khu B', 6,  N'HoatDong'),
    (13, N'Phòng 13', N'Tầng 2 - Khu B', 7,  N'HoatDong'),
    (14, N'Phòng 14', N'Tầng 2 - Khu B', 7,  N'HoatDong'),
    (15, N'Phòng 15', N'Tầng 3 - Khu C', 8,  N'HoatDong'),
    (16, N'Phòng 16', N'Tầng 3 - Khu C', 8,  N'HoatDong'),
    (17, N'Phòng 17', N'Tầng 3 - Khu C', 9,  N'HoatDong'),
    (18, N'Phòng 18', N'Tầng 3 - Khu C', 9,  N'HoatDong'),
    (19, N'Phòng 19', N'Tầng 3 - Khu C', 10, N'HoatDong'),
    (20, N'Phòng 20', N'Tầng 3 - Khu C', 10, N'HoatDong');
    SET IDENTITY_INSERT [PhongKham] OFF;

    -- E. Bác sĩ (37 bác sĩ phân bổ đều 3–5 bác sĩ / chuyên khoa)
    SET IDENTITY_INSERT [BacSi] ON;
    INSERT INTO [BacSi] ([MaBacSi], [HoTenBacSi], [HocVi], [SoDienThoai], [MaChuyenKhoa], [MaTaiKhoan], [TrangThai]) VALUES
    (1,  N'Nguyễn Minh Khôi',     N'BS.CKI',  N'0901234561', 1,  3,  N'HoatDong'),
    (2,  N'Trần Ngọc Hân',        N'ThS.BS',  N'0901234562', 2,  4,  N'HoatDong'),
    (3,  N'Lê Hoàng Phúc',        N'BS.CKI',  N'0901234563', 3,  5,  N'HoatDong'),
    (4,  N'Phạm Thảo Vy',         N'ThS.BS',  N'0901234564', 4,  6,  N'HoatDong'),
    (5,  N'Võ Quốc Bảo',          N'BS.CKII', N'0901234565', 5,  7,  N'HoatDong'),
    (6,  N'Đặng Thùy Trang',      N'ThS.BS',  N'0901234566', 6,  8,  N'HoatDong'),
    (7,  N'Hoàng Trung Kiên',     N'BS.CKI',  N'0901234567', 7,  9,  N'HoatDong'),
    (8,  N'Bùi Lan Phương',       N'BS.CKII', N'0901234568', 8,  10, N'HoatDong'),
    (9,  N'Đoàn Quang Hải',       N'ThS.BS',  N'0901234569', 9,  11, N'HoatDong'),
    (10, N'Ngô Thanh Tâm',        N'BS.CKI',  N'0901234570', 10, 12, N'HoatDong'),
    (11, N'Trần Quốc Tuấn',       N'TS.BS',   N'0935100011', 1,  16, N'HoatDong'),
    (12, N'Lê Ngọc Minh Châu',    N'ThS.BS',  N'0935100012', 1,  17, N'HoatDong'),
    (13, N'Phạm Hoàng Nam',       N'BS.CKI',  N'0935100013', 1,  18, N'HoatDong'),
    (14, N'Võ Thị Thu Hà',        N'BS',      N'0935100014', 1,  19, N'HoatDong'),
    (15, N'Đặng Minh Quân',       N'BS.CKII', N'0935100015', 2,  20, N'HoatDong'),
    (16, N'Huỳnh Ngọc Lan Anh',   N'ThS.BS',  N'0935100016', 2,  21, N'HoatDong'),
    (17, N'Đỗ Gia Khánh',         N'BS.CKI',  N'0935100017', 2,  22, N'HoatDong'),
    (18, N'Bùi Phương Linh',      N'ThS.BS',  N'0935100018', 3,  23, N'HoatDong'),
    (19, N'Nguyễn Hữu Thành',     N'BS.CKI',  N'0935100019', 3,  24, N'HoatDong'),
    (20, N'Trần Thị Thanh Thảo',  N'BS.CKII', N'0935100020', 4,  25, N'HoatDong'),
    (21, N'Lý Minh Hiếu',         N'ThS.BS',  N'0935100021', 4,  26, N'HoatDong'),
    (22, N'Phan Ngọc Bảo Trâm',   N'BS',      N'0935100022', 4,  27, N'HoatDong'),
    (23, N'Vũ Đình Trọng',        N'TS.BS',   N'0935100023', 5,  28, N'HoatDong'),
    (24, N'Ngô Thị Khánh Vy',     N'BS.CKI',  N'0935100024', 5,  29, N'HoatDong'),
    (25, N'Trịnh Quang Huy',      N'ThS.BS',  N'0935100025', 5,  30, N'HoatDong'),
    (26, N'Dương Tấn Tài',        N'BS.CKII', N'0935100026', 6,  31, N'HoatDong'),
    (27, N'Hoàng Mai Phương',     N'BS.CKI',  N'0935100027', 6,  32, N'HoatDong'),
    (28, N'Lâm Đức Anh',          N'TS.BS',   N'0935100028', 7,  33, N'HoatDong'),
    (29, N'Nguyễn Thị Hồng Nhung',N'ThS.BS',  N'0935100029', 7,  34, N'HoatDong'),
    (30, N'Phạm Gia Huy',         N'BS.CKI',  N'0935100030', 7,  35, N'HoatDong'),
    (31, N'Võ Ngọc Bích Tuyền',   N'BS.CKII', N'0935100031', 8,  36, N'HoatDong'),
    (32, N'Đặng Thị Cẩm Tú',      N'ThS.BS',  N'0935100032', 8,  37, N'HoatDong'),
    (33, N'Trần Thanh Tùng',      N'BS.CKI',  N'0935100033', 8,  38, N'HoatDong'),
    (34, N'Lê Văn Hoàng',         N'ThS.BS',  N'0935100034', 9,  39, N'HoatDong'),
    (35, N'Huỳnh Thị Kim Ngân',   N'BS',      N'0935100035', 9,  40, N'HoatDong'),
    (36, N'Nguyễn Nhật Minh',     N'BS.CKI',  N'0935100036', 10, 41, N'HoatDong'),
    (37, N'Bùi Thị Mỹ Duyên',     N'ThS.BS',  N'0935100037', 10, 42, N'HoatDong');
    SET IDENTITY_INSERT [BacSi] OFF;

    -- F. Bệnh nhân mẫu cơ bản (đồng bộ SoLanVangHen qua --reseed hoặc DACN_HTQL_DuLieuMau.sql)
    SET IDENTITY_INSERT [BenhNhan] ON;
    INSERT INTO [BenhNhan] ([MaBenhNhan], [TenBenhNhan], [SoDienThoai], [NamSinh], [GioiTinh], [Email], [SoLanVangHen]) VALUES
    (1, N'Lê Tuấn Anh',        N'0912345671', 1990, N'Nam', N'tuananh.le90@gmail.com',       0),
    (2, N'Trần Minh Châu',     N'0912345672', 1994, N'Nu',  N'minhchau.tran94@gmail.com',    0),
    (3, N'Phạm Đức Thịnh',     N'0912345673', 1985, N'Nam', N'ducthinh.pham85@gmail.com',    0);
    SET IDENTITY_INSERT [BenhNhan] OFF;
END;
GO

PRINT N'Hoàn tất cấu hình Schema và Dữ liệu mẫu chuẩn cho DACN_HTQL!';
GO
