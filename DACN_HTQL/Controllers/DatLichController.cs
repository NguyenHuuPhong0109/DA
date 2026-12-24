using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using DACN_HTQL.Data;
using DACN_HTQL.Helpers;
using DACN_HTQL.Hubs;
using DACN_HTQL.Models.Entities;
using DACN_HTQL.Models.ViewModels;
using DACN_HTQL.Services;

namespace DACN_HTQL.Controllers;

public class DatLichController : Controller
{
    private readonly ClinicDbContext _db;
    private readonly DatLichService _datLichSvc;
    private readonly IHubContext<ClinicRealtimeHub>? _hub;

    public DatLichController(ClinicDbContext db, DatLichService datLichSvc, IHubContext<ClinicRealtimeHub>? hub = null)
    {
        _db         = db;
        _datLichSvc = datLichSvc;
        _hub        = hub;
    }

    // ─── Trang chính đặt lịch ───────────────────────────────────────────────
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Đặt lịch khám";
        var chuyenKhoas = await _db.ChuyenKhoas
            .Where(c => c.TrangThai == "HoatDong")
            .OrderBy(c => c.TenChuyenKhoa)
            .ToListAsync();
        return View(chuyenKhoas);
    }

    // ─── AJAX: Lấy danh sách Bác sĩ theo Chuyên khoa + Ngày ───────────────
    [HttpGet]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> LayBacSi(int maChuyenKhoa, string ngay)
    {
        if (!DateOnly.TryParse(ngay, out var ngayKham))
            return BadRequest("Ngày không hợp lệ.");

        // Quy tắc BR-01: chỉ đặt được khi còn >= 30 phút trước giờ khám → không đếm slot đã quá hạn.
        var moc = DateTime.Now.AddMinutes(30);
        var ngayMoc = DateOnly.FromDateTime(moc);
        var gioMoc  = TimeOnly.FromDateTime(moc);
        bool daQuaNgay = ngayKham < ngayMoc;
        bool laHomNay  = ngayKham == ngayMoc;

        var bacSis = daQuaNgay
            ? new List<BacSiSlotDto>()
            : await _db.BacSis
                .Where(b => b.MaChuyenKhoa == maChuyenKhoa && b.TrangThai == "HoatDong")
                .Select(b => new BacSiSlotDto
                {
                    MaBacSi    = b.MaBacSi,
                    HoTenBacSi = b.HoTenBacSi,
                    HocVi      = b.HocVi,
                    SoSlotTrong = _db.KhungGios.Count(k =>
                        k.CaTruc.MaBacSi == b.MaBacSi &&
                        k.CaTruc.NgayTruc == ngayKham &&
                        k.CaTruc.TrangThaiCa == "MoKham" &&
                        k.LoaiKhungGio == "DatHen" &&
                        k.TrangThai == "ConTrong" &&
                        (!laHomNay || k.GioBatDau >= gioMoc)),
                })
                .Where(b => b.SoSlotTrong > 0)
                .OrderBy(b => b.HoTenBacSi)
                .ToListAsync();

        // Trả kèm maChuyenKhoa + ngay để frontend đối chiếu response với chuyên khoa đang chọn.
        return Json(new
        {
            maChuyenKhoa,
            ngay = ngayKham.ToString("yyyy-MM-dd"),
            bacSis,
        });
    }

    private sealed class BacSiSlotDto
    {
        public int MaBacSi { get; set; }
        public string HoTenBacSi { get; set; } = "";
        public string? HocVi { get; set; }
        public int SoSlotTrong { get; set; }
    }

    // ─── AJAX: Lấy lưới khung giờ theo Bác sĩ + Ngày ──────────────────────
    [HttpGet]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> LayKhungGio(int maBacSi, string ngay)
    {
        if (!DateOnly.TryParse(ngay, out var ngayKham))
            return BadRequest();

        // Lấy TẤT CẢ ca trực đang mở khám của bác sĩ trong ngày (Sáng/Chiều/Tối).
        var cas = await _db.CaTrucs
            .Include(c => c.BacSi).ThenInclude(b => b.ChuyenKhoa)
            .Include(c => c.PhongKham)
            .Include(c => c.KhungGios)
            .Where(c => c.MaBacSi == maBacSi && c.NgayTruc == ngayKham && c.TrangThaiCa == "MoKham")
            .OrderBy(c => c.GioBatDauCa)
            .ToListAsync();

        if (cas.Count == 0) return Json(null);

        var bs = cas[0].BacSi;
        var moc = DateTime.Now.AddMinutes(30);

        var slots = cas
            .SelectMany(c => c.KhungGios)
            .Where(k => k.LoaiKhungGio == "DatHen")
            .OrderBy(k => k.GioBatDau)
            .Select(k => new SlotVM
            {
                MaKhungGio = k.MaKhungGio,
                GioBatDau  = k.GioBatDau,
                GioKetThuc = k.GioKetThuc,
                // Slot còn trống nhưng đã quá hạn đặt (< 30 phút) → hiển thị khóa, không cho bấm.
                TrangThai  = (k.TrangThai == "ConTrong" &&
                              ngayKham.ToDateTime(k.GioBatDau) < moc)
                                ? "QuaGio" : k.TrangThai,
                LoaiKhungGio = k.LoaiKhungGio,
                PhienBanDongBase64 = k.PhienBanDong == null
                    ? null : Convert.ToBase64String(k.PhienBanDong),
            })
            .ToList();

        var vm = new LuoiKhungGioVM
        {
            MaBacSi       = bs.MaBacSi,
            MaChuyenKhoa  = bs.MaChuyenKhoa,
            HoTenBacSi    = bs.HoTenBacSi,
            HocVi         = bs.HocVi,
            TenChuyenKhoa = bs.ChuyenKhoa?.TenChuyenKhoa ?? "",
            TenPhong      = string.Join(", ", cas.Select(c => c.PhongKham.TenPhong).Distinct()),
            NgayKham      = ngayKham,
            Slots         = slots,
        };

        return Json(vm);
    }

    // ─── Trang xác nhận đặt lịch (GET) ─────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> XacNhan(int maKhungGio)
    {
        // Yêu cầu đăng nhập
        if (!User.Identity!.IsAuthenticated)
            return RedirectToAction("DangNhap", "TaiKhoan",
                new { returnUrl = $"/DatLich/XacNhan?maKhungGio={maKhungGio}" });

        var kg = await _db.KhungGios
            .Include(k => k.CaTruc)
                .ThenInclude(c => c.BacSi)
                    .ThenInclude(b => b.ChuyenKhoa)
            .Include(k => k.CaTruc)
                .ThenInclude(c => c.PhongKham)
            .FirstOrDefaultAsync(k => k.MaKhungGio == maKhungGio);

        if (kg == null) return NotFound();
        if (kg.TrangThai != "ConTrong" || kg.LoaiKhungGio != "DatHen")
        {
            TempData["Error"] = "Khung giờ này không còn trống. Vui lòng chọn khung giờ khác.";
            return RedirectToAction(nameof(Index));
        }

        // Kiểm tra thời điểm hợp lệ (BR-01)
        var loiThoiDiem = _datLichSvc.KiemTraThoiDiemDatHen(
            kg.CaTruc.NgayTruc, kg.GioBatDau);
        if (loiThoiDiem != null)
        {
            TempData["Error"] = loiThoiDiem;
            return RedirectToAction(nameof(Index));
        }

        var vm = new XacNhanDatLichVM
        {
            MaKhungGio         = kg.MaKhungGio,
            PhienBanDongBase64 = kg.PhienBanDong == null
                ? null : Convert.ToBase64String(kg.PhienBanDong),
            TenBacSi     = $"{kg.CaTruc.BacSi.HocVi} {kg.CaTruc.BacSi.HoTenBacSi}".Trim(),
            TenChuyenKhoa = kg.CaTruc.BacSi.ChuyenKhoa?.TenChuyenKhoa,
            TenPhong     = kg.CaTruc.PhongKham.TenPhong,
            NgayKham     = kg.CaTruc.NgayTruc,
            GioBatDau    = kg.GioBatDau,
            GioKetThuc   = kg.GioKetThuc,
            GuiNhacLich  = true,
        };

        // Điền sẵn SĐT (từ TaiKhoan) và Email (từ BenhNhan cùng SĐT); KHÔNG điền họ tên.
        await DienSanThongTinLienLacAsync(vm);

        ViewData["Title"] = "Xác nhận đặt lịch";
        return View(vm);
    }

    // ─── Xác nhận đặt lịch (POST) ───────────────────────────────────────────
    [Authorize]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhan(XacNhanDatLichVM vm)
    {
        if (!ModelState.IsValid)
        {
            // Nạp lại thông tin slot
            await NapLaiThongTinSlot(vm);
            ViewData["Title"] = "Xác nhận đặt lịch";
            return View(vm);
        }

        int maTaiKhoan = int.Parse(
            User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // Kiểm tra trùng lịch trước (BR-02 lightweight check)
        var loiTrung = await _datLichSvc.KiemTraTrungLichAsync(
            vm.SoDienThoai, vm.MaKhungGio,
            vm.NgayKham == default ? DateOnly.FromDateTime(DateTime.Today) : vm.NgayKham);
        if (loiTrung != null)
        {
            ModelState.AddModelError("", loiTrung);
            await NapLaiThongTinSlot(vm);
            ViewData["Title"] = "Xác nhận đặt lịch";
            return View(vm);
        }

        // Lấy / tạo BenhNhan
        var bn = await _datLichSvc.LayHoacTaoBenhNhanAsync(
            vm.SoDienThoai, vm.TenBenhNhan,
            vm.NamSinh, vm.GioiTinh, vm.Email);

        // Chuyển RowVersion từ Base64
        byte[]? phienBanDong = string.IsNullOrEmpty(vm.PhienBanDongBase64)
            ? null : Convert.FromBase64String(vm.PhienBanDongBase64);

        var (ok, loiMsg, phieu) = await _datLichSvc.DatLichAsync(
            vm.MaKhungGio, phienBanDong,
            bn.MaBenhNhan, maTaiKhoan,
            vm.LyDoKham ?? "", vm.GuiNhacLich);

        if (!ok)
        {
            ModelState.AddModelError("", loiMsg!);
            await NapLaiThongTinSlot(vm);
            ViewData["Title"] = "Xác nhận đặt lịch";
            return View(vm);
        }

        if (_hub != null)
            await _hub.Clients.All.SendAsync("ClinicDataChanged");

        return RedirectToAction(nameof(PhieuHen),
            new { maDatHen = phieu!.MaDatHen });
    }

    // ─── Phiếu hẹn điện tử ──────────────────────────────────────────────────
    [Authorize]
    public async Task<IActionResult> PhieuHen(string maDatHen)
    {
        var phieu = await _db.PhieuDatHens
            .Include(p => p.BenhNhan)
            .Include(p => p.KhungGio)
                .ThenInclude(k => k.CaTruc)
                    .ThenInclude(c => c.BacSi)
                        .ThenInclude(b => b.ChuyenKhoa)
            .Include(p => p.KhungGio)
                .ThenInclude(k => k.CaTruc)
                    .ThenInclude(c => c.PhongKham)
            .FirstOrDefaultAsync(p => p.MaDatHen == maDatHen);

        if (phieu == null) return NotFound();

        if (!LaNhanVienTiepNhan())
        {
            var (currentUserId, currentPhone) = await LayThongTinNguoiDungHienTaiAsync();
            bool laChuSoHuu = (currentUserId > 0 && phieu.MaNguoiTao == currentUserId)
                || (!string.IsNullOrEmpty(currentPhone) && phieu.BenhNhan.SoDienThoai == currentPhone);
            if (!laChuSoHuu)
                return Forbid();
        }

        var sdt = phieu.BenhNhan.SoDienThoai;
        var vm = new PhieuHenDienTuVM
        {
            MaDatHen           = phieu.MaDatHen,
            TrangThaiHen       = phieu.TrangThaiHen,
            TenBenhNhan        = phieu.BenhNhan.TenBenhNhan,
            SoDienThoaiAnPhan  = AnPhanSoDienThoai(sdt),
            TenBacSi           = $"{phieu.KhungGio.CaTruc.BacSi.HocVi} {phieu.KhungGio.CaTruc.BacSi.HoTenBacSi}".Trim(),
            TenChuyenKhoa      = phieu.KhungGio.CaTruc.BacSi.ChuyenKhoa?.TenChuyenKhoa ?? "",
            TenPhong           = phieu.KhungGio.CaTruc.PhongKham.TenPhong,
            NgayKham           = phieu.KhungGio.CaTruc.NgayTruc,
            GioBatDau          = phieu.KhungGio.GioBatDau,
            GioKetThuc         = phieu.KhungGio.GioKetThuc,
            LyDoKham           = phieu.LyDoKhamSoBo,
            ThoiGianTao        = phieu.ThoiGianTaoPhieu,
            CoCanhBao          = phieu.BenhNhan.CoCanhBao,
            QrCodeBase64       = QrCodeHelper.GeneratePngDataUri(BuildPhieuHenQrUrl(phieu.MaDatHen)),
        };

        ViewData["Title"] = $"Phiếu hẹn {phieu.MaDatHen}";
        return View(vm);
    }

    // ─── Hủy phiếu ──────────────────────────────────────────────────────────
    [Authorize]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> HuyPhieu(int maPhieuHen, string? returnUrl)
    {
        int maTaiKhoan = int.Parse(
            User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var (ok, loiMsg) = await _datLichSvc.HuyLichAsync(maPhieuHen, maTaiKhoan);
        if (ok)
        {
            if (_hub != null)
                await _hub.Clients.All.SendAsync("ClinicDataChanged");
            TempData["Success"] = "Hủy lịch hẹn thành công.";
        }
        else
            TempData["Error"] = loiMsg;

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return RedirectToAction(nameof(TraCuu));
    }

    // ─── Tra cứu ────────────────────────────────────────────────────────────
    [Authorize]
    public async Task<IActionResult> TraCuu(string? q)
    {
        ViewData["Title"] = "Tra cứu lịch hẹn";
        var vm = new KetQuaTraCuuVM { TuKhoa = q };
        bool laNhanVien = LaNhanVienTiepNhan();
        var (currentUserId, currentPhone) = laNhanVien ? (0, (string?)null) : await LayThongTinNguoiDungHienTaiAsync();

        if (string.IsNullOrWhiteSpace(q))
        {
            if (laNhanVien) return View(vm);

            if (!string.IsNullOrEmpty(currentPhone))
            {
                vm.TuKhoa = currentPhone;
                vm.DanhSachPhieu = await LayDanhSachPhieuAsync(
                    p => (currentUserId > 0 && p.MaNguoiTao == currentUserId) || p.BenhNhan.SoDienThoai == currentPhone);
            }
            else if (currentUserId > 0)
            {
                vm.DanhSachPhieu = await LayDanhSachPhieuAsync(
                    p => p.MaNguoiTao == currentUserId);
            }
            return View(vm);
        }

        var tuKhoa = q.Trim();
        bool timTheoMa = tuKhoa.StartsWith("BK", StringComparison.OrdinalIgnoreCase);
        var tuKhoaUpper = tuKhoa.ToUpper();

        if (laNhanVien)
        {
            vm.DanhSachPhieu = timTheoMa
                ? await LayDanhSachPhieuAsync(p => p.MaDatHen == tuKhoaUpper)
                : await LayDanhSachPhieuAsync(p => p.BenhNhan.SoDienThoai == tuKhoa);
        }
        else
        {
            vm.DanhSachPhieu = timTheoMa
                ? await LayDanhSachPhieuAsync(p =>
                    p.MaDatHen == tuKhoaUpper &&
                    ((currentUserId > 0 && p.MaNguoiTao == currentUserId) || (!string.IsNullOrEmpty(currentPhone) && p.BenhNhan.SoDienThoai == currentPhone)))
                : await LayDanhSachPhieuAsync(p =>
                    p.BenhNhan.SoDienThoai == tuKhoa &&
                    ((currentUserId > 0 && p.MaNguoiTao == currentUserId) || (!string.IsNullOrEmpty(currentPhone) && p.BenhNhan.SoDienThoai == currentPhone)));
        }

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> TienDoHangDoi(int maPhong, int? soThuTu, int? maPhieu = null)
    {
        var dto = await _datLichSvc.LayTienDoHangDoiAsync(maPhong, soThuTu, maPhieu);
        return Json(dto);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> TraCuuBenhNhan(string sdt)
    {
        var cleanSdt = (sdt ?? "").Trim();
        bool leTanMode = LaNhanVienTiepNhan();
        if (!leTanMode)
        {
            var (_, currentPhone) = await LayThongTinNguoiDungHienTaiAsync();
            if (string.IsNullOrEmpty(currentPhone) || !string.Equals(cleanSdt, currentPhone, StringComparison.Ordinal))
                return Forbid();
        }
        var result = await _datLichSvc.TraCuuBenhNhanAsync(cleanSdt, leTanMode);
        if (result == null) return Json(null);
        return Json(result);
    }

    private bool LaNhanVienTiepNhan() => User.IsInRole("Admin") || User.IsInRole("LeTan");

    private async Task<(int UserId, string? Phone)> LayThongTinNguoiDungHienTaiAsync()
    {
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId);
        TaiKhoan? tk = null;
        if (userId > 0)
        {
            tk = await _db.TaiKhoans.AsNoTracking()
                .FirstOrDefaultAsync(t => t.MaTaiKhoan == userId);
        }
        if (tk == null && !string.IsNullOrEmpty(User.Identity?.Name))
        {
            var ten = User.Identity.Name;
            tk = await _db.TaiKhoans.AsNoTracking()
                .FirstOrDefaultAsync(t => t.TenTaiKhoan == ten);
        }
        return (userId, tk?.SoDienThoai?.Trim());
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────
    private string BuildPhieuHenQrUrl(string maDatHen)
    {
        var host = Request.Host.HasValue ? Request.Host.Value : "localhost";
        var scheme = string.IsNullOrWhiteSpace(Request.Scheme) ? "https" : Request.Scheme;
        return $"{scheme}://{host}/DatLich/PhieuHen?maDatHen={Uri.EscapeDataString(maDatHen)}";
    }

    private static string AnPhanSoDienThoai(string sdt)
    {
        if (sdt.Length < 7) return sdt;
        return sdt[..3] + "***" + sdt[^3..];
    }

    /// <summary>
    /// Lấy SĐT từ tài khoản đang đăng nhập và Email từ bản ghi BenhNhan trùng SĐT (nếu có)
    /// để điền sẵn vào form xác nhận. Người dùng vẫn chỉnh sửa được.
    /// </summary>
    private async Task DienSanThongTinLienLacAsync(XacNhanDatLichVM vm)
    {
        TaiKhoan? tk = null;
        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var maTaiKhoan))
        {
            tk = await _db.TaiKhoans.AsNoTracking()
                .FirstOrDefaultAsync(t => t.MaTaiKhoan == maTaiKhoan);
        }
        if (tk == null && !string.IsNullOrEmpty(User.Identity?.Name))
        {
            var ten = User.Identity!.Name;
            tk = await _db.TaiKhoans.AsNoTracking()
                .FirstOrDefaultAsync(t => t.TenTaiKhoan == ten);
        }

        var sdt = tk?.SoDienThoai?.Trim();
        if (string.IsNullOrEmpty(sdt)) return;

        vm.SoDienThoai = sdt;
        vm.Email = await _db.BenhNhans.AsNoTracking()
            .Where(b => b.SoDienThoai == sdt)
            .Select(b => b.Email)
            .FirstOrDefaultAsync();
    }

    private async Task NapLaiThongTinSlot(XacNhanDatLichVM vm)
    {
        var kg = await _db.KhungGios
            .Include(k => k.CaTruc)
                .ThenInclude(c => c.BacSi)
                    .ThenInclude(b => b.ChuyenKhoa)
            .Include(k => k.CaTruc)
                .ThenInclude(c => c.PhongKham)
            .FirstOrDefaultAsync(k => k.MaKhungGio == vm.MaKhungGio);

        if (kg == null) return;
        vm.TenBacSi     = $"{kg.CaTruc.BacSi.HocVi} {kg.CaTruc.BacSi.HoTenBacSi}".Trim();
        vm.TenChuyenKhoa = kg.CaTruc.BacSi.ChuyenKhoa?.TenChuyenKhoa;
        vm.TenPhong     = kg.CaTruc.PhongKham.TenPhong;
        vm.NgayKham     = kg.CaTruc.NgayTruc;
        vm.GioBatDau    = kg.GioBatDau;
        vm.GioKetThuc   = kg.GioKetThuc;
        vm.PhienBanDongBase64 = kg.PhienBanDong == null
            ? null : Convert.ToBase64String(kg.PhienBanDong);
    }

    private async Task<List<PhieuHenTraCuuVM>> LayDanhSachPhieuAsync(
        System.Linq.Expressions.Expression<Func<PhieuDatHen, bool>> filter)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var phieus = await _db.PhieuDatHens
            .Include(p => p.BenhNhan)
            .Include(p => p.KhungGio)
                .ThenInclude(k => k.CaTruc)
                    .ThenInclude(c => c.BacSi)
                        .ThenInclude(b => b.ChuyenKhoa)
            .Include(p => p.KhungGio)
                .ThenInclude(k => k.CaTruc)
                    .ThenInclude(c => c.PhongKham)
            .Include(p => p.PhieuSoThuTu)
            .Where(filter)
            .OrderByDescending(p => p.ThoiGianTaoPhieu)
            .Take(20)
            .ToListAsync();

        var result = new List<PhieuHenTraCuuVM>();
        foreach (var p in phieus)
        {
            var stt = p.PhieuSoThuTu;
            HangDoiProgressDto? tienDo = null;
            if (stt != null
                && p.KhungGio.CaTruc.NgayTruc == today
                && stt.TrangThaiPhieu is "DangCho" or "DangGoi" or "DangKham")
            {
                tienDo = await _datLichSvc.LayTienDoHangDoiAsync(
                    p.KhungGio.CaTruc.MaPhong, stt.SoThuTu, stt.MaPhieu);
            }

            // Kiểm tra điều kiện hủy
            var loiHuy = _datLichSvc.KiemTraDieuKienHuy(p);
            var sdt    = p.BenhNhan.SoDienThoai;

            result.Add(new PhieuHenTraCuuVM
            {
                MaPhieuHen        = p.MaPhieuHen,
                MaDatHen          = p.MaDatHen,
                TrangThaiHen      = p.TrangThaiHen,
                TenBenhNhan       = p.BenhNhan.TenBenhNhan,
                SoDienThoaiAnPhan = AnPhanSoDienThoai(sdt),
                TenBacSi          = $"{p.KhungGio.CaTruc.BacSi.HocVi} {p.KhungGio.CaTruc.BacSi.HoTenBacSi}".Trim(),
                TenChuyenKhoa     = p.KhungGio.CaTruc.BacSi.ChuyenKhoa?.TenChuyenKhoa ?? "",
                TenPhong          = p.KhungGio.CaTruc.PhongKham.TenPhong,
                NgayKham          = p.KhungGio.CaTruc.NgayTruc,
                GioBatDau         = p.KhungGio.GioBatDau,
                ThoiGianTao       = p.ThoiGianTaoPhieu,
                SoThuTuBenhNhan   = stt?.SoThuTu,
                TienDoHangDoi     = tienDo,
                CoTheHuy          = loiHuy == null,
                LyDoKhongTheHuy   = loiHuy,
                MaPhong           = p.KhungGio.CaTruc.MaPhong,
                QrCodeBase64      = QrCodeHelper.GeneratePngDataUri(BuildPhieuHenQrUrl(p.MaDatHen)),
            });
        }
        return result;
    }
}
