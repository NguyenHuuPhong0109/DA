using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using DACN_HTQL.Data;
using DACN_HTQL.Hubs;
using DACN_HTQL.Models.Entities;
using DACN_HTQL.Models.ViewModels;
using DACN_HTQL.Services;

namespace DACN_HTQL.Controllers;

[Authorize(Roles = "LeTan,Admin")]
public class LeTanController : Controller
{
    private readonly ClinicDbContext _db;
    private readonly HangDoiService  _hangDoi;
    private readonly IHubContext<ClinicRealtimeHub>? _hub;

    public LeTanController(ClinicDbContext db, HangDoiService hangDoi, IHubContext<ClinicRealtimeHub>? hub = null)
    {
        _db      = db;
        _hangDoi = hangDoi;
        _hub     = hub;
    }

    private Task NotifyChangedAsync() =>
        _hub != null ? _hub.Clients.All.SendAsync("ClinicDataChanged") : Task.CompletedTask;

    // ══════════════════════════════════════════════════════════════
    //  TRANG CHÍNH — Hàng đợi + Check-in nhanh + Chờ xác nhận
    // ══════════════════════════════════════════════════════════════
    public async Task<IActionResult> Index(int? maPhong, int? maChuyenKhoa)
    {
        ViewData["Title"]      = "Quầy lễ tân";
        ViewData["ActiveMenu"] = "LeTan";

        var today = DateOnly.FromDateTime(DateTime.Today);

        // Danh sách phòng + thống kê chờ
        var thongKePhong = await _hangDoi.LayThongKePhongChoAsync(maChuyenKhoa ?? 0);
        ViewBag.ThongKePhong   = thongKePhong;
        ViewBag.DanhSachPhong  = thongKePhong; // alias for select

        // Danh sách chuyên khoa (filter)
        ViewBag.DanhSachChuyenKhoa = await _db.ChuyenKhoas
            .Where(c => c.TrangThai == "HoatDong")
            .OrderBy(c => c.TenChuyenKhoa)
            .ToListAsync();

        var vm = new LeTanIndexVM
        {
            MaPhongDangChon = maPhong,
            NgayHienTai     = today,
        };

        if (maPhong.HasValue)
        {
            // Hàng đợi hôm nay — sắp theo thuật toán 4 nhóm (A cửa sổ 15p > L > W/Khôi phục > A sớm)
            var hangDoiRaw = await _db.PhieuSoThuTus
                .Include(p => p.BenhNhan)
                .Include(p => p.PhieuDatHen)
                .Where(p => p.MaPhong == maPhong.Value && p.NgayCapSo == today)
                .ToListAsync();

            var hangDoi = HangDoiService.SapXepHangDoi(hangDoiRaw);

            vm.HangDoi    = hangDoi;
            vm.SoDangCho  = hangDoi.Count(h => h.TrangThaiPhieu == "DangCho");
            vm.SoDangGoi  = hangDoi.Count(h => h.TrangThaiPhieu == "DangGoi");
            vm.SoDangKham = hangDoi.Count(h => h.TrangThaiPhieu == "DangKham");
            vm.SoHoanTat  = hangDoi.Count(h => h.TrangThaiPhieu == "HoanTat");

            // Phiếu ChoXacNhan của phòng hôm nay
            var choXacNhan = await _db.PhieuDatHens
                .Include(p => p.BenhNhan)
                .Include(p => p.KhungGio)
                    .ThenInclude(k => k.CaTruc)
                        .ThenInclude(c => c.BacSi)
                .Where(p =>
                    p.TrangThaiHen == "ChoXacNhan" &&
                    p.KhungGio.CaTruc.MaPhong == maPhong.Value &&
                    p.KhungGio.CaTruc.NgayTruc == today)
                .OrderBy(p => p.KhungGio.GioBatDau)
                .ToListAsync();

            vm.ChoXacNhan   = choXacNhan;
            vm.SoChoXacNhan = choXacNhan.Count;
        }

        return View(vm);
    }

    // ══════════════════════════════════════════════════════════════
    //  CHECK-IN: Khách đặt trước (theo MaDatHen hoặc SoDienThoai)
    // ══════════════════════════════════════════════════════════════
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckIn(int maPhieuHen, int maPhong)
    {
        var (phieu, error) = await _hangDoi.CheckInDatTruocAsync(maPhieuHen, maPhong);

        if (error != null)
            TempData["ErrorMessage"] = error;
        else
        {
            await NotifyChangedAsync();
            TempData["SuccessMessage"] = $"Check-in thành công. Số: {HangDoiService.FormatSoThuTu(phieu!)}";
        }

        return RedirectToAction(nameof(Index), new { maPhong });
    }

    // ══════════════════════════════════════════════════════════════
    //  CHECK-IN: Vãng lai (Walk-in) + hỗ trợ auto-fill khách quen
    // ══════════════════════════════════════════════════════════════
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckInVangLai(string soDienThoai, int maPhong)
    {
        if (string.IsNullOrWhiteSpace(soDienThoai))
        {
            TempData["ErrorMessage"] = "Nhập số điện thoại để check-in.";
            return RedirectToAction(nameof(Index), new { maPhong });
        }

        var (phieu, isNew) = await _hangDoi.CheckInVangLaiAsync(soDienThoai, maPhong);
        await NotifyChangedAsync();
        TempData["SuccessMessage"] =
            $"Check-in vãng lai thành công. Số: {HangDoiService.FormatSoThuTu(phieu)}" +
            (isNew ? " (khách mới)" : "");

        return RedirectToAction(nameof(Index), new { maPhong });
    }

    // ══════════════════════════════════════════════════════════════
    //  AJAX: Tra cứu nhanh theo MaDatHen (cho khung Check-in nhanh)
    // ══════════════════════════════════════════════════════════════
    [HttpGet]
    public async Task<IActionResult> TraCuuNhanh(string q)
    {
        if (string.IsNullOrWhiteSpace(q))
            return Json(null);

        q = q.Trim().ToUpper();
        var today = DateOnly.FromDateTime(DateTime.Today);

        // Tìm theo MaDatHen hoặc SoDienThoai
        var phieu = await _db.PhieuDatHens
            .Include(p => p.BenhNhan)
            .Include(p => p.KhungGio)
                .ThenInclude(k => k.CaTruc)
                    .ThenInclude(c => c.PhongKham)
            .Include(p => p.KhungGio)
                .ThenInclude(k => k.CaTruc)
                    .ThenInclude(c => c.BacSi)
            .Where(p =>
                (p.MaDatHen.ToUpper() == q || p.BenhNhan.SoDienThoai == q) &&
                p.KhungGio.CaTruc.NgayTruc == today &&
                p.TrangThaiHen != "DaHuy")
            .FirstOrDefaultAsync();

        if (phieu == null) return Json(null);

        return Json(new
        {
            phieu.MaPhieuHen,
            phieu.MaDatHen,
            phieu.TrangThaiHen,
            TenBenhNhan    = phieu.BenhNhan.TenBenhNhan,
            SoDienThoai    = phieu.BenhNhan.SoDienThoai,
            CoCanhBao      = phieu.BenhNhan.CoCanhBao,
            SoLanVangHen   = phieu.BenhNhan.SoLanVangHen,
            GioHen         = phieu.KhungGio.GioBatDau.ToString(@"HH\:mm"),
            TenBacSi       = $"{phieu.KhungGio.CaTruc.BacSi.HocVi} {phieu.KhungGio.CaTruc.BacSi.HoTenBacSi}".Trim(),
            TenPhong       = phieu.KhungGio.CaTruc.PhongKham.TenPhong,
            MaPhong        = phieu.KhungGio.CaTruc.MaPhong,
        });
    }

    // ══════════════════════════════════════════════════════════════
    //  AJAX: Tra cứu chi tiết phiếu hẹn từ QR Check-in
    // ══════════════════════════════════════════════════════════════
    [HttpGet]
    public async Task<IActionResult> TraCuuPhieuQr(string maDatHen)
    {
        if (string.IsNullOrWhiteSpace(maDatHen))
            return Json(new { found = false, message = "Mã QR không hợp lệ hoặc trống." });

        // Hỗ trợ cả URL đầy đủ (.../DatLich/PhieuHen?maDatHen=BK...) lẫn mã thô (BK...)
        var raw = maDatHen.Trim();
        var m = System.Text.RegularExpressions.Regex.Match(
            raw, @"BK\d{6}-\d{3}", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        var code = m.Success ? m.Value.ToUpperInvariant() : raw.ToUpperInvariant();

        var phieu = await _db.PhieuDatHens
            .Include(p => p.BenhNhan)
            .Include(p => p.PhieuSoThuTu)
            .Include(p => p.KhungGio)
                .ThenInclude(k => k.CaTruc)
                    .ThenInclude(c => c.PhongKham)
            .Include(p => p.KhungGio)
                .ThenInclude(k => k.CaTruc)
                    .ThenInclude(c => c.BacSi)
                        .ThenInclude(b => b.ChuyenKhoa)
            .FirstOrDefaultAsync(p => p.MaDatHen.ToUpper() == code);

        if (phieu == null)
            return Json(new { found = false, message = $"Không tìm thấy phiếu hẹn [{code}]." });

        var today = DateOnly.FromDateTime(DateTime.Today);
        var ngayKham = phieu.KhungGio.CaTruc.NgayTruc;
        var gioHen = phieu.KhungGio.GioBatDau;

        bool canCheckIn = false;
        bool isQuaHan30Phut = false;
        string nhomDuKien = "";
        string moTaNhom = "";
        string lyDoKhongCheckIn = "";

        if (phieu.TrangThaiHen == "DaHuy")
        {
            lyDoKhongCheckIn = "Phiếu hẹn này đã bị hủy.";
        }
        else if (phieu.TrangThaiHen == "DaCheckIn")
        {
            var sttStr = phieu.PhieuSoThuTu != null
                ? $" (Số: {HangDoiService.FormatSoThuTu(phieu.PhieuSoThuTu)})"
                : "";
            lyDoKhongCheckIn = $"Phiếu hẹn đã được check-in trước đó{sttStr}.";
        }
        else if (phieu.TrangThaiHen == "DaKham")
        {
            lyDoKhongCheckIn = "Bệnh nhân đã hoàn tất khám cho phiếu hẹn này.";
        }
        else if (phieu.TrangThaiHen == "VangHen")
        {
            isQuaHan30Phut = true;
            lyDoKhongCheckIn = "Phiếu đã chuyển trạng thái vắng hẹn (quá 30 phút). Vui lòng tiếp nhận theo diện khách đến trực tiếp.";
        }
        else if (ngayKham > today)
        {
            lyDoKhongCheckIn = $"Phiếu hẹn khám vào ngày {ngayKham:dd/MM/yyyy}, chưa đến ngày khám.";
        }
        else if (ngayKham < today)
        {
            isQuaHan30Phut = true;
            lyDoKhongCheckIn = $"Phiếu hẹn ngày {ngayKham:dd/MM/yyyy} đã quá hạn.";
        }
        else
        {
            var thoiDiemHen = ngayKham.ToDateTime(gioHen);
            var trePhut = (DateTime.Now - thoiDiemHen).TotalMinutes;

            if (trePhut > 30)
            {
                isQuaHan30Phut = true;
                nhomDuKien = "QuaHan";
                lyDoKhongCheckIn = $"Bệnh nhân đến trễ {(int)Math.Floor(trePhut)} phút (quá 30 phút so với giờ hẹn {gioHen:HH\\:mm}). Vui lòng tiếp nhận theo diện khách đến trực tiếp.";
            }
            else if (trePhut > 15)
            {
                canCheckIn = true;
                nhomDuKien = "2";
                moTaNhom = $"Trễ {(int)Math.Ceiling(trePhut)} phút (16–30 phút) → Xếp ưu tiên Trễ hẹn (Mức 2)";
            }
            else
            {
                canCheckIn = true;
                nhomDuKien = "1";
                moTaNhom = trePhut <= 0
                    ? "Đến đúng giờ / sớm → Xếp ưu tiên Đặt hẹn (Mức 1)"
                    : $"Trễ {(int)Math.Ceiling(trePhut)} phút (≤ 15 phút) → Xếp ưu tiên Đặt hẹn (Mức 1)";
            }
        }

        return Json(new
        {
            found = true,
            phieu.MaPhieuHen,
            phieu.MaDatHen,
            phieu.TrangThaiHen,
            tenBenhNhan = phieu.BenhNhan.TenBenhNhan,
            soDienThoai = phieu.BenhNhan.SoDienThoai,
            coCanhBao = phieu.BenhNhan.CoCanhBao,
            soLanVangHen = phieu.BenhNhan.SoLanVangHen,
            tenBacSi = $"{phieu.KhungGio.CaTruc.BacSi.HocVi} {phieu.KhungGio.CaTruc.BacSi.HoTenBacSi}".Trim(),
            tenChuyenKhoa = phieu.KhungGio.CaTruc.BacSi.ChuyenKhoa?.TenChuyenKhoa ?? "",
            tenPhong = phieu.KhungGio.CaTruc.PhongKham.TenPhong,
            maPhong = phieu.KhungGio.CaTruc.MaPhong,
            ngayKham = ngayKham.ToString("dd/MM/yyyy"),
            gioHen = gioHen.ToString(@"HH\:mm"),
            canCheckIn,
            isQuaHan30Phut,
            nhomDuKien,
            moTaNhom,
            lyDoKhongCheckIn,
        });
    }

    // ══════════════════════════════════════════════════════════════
    //  AJAX: Tra cứu BenhNhan theo SoDienThoai (auto-fill walk-in)
    // ══════════════════════════════════════════════════════════════
    [HttpGet]
    public async Task<IActionResult> TraCuuBenhNhan(string sdt)
    {
        if (string.IsNullOrWhiteSpace(sdt)) return Json(null);
        var bn = await _db.BenhNhans
            .FirstOrDefaultAsync(b => b.SoDienThoai == sdt.Trim());
        if (bn == null) return Json(null);

        return Json(new
        {
            bn.MaBenhNhan,
            bn.TenBenhNhan,
            bn.SoDienThoai,
            bn.NamSinh,
            bn.GioiTinh,
            bn.Email,
            bn.CoCanhBao,
            bn.SoLanVangHen,
        });
    }

    // ══════════════════════════════════════════════════════════════
    //  XÁC NHẬN PHIẾU ChoXacNhan → DaXacNhan (Lễ tân)
    // ══════════════════════════════════════════════════════════════
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhanPhieu(int maPhieuHen, int maPhong)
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

        return RedirectToAction(nameof(Index), new { maPhong });
    }

    // ══════════════════════════════════════════════════════════════
    //  KHÔI PHỤC VÀO HÀNG CHỜ (sau QuaLuot)
    // ══════════════════════════════════════════════════════════════
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KhoiPhuc(int maPhieu, int maPhong)
    {
        var error = await _hangDoi.KhoiPhucHangChoAsync(maPhieu);
        if (error != null)
            TempData["ErrorMessage"] = error;
        else
        {
            await NotifyChangedAsync();
            TempData["SuccessMessage"] = "Đã khôi phục bệnh nhân vào hàng chờ (ưu tiên thấp).";
        }

        return RedirectToAction(nameof(Index), new { maPhong });
    }

    // ══════════════════════════════════════════════════════════════
    //  Các thao tác cũ (tương thích BacSiController gọi)
    // ══════════════════════════════════════════════════════════════
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> BatDauKham(int maPhieu, int maPhong)
    {
        var p = await _db.PhieuSoThuTus.Include(x => x.PhieuDatHen)
            .FirstOrDefaultAsync(x => x.MaPhieu == maPhieu);
        if (p != null)
        {
            p.TrangThaiPhieu     = "DangKham";
            p.ThoiGianBatDauKham = DateTime.Now;
            await _db.SaveChangesAsync();
            await NotifyChangedAsync();
        }
        return RedirectToAction(nameof(Index), new { maPhong });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> HoanTat(int maPhieu, int maPhong)
    {
        var p = await _db.PhieuSoThuTus.Include(x => x.PhieuDatHen)
            .FirstOrDefaultAsync(x => x.MaPhieu == maPhieu);
        if (p != null)
        {
            p.TrangThaiPhieu  = "HoanTat";
            p.ThoiGianHoanTat = DateTime.Now;
            if (p.PhieuDatHen != null)
                p.PhieuDatHen.TrangThaiHen = "DaKham";
            await _db.SaveChangesAsync();
            await NotifyChangedAsync();
        }
        return RedirectToAction(nameof(Index), new { maPhong });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> QuetQuaHanNgay([FromServices] VangHenService vangHenService, int? maPhong)
    {
        var (soVangHen, soNhacLich) = await vangHenService.QuetVaXuLyAsync();
        if (soVangHen > 0)
            await NotifyChangedAsync();
        TempData["SuccessMessage"] = $"Đã quét hệ thống: {soVangHen} phiếu quá hạn chuyển thành Vắng hẹn, {soNhacLich} lịch hẹn ngày mai được gửi nhắc khám.";
        return RedirectToAction(nameof(Index), new { maPhong });
    }

    [HttpGet]
    public async Task<IActionResult> TrangThaiRealtime(int? maPhong, int? maChuyenKhoa)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var thongKePhong = await _hangDoi.LayThongKePhongChoAsync(maChuyenKhoa ?? 0);

        if (!maPhong.HasValue)
        {
            return Json(new
            {
                thongKePhong = thongKePhong.Select(p => new
                {
                    p.MaPhong,
                    p.TenPhong,
                    p.TenChuyenKhoa,
                    p.SoDangCho,
                    p.SoDangGoi
                })
            });
        }

        var hangDoiRaw = await _db.PhieuSoThuTus
            .Include(p => p.BenhNhan)
            .Where(p => p.MaPhong == maPhong.Value && p.NgayCapSo == today)
            .ToListAsync();

        var hangDoi = HangDoiService.SapXepHangDoi(hangDoiRaw);

        var choXacNhan = await _db.PhieuDatHens
            .Include(p => p.BenhNhan)
            .Include(p => p.KhungGio)
                .ThenInclude(k => k.CaTruc)
                    .ThenInclude(c => c.BacSi)
            .Where(p =>
                p.TrangThaiHen == "ChoXacNhan" &&
                p.KhungGio.CaTruc.MaPhong == maPhong.Value &&
                p.KhungGio.CaTruc.NgayTruc == today)
            .OrderBy(p => p.KhungGio.GioBatDau)
            .ToListAsync();

        return Json(new
        {
            thongKePhong = thongKePhong.Select(p => new
            {
                p.MaPhong,
                p.TenPhong,
                p.TenChuyenKhoa,
                p.SoDangCho,
                p.SoDangGoi
            }),
            soDangCho = hangDoi.Count(h => h.TrangThaiPhieu == "DangCho"),
            soDangGoi = hangDoi.Count(h => h.TrangThaiPhieu == "DangGoi"),
            soDangKham = hangDoi.Count(h => h.TrangThaiPhieu == "DangKham"),
            soHoanTat = hangDoi.Count(h => h.TrangThaiPhieu == "HoanTat"),
            hangDoi = hangDoi.Select(h => new
            {
                h.MaPhieu,
                soThuTu = HangDoiService.FormatSoThuTu(h),
                tenBenhNhan = h.BenhNhan?.TenBenhNhan ?? "",
                coCanhBao = h.BenhNhan?.CoCanhBao ?? false,
                soLanVangHen = h.BenhNhan?.SoLanVangHen ?? 0,
                h.MucUuTien,
                gioHen = h.GioHen?.ToString(@"HH\:mm"),
                h.TrangThaiPhieu
            }),
            choXacNhan = choXacNhan.Select(p => new
            {
                p.MaPhieuHen,
                p.MaDatHen,
                tenBenhNhan = p.BenhNhan?.TenBenhNhan ?? "",
                coCanhBao = p.BenhNhan?.CoCanhBao ?? false,
                soLanVangHen = p.BenhNhan?.SoLanVangHen ?? 0,
                gioHen = p.KhungGio?.GioBatDau.ToString(@"HH\:mm") ?? "",
                tenBacSi = p.KhungGio?.CaTruc?.BacSi?.HoTenBacSi ?? ""
            })
        });
    }
}
