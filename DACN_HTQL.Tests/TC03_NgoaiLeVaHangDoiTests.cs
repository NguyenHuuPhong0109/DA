using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using DACN_HTQL.Models.Entities;
using DACN_HTQL.Services;
using Xunit;

namespace DACN_HTQL.Tests;

public class TC03_NgoaiLeVaHangDoiTests
{
    public TC03_NgoaiLeVaHangDoiTests()
    {
        TestDbFixture.EnsureDatabaseInitializedAsync().Wait();
    }

    // ─────────────────────────────────────────────────────────────
    // 1. Chặn đặt lịch cách hiện tại < 30 phút và chặn hủy khi < 2 giờ
    // ─────────────────────────────────────────────────────────────
    [Fact]
    public void ChanDatLich_CachHienTaiDuoi30Phut()
    {
        using var db = TestDbFixture.CreateContext();
        var datLichService = new DatLichService(db);

        var target15 = DateTime.Now.AddMinutes(15);
        var target45 = DateTime.Now.AddMinutes(45);

        // Cách hiện tại 15 phút (< 30 phút) -> Bị chặn
        var loiDat15 = datLichService.KiemTraThoiDiemDatHen(DateOnly.FromDateTime(target15), TimeOnly.FromDateTime(target15));
        Assert.Equal("Chỉ được đặt lịch trước giờ khám ít nhất 30 phút.", loiDat15);

        // Cách hiện tại 45 phút (>= 30 phút) -> Hợp lệ
        var loiDat45 = datLichService.KiemTraThoiDiemDatHen(DateOnly.FromDateTime(target45), TimeOnly.FromDateTime(target45));
        Assert.Null(loiDat45);
    }

    [Fact]
    public void ChanHuyLich_KhiConDuoi2Gio()
    {
        using var db = TestDbFixture.CreateContext();
        var datLichService = new DatLichService(db);

        // Phiếu hẹn còn 1 giờ nữa là khám (< 2 giờ)
        var target1H = DateTime.Now.AddHours(1);
        var caTruc1H = new CaTruc { NgayTruc = DateOnly.FromDateTime(target1H) };
        var kg1H = new KhungGio { CaTruc = caTruc1H, GioBatDau = TimeOnly.FromDateTime(target1H) };
        var phieu1H = new PhieuDatHen { KhungGio = kg1H, TrangThaiHen = "DaXacNhan" };

        var loiHuy1H = datLichService.KiemTraDieuKienHuy(phieu1H);
        Assert.Equal("Chỉ được hủy lịch trước giờ hẹn ít nhất 2 giờ.", loiHuy1H);

        // Phiếu hẹn còn 3 giờ nữa mới khám (>= 2 giờ)
        var target3H = DateTime.Now.AddHours(3);
        var caTruc3H = new CaTruc { NgayTruc = DateOnly.FromDateTime(target3H) };
        var kg3H = new KhungGio { CaTruc = caTruc3H, GioBatDau = TimeOnly.FromDateTime(target3H) };
        var phieu3H = new PhieuDatHen { KhungGio = kg3H, TrangThaiHen = "DaXacNhan" };

        var loiHuy3H = datLichService.KiemTraDieuKienHuy(phieu3H);
        Assert.Null(loiHuy3H);

        // Phiếu đã hủy trước đó
        var phieuDaHuy = new PhieuDatHen { KhungGio = kg3H, TrangThaiHen = "DaHuy" };
        Assert.Equal("Phiếu hẹn này đã được hủy trước đó.", datLichService.KiemTraDieuKienHuy(phieuDaHuy));

        // Phiếu đã khám / đã check-in
        var phieuDaKham = new PhieuDatHen { KhungGio = kg3H, TrangThaiHen = "DaKham" };
        Assert.Equal("Không thể hủy phiếu hẹn đã check-in hoặc đã khám.", datLichService.KiemTraDieuKienHuy(phieuDaKham));
    }

    // ─────────────────────────────────────────────────────────────
    // 2. Chặn 1 SoDienThoai đặt 2 lịch giao nhau khung giờ trong cùng ngày
    // ─────────────────────────────────────────────────────────────
    [Fact]
    public async Task ChanMotSoDienThoai_Dat2LichTrongCungMotNgay()
    {
        using var db = TestDbFixture.CreateContext();
        var datLichService = new DatLichService(db);
        var bacSi = await db.BacSis.FirstAsync();
        var admin = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "admin");

        int? createdPhongId = null;
        var sdt = "0966" + Random.Shared.Next(100000, 999999);

        try
        {
            var testPhong = new PhongKham
            {
                TenPhong = "Phòng Tạm " + Guid.NewGuid().ToString("N")[..6],
                MaChuyenKhoa = bacSi.MaChuyenKhoa,
                TrangThai = "HoatDong"
            };
            db.PhongKhams.Add(testPhong);
            await db.SaveChangesAsync();
            createdPhongId = testPhong.MaPhong;

            var bn = await datLichService.LayHoacTaoBenhNhanAsync(sdt, "Võ Minh Khang");

            var ngayKham = DateOnly.FromDateTime(DateTime.Today.AddDays(3));
            var ca = new CaTruc
            {
                MaBacSi = bacSi.MaBacSi,
                MaPhong = testPhong.MaPhong,
                NgayTruc = ngayKham,
                CaLamViec = "CaTrung_" + Guid.NewGuid().ToString("N")[..6],
                GioBatDauCa = new TimeOnly(8, 0),
                GioKetThucCa = new TimeOnly(9, 0),
                ThoiLuongMoiKhungGio = 15
            };
            db.CaTrucs.Add(ca);
            await db.SaveChangesAsync();

            var slot1 = new KhungGio { MaCa = ca.MaCa, GioBatDau = new TimeOnly(8, 0), GioKetThuc = new TimeOnly(8, 15), LoaiKhungGio = "DatHen", TrangThai = "ConTrong" };
            var slot2 = new KhungGio { MaCa = ca.MaCa, GioBatDau = new TimeOnly(8, 15), GioKetThuc = new TimeOnly(8, 30), LoaiKhungGio = "DatHen", TrangThai = "ConTrong" };
            db.KhungGios.AddRange(slot1, slot2);
            await db.SaveChangesAsync();

            // Đặt lịch lần 1 ở slot1 thành công
            var (ok1, _, _) = await datLichService.DatLichAsync(
                slot1.MaKhungGio, slot1.PhienBanDong, bn.MaBenhNhan, admin.MaTaiKhoan, "Khám chuyên khoa lần 1", false);
            Assert.True(ok1);

            // Kiểm tra đặt lần 2 ở slot2 cùng ngày -> Bị chặn
            var loiTrung = await datLichService.KiemTraTrungLichAsync(sdt, slot2.MaKhungGio, ngayKham);
            Assert.Equal("Bạn đã có lịch khám khác trong ngày này. Vui lòng hủy lịch cũ hoặc chọn ngày khác.", loiTrung);

            // Thử đặt lịch trực tiếp bằng DatLichAsync cũng phải bị chặn
            var (ok2, loiMsg2, _) = await datLichService.DatLichAsync(
                slot2.MaKhungGio, slot2.PhienBanDong, bn.MaBenhNhan, admin.MaTaiKhoan, "Khám chuyên khoa lần 2", false);
            Assert.False(ok2);
            Assert.Equal("Bạn đã có lịch khám khác trong ngày này. Vui lòng hủy lịch cũ hoặc chọn ngày khác.", loiMsg2);

            // Kiểm tra khác ngày thì không bị chặn
            var ngayKhac = ngayKham.AddDays(1);
            var loiKhacNgay = await datLichService.KiemTraTrungLichAsync(sdt, slot2.MaKhungGio, ngayKhac);
            Assert.Null(loiKhacNgay);
        }
        finally
        {
            await TestDbFixture.CleanupTestDataAsync(createdPhongId, soDienThoais: [sdt]);
        }
    }

    // ─────────────────────────────────────────────────────────────
    // 3. Hủy lịch hợp lệ (>= 2 giờ) phải mở lại KhungGio.TrangThai = "ConTrong"
    // ─────────────────────────────────────────────────────────────
    [Fact]
    public async Task HuyLichHopLe_MoLaiKhungGioConTrong()
    {
        using var db = TestDbFixture.CreateContext();
        var datLichService = new DatLichService(db);
        var bacSi = await db.BacSis.FirstAsync();
        var admin = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "admin");

        int? createdPhongId = null;
        var sdt = "0966" + Random.Shared.Next(100000, 999999);

        try
        {
            var testPhong = new PhongKham
            {
                TenPhong = "Phòng Tạm " + Guid.NewGuid().ToString("N")[..6],
                MaChuyenKhoa = bacSi.MaChuyenKhoa,
                TrangThai = "HoatDong"
            };
            db.PhongKhams.Add(testPhong);
            await db.SaveChangesAsync();
            createdPhongId = testPhong.MaPhong;

            var bn = await datLichService.LayHoacTaoBenhNhanAsync(sdt, "Đỗ Bảo Ngọc");

            // Đặt trước 4 ngày (rất xa thời điểm hiện tại, > 2 giờ)
            var ngayKham = DateOnly.FromDateTime(DateTime.Today.AddDays(4));
            var ca = new CaTruc
            {
                MaBacSi = bacSi.MaBacSi,
                MaPhong = testPhong.MaPhong,
                NgayTruc = ngayKham,
                CaLamViec = "CaHuy_" + Guid.NewGuid().ToString("N")[..6],
                GioBatDauCa = new TimeOnly(14, 0),
                GioKetThucCa = new TimeOnly(14, 15),
                ThoiLuongMoiKhungGio = 15
            };
            db.CaTrucs.Add(ca);
            await db.SaveChangesAsync();

            var slot = new KhungGio { MaCa = ca.MaCa, GioBatDau = new TimeOnly(14, 0), GioKetThuc = new TimeOnly(14, 15), LoaiKhungGio = "DatHen", TrangThai = "ConTrong" };
            db.KhungGios.Add(slot);
            await db.SaveChangesAsync();

            var (ok, loiMsg, phieu) = await datLichService.DatLichAsync(
                slot.MaKhungGio, null, bn.MaBenhNhan, admin.MaTaiKhoan, "Khám tổng quát", false);
            Assert.True(ok, $"Đặt lịch thất bại: {loiMsg}");
            Assert.NotNull(phieu);

            // Sau khi đặt: slot là DaDat
            var slotSauDat = await db.KhungGios.FindAsync(slot.MaKhungGio);
            Assert.Equal("DaDat", slotSauDat!.TrangThai);

            // Thực hiện hủy lịch
            var (okHuy, loiHuy) = await datLichService.HuyLichAsync(phieu.MaPhieuHen, admin.MaTaiKhoan);
            Assert.True(okHuy, $"Hủy lịch lỗi: {loiHuy}");
            Assert.Null(loiHuy);

            // Xác nhận trạng thái sau hủy
            var phieuSauHuy = await db.PhieuDatHens.FindAsync(phieu.MaPhieuHen);
            Assert.Equal("DaHuy", phieuSauHuy!.TrangThaiHen);

            var slotSauHuy = await db.KhungGios.FindAsync(slot.MaKhungGio);
            Assert.Equal("ConTrong", slotSauHuy!.TrangThai);
        }
        finally
        {
            await TestDbFixture.CleanupTestDataAsync(createdPhongId, soDienThoais: [sdt]);
        }
    }

    // ─────────────────────────────────────────────────────────────
    // 4. Thuật toán hàng đợi 3 mức (A > L > W):
    //    - Khách đến sớm (> 15 phút) không nhảy cóc giành lượt
    //    - Khách trễ 16-30 phút bị gán MucUuTien = 2 (prefix L)
    //    - Khách A chưa check-in thì gọi ngay W-xxx (MucUuTien = 3)
    //    - Gọi lại tối đa 3 lần không vượt SoLanGoi = 3
    // ─────────────────────────────────────────────────────────────
    [Fact]
    public async Task HangDoi_KhachDatSomHon15Phut_KhongNhayCoc()
    {
        using var db = TestDbFixture.CreateContext();
        var hangDoiService = new HangDoiService(db);
        var bacSi = await db.BacSis.FirstAsync();
        var today = DateOnly.FromDateTime(DateTime.Today);

        int? createdPhongId = null;
        var sdtA = "0944" + Random.Shared.Next(100000, 999999);
        var sdtW = "0944" + Random.Shared.Next(100000, 999999);

        try
        {
            var testPhong = new PhongKham
            {
                TenPhong = "Phòng Tạm " + Guid.NewGuid().ToString("N")[..6],
                MaChuyenKhoa = bacSi.MaChuyenKhoa,
                TrangThai = "HoatDong"
            };
            db.PhongKhams.Add(testPhong);
            await db.SaveChangesAsync();
            createdPhongId = testPhong.MaPhong;

            var bnA = new BenhNhan { TenBenhNhan = "Trần Quốc Đạt", SoDienThoai = sdtA };
            var bnW = new BenhNhan { TenBenhNhan = "Ngô Gia Bảo", SoDienThoai = sdtW };
            db.BenhNhans.AddRange(bnA, bnW);
            await db.SaveChangesAsync();

            var baseNow = new TimeOnly(9, 0);
            var phieuSTT_A = new PhieuSoThuTu
            {
                SoThuTu = 1,
                NgayCapSo = today,
                LoaiKhach = "DatTruoc",
                MucUuTien = 1,
                GioHen = baseNow.AddMinutes(25),
                ThoiGianCheckIn = DateTime.Today.AddHours(8).AddMinutes(55),
                TrangThaiPhieu = "DangCho",
                MaPhong = testPhong.MaPhong,
                MaBenhNhan = bnA.MaBenhNhan
            };

            var phieuSTT_W = new PhieuSoThuTu
            {
                SoThuTu = 1,
                NgayCapSo = today,
                LoaiKhach = "VangLai",
                MucUuTien = 3,
                GioHen = null,
                ThoiGianCheckIn = DateTime.Today.AddHours(8).AddMinutes(50),
                TrangThaiPhieu = "DangCho",
                MaPhong = testPhong.MaPhong,
                MaBenhNhan = bnW.MaBenhNhan
            };

            db.PhieuSoThuTus.AddRange(phieuSTT_A, phieuSTT_W);
            await db.SaveChangesAsync();

            var result = await hangDoiService.GoiSoTiepTheoAsync(testPhong.MaPhong, baseNow);
            Assert.NotNull(result);
            Assert.Equal(phieuSTT_W.MaPhieu, result.MaPhieu);
            Assert.Equal("W", result.Prefix);
            Assert.Equal("VangLai", result.LoaiKhach);
        }
        finally
        {
            await TestDbFixture.CleanupTestDataAsync(createdPhongId, soDienThoais: [sdtA, sdtW]);
        }
    }

    [Fact]
    public async Task HangDoi_KhachDenTre16Den30Phut_BiGanMucUuTien2_PrefixL()
    {
        using var db = TestDbFixture.CreateContext();
        var hangDoiService = new HangDoiService(db);
        var bacSi = await db.BacSis.FirstAsync();
        var admin = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "admin");
        var today = DateOnly.FromDateTime(DateTime.Today);

        int? createdPhongId = null;
        var sdt = "0933" + Random.Shared.Next(100000, 999999);

        try
        {
            var testPhong = new PhongKham
            {
                TenPhong = "Phòng Tạm " + Guid.NewGuid().ToString("N")[..6],
                MaChuyenKhoa = bacSi.MaChuyenKhoa,
                TrangThai = "HoatDong"
            };
            db.PhongKhams.Add(testPhong);
            await db.SaveChangesAsync();
            createdPhongId = testPhong.MaPhong;

            var bn = new BenhNhan { TenBenhNhan = "Hoàng Hải Yến", SoDienThoai = sdt };
            db.BenhNhans.Add(bn);
            await db.SaveChangesAsync();

            var thoiDiemHenTre20Phut = DateTime.Now.AddMinutes(-20);
            var ngayTrucCaTre = DateOnly.FromDateTime(thoiDiemHenTre20Phut);
            var gioHenTre20Phut = TimeOnly.FromDateTime(thoiDiemHenTre20Phut);
            var gioKetThucCa = gioHenTre20Phut.AddHours(1);
            if (gioKetThucCa <= gioHenTre20Phut) gioKetThucCa = new TimeOnly(23, 59, 59);

            var ca = new CaTruc
            {
                MaBacSi = bacSi.MaBacSi,
                MaPhong = testPhong.MaPhong,
                NgayTruc = ngayTrucCaTre,
                CaLamViec = "CaTre_" + Guid.NewGuid().ToString("N")[..6],
                GioBatDauCa = gioHenTre20Phut,
                GioKetThucCa = gioKetThucCa,
                ThoiLuongMoiKhungGio = 15
            };
            db.CaTrucs.Add(ca);
            await db.SaveChangesAsync();

            var gioKetThucKg = gioHenTre20Phut.AddMinutes(15);
            if (gioKetThucKg <= gioHenTre20Phut) gioKetThucKg = new TimeOnly(23, 59, 59);

            var kg = new KhungGio
            {
                MaCa = ca.MaCa,
                GioBatDau = gioHenTre20Phut,
                GioKetThuc = gioKetThucKg,
                LoaiKhungGio = "DatHen",
                TrangThai = "DaDat"
            };
            db.KhungGios.Add(kg);
            await db.SaveChangesAsync();

            var phieu = new PhieuDatHen
            {
                MaDatHen = $"BK{today:yyMMdd}-{Random.Shared.Next(100, 999):D3}{Random.Shared.Next(10, 99)}",
                KenhDatLich = "Online",
                ThoiGianTaoPhieu = DateTime.Now.AddHours(-2),
                TrangThaiHen = "DaXacNhan",
                MaBenhNhan = bn.MaBenhNhan,
                MaNguoiTao = admin.MaTaiKhoan,
                MaKhungGio = kg.MaKhungGio
            };
            db.PhieuDatHens.Add(phieu);
            await db.SaveChangesAsync();

            var (phieuSTT, err) = await hangDoiService.CheckInDatTruocAsync(phieu.MaPhieuHen, testPhong.MaPhong);
            Assert.Null(err);
            Assert.NotNull(phieuSTT);
            Assert.Equal("DatTruocTre", phieuSTT.LoaiKhach);
            Assert.Equal(2, phieuSTT.MucUuTien);

            var maSTT = HangDoiService.FormatSoThuTu(phieuSTT);
            Assert.True(int.TryParse(maSTT, out var sttSo) && sttSo >= 1,
                $"Số thứ tự phải là số nguyên dương tuần tự, nhận được: '{maSTT}'");
        }
        finally
        {
            await TestDbFixture.CleanupTestDataAsync(createdPhongId, soDienThoais: [sdt]);
        }
    }

    [Fact]
    public async Task HangDoi_KhachDatHenChuaDen_GoiNgayKhachVangLai()
    {
        using var db = TestDbFixture.CreateContext();
        var hangDoiService = new HangDoiService(db);
        var bacSi = await db.BacSis.FirstAsync();

        int? createdPhongId = null;
        var sdtW = "0922" + Random.Shared.Next(100000, 999999);

        try
        {
            var testPhong = new PhongKham
            {
                TenPhong = "Phòng Tạm " + Guid.NewGuid().ToString("N")[..6],
                MaChuyenKhoa = bacSi.MaChuyenKhoa,
                TrangThai = "HoatDong"
            };
            db.PhongKhams.Add(testPhong);
            await db.SaveChangesAsync();
            createdPhongId = testPhong.MaPhong;

            var (phieuW, isNew) = await hangDoiService.CheckInVangLaiAsync(sdtW, testPhong.MaPhong);
            Assert.NotNull(phieuW);
            Assert.Equal("VangLai", phieuW.LoaiKhach);
            Assert.Equal(3, phieuW.MucUuTien);
            Assert.Equal("DangCho", phieuW.TrangThaiPhieu);

            var goiResult = await hangDoiService.GoiSoTiepTheoAsync(testPhong.MaPhong);
            Assert.NotNull(goiResult);
            Assert.Equal(phieuW.MaPhieu, goiResult.MaPhieu);
            Assert.Equal("W", goiResult.Prefix);
            Assert.Equal("DangGoi", goiResult.TrangThaiPhieu);
        }
        finally
        {
            await TestDbFixture.CleanupTestDataAsync(createdPhongId, soDienThoais: [sdtW]);
        }
    }

    [Fact]
    public async Task HangDoi_GoiLaiToiDa3Lan_KhongVuotQua3()
    {
        using var db = TestDbFixture.CreateContext();
        var hangDoiService = new HangDoiService(db);
        var bacSi = await db.BacSis.FirstAsync();

        int? createdPhongId = null;
        var sdtW = "0911" + Random.Shared.Next(100000, 999999);

        try
        {
            var testPhong = new PhongKham
            {
                TenPhong = "Phòng Tạm " + Guid.NewGuid().ToString("N")[..6],
                MaChuyenKhoa = bacSi.MaChuyenKhoa,
                TrangThai = "HoatDong"
            };
            db.PhongKhams.Add(testPhong);
            await db.SaveChangesAsync();
            createdPhongId = testPhong.MaPhong;

            var (phieuW, _) = await hangDoiService.CheckInVangLaiAsync(sdtW, testPhong.MaPhong);

            var call1 = await hangDoiService.GoiSoTiepTheoAsync(testPhong.MaPhong);
            Assert.NotNull(call1);
            Assert.Equal(1, call1.SoLanGoi);

            var recall1 = await hangDoiService.GoiLaiAsync(phieuW.MaPhieu);
            Assert.NotNull(recall1);
            Assert.Equal(2, recall1.SoLanGoi);

            var recall2 = await hangDoiService.GoiLaiAsync(phieuW.MaPhieu);
            Assert.NotNull(recall2);
            Assert.Equal(3, recall2.SoLanGoi);

            var recall3 = await hangDoiService.GoiLaiAsync(phieuW.MaPhieu);
            Assert.Null(recall3);

            var inDb = await db.PhieuSoThuTus.FindAsync(phieuW.MaPhieu);
            Assert.Equal(3, inDb!.SoLanGoi);
        }
        finally
        {
            await TestDbFixture.CleanupTestDataAsync(createdPhongId, soDienThoais: [sdtW]);
        }
    }

    // ─────────────────────────────────────────────────────────────
    // 5. Kiểm tra VangHenService: Quá 30 phút chưa check-in -> VangHen,
    //    cộng SoLanVangHen, bật CoCanhBao = true khi đạt >= 2
    //    (Chạy trong Transaction rollback để không làm bẩn dữ liệu DB thật)
    // ─────────────────────────────────────────────────────────────
    [Fact]
    public async Task VangHenService_Qua30PhutChuaCheckIn_ChuyenVangHen_BatCoCanhBaoKhiDat2Lan()
    {
        using var db = TestDbFixture.CreateContext();
        await using var tx = await db.Database.BeginTransactionAsync();

        var logger = NullLogger<VangHenService>.Instance;
        var vangHenService = new VangHenService(db, logger);
        var bacSi = await db.BacSis.FirstAsync();
        var admin = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "admin");
        var today = DateOnly.FromDateTime(DateTime.Today);

        var testPhong = new PhongKham
        {
            TenPhong = "Phòng Tạm " + Guid.NewGuid().ToString("N")[..6],
            MaChuyenKhoa = bacSi.MaChuyenKhoa,
            TrangThai = "HoatDong"
        };
        db.PhongKhams.Add(testPhong);
        await db.SaveChangesAsync();

        var bn = new BenhNhan
        {
            TenBenhNhan = "Lương Văn Tú",
            SoDienThoai = "0955" + Random.Shared.Next(100000, 999999),
            SoLanVangHen = 1,
            CoCanhBao = false
        };
        db.BenhNhans.Add(bn);
        await db.SaveChangesAsync();

        var thoiDiemHenQuaHan = DateTime.Now.AddMinutes(-45);
        var ngayTrucCaVang = DateOnly.FromDateTime(thoiDiemHenQuaHan);
        var gioHenQuaHan = TimeOnly.FromDateTime(thoiDiemHenQuaHan);
        var gioKetThucCa = gioHenQuaHan.AddHours(1);
        if (gioKetThucCa <= gioHenQuaHan) gioKetThucCa = new TimeOnly(23, 59, 59);

        var ca = new CaTruc
        {
            MaBacSi = bacSi.MaBacSi,
            MaPhong = testPhong.MaPhong,
            NgayTruc = ngayTrucCaVang,
            CaLamViec = "CaVang_" + Guid.NewGuid().ToString("N")[..6],
            GioBatDauCa = gioHenQuaHan,
            GioKetThucCa = gioKetThucCa,
            ThoiLuongMoiKhungGio = 15
        };
        db.CaTrucs.Add(ca);
        await db.SaveChangesAsync();

        var gioKetThucKg = gioHenQuaHan.AddMinutes(15);
        if (gioKetThucKg <= gioHenQuaHan) gioKetThucKg = new TimeOnly(23, 59, 59);

        var kg = new KhungGio
        {
            MaCa = ca.MaCa,
            GioBatDau = gioHenQuaHan,
            GioKetThuc = gioKetThucKg,
            LoaiKhungGio = "DatHen",
            TrangThai = "DaDat"
        };
        db.KhungGios.Add(kg);
        await db.SaveChangesAsync();

        var phieu = new PhieuDatHen
        {
            MaDatHen = $"BK{today:yyMMdd}-{Random.Shared.Next(100, 999):D3}{Random.Shared.Next(10, 99)}",
            KenhDatLich = "Online",
            ThoiGianTaoPhieu = DateTime.Now.AddHours(-3),
            TrangThaiHen = "DaXacNhan",
            MaBenhNhan = bn.MaBenhNhan,
            MaNguoiTao = admin.MaTaiKhoan,
            MaKhungGio = kg.MaKhungGio
        };
        db.PhieuDatHens.Add(phieu);
        await db.SaveChangesAsync();

        // Chạy tiến trình quét vắng hẹn
        var (soVang, _) = await vangHenService.QuetVaXuLyAsync();
        Assert.True(soVang >= 1, "Phải quét được ít nhất 1 phiếu vắng hẹn");

        var phieuSauQuet = await db.PhieuDatHens.FindAsync(phieu.MaPhieuHen);
        Assert.Equal("VangHen", phieuSauQuet!.TrangThaiHen);

        var bnSauQuet = await db.BenhNhans.FindAsync(bn.MaBenhNhan);
        Assert.NotNull(bnSauQuet);
        Assert.Equal(2, bnSauQuet.SoLanVangHen);
        Assert.True(bnSauQuet.CoCanhBao, "Bệnh nhân có 2 lần vắng hẹn phải được bật cờ CoCanhBao = true");

        await tx.RollbackAsync();
    }

    // ─────────────────────────────────────────────────────────────
    // 6. Kiểm tra ưu tiên A > L > W và hoàn SoLanVangHen khi khôi phục
    // ─────────────────────────────────────────────────────────────
    [Fact]
    public async Task GoiSoTiepTheo_UuTienDatTruocTre_TruocVangLai()
    {
        using var db = TestDbFixture.CreateContext();
        var hangDoiService = new HangDoiService(db);
        var bacSi = await db.BacSis.FirstAsync();
        var admin = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "admin");
        var today = DateOnly.FromDateTime(DateTime.Today);

        int? createdPhongId = null;
        var sdtW = "0915" + Random.Shared.Next(100000, 999999);
        var sdtL = "0916" + Random.Shared.Next(100000, 999999);

        try
        {
            var testPhong = new PhongKham
            {
                TenPhong = "Phòng Tạm " + Guid.NewGuid().ToString("N")[..6],
                MaChuyenKhoa = bacSi.MaChuyenKhoa,
                TrangThai = "HoatDong"
            };
            db.PhongKhams.Add(testPhong);
            await db.SaveChangesAsync();
            createdPhongId = testPhong.MaPhong;

            // 1. Khách vãng lai W check-in sớm hơn
            var (phieuW, _) = await hangDoiService.CheckInVangLaiAsync(sdtW, testPhong.MaPhong);
            phieuW.ThoiGianCheckIn = DateTime.Now.AddMinutes(-10);
            await db.SaveChangesAsync();
            Assert.Equal(3, phieuW.MucUuTien);

            // 2. Khách đặt trước trễ 20 phút (L) check-in sau
            var bnL = new BenhNhan
            {
                TenBenhNhan = "Đinh Thùy Dương",
                SoDienThoai = sdtL
            };
            db.BenhNhans.Add(bnL);
            await db.SaveChangesAsync();

            var thoiDiemHenTre20Phut = DateTime.Now.AddMinutes(-20);
            var ngayTrucL = DateOnly.FromDateTime(thoiDiemHenTre20Phut);
            var gioHenL = TimeOnly.FromDateTime(thoiDiemHenTre20Phut);
            var gioKetThucCa = gioHenL.AddHours(1);
            if (gioKetThucCa <= gioHenL) gioKetThucCa = new TimeOnly(23, 59, 59);

            var ca = new CaTruc
            {
                MaBacSi = bacSi.MaBacSi,
                MaPhong = testPhong.MaPhong,
                NgayTruc = ngayTrucL,
                CaLamViec = "CaLW_" + Guid.NewGuid().ToString("N")[..6],
                GioBatDauCa = gioHenL,
                GioKetThucCa = gioKetThucCa,
                ThoiLuongMoiKhungGio = 15
            };
            db.CaTrucs.Add(ca);
            await db.SaveChangesAsync();

            var gioKetThucKg = gioHenL.AddMinutes(15);
            if (gioKetThucKg <= gioHenL) gioKetThucKg = new TimeOnly(23, 59, 59);

            var kg = new KhungGio
            {
                MaCa = ca.MaCa,
                GioBatDau = gioHenL,
                GioKetThuc = gioKetThucKg,
                LoaiKhungGio = "DatHen",
                TrangThai = "DaDat"
            };
            db.KhungGios.Add(kg);
            await db.SaveChangesAsync();

            var phieuHen = new PhieuDatHen
            {
                MaDatHen = $"BK{today:yyMMdd}-{Random.Shared.Next(100, 999):D3}{Random.Shared.Next(10, 99)}",
                KenhDatLich = "Online",
                ThoiGianTaoPhieu = DateTime.Now.AddHours(-2),
                TrangThaiHen = "DaXacNhan",
                MaBenhNhan = bnL.MaBenhNhan,
                MaNguoiTao = admin.MaTaiKhoan,
                MaKhungGio = kg.MaKhungGio
            };
            db.PhieuDatHens.Add(phieuHen);
            await db.SaveChangesAsync();

            var (phieuL, errL) = await hangDoiService.CheckInDatTruocAsync(phieuHen.MaPhieuHen, testPhong.MaPhong);
            Assert.Null(errL);
            Assert.NotNull(phieuL);
            Assert.Equal("DatTruocTre", phieuL.LoaiKhach);
            Assert.Equal(2, phieuL.MucUuTien);

            var call1 = await hangDoiService.GoiSoTiepTheoAsync(testPhong.MaPhong);
            Assert.NotNull(call1);
            Assert.Equal(phieuL.MaPhieu, call1.MaPhieu);
            Assert.Equal("L", call1.Prefix);
            Assert.Equal("DatTruocTre", call1.LoaiKhach);

            var blockedCall = await hangDoiService.GoiSoTiepTheoAsync(testPhong.MaPhong);
            Assert.NotNull(blockedCall);
            Assert.False(string.IsNullOrEmpty(blockedCall.ErrorMessage));

            await hangDoiService.QuaLuotAsync(call1.MaPhieu);

            var call2 = await hangDoiService.GoiSoTiepTheoAsync(testPhong.MaPhong);
            Assert.NotNull(call2);
            Assert.Equal(phieuW.MaPhieu, call2.MaPhieu);
            Assert.Equal("W", call2.Prefix);
            Assert.Equal("VangLai", call2.LoaiKhach);
        }
        finally
        {
            await TestDbFixture.CleanupTestDataAsync(createdPhongId, soDienThoais: [sdtW, sdtL]);
        }
    }

    [Fact]
    public async Task KhoiPhucHangCho_HoanLaiSoLanVangHen()
    {
        using var db = TestDbFixture.CreateContext();
        var hangDoiService = new HangDoiService(db);
        var bacSi = await db.BacSis.FirstAsync();
        var admin = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "admin");
        var today = DateOnly.FromDateTime(DateTime.Today);

        int? createdPhongId = null;
        var sdt = "0917" + Random.Shared.Next(100000, 999999);

        try
        {
            var testPhong = new PhongKham
            {
                TenPhong = "Phòng Tạm " + Guid.NewGuid().ToString("N")[..6],
                MaChuyenKhoa = bacSi.MaChuyenKhoa,
                TrangThai = "HoatDong"
            };
            db.PhongKhams.Add(testPhong);
            await db.SaveChangesAsync();
            createdPhongId = testPhong.MaPhong;

            var bn = new BenhNhan
            {
                TenBenhNhan = "Cao Minh Triết",
                SoDienThoai = sdt,
                SoLanVangHen = 0
            };
            db.BenhNhans.Add(bn);
            await db.SaveChangesAsync();

            var thoiDiemHen = DateTime.Now.AddMinutes(-5);
            var ngayTruc = DateOnly.FromDateTime(thoiDiemHen);
            var gioHen = TimeOnly.FromDateTime(thoiDiemHen);
            var gioKetThucCa = gioHen.AddHours(1);
            if (gioKetThucCa <= gioHen) gioKetThucCa = new TimeOnly(23, 59, 59);

            var ca = new CaTruc
            {
                MaBacSi = bacSi.MaBacSi,
                MaPhong = testPhong.MaPhong,
                NgayTruc = ngayTruc,
                CaLamViec = "CaKP_" + Guid.NewGuid().ToString("N")[..6],
                GioBatDauCa = gioHen,
                GioKetThucCa = gioKetThucCa,
                ThoiLuongMoiKhungGio = 15
            };
            db.CaTrucs.Add(ca);
            await db.SaveChangesAsync();

            var gioKetThucKg = gioHen.AddMinutes(15);
            if (gioKetThucKg <= gioHen) gioKetThucKg = new TimeOnly(23, 59, 59);

            var kg = new KhungGio
            {
                MaCa = ca.MaCa,
                GioBatDau = gioHen,
                GioKetThuc = gioKetThucKg,
                LoaiKhungGio = "DatHen",
                TrangThai = "DaDat"
            };
            db.KhungGios.Add(kg);
            await db.SaveChangesAsync();

            var phieuHen = new PhieuDatHen
            {
                MaDatHen = $"BK{today:yyMMdd}-{Random.Shared.Next(100, 999):D3}{Random.Shared.Next(10, 99)}",
                KenhDatLich = "Online",
                ThoiGianTaoPhieu = DateTime.Now.AddHours(-2),
                TrangThaiHen = "DaXacNhan",
                MaBenhNhan = bn.MaBenhNhan,
                MaNguoiTao = admin.MaTaiKhoan,
                MaKhungGio = kg.MaKhungGio
            };
            db.PhieuDatHens.Add(phieuHen);
            await db.SaveChangesAsync();

            var (phieuSTT, errCi) = await hangDoiService.CheckInDatTruocAsync(phieuHen.MaPhieuHen, testPhong.MaPhong);
            Assert.Null(errCi);
            Assert.NotNull(phieuSTT);

            var callRes = await hangDoiService.GoiSoTiepTheoAsync(testPhong.MaPhong);
            Assert.NotNull(callRes);

            var errQl = await hangDoiService.QuaLuotAsync(phieuSTT.MaPhieu);
            Assert.Null(errQl);

            var phieuSauQl = await db.PhieuDatHens.FindAsync(phieuHen.MaPhieuHen);
            var bnSauQl = await db.BenhNhans.FindAsync(bn.MaBenhNhan);
            Assert.Equal("VangHen", phieuSauQl!.TrangThaiHen);
            Assert.Equal(1, bnSauQl!.SoLanVangHen);

            var errKp = await hangDoiService.KhoiPhucHangChoAsync(phieuSTT.MaPhieu);
            Assert.Null(errKp);

            var sttSauKp = await db.PhieuSoThuTus.FindAsync(phieuSTT.MaPhieu);
            var phieuSauKp = await db.PhieuDatHens.FindAsync(phieuHen.MaPhieuHen);
            var bnSauKp = await db.BenhNhans.FindAsync(bn.MaBenhNhan);

            Assert.Equal("DangCho", sttSauKp!.TrangThaiPhieu);
            Assert.Equal(3, sttSauKp.MucUuTien);
            Assert.Equal(0, sttSauKp.SoLanGoi);
            Assert.Equal("DaCheckIn", phieuSauKp!.TrangThaiHen);
            Assert.Equal(0, bnSauKp!.SoLanVangHen);
        }
        finally
        {
            await TestDbFixture.CleanupTestDataAsync(createdPhongId, soDienThoais: [sdt]);
        }
    }

    [Fact]
    public async Task DatLich_BenhNhanCoCanhBao_TuDongDaXacNhan_VaGiuCoCanhBao()
    {
        using var db = TestDbFixture.CreateContext();
        var datLichService = new DatLichService(db);
        var caTrucService = new CaTrucService(db);
        var sdt = "0997766554";
        int? createdPhongId = null;

        try
        {
            var bacSi = await db.BacSis.FirstAsync();
            var admin = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "admin");
            var phong = new PhongKham
            {
                TenPhong = "PhongTestCB_" + Guid.NewGuid().ToString("N")[..6],
                ViTri = "Tầng 1",
                MaChuyenKhoa = bacSi.MaChuyenKhoa,
                TrangThai = "HoatDong"
            };
            db.PhongKhams.Add(phong);
            await db.SaveChangesAsync();
            createdPhongId = phong.MaPhong;

            var bn = new BenhNhan
            {
                TenBenhNhan = "Trần Cảnh Báo",
                SoDienThoai = sdt,
                NamSinh = 1991,
                GioiTinh = "Nam",
                SoLanVangHen = 2
            };
            db.BenhNhans.Add(bn);
            await db.SaveChangesAsync();

            var bnReload = await db.BenhNhans.AsNoTracking().FirstAsync(b => b.MaBenhNhan == bn.MaBenhNhan);
            Assert.True(bnReload.CoCanhBao);

            var ca = new CaTruc
            {
                MaBacSi = bacSi.MaBacSi,
                MaPhong = phong.MaPhong,
                NgayTruc = DateOnly.FromDateTime(DateTime.Today.AddDays(2)),
                CaLamViec = "CaCB_" + Guid.NewGuid().ToString("N")[..6],
                GioBatDauCa = new TimeOnly(8, 0),
                GioKetThucCa = new TimeOnly(10, 0),
                ThoiLuongMoiKhungGio = 15
            };
            db.CaTrucs.Add(ca);
            await db.SaveChangesAsync();

            var slots = caTrucService.SinhKhungGio(ca, tanSuatKhungDem: 3);
            db.KhungGios.AddRange(slots);
            await db.SaveChangesAsync();

            var slot = slots.First(s => s.LoaiKhungGio == "DatHen");
            var (ok, loiMsg, phieu) = await datLichService.DatLichAsync(
                slot.MaKhungGio, slot.PhienBanDong, bn.MaBenhNhan, admin.MaTaiKhoan, "Khám kiểm tra", false);

            Assert.True(ok, loiMsg);
            Assert.NotNull(phieu);
            Assert.Equal("DaXacNhan", phieu!.TrangThaiHen);
            Assert.True((await db.BenhNhans.AsNoTracking().FirstAsync(b => b.MaBenhNhan == bn.MaBenhNhan)).CoCanhBao);
        }
        finally
        {
            await TestDbFixture.CleanupTestDataAsync(createdPhongId, soDienThoais: [sdt]);
        }
    }

    [Fact]
    public async Task LeTan_LichSuBenhNhan_TraVeDuLichSuTheoThuTuMoiNhat()
    {
        using var db = TestDbFixture.CreateContext();
        var hangDoiService = new HangDoiService(db);
        var controller = new DACN_HTQL.Controllers.LeTanController(db, hangDoiService);

        var bnCanhBao = await db.BenhNhans.FirstAsync(b => b.SoDienThoai == "0988000101");
        var res = await controller.LichSuBenhNhan(bnCanhBao.MaBenhNhan);
        var jsonRes = Assert.IsType<Microsoft.AspNetCore.Mvc.JsonResult>(res);

        var json = System.Text.Json.JsonSerializer.Serialize(jsonRes.Value);
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var root = doc.RootElement;

        var bnNode = root.GetProperty("benhNhan");
        int reportedVang = bnNode.GetProperty("soLanVangHen").GetInt32();
        Assert.True(reportedVang >= 2);

        var lichSu = root.GetProperty("lichSu").EnumerateArray().ToList();
        Assert.True(lichSu.Count >= 4);

        var statuses = lichSu.Select(x => x.GetProperty("trangThaiHen").GetString()).ToList();
        Assert.Equal(statuses.Count(s => s == "VangHen"), reportedVang);
        Assert.Equal(bnCanhBao.SoLanVangHen, reportedVang);
        Assert.All(lichSu, x => Assert.True(x.TryGetProperty("laHomNay", out _)));
        Assert.Contains("VangHen", statuses);
        Assert.Contains("DaKham", statuses);
        Assert.Contains("DaHuy", statuses);

        var warnPatients = await db.BenhNhans.AsNoTracking().Where(b => b.CoCanhBao).ToListAsync();
        Assert.NotEmpty(warnPatients);
        foreach (var wp in warnPatients)
        {
            int actualVang = await db.PhieuDatHens.CountAsync(p => p.MaBenhNhan == wp.MaBenhNhan && p.TrangThaiHen == "VangHen");
            Assert.Equal(actualVang, wp.SoLanVangHen);
        }

        var dates = lichSu
            .Select(x => DateOnly.ParseExact(x.GetProperty("ngayKham").GetString()!, "dd/MM/yyyy"))
            .ToList();
        for (int i = 1; i < dates.Count; i++)
        {
            Assert.True(dates[i - 1] >= dates[i], "Lịch sử phải sắp xếp ngày mới nhất lên đầu.");
        }
    }

    [Fact]
    public async Task LeTan_HuyLichThuCong_CoLyDo_ChuyenDaHuy_MoLaiKhungGio_VaLuuLyDo()
    {
        using var db = TestDbFixture.CreateContext();
        var datLichService = new DatLichService(db);
        var now = DateTime.Now;
        var todayDate = DateOnly.FromDateTime(now);
        var bacSi = await db.BacSis.FirstAsync(b => !db.CaTrucs.Any(c => c.MaBacSi == b.MaBacSi && c.NgayTruc == todayDate));
        var leTan = await db.TaiKhoans.Include(t => t.VaiTro)
            .FirstAsync(t => t.VaiTro.TenVaiTro == "LeTan");

        int? createdPhongId = null;
        var sdt = "0966" + Random.Shared.Next(100000, 999999);

        try
        {
            var testPhong = new PhongKham
            {
                TenPhong = "Phòng Tạm " + Guid.NewGuid().ToString("N")[..6],
                MaChuyenKhoa = bacSi.MaChuyenKhoa,
                TrangThai = "HoatDong"
            };
            db.PhongKhams.Add(testPhong);
            await db.SaveChangesAsync();
            createdPhongId = testPhong.MaPhong;

            var ca = new CaTruc
            {
                MaBacSi = bacSi.MaBacSi,
                MaPhong = testPhong.MaPhong,
                NgayTruc = DateOnly.FromDateTime(now),
                CaLamViec = "Sang",
                GioBatDauCa = TimeOnly.FromDateTime(now.AddMinutes(30)),
                GioKetThucCa = TimeOnly.FromDateTime(now.AddMinutes(90)),
                ThoiLuongMoiKhungGio = 15,
                TrangThaiCa = "MoKham"
            };
            db.CaTrucs.Add(ca);
            await db.SaveChangesAsync();

            var slot = new KhungGio
            {
                MaCa = ca.MaCa,
                GioBatDau = TimeOnly.FromDateTime(now.AddMinutes(45)),
                GioKetThuc = TimeOnly.FromDateTime(now.AddMinutes(60)),
                LoaiKhungGio = "DatHen",
                TrangThai = "ConTrong"
            };
            db.KhungGios.Add(slot);
            await db.SaveChangesAsync();

            var bn = await datLichService.LayHoacTaoBenhNhanAsync(sdt, "Trần Thị Hủy Lịch", 1995, "Nu", null);
            var (okDat, loiDat, phieu) = await datLichService.DatLichAsync(
                slot.MaKhungGio, slot.PhienBanDong, bn.MaBenhNhan, leTan.MaTaiKhoan, "Khám tổng quát", false);
            Assert.True(okDat, loiDat);
            Assert.NotNull(phieu);

            var (okHuy, loiHuy) = await datLichService.HuyLichThuCongAsync(
                phieu!.MaPhieuHen, leTan.MaTaiKhoan, "Khách báo bận qua điện thoại");
            Assert.True(okHuy, loiHuy);

            var phieuSau = await db.PhieuDatHens.AsNoTracking().FirstAsync(p => p.MaPhieuHen == phieu.MaPhieuHen);
            var slotSau = await db.KhungGios.AsNoTracking().FirstAsync(k => k.MaKhungGio == slot.MaKhungGio);
            Assert.Equal("DaHuy", phieuSau.TrangThaiHen);
            Assert.Equal("ConTrong", slotSau.TrangThai);
            Assert.Contains("Lý do hủy: Khách báo bận qua điện thoại", phieuSau.LyDoKhamSoBo);
        }
        finally
        {
            await TestDbFixture.CleanupTestDataAsync(createdPhongId, soDienThoais: [sdt]);
        }
    }

    [Fact]
    public async Task LeTan_HuyLichThuCong_ThieuLyDo_HoacDaCheckIn_BiChan()
    {
        using var db = TestDbFixture.CreateContext();
        var datLichService = new DatLichService(db);
        var hangDoiService = new HangDoiService(db);
        var now = DateTime.Now;
        var todayDate = DateOnly.FromDateTime(now);
        var bacSi = await db.BacSis
            .OrderByDescending(b => b.MaBacSi)
            .FirstAsync(b => !db.CaTrucs.Any(c => c.MaBacSi == b.MaBacSi && c.NgayTruc == todayDate));
        var leTan = await db.TaiKhoans.Include(t => t.VaiTro)
            .FirstAsync(t => t.VaiTro.TenVaiTro == "LeTan");

        int? createdPhongId = null;
        var sdt = "0967" + Random.Shared.Next(100000, 999999);

        try
        {
            var testPhong = new PhongKham
            {
                TenPhong = "Phòng Tạm " + Guid.NewGuid().ToString("N")[..6],
                MaChuyenKhoa = bacSi.MaChuyenKhoa,
                TrangThai = "HoatDong"
            };
            db.PhongKhams.Add(testPhong);
            await db.SaveChangesAsync();
            createdPhongId = testPhong.MaPhong;

            var ca = new CaTruc
            {
                MaBacSi = bacSi.MaBacSi,
                MaPhong = testPhong.MaPhong,
                NgayTruc = DateOnly.FromDateTime(now),
                CaLamViec = "Chieu",
                GioBatDauCa = TimeOnly.FromDateTime(now.AddMinutes(30)),
                GioKetThucCa = TimeOnly.FromDateTime(now.AddMinutes(90)),
                ThoiLuongMoiKhungGio = 15,
                TrangThaiCa = "MoKham"
            };
            db.CaTrucs.Add(ca);
            await db.SaveChangesAsync();

            var slot = new KhungGio
            {
                MaCa = ca.MaCa,
                GioBatDau = TimeOnly.FromDateTime(now.AddMinutes(45)),
                GioKetThuc = TimeOnly.FromDateTime(now.AddMinutes(60)),
                LoaiKhungGio = "DatHen",
                TrangThai = "ConTrong"
            };
            db.KhungGios.Add(slot);
            await db.SaveChangesAsync();

            var bn = await datLichService.LayHoacTaoBenhNhanAsync(sdt, "Lê Văn Chặn Hủy", 1991, "Nam", null);
            var (okDat, loiDat, phieu) = await datLichService.DatLichAsync(
                slot.MaKhungGio, slot.PhienBanDong, bn.MaBenhNhan, leTan.MaTaiKhoan, "Khám nội", false);
            Assert.True(okDat, loiDat);

            var (okBlank, loiBlank) = await datLichService.HuyLichThuCongAsync(phieu!.MaPhieuHen, leTan.MaTaiKhoan, "   ");
            Assert.False(okBlank);
            Assert.False(string.IsNullOrWhiteSpace(loiBlank));

            var (phieuCi, loiCi) = await hangDoiService.CheckInDatTruocAsync(phieu.MaPhieuHen, testPhong.MaPhong);
            Assert.NotNull(phieuCi);
            Assert.Null(loiCi);

            var (okCheckedIn, loiCheckedIn) = await datLichService.HuyLichThuCongAsync(
                phieu.MaPhieuHen, leTan.MaTaiKhoan, "Khách đổi ý");
            Assert.False(okCheckedIn);
            Assert.False(string.IsNullOrWhiteSpace(loiCheckedIn));
        }
        finally
        {
            await TestDbFixture.CleanupTestDataAsync(createdPhongId, soDienThoais: [sdt]);
        }
    }

    [Fact]
    public async Task VangHenService_ChayQuet2LanLienTiep_KhongCongTrungSoLanVangHen()
    {
        using var db = TestDbFixture.CreateContext();
        var vangHenService = new VangHenService(db, NullLogger<VangHenService>.Instance);
        var thoiDiemHen = DateTime.Now.AddMinutes(-45);
        var ngayHen = DateOnly.FromDateTime(thoiDiemHen);
        var bacSi = await db.BacSis.FirstAsync(b => !db.CaTrucs.Any(c => c.MaBacSi == b.MaBacSi && c.NgayTruc == ngayHen));
        var admin = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "admin");

        int? createdPhongId = null;
        var sdt = "0956" + Random.Shared.Next(100000, 999999);

        try
        {
            var testPhong = new PhongKham
            {
                TenPhong = "Phòng Tạm " + Guid.NewGuid().ToString("N")[..6],
                MaChuyenKhoa = bacSi.MaChuyenKhoa,
                TrangThai = "HoatDong"
            };
            db.PhongKhams.Add(testPhong);
            await db.SaveChangesAsync();
            createdPhongId = testPhong.MaPhong;

            var bn = new BenhNhan
            {
                TenBenhNhan = "Trịnh Văn Lũy Đẳng",
                SoDienThoai = sdt,
                SoLanVangHen = 0
            };
            db.BenhNhans.Add(bn);
            await db.SaveChangesAsync();

            var gioHen = TimeOnly.FromDateTime(thoiDiemHen);
            var gioKetThucCa = gioHen.AddHours(1);
            if (gioKetThucCa <= gioHen) gioKetThucCa = new TimeOnly(23, 59, 59);
            var ca = new CaTruc
            {
                MaBacSi = bacSi.MaBacSi,
                MaPhong = testPhong.MaPhong,
                NgayTruc = ngayHen,
                CaLamViec = "Sang",
                GioBatDauCa = gioHen,
                GioKetThucCa = gioKetThucCa,
                ThoiLuongMoiKhungGio = 15,
                TrangThaiCa = "MoKham"
            };
            db.CaTrucs.Add(ca);
            await db.SaveChangesAsync();

            var gioKetThucKg = gioHen.AddMinutes(15);
            if (gioKetThucKg <= gioHen) gioKetThucKg = new TimeOnly(23, 59, 59);
            var kg = new KhungGio
            {
                MaCa = ca.MaCa,
                GioBatDau = gioHen,
                GioKetThuc = gioKetThucKg,
                LoaiKhungGio = "DatHen",
                TrangThai = "DaDat"
            };
            db.KhungGios.Add(kg);
            await db.SaveChangesAsync();

            var phieu = new PhieuDatHen
            {
                MaDatHen = $"BK{ngayHen:yyMMdd}-{Random.Shared.Next(100, 999):D3}{Random.Shared.Next(10, 99)}",
                KenhDatLich = "Online",
                ThoiGianTaoPhieu = DateTime.Now.AddHours(-3),
                TrangThaiHen = "DaXacNhan",
                MaBenhNhan = bn.MaBenhNhan,
                MaNguoiTao = admin.MaTaiKhoan,
                MaKhungGio = kg.MaKhungGio
            };
            db.PhieuDatHens.Add(phieu);
            await db.SaveChangesAsync();

            var (soVang1, _) = await vangHenService.QuetVaXuLyAsync();
            Assert.True(soVang1 >= 1);

            var (soVang2, _) = await vangHenService.QuetVaXuLyAsync();
            Assert.Equal(0, soVang2);

            var bnSau = await db.BenhNhans.AsNoTracking().FirstAsync(b => b.MaBenhNhan == bn.MaBenhNhan);
            var phieuSau = await db.PhieuDatHens.AsNoTracking().FirstAsync(p => p.MaPhieuHen == phieu.MaPhieuHen);
            Assert.Equal("VangHen", phieuSau.TrangThaiHen);
            Assert.Equal(1, bnSau.SoLanVangHen);
        }
        finally
        {
            await TestDbFixture.CleanupTestDataAsync(createdPhongId, soDienThoais: [sdt]);
        }
    }

    [Fact]
    public async Task CaTrucService_ChanLechChuyenKhoa_VaChongLanGio()
    {
        using var db = TestDbFixture.CreateContext();
        var caTrucSvc = new CaTrucService(db);
        var bacSi = await db.BacSis.FirstAsync();
        var phongKhacKhoa = await db.PhongKhams.FirstAsync(p => p.MaChuyenKhoa != bacSi.MaChuyenKhoa);
        var phongCungKhoa = await db.PhongKhams.FirstAsync(p => p.MaChuyenKhoa == bacSi.MaChuyenKhoa);
        var ngayXa = DateOnly.FromDateTime(DateTime.Today.AddDays(45));

        var errKhoa = await caTrucSvc.KiemTraTrungCaAsync(
            bacSi.MaBacSi, phongKhacKhoa.MaPhong, ngayXa, "Sang",
            gioBatDauCa: new TimeOnly(8, 0), gioKetThucCa: new TimeOnly(11, 0));
        Assert.False(string.IsNullOrWhiteSpace(errKhoa));

        CaTruc? createdCa = null;
        try
        {
            createdCa = new CaTruc
            {
                MaBacSi = bacSi.MaBacSi,
                MaPhong = phongCungKhoa.MaPhong,
                NgayTruc = ngayXa,
                CaLamViec = "Sang",
                GioBatDauCa = new TimeOnly(8, 0),
                GioKetThucCa = new TimeOnly(11, 0),
                ThoiLuongMoiKhungGio = 15,
                TrangThaiCa = "MoKham"
            };
            db.CaTrucs.Add(createdCa);
            await db.SaveChangesAsync();

            var errChongLan = await caTrucSvc.KiemTraTrungCaAsync(
                bacSi.MaBacSi, phongCungKhoa.MaPhong, ngayXa, "Chieu",
                gioBatDauCa: new TimeOnly(10, 0), gioKetThucCa: new TimeOnly(13, 0));
            Assert.False(string.IsNullOrWhiteSpace(errChongLan));
        }
        finally
        {
            if (createdCa != null)
            {
                var reload = await db.CaTrucs.FindAsync(createdCa.MaCa);
                if (reload != null)
                {
                    db.CaTrucs.Remove(reload);
                    await db.SaveChangesAsync();
                }
            }
        }
    }

    [Fact]
    public async Task HangDoi_KhachVangLaiChoQua45Phut_DuocNangUuTienChongDoiLuot()
    {
        using var db = TestDbFixture.CreateContext();
        var hangDoiService = new HangDoiService(db);
        var bacSi = await db.BacSis.FirstAsync();
        var today = DateOnly.FromDateTime(DateTime.Today);

        int? createdPhongId = null;
        var sdtW = "0971" + Random.Shared.Next(100000, 999999);
        var sdtA = "0972" + Random.Shared.Next(100000, 999999);

        try
        {
            var testPhong = new PhongKham
            {
                TenPhong = "Phòng Tạm " + Guid.NewGuid().ToString("N")[..6],
                MaChuyenKhoa = bacSi.MaChuyenKhoa,
                TrangThai = "HoatDong"
            };
            db.PhongKhams.Add(testPhong);
            await db.SaveChangesAsync();
            createdPhongId = testPhong.MaPhong;

            var (phieuW, _) = await hangDoiService.CheckInVangLaiAsync(sdtW, testPhong.MaPhong, "Khách Đợi Lâu");
            phieuW.ThoiGianCheckIn = today.ToDateTime(new TimeOnly(9, 10));
            await db.SaveChangesAsync();

            var bnA = new BenhNhan { TenBenhNhan = "Khách Đặt Hẹn A", SoDienThoai = sdtA };
            db.BenhNhans.Add(bnA);
            await db.SaveChangesAsync();

            int maxStt = await db.PhieuSoThuTus.Where(p => p.NgayCapSo == today).Select(p => (int?)p.SoThuTu).MaxAsync() ?? 0;
            var phieuA = new PhieuSoThuTu
            {
                SoThuTu = maxStt + 1,
                NgayCapSo = today,
                LoaiKhach = "DatTruoc",
                MucUuTien = 1,
                GioHen = new TimeOnly(10, 5),
                ThoiGianCheckIn = today.ToDateTime(new TimeOnly(9, 55)),
                TrangThaiPhieu = "DangCho",
                MaPhong = testPhong.MaPhong,
                MaBenhNhan = bnA.MaBenhNhan
            };
            db.PhieuSoThuTus.Add(phieuA);
            await db.SaveChangesAsync();

            var call1 = await hangDoiService.GoiSoTiepTheoAsync(testPhong.MaPhong, mockGioHienTai: new TimeOnly(10, 0));
            Assert.NotNull(call1);
            Assert.Equal(phieuW.MaPhieu, call1!.MaPhieu);
            Assert.Equal("VangLai", call1.LoaiKhach);
        }
        finally
        {
            await TestDbFixture.CleanupTestDataAsync(createdPhongId, soDienThoais: [sdtW, sdtA]);
        }
    }

    [Fact]
    public async Task HangDoi_NgoaiLeKhanCap_DuocGoiDauTien()
    {
        using var db = TestDbFixture.CreateContext();
        var hangDoiService = new HangDoiService(db);
        var bacSi = await db.BacSis.FirstAsync();
        var today = DateOnly.FromDateTime(DateTime.Today);

        int? createdPhongId = null;
        var sdtW = "0973" + Random.Shared.Next(100000, 999999);
        var sdtA = "0974" + Random.Shared.Next(100000, 999999);
        var sdtKc = "0975" + Random.Shared.Next(100000, 999999);

        try
        {
            var testPhong = new PhongKham
            {
                TenPhong = "Phòng Tạm " + Guid.NewGuid().ToString("N")[..6],
                MaChuyenKhoa = bacSi.MaChuyenKhoa,
                TrangThai = "HoatDong"
            };
            db.PhongKhams.Add(testPhong);
            await db.SaveChangesAsync();
            createdPhongId = testPhong.MaPhong;

            var (phieuW, _) = await hangDoiService.CheckInVangLaiAsync(sdtW, testPhong.MaPhong, "Khách Đợi 50p");
            phieuW.ThoiGianCheckIn = today.ToDateTime(new TimeOnly(9, 10));
            await db.SaveChangesAsync();

            var bnA = new BenhNhan { TenBenhNhan = "Khách Hẹn A", SoDienThoai = sdtA };
            db.BenhNhans.Add(bnA);
            await db.SaveChangesAsync();

            int maxStt = await db.PhieuSoThuTus.Where(p => p.NgayCapSo == today).Select(p => (int?)p.SoThuTu).MaxAsync() ?? 0;
            db.PhieuSoThuTus.Add(new PhieuSoThuTu
            {
                SoThuTu = maxStt + 1,
                NgayCapSo = today,
                LoaiKhach = "DatTruoc",
                MucUuTien = 1,
                GioHen = new TimeOnly(10, 5),
                ThoiGianCheckIn = today.ToDateTime(new TimeOnly(9, 55)),
                TrangThaiPhieu = "DangCho",
                MaPhong = testPhong.MaPhong,
                MaBenhNhan = bnA.MaBenhNhan
            });
            await db.SaveChangesAsync();

            var (phieuKc, _) = await hangDoiService.CheckInVangLaiAsync(sdtKc, testPhong.MaPhong, "Bệnh Nhân Khẩn Cấp", khanCap: true);
            Assert.Equal("KhanCap", phieuKc.LoaiKhach);
            Assert.Equal(1, phieuKc.MucUuTien);

            var call1 = await hangDoiService.GoiSoTiepTheoAsync(testPhong.MaPhong, mockGioHienTai: new TimeOnly(10, 0));
            Assert.NotNull(call1);
            Assert.Equal(phieuKc.MaPhieu, call1!.MaPhieu);
            Assert.Equal("KhanCap", call1.LoaiKhach);
        }
        finally
        {
            await TestDbFixture.CleanupTestDataAsync(createdPhongId, soDienThoais: [sdtW, sdtA, sdtKc]);
        }
    }
}
