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
    private readonly DatLichService  _datLichSvc;
    private readonly IHubContext<ClinicRealtimeHub>? _hub;

    public LeTanController(ClinicDbContext db, HangDoiService hangDoi, IHubContext<ClinicRealtimeHub>? hub = null, DatLichService? datLichSvc = null)
    {
        _db         = db;
        _hangDoi    = hangDoi;
        _hub        = hub;
        _datLichSvc = datLichSvc ?? new DatLichService(db);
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
            MaPhongDangChon     = maPhong,
            NgayHienTai         = today,
            ChoXacNhan          = new List<PhieuDatHen>(),
            KhachCanhBaoDatHen  = await LayKhachCanhBaoDatHenAsync(today, null),
        };
        vm.SoChoXacNhan = vm.KhachCanhBaoDatHen.Count;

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
            vm.GioDuKienMap = await _hangDoi.TinhGioHenDuKienTheoPhongAsync(maPhong.Value, today);
        }

        return View(vm);
    }

    private Task<List<PhieuDatHen>> LayKhachCanhBaoDatHenAsync(DateOnly today, int? maPhong)
    {
        return _db.PhieuDatHens
            .Include(p => p.BenhNhan)
            .Include(p => p.PhieuSoThuTu)
            .Include(p => p.KhungGio)
                .ThenInclude(k => k.CaTruc)
                    .ThenInclude(c => c.BacSi)
                        .ThenInclude(b => b.ChuyenKhoa)
            .Include(p => p.KhungGio)
                .ThenInclude(k => k.CaTruc)
                    .ThenInclude(c => c.PhongKham)
            .Where(p =>
                (p.BenhNhan.CoCanhBao || p.BenhNhan.SoLanVangHen >= 2) &&
                p.KhungGio.CaTruc.NgayTruc == today &&
                (!maPhong.HasValue || p.KhungGio.CaTruc.MaPhong == maPhong.Value) &&
                (p.TrangThaiHen == "DaXacNhan" || p.TrangThaiHen == "DaCheckIn" || p.TrangThaiHen == "ChoXacNhan"))
            .OrderBy(p => p.KhungGio.GioBatDau)
            .ToListAsync();
    }

    private static IEnumerable<object> ProjectKhachCanhBao(List<PhieuDatHen> list)
    {
        return list.Select(p =>
        {
            var hocVi = p.KhungGio?.CaTruc?.BacSi?.HocVi ?? "";
            var hoTen = p.KhungGio?.CaTruc?.BacSi?.HoTenBacSi ?? "";
            var tenBacSiHienThi = !string.IsNullOrWhiteSpace(hocVi) ? $"{hocVi} {hoTen}".Trim() : $"BS. {hoTen}".Trim();

            var trangThaiHienTai = p.PhieuSoThuTu != null
                ? p.PhieuSoThuTu.TrangThaiPhieu switch
                {
                    "DangCho"  => "Đang chờ",
                    "DangGoi"  => "Đang gọi",
                    "DangKham" => "Đang khám",
                    "HoanTat"  => "Hoàn tất",
                    "QuaLuot"  => "Qua lượt",
                    _          => p.PhieuSoThuTu.TrangThaiPhieu
                }
                : p.TrangThaiHen switch
                {
                    "DaXacNhan"  => "Đã xác nhận",
                    "DaCheckIn"  => "Đã check-in",
                    "ChoXacNhan" => "Chờ xác nhận",
                    _            => p.TrangThaiHen
                };

            return new
            {
                p.MaBenhNhan,
                p.MaPhieuHen,
                p.MaDatHen,
                tenBenhNhan = p.BenhNhan?.TenBenhNhan ?? "",
                soDienThoai = p.BenhNhan?.SoDienThoai ?? "",
                gioHen = p.KhungGio?.GioBatDau.ToString(@"HH\:mm") ?? "",
                tenChuyenKhoa = p.KhungGio?.CaTruc?.BacSi?.ChuyenKhoa?.TenChuyenKhoa ?? "",
                tenPhong = p.KhungGio?.CaTruc?.PhongKham?.TenPhong ?? "",
                hocVi,
                hoTenBacSi = hoTen,
                tenBacSiHienThi,
                soLanVangHen = p.BenhNhan?.SoLanVangHen ?? 0,
                p.TrangThaiHen,
                trangThaiHienTai
            };
        });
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckInVangLaiAjax(string soDienThoai, string? tenBenhNhan, int maPhong, bool khanCap = false)
    {
        if (string.IsNullOrWhiteSpace(soDienThoai))
            return Json(new { ok = false, message = "Vui lòng nhập số điện thoại." });

        var sdt = soDienThoai.Trim();
        var cleanTen = tenBenhNhan?.Trim();

        var existingBn = await _db.BenhNhans.AsNoTracking().FirstOrDefaultAsync(b => b.SoDienThoai == sdt);
        if (existingBn == null && string.IsNullOrWhiteSpace(cleanTen))
            return Json(new { ok = false, message = "Vui lòng nhập họ tên cho khách mới." });

        var phong = await _db.PhongKhams
            .Include(p => p.ChuyenKhoa)
            .FirstOrDefaultAsync(p => p.MaPhong == maPhong);
        if (phong == null)
            return Json(new { ok = false, message = "Phòng khám không tồn tại." });

        var (phieu, isNew) = await _hangDoi.CheckInVangLaiAsync(sdt, maPhong, cleanTen, khanCap);
        var gioDuKienMap = await _hangDoi.TinhGioHenDuKienTheoPhongAsync(maPhong);
        var gioDuKien = gioDuKienMap.TryGetValue(phieu.MaPhieu, out var dk) ? dk.ToString(@"HH\:mm") : "";
        await NotifyChangedAsync();

        var finalTen = !string.IsNullOrWhiteSpace(cleanTen)
            ? cleanTen
            : (existingBn?.TenBenhNhan ?? $"Khách vãng lai ({sdt})");

        return Json(new
        {
            ok = true,
            soThuTu = HangDoiService.FormatSoThuTu(phieu),
            tenPhong = phong.TenPhong,
            tenChuyenKhoa = phong.ChuyenKhoa?.TenChuyenKhoa ?? "",
            tenBenhNhan = finalTen,
            soDienThoai = sdt,
            gioDuKien,
            khanCap,
            loaiKhach = phieu.LoaiKhach,
            isNew
        });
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

        var khachCanhBao = await LayKhachCanhBaoDatHenAsync(today, null);

        if (!maPhong.HasValue)
        {
            return Json(new
            {
                thongKePhong = thongKePhong.Select(p => new
                {
                    p.MaPhong,
                    p.TenPhong,
                    p.MaChuyenKhoa,
                    p.TenChuyenKhoa,
                    p.SoDangCho,
                    p.SoDangGoi
                }),
                khachCanhBao = ProjectKhachCanhBao(khachCanhBao)
            });
        }

        var hangDoiRaw = await _db.PhieuSoThuTus
            .Include(p => p.BenhNhan)
            .Where(p => p.MaPhong == maPhong.Value && p.NgayCapSo == today)
            .ToListAsync();

        var hangDoi = HangDoiService.SapXepHangDoi(hangDoiRaw);
        var gioDuKienMap = await _hangDoi.TinhGioHenDuKienTheoPhongAsync(maPhong.Value, today);

        return Json(new
        {
            thongKePhong = thongKePhong.Select(p => new
            {
                p.MaPhong,
                p.TenPhong,
                p.MaChuyenKhoa,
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
                h.MucUuTien,
                h.LoaiKhach,
                gioHen = h.GioHen.HasValue
                    ? h.GioHen.Value.ToString(@"HH\:mm")
                    : (gioDuKienMap.TryGetValue(h.MaPhieu, out var dk) ? dk.ToString(@"HH\:mm") : null),
                laGioDuKien = !h.GioHen.HasValue && gioDuKienMap.ContainsKey(h.MaPhieu),
                h.TrangThaiPhieu
            }),
            khachCanhBao = ProjectKhachCanhBao(khachCanhBao)
        });
    }

    [HttpGet]
    public async Task<IActionResult> LichSuBenhNhan(int maBenhNhan)
    {
        var bn = await _db.BenhNhans.FirstOrDefaultAsync(b => b.MaBenhNhan == maBenhNhan);
        if (bn == null) return NotFound();

        var phieus = await _db.PhieuDatHens
            .Include(p => p.PhieuSoThuTu)
            .Include(p => p.KhungGio)
                .ThenInclude(k => k.CaTruc)
                    .ThenInclude(c => c.PhongKham)
            .Include(p => p.KhungGio)
                .ThenInclude(k => k.CaTruc)
                    .ThenInclude(c => c.BacSi)
                        .ThenInclude(b => b.ChuyenKhoa)
            .Where(p => p.MaBenhNhan == maBenhNhan)
            .OrderByDescending(p => p.KhungGio.CaTruc.NgayTruc)
            .ThenByDescending(p => p.KhungGio.GioBatDau)
            .ThenByDescending(p => p.ThoiGianTaoPhieu)
            .ToListAsync();

        static string MapTrangThaiHen(string s) => s switch
        {
            "DaXacNhan"  => "Đã xác nhận",
            "DaCheckIn"  => "Đã check-in",
            "DaKham"     => "Đã khám",
            "VangHen"    => "Vắng hẹn",
            "DaHuy"      => "Đã hủy",
            "ChoXacNhan" => "Chờ xác nhận",
            _            => s
        };

        static string MapTrangThaiPhieu(string s) => s switch
        {
            "DangCho"  => "Đang chờ",
            "DangGoi"  => "Đang gọi",
            "DangKham" => "Đang khám",
            "QuaLuot"  => "Qua lượt",
            "HoanTat"  => "Hoàn tất",
            _          => s
        };

        static string MapLoaiKhach(string s) => s switch
        {
            "KhanCap"     => "Khẩn cấp",
            "DatTruoc"    => "Đặt hẹn",
            "DatTruocTre" => "Trễ hẹn",
            "VangLai"     => "Khách trực tiếp",
            _             => s
        };

        var today = DateOnly.FromDateTime(DateTime.Today);

        return Json(new
        {
            benhNhan = new
            {
                bn.MaBenhNhan,
                bn.TenBenhNhan,
                bn.SoDienThoai,
                bn.NamSinh,
                bn.GioiTinh,
                bn.Email,
                tongLanDat = phieus.Count,
                soDaKham = phieus.Count(p => p.TrangThaiHen == "DaKham"),
                soLanVangHen = phieus.Count(p => p.TrangThaiHen == "VangHen"),
                soDaHuy = phieus.Count(p => p.TrangThaiHen == "DaHuy")
            },
            lichSu = phieus.Select(p => new
            {
                p.MaPhieuHen,
                p.MaDatHen,
                ngayKham = p.KhungGio.CaTruc.NgayTruc.ToString("dd/MM/yyyy"),
                laHomNay = p.KhungGio.CaTruc.NgayTruc == today,
                khungGio = $"{p.KhungGio.GioBatDau:HH\\:mm} - {p.KhungGio.GioKetThuc:HH\\:mm}",
                tenChuyenKhoa = p.KhungGio.CaTruc.BacSi.ChuyenKhoa?.TenChuyenKhoa ?? "",
                tenPhong = p.KhungGio.CaTruc.PhongKham.TenPhong,
                hoTenBacSi = $"{p.KhungGio.CaTruc.BacSi.HocVi} {p.KhungGio.CaTruc.BacSi.HoTenBacSi}".Trim(),
                lyDoKhamSoBo = string.IsNullOrWhiteSpace(p.LyDoKhamSoBo) ? "—" : p.LyDoKhamSoBo,
                kenhDatLich = p.KenhDatLich,
                thoiGianTaoPhieu = p.ThoiGianTaoPhieu.ToString("dd/MM/yyyy HH:mm"),
                trangThaiHen = p.TrangThaiHen,
                trangThaiHenText = MapTrangThaiHen(p.TrangThaiHen),
                coTheHuyThuCong = (p.TrangThaiHen == "DaXacNhan" || p.TrangThaiHen == "ChoXacNhan") && p.PhieuSoThuTu == null,
                hangDoi = p.PhieuSoThuTu == null ? null : new
                {
                    soThuTu = HangDoiService.FormatSoThuTu(p.PhieuSoThuTu),
                    loaiKhach = MapLoaiKhach(p.PhieuSoThuTu.LoaiKhach),
                    gioCheckIn = p.PhieuSoThuTu.ThoiGianCheckIn.ToString("HH:mm"),
                    p.PhieuSoThuTu.SoLanGoi,
                    trangThaiPhieu = p.PhieuSoThuTu.TrangThaiPhieu,
                    trangThaiPhieuText = MapTrangThaiPhieu(p.PhieuSoThuTu.TrangThaiPhieu)
                }
            })
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> HuyPhieuAjax(int maPhieuHen, string lyDoHuy)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var maTaiKhoan))
            return Unauthorized(new { ok = false, error = "Phiên đăng nhập không hợp lệ." });

        var (ok, loiMsg) = await _datLichSvc.HuyLichThuCongAsync(maPhieuHen, maTaiKhoan, lyDoHuy);
        if (!ok)
            return BadRequest(new { ok = false, error = loiMsg ?? "Không thể hủy lịch hẹn." });

        await NotifyChangedAsync();
        return Json(new { ok = true, message = "Đã hủy lịch hẹn và mở lại khung giờ trống." });
    }
}
