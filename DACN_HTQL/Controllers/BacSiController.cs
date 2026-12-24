using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using DACN_HTQL.Data;
using DACN_HTQL.Hubs;
using DACN_HTQL.Models.ViewModels;
using DACN_HTQL.Services;

namespace DACN_HTQL.Controllers;

[Authorize(Roles = "BacSi")]
public class BacSiController : Controller
{
    private readonly ClinicDbContext _db;
    private readonly HangDoiService  _hangDoi;
    private readonly IHubContext<ClinicRealtimeHub>? _hub;

    public BacSiController(ClinicDbContext db, HangDoiService hangDoi, IHubContext<ClinicRealtimeHub>? hub = null)
    {
        _db      = db;
        _hangDoi = hangDoi;
        _hub     = hub;
    }

    private Task NotifyChangedAsync() =>
        _hub != null ? _hub.Clients.All.SendAsync("ClinicDataChanged") : Task.CompletedTask;

    private static string AnSdt(string sdt) =>
        sdt.Length < 7 ? sdt : sdt[..3] + "***" + sdt[^3..];

    // ══════════════════════════════════════════════════════════════
    //  DASHBOARD — Ca trực hôm nay
    // ══════════════════════════════════════════════════════════════
    public async Task<IActionResult> Index()
    {
        ViewData["Title"]      = "Phòng khám của tôi";
        ViewData["ActiveMenu"] = "BacSi";

        int maTaiKhoan = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var bacSi = await _db.BacSis
            .FirstOrDefaultAsync(b => b.MaTaiKhoan == maTaiKhoan);

        if (bacSi == null) return Forbid();

        var today = DateOnly.FromDateTime(DateTime.Today);

        // Lấy ca trực hôm nay
        var caTrucs = await _db.CaTrucs
            .Include(c => c.PhongKham)
                .ThenInclude(pk => pk.ChuyenKhoa)
            .Include(c => c.KhungGios)
            .Where(c => c.MaBacSi == bacSi.MaBacSi && c.NgayTruc == today)
            .OrderBy(c => c.GioBatDauCa)
            .ToListAsync();

        var maCaList = caTrucs.Select(c => c.MaCa).ToList();
        var maPhongList = caTrucs.Select(c => c.MaPhong).Distinct().ToList();

        // Phiếu đặt hẹn hôm nay trong phòng bác sĩ
        var phieus = await _db.PhieuDatHens
            .Include(p => p.BenhNhan)
            .Include(p => p.KhungGio)
            .Include(p => p.PhieuSoThuTu)
            .Where(p => maCaList.Contains(p.KhungGio.MaCa)
                     && p.TrangThaiHen != "DaHuy"
                     && p.TrangThaiHen != "VangHen")
            .ToListAsync();

        var caTrucVMs = new List<BacSiCaTrucVM>();
        foreach (var ca in caTrucs)
        {
            var phieuTrongCa = phieus
                .Where(p => p.KhungGio.MaCa == ca.MaCa)
                .OrderBy(p => p.KhungGio.GioBatDau)
                .ToList();

            caTrucVMs.Add(new BacSiCaTrucVM
            {
                MaCa         = ca.MaCa,
                CaLamViec    = ca.CaLamViec,
                GioBatDauCa  = ca.GioBatDauCa,
                GioKetThucCa = ca.GioKetThucCa,
                TenPhong     = ca.PhongKham.TenPhong,
                TrangThaiCa  = ca.TrangThaiCa,
                BenhNhans    = phieuTrongCa.Select(p => new BenhNhanTrongCaVM
                {
                    MaPhieuHen        = p.MaPhieuHen,
                    MaDatHen          = p.MaDatHen,
                    TenBenhNhan       = p.BenhNhan.TenBenhNhan,
                    SoDienThoaiAnPhan = AnSdt(p.BenhNhan.SoDienThoai),
                    NamSinh           = p.BenhNhan.NamSinh,
                    GioiTinh          = p.BenhNhan.GioiTinh,
                    CoCanhBao         = p.BenhNhan.CoCanhBao,
                    LyDoKhamSoBo      = p.LyDoKhamSoBo,
                    GioBatDau         = p.KhungGio.GioBatDau,
                    TrangThaiHen      = p.TrangThaiHen,
                    SoThuTu           = p.PhieuSoThuTu?.SoThuTu,
                    TrangThaiPhieu    = p.PhieuSoThuTu?.TrangThaiPhieu,
                }).ToList(),
            });
        }

        // Hàng đợi thực tế (PhieuSoThuTu) của phòng bác sĩ hôm nay (4 nhóm: A cửa sổ 15p > L > W/Khôi phục > A sớm)
        var hangDoiPhong = new Dictionary<int, List<HangDoiPhieuVM>>();
        foreach (var maPhong in maPhongList)
        {
            var dsRaw = await _db.PhieuSoThuTus
                .Include(p => p.BenhNhan)
                .Where(p => p.MaPhong == maPhong
                         && p.NgayCapSo == today
                         && p.TrangThaiPhieu != "HoanTat"
                         && p.TrangThaiPhieu != "QuaLuot")
                .ToListAsync();

            var ds = HangDoiService.SapXepHangDoi(dsRaw);
            var gioDuKienMap = await _hangDoi.TinhGioHenDuKienTheoPhongAsync(maPhong, today);

            hangDoiPhong[maPhong] = ds.Select(p => new HangDoiPhieuVM
            {
                MaPhieu        = p.MaPhieu,
                SoThuTu        = HangDoiService.FormatSoThuTu(p),
                TenBenhNhan    = p.BenhNhan?.TenBenhNhan ?? "",
                TrangThaiPhieu = p.TrangThaiPhieu,
                GioHen         = p.GioHen.HasValue
                    ? p.GioHen.Value.ToString(@"HH\:mm")
                    : (gioDuKienMap.TryGetValue(p.MaPhieu, out var dk) ? dk.ToString(@"HH\:mm") : null),
                LaGioDuKien    = !p.GioHen.HasValue && gioDuKienMap.ContainsKey(p.MaPhieu),
                SoLanGoi       = p.SoLanGoi,
                MucUuTien      = p.MucUuTien,
                LoaiKhach      = p.LoaiKhach,
            }).ToList();
        }

        ViewBag.HangDoiPhong    = hangDoiPhong;
        ViewBag.MaPhongList     = maPhongList;
        ViewBag.TenPhongMap      = caTrucs
            .DistinctBy(c => c.MaPhong)
            .ToDictionary(c => c.MaPhong, c => c.PhongKham.TenPhong);
        ViewBag.TenChuyenKhoaMap = caTrucs
            .DistinctBy(c => c.MaPhong)
            .ToDictionary(c => c.MaPhong, c => c.PhongKham.ChuyenKhoa?.TenChuyenKhoa ?? "");

        var vm = new BacSiDashboardVM
        {
            HoTenBacSi    = bacSi.HoTenBacSi,
            HocVi         = bacSi.HocVi,
            NgayHomNay    = today,
            CaTrucsHomNay = caTrucVMs,
            TongBenhNhan  = caTrucVMs.Sum(c => c.BenhNhans.Count),
            SoChoXacNhan  = caTrucVMs.Sum(c => c.BenhNhans.Count(b => b.TrangThaiHen == "ChoXacNhan")),
            SoDaKham      = caTrucVMs.Sum(c => c.BenhNhans.Count(b => b.TrangThaiHen == "DaKham")),
        };

        return View(vm);
    }

    // ══════════════════════════════════════════════════════════════
    //  AJAX: Gọi số tiếp theo
    // ══════════════════════════════════════════════════════════════
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GoiSoTiepTheo(int maPhong)
    {
        var result = await _hangDoi.GoiSoTiepTheoAsync(maPhong);
        if (result == null)
            return Json(new { ok = false, message = "Không còn bệnh nhân nào đang chờ." });
        if (!string.IsNullOrEmpty(result.ErrorMessage))
            return Json(new { ok = false, message = result.ErrorMessage });

        await NotifyChangedAsync();
        return Json(new
        {
            ok             = true,
            maPhieu        = result.MaPhieu,
            soThuTu        = result.SoThuTu,
            maSoThuTu      = result.MaSoThuTu,
            mucUuTien      = result.MucUuTien,
            tenBenhNhan    = result.TenBenhNhan,
            tenPhong       = result.TenPhong,
            tenChuyenKhoa  = result.TenChuyenKhoa,
            soLanGoi       = result.SoLanGoi,
            trangThaiPhieu = result.TrangThaiPhieu,
        });
    }

    // ══════════════════════════════════════════════════════════════
    //  AJAX: Gọi lại (Recall)
    // ══════════════════════════════════════════════════════════════
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GoiLai(int maPhieu)
    {
        var result = await _hangDoi.GoiLaiAsync(maPhieu);
        if (result == null)
            return Json(new { ok = false, message = "Đã gọi đủ 3 lần. Vui lòng chọn Qua lượt." });

        await NotifyChangedAsync();
        return Json(new
        {
            ok             = true,
            maPhieu        = result.MaPhieu,
            soThuTu        = result.SoThuTu,
            maSoThuTu      = result.MaSoThuTu,
            mucUuTien      = result.MucUuTien,
            tenBenhNhan    = result.TenBenhNhan,
            tenPhong       = result.TenPhong,
            tenChuyenKhoa  = result.TenChuyenKhoa,
            soLanGoi       = result.SoLanGoi,
            trangThaiPhieu = result.TrangThaiPhieu,
        });
    }

    // ══════════════════════════════════════════════════════════════
    //  AJAX: Bắt đầu khám
    // ══════════════════════════════════════════════════════════════
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BatDauKham(int maPhieu)
    {
        var p = await _db.PhieuSoThuTus.Include(x => x.PhieuDatHen)
            .FirstOrDefaultAsync(x => x.MaPhieu == maPhieu);
        if (p == null) return Json(new { ok = false, message = "Phiếu không tồn tại." });
        if (p.TrangThaiPhieu != "DangGoi")
            return Json(new { ok = false, message = "Chỉ có thể bắt đầu khám khi bệnh nhân đang được gọi." });

        p.TrangThaiPhieu     = "DangKham";
        p.ThoiGianBatDauKham = DateTime.Now;
        await _db.SaveChangesAsync();
        await NotifyChangedAsync();
        return Json(new { ok = true, trangThaiPhieu = p.TrangThaiPhieu });
    }

    // ══════════════════════════════════════════════════════════════
    //  AJAX: Hoàn tất khám
    // ══════════════════════════════════════════════════════════════
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HoanTat(int maPhieu)
    {
        var p = await _db.PhieuSoThuTus.Include(x => x.PhieuDatHen)
            .FirstOrDefaultAsync(x => x.MaPhieu == maPhieu);
        if (p == null) return Json(new { ok = false, message = "Phiếu không tồn tại." });
        if (p.TrangThaiPhieu != "DangKham")
            return Json(new { ok = false, message = "Chỉ có thể hoàn tất khi bệnh nhân đang trong phòng khám." });

        p.TrangThaiPhieu  = "HoanTat";
        p.ThoiGianHoanTat = DateTime.Now;
        if (p.PhieuDatHen != null)
            p.PhieuDatHen.TrangThaiHen = "DaKham";
        await _db.SaveChangesAsync();
        await NotifyChangedAsync();
        return Json(new { ok = true, trangThaiPhieu = p.TrangThaiPhieu });
    }

    // ══════════════════════════════════════════════════════════════
    //  AJAX: Qua lượt
    // ══════════════════════════════════════════════════════════════
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuaLuot(int maPhieu)
    {
        var error = await _hangDoi.QuaLuotAsync(maPhieu);
        if (error != null) return Json(new { ok = false, message = error });
        await NotifyChangedAsync();
        return Json(new { ok = true });
    }

    // ══════════════════════════════════════════════════════════════
    //  AJAX: Polling trạng thái hàng đợi phòng (mỗi 10s)
    // ══════════════════════════════════════════════════════════════
    [HttpGet]
    public async Task<IActionResult> LayHangDoi(int maPhong)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var dsRaw = await _db.PhieuSoThuTus
            .Include(p => p.BenhNhan)
            .Where(p => p.MaPhong == maPhong
                     && p.NgayCapSo == today
                     && p.TrangThaiPhieu != "HoanTat"
                     && p.TrangThaiPhieu != "QuaLuot")
            .ToListAsync();

        var gioDuKienMap = await _hangDoi.TinhGioHenDuKienTheoPhongAsync(maPhong, today);
        var ds = HangDoiService.SapXepHangDoi(dsRaw)
            .Select(p => new
            {
                p.MaPhieu,
                SoThuTu        = HangDoiService.FormatSoThuTu(p),
                TenBenhNhan    = p.BenhNhan != null ? p.BenhNhan.TenBenhNhan : "",
                p.TrangThaiPhieu,
                GioHen         = p.GioHen != null
                    ? p.GioHen.Value.ToString(@"HH\:mm")
                    : (gioDuKienMap.TryGetValue(p.MaPhieu, out var dk) ? dk.ToString(@"HH\:mm") : null),
                LaGioDuKien    = p.GioHen == null && gioDuKienMap.ContainsKey(p.MaPhieu),
                p.SoLanGoi,
                p.MucUuTien,
                p.LoaiKhach,
            })
            .ToList();

        return Json(ds);
    }

    // ══════════════════════════════════════════════════════════════
    //  Xác nhận phiếu ChoXacNhan → DaXacNhan (Bác sĩ)
    // ══════════════════════════════════════════════════════════════
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhanPhieu(int maPhieuHen)
    {
        var phieu = await _db.PhieuDatHens
            .FirstOrDefaultAsync(p => p.MaPhieuHen == maPhieuHen);

        if (phieu != null && phieu.TrangThaiHen == "ChoXacNhan")
        {
            phieu.TrangThaiHen = "DaXacNhan";
            await _db.SaveChangesAsync();
            await NotifyChangedAsync();
            TempData["SuccessMessage"] = $"Đã xác nhận phiếu {phieu.MaDatHen}.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> TrangThaiRealtime()
    {
        int maTaiKhoan = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var bacSi = await _db.BacSis.FirstOrDefaultAsync(b => b.MaTaiKhoan == maTaiKhoan);
        if (bacSi == null) return Forbid();

        var today = DateOnly.FromDateTime(DateTime.Today);
        var caTrucs = await _db.CaTrucs
            .Include(c => c.PhongKham).ThenInclude(pk => pk.ChuyenKhoa)
            .Where(c => c.MaBacSi == bacSi.MaBacSi && c.NgayTruc == today)
            .OrderBy(c => c.GioBatDauCa)
            .ToListAsync();

        var maCaList = caTrucs.Select(c => c.MaCa).ToList();
        var maPhongList = caTrucs.Select(c => c.MaPhong).Distinct().ToList();

        var phieus = await _db.PhieuDatHens
            .Include(p => p.BenhNhan)
            .Include(p => p.KhungGio)
            .Include(p => p.PhieuSoThuTu)
            .Where(p => maCaList.Contains(p.KhungGio.MaCa)
                     && p.TrangThaiHen != "DaHuy"
                     && p.TrangThaiHen != "VangHen")
            .ToListAsync();

        var phongs = new List<object>();
        foreach (var mp in maPhongList)
        {
            var pk = caTrucs.First(c => c.MaPhong == mp).PhongKham;
            var dsRaw = await _db.PhieuSoThuTus
                .Include(p => p.BenhNhan)
                .Where(p => p.MaPhong == mp
                         && p.NgayCapSo == today
                         && p.TrangThaiPhieu != "HoanTat"
                         && p.TrangThaiPhieu != "QuaLuot")
                .ToListAsync();

            var ds = HangDoiService.SapXepHangDoi(dsRaw);
            var gioDuKienMap = await _hangDoi.TinhGioHenDuKienTheoPhongAsync(mp, today);
            var dg = ds.FirstOrDefault(p => p.TrangThaiPhieu == "DangGoi");
            var dk = ds.FirstOrDefault(p => p.TrangThaiPhieu == "DangKham");

            phongs.Add(new
            {
                maPhong = mp,
                tenPhong = pk.TenPhong,
                tenChuyenKhoa = pk.ChuyenKhoa?.TenChuyenKhoa ?? "",
                choCount = ds.Count(p => p.TrangThaiPhieu == "DangCho"),
                dangGoi = dg == null ? null : new
                {
                    maPhieu = dg.MaPhieu,
                    soThuTu = HangDoiService.FormatSoThuTu(dg),
                    tenBenhNhan = dg.BenhNhan?.TenBenhNhan ?? "",
                    soLanGoi = dg.SoLanGoi
                },
                dangKham = dk == null ? null : new
                {
                    maPhieu = dk.MaPhieu,
                    soThuTu = HangDoiService.FormatSoThuTu(dk),
                    tenBenhNhan = dk.BenhNhan?.TenBenhNhan ?? ""
                },
                hangDoi = ds.Select(p => new
                {
                    maPhieu = p.MaPhieu,
                    soThuTu = HangDoiService.FormatSoThuTu(p),
                    tenBenhNhan = p.BenhNhan?.TenBenhNhan ?? "",
                    trangThaiPhieu = p.TrangThaiPhieu,
                    gioHen = p.GioHen.HasValue
                        ? p.GioHen.Value.ToString(@"HH\:mm")
                        : (gioDuKienMap.TryGetValue(p.MaPhieu, out var gdk) ? gdk.ToString(@"HH\:mm") : null),
                    laGioDuKien = !p.GioHen.HasValue && gioDuKienMap.ContainsKey(p.MaPhieu),
                    mucUuTien = p.MucUuTien,
                    loaiKhach = p.LoaiKhach
                }).ToList()
            });
        }

        var caCoBenhNhan = caTrucs
            .Select(ca => new
            {
                gioBatDauCa = ca.GioBatDauCa.ToString(@"HH\:mm"),
                gioKetThucCa = ca.GioKetThucCa.ToString(@"HH\:mm"),
                tenPhong = ca.PhongKham.TenPhong,
                benhNhans = phieus
                    .Where(p => p.KhungGio.MaCa == ca.MaCa)
                    .OrderBy(p => p.KhungGio.GioBatDau)
                    .Select(p => new
                    {
                        soThuTu = p.PhieuSoThuTu?.SoThuTu,
                        maDatHen = p.MaDatHen,
                        tenBenhNhan = p.BenhNhan.TenBenhNhan,
                        gioBatDau = p.KhungGio.GioBatDau.ToString(@"HH\:mm"),
                        lyDoKhamSoBo = p.LyDoKhamSoBo ?? "",
                        trangThaiHen = p.TrangThaiHen
                    }).ToList()
            })
            .Where(c => c.benhNhans.Count > 0)
            .ToList();

        return Json(new
        {
            tongBenhNhan = phieus.Count,
            soChoXacNhan = phieus.Count(p => p.TrangThaiHen == "ChoXacNhan"),
            soDaKham = phieus.Count(p => p.TrangThaiHen == "DaKham"),
            phongs,
            caTrucs = caCoBenhNhan
        });
    }

    // ══════════════════════════════════════════════════════════════
    //  Lịch sử ca trực
    // ══════════════════════════════════════════════════════════════
    public async Task<IActionResult> LichSuCa(int tuan = 0)
    {
        ViewData["Title"]      = "Lịch sử ca trực";
        ViewData["ActiveMenu"] = "BacSi";

        int maTaiKhoan = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var bacSi = await _db.BacSis.FirstOrDefaultAsync(b => b.MaTaiKhoan == maTaiKhoan);
        if (bacSi == null) return Forbid();

        var refDay = DateTime.Today.AddDays(tuan * 7);
        int dow    = (int)refDay.DayOfWeek;
        var tuanBD = DateOnly.FromDateTime(refDay.AddDays(-(dow == 0 ? 6 : dow - 1)));
        var tuanKT = tuanBD.AddDays(6);

        var caTrucs = await _db.CaTrucs
            .Include(c => c.PhongKham)
            .Where(c => c.MaBacSi == bacSi.MaBacSi &&
                        c.NgayTruc >= tuanBD && c.NgayTruc <= tuanKT)
            .OrderBy(c => c.NgayTruc).ThenBy(c => c.GioBatDauCa)
            .ToListAsync();

        ViewBag.TuanBatDau  = tuanBD;
        ViewBag.TuanKetThuc = tuanKT;
        ViewBag.TuanOffset  = tuan;
        ViewBag.HoTenBacSi  = bacSi.HoTenBacSi;
        return View(caTrucs);
    }
}
