using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DACN_HTQL.Controllers;
using DACN_HTQL.Models.ViewModels;
using DACN_HTQL.Services;
using Xunit;

namespace DACN_HTQL.Tests;

public class TC06_DaBacSiChuyenKhoaTests
{
    public TC06_DaBacSiChuyenKhoaTests()
    {
        TestDbFixture.EnsureDatabaseInitializedAsync().Wait();
    }

    [Fact]
    public async Task MoiChuyenKhoa_PhaiCoTu3Den5BacSi_VaDuLieuDuyNhat()
    {
        using var db = TestDbFixture.CreateContext();

        var chuyenKhoas = await db.ChuyenKhoas
            .Include(ck => ck.BacSis.Where(b => b.TrangThai == "HoatDong"))
                .ThenInclude(b => b.TaiKhoan)
            .Where(ck => ck.TrangThai == "HoatDong")
            .ToListAsync();

        Assert.Equal(10, chuyenKhoas.Count);

        foreach (var ck in chuyenKhoas)
        {
            Assert.InRange(ck.BacSis.Count, 3, 5);
        }

        var allBacSi = await db.BacSis
            .Include(b => b.TaiKhoan)
            .Where(b => b.TrangThai == "HoatDong")
            .ToListAsync();

        Assert.All(allBacSi, b =>
        {
            Assert.False(string.IsNullOrWhiteSpace(b.HoTenBacSi));
            Assert.False(string.IsNullOrWhiteSpace(b.SoDienThoai));
            Assert.NotNull(b.TaiKhoan);
            Assert.False(string.IsNullOrWhiteSpace(b.TaiKhoan!.TenTaiKhoan));
            Assert.DoesNotContain("Test", b.HoTenBacSi, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Demo", b.HoTenBacSi, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Bác sĩ A", b.HoTenBacSi, StringComparison.OrdinalIgnoreCase);
        });

        Assert.Equal(allBacSi.Count, allBacSi.Select(b => b.HoTenBacSi).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(allBacSi.Count, allBacSi.Select(b => b.SoDienThoai).Distinct().Count());
        Assert.Equal(allBacSi.Count, allBacSi.Select(b => b.MaTaiKhoan).Distinct().Count());
        Assert.Equal(allBacSi.Count, allBacSi.Select(b => b.TaiKhoan!.TenTaiKhoan).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public async Task TaiKhoanBacSiMoi_DangNhapThanhCong_VaDungVaiTroRBAC()
    {
        using var db = TestDbFixture.CreateContext();

        var roleBacSi = await db.VaiTros.FirstAsync(v => v.TenVaiTro == "BacSi");
        var extraAccounts = await db.TaiKhoans
            .Where(t => t.MaVaiTro == roleBacSi.MaVaiTro && t.TenTaiKhoan.StartsWith("bacsi") && t.TenTaiKhoan != "bacsi01" && t.TenTaiKhoan != "bacsi02" && t.TenTaiKhoan != "bacsi03" && t.TenTaiKhoan != "bacsi04" && t.TenTaiKhoan != "bacsi05" && t.TenTaiKhoan != "bacsi06" && t.TenTaiKhoan != "bacsi07" && t.TenTaiKhoan != "bacsi08" && t.TenTaiKhoan != "bacsi09" && t.TenTaiKhoan != "bacsi10")
            .OrderBy(t => t.TenTaiKhoan)
            .ToListAsync();

        Assert.True(extraAccounts.Count >= 20);
        foreach (var tk in extraAccounts)
        {
            Assert.Equal(roleBacSi.MaVaiTro, tk.MaVaiTro);
            Assert.Equal("HoatDong", tk.TrangThai);
            Assert.True(BCrypt.Net.BCrypt.Verify("123456", tk.MatKhau));
        }
    }

    [Fact]
    public async Task CaTrucBacSiMoi_KhongTrungPhongVaGio_VaChiaKhungGioTyLe31()
    {
        using var db = TestDbFixture.CreateContext();

        var allCaTrucs = await db.CaTrucs
            .Include(c => c.KhungGios)
            .Include(c => c.BacSi)
                .ThenInclude(b => b.TaiKhoan)
            .ToListAsync();

        var groups = allCaTrucs.GroupBy(c => (c.MaPhong, c.NgayTruc));
        foreach (var g in groups)
        {
            var sorted = g.OrderBy(c => c.GioBatDauCa).ToList();
            for (int i = 1; i < sorted.Count; i++)
            {
                Assert.True(sorted[i - 1].GioKetThucCa <= sorted[i].GioBatDauCa,
                    $"Trùng giờ tại Phòng {g.Key.MaPhong} ngày {g.Key.NgayTruc}");
            }
        }

        var extraCas = allCaTrucs
            .Where(c => c.BacSi.TaiKhoan != null && c.BacSi.TaiKhoan.TenTaiKhoan.Length == 7 &&
                        string.Compare(c.BacSi.TaiKhoan.TenTaiKhoan, "bacsi11", StringComparison.Ordinal) >= 0)
            .ToList();

        Assert.NotEmpty(extraCas);
        foreach (var ca in extraCas)
        {
            var orderedSlots = ca.KhungGios.OrderBy(k => k.GioBatDau).ToList();
            Assert.NotEmpty(orderedSlots);
            for (int i = 0; i < orderedSlots.Count; i++)
            {
                var expectedType = ((i + 1) % 4 == 0) ? "KhungDem" : "DatHen";
                Assert.Equal(expectedType, orderedSlots[i].LoaiKhungGio);
            }
        }
    }

    [Fact]
    public async Task DatLich_VoiBacSiMoi_ThanhCong_VaChuyenKhungGioSangDaDat()
    {
        using var db = TestDbFixture.CreateContext();
        var datLichService = new DatLichService(db);
        var sdtTest = "0998877661";
        int? createdPhieuHenId = null;
        int? bookedSlotId = null;

        try
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var minTodayTime = TimeOnly.FromDateTime(DateTime.Now.AddMinutes(30));

            var bsMoi = await db.BacSis
                .Include(b => b.TaiKhoan)
                .FirstAsync(b => b.TaiKhoan != null && b.TaiKhoan.TenTaiKhoan == "bacsi11");

            var slot = await db.KhungGios
                .Include(k => k.CaTruc)
                .Where(k => k.CaTruc.MaBacSi == bsMoi.MaBacSi
                         && k.LoaiKhungGio == "DatHen"
                         && k.TrangThai == "ConTrong"
                         && (k.CaTruc.NgayTruc > today || (k.CaTruc.NgayTruc == today && k.GioBatDau >= minTodayTime)))
                .OrderBy(k => k.CaTruc.NgayTruc)
                .ThenBy(k => k.GioBatDau)
                .FirstAsync();

            var admin = await db.TaiKhoans.FirstAsync(t => t.TenTaiKhoan == "admin");
            var bn = await datLichService.LayHoacTaoBenhNhanAsync(sdtTest, "Nguyễn Văn Hùng", 1992, "Nam", "hung.nguyen92@example.com");

            var (ok, loiMsg, phieu) = await datLichService.DatLichAsync(
                slot.MaKhungGio,
                slot.PhienBanDong,
                bn.MaBenhNhan,
                admin.MaTaiKhoan,
                "Khám kiểm tra sức khỏe với bác sĩ mới",
                guiNhacLich: false);

            Assert.True(ok, $"Đặt lịch thất bại: {loiMsg}");
            Assert.NotNull(phieu);
            Assert.StartsWith("BK", phieu!.MaDatHen);

            createdPhieuHenId = phieu.MaPhieuHen;
            bookedSlotId = slot.MaKhungGio;

            var updatedSlot = await db.KhungGios.AsNoTracking().FirstAsync(k => k.MaKhungGio == slot.MaKhungGio);
            Assert.Equal("DaDat", updatedSlot.TrangThai);
        }
        finally
        {
            if (createdPhieuHenId.HasValue)
            {
                var p = await db.PhieuDatHens.FindAsync(createdPhieuHenId.Value);
                if (p != null) db.PhieuDatHens.Remove(p);
            }
            if (bookedSlotId.HasValue)
            {
                var s = await db.KhungGios.FindAsync(bookedSlotId.Value);
                if (s != null) s.TrangThai = "ConTrong";
            }
            await db.SaveChangesAsync();
            await TestDbFixture.CleanupTestDataAsync(soDienThoais: [sdtTest]);
        }
    }

    [Fact]
    public async Task BacSiMoi_CoLapDuLieuTheoPhong_VaKhongGoiNhamPhongKhac()
    {
        using var db = TestDbFixture.CreateContext();
        var hangDoiService = new HangDoiService(db);

        var bs11 = await db.BacSis
            .Include(b => b.TaiKhoan)
            .FirstAsync(b => b.TaiKhoan != null && b.TaiKhoan.TenTaiKhoan == "bacsi11");

        var controller = new BacSiController(db, hangDoiService);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, bs11.MaTaiKhoan.ToString()),
                    new Claim(ClaimTypes.Name, bs11.TaiKhoan!.TenTaiKhoan),
                    new Claim(ClaimTypes.Role, "BacSi")
                }, "mock"))
            }
        };

        var res = await controller.LichSuCa(0);
        var view = Assert.IsType<ViewResult>(res);
        var caList = Assert.IsAssignableFrom<List<DACN_HTQL.Models.Entities.CaTruc>>(view.Model);

        Assert.NotEmpty(caList);
        Assert.All(caList, c => Assert.Equal(bs11.MaBacSi, c.MaBacSi));

        var indexRes = await controller.Index();
        var indexView = Assert.IsType<ViewResult>(indexRes);
        var vm = Assert.IsType<BacSiDashboardVM>(indexView.Model);
        Assert.Equal(bs11.HoTenBacSi, vm.HoTenBacSi);
    }
}
