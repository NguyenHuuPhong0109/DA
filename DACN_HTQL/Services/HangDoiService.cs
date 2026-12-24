using Microsoft.EntityFrameworkCore;
using DACN_HTQL.Data;
using DACN_HTQL.Models.Entities;

namespace DACN_HTQL.Services;

public class HangDoiService
{
    public const int NguongChongDoiLuotPhut = 45;
    private readonly ClinicDbContext _db;

    public HangDoiService(ClinicDbContext db) { _db = db; }

    public async Task<(PhieuSoThuTu? Phieu, string? Error)> CheckInDatTruocAsync(
        int maPhieuHen, int maPhong)
    {
        if (_db.Database.IsRelational() && _db.Database.CurrentTransaction == null)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var result = await ThucHienCheckInDatTruocAsync(maPhieuHen, maPhong);
            if (result.Phieu != null)
                await tx.CommitAsync();
            else
                await tx.RollbackAsync();
            return result;
        }

        return await ThucHienCheckInDatTruocAsync(maPhieuHen, maPhong);
    }

    private async Task<(PhieuSoThuTu? Phieu, string? Error)> ThucHienCheckInDatTruocAsync(
        int maPhieuHen, int maPhong)
    {
        var phieuHen = await _db.PhieuDatHens
            .Include(p => p.BenhNhan)
            .Include(p => p.KhungGio)
                .ThenInclude(k => k.CaTruc)
            .Include(p => p.PhieuSoThuTu)
            .FirstOrDefaultAsync(p => p.MaPhieuHen == maPhieuHen);

        if (phieuHen == null)
            return (null, "Không tìm thấy phiếu hẹn.");

        if (phieuHen.TrangThaiHen is "DaHuy" or "DaCheckIn" or "DaKham" or "VangHen" || phieuHen.PhieuSoThuTu != null)
            return (null, $"Phiếu hẹn đang ở trạng thái [{phieuHen.TrangThaiHen}], không thể check-in.");

        var gioHen = phieuHen.KhungGio.GioBatDau;
        var thoiDiemHen = phieuHen.KhungGio.CaTruc.NgayTruc.ToDateTime(gioHen);
        var thoiGianTre = (DateTime.Now - thoiDiemHen).TotalMinutes;

        if (thoiGianTre > 30)
        {
            return (null,
                $"Bệnh nhân đến trễ hơn 30 phút (giờ hẹn {gioHen:HH\\:mm}). Phiếu đã quá hạn vắng hẹn. Vui lòng tiếp nhận theo diện khách vãng lai.");
        }

        string loaiKhach;
        int mucUuTien;
        if (thoiGianTre <= 15)
        {
            loaiKhach = "DatTruoc";
            mucUuTien = 1;
        }
        else
        {
            loaiKhach = "DatTruocTre";
            mucUuTien = 2;
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        int soThuTuMoi = await DemSoThuTuTiepTheoAsync(today);
        var phieu = new PhieuSoThuTu
        {
            SoThuTu         = soThuTuMoi,
            NgayCapSo       = today,
            LoaiKhach       = loaiKhach,
            MucUuTien       = mucUuTien,
            GioHen          = gioHen,
            ThoiGianCheckIn = DateTime.Now,
            TrangThaiPhieu  = "DangCho",
            MaPhong         = maPhong,
            MaBenhNhan      = phieuHen.MaBenhNhan,
            MaPhieuHen      = maPhieuHen,
        };
        phieuHen.TrangThaiHen = "DaCheckIn";
        _db.PhieuSoThuTus.Add(phieu);
        await _db.SaveChangesAsync();

        return (phieu, null);
    }

    public async Task<(PhieuSoThuTu Phieu, bool IsNew)> CheckInVangLaiAsync(
        string soDienThoai, int maPhong, string? tenBenhNhan = null, bool khanCap = false)
    {
        var bn = await _db.BenhNhans
            .FirstOrDefaultAsync(b => b.SoDienThoai == soDienThoai.Trim());

        bool isNew = false;
        var cleanTen = tenBenhNhan?.Trim();
        if (bn == null)
        {
            bn = new BenhNhan
            {
                TenBenhNhan  = !string.IsNullOrWhiteSpace(cleanTen) ? cleanTen : "Khách vãng lai",
                SoDienThoai  = soDienThoai.Trim(),
                SoLanVangHen = 0,
            };
            _db.BenhNhans.Add(bn);
            await _db.SaveChangesAsync();
            isNew = true;
        }
        else if (!string.IsNullOrWhiteSpace(cleanTen) && bn.TenBenhNhan != cleanTen)
        {
            bn.TenBenhNhan = cleanTen;
            await _db.SaveChangesAsync();
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        string loaiKhach = khanCap ? "KhanCap" : "VangLai";
        int mucUuTien = khanCap ? 1 : 3;
        PhieuSoThuTu phieu;

        if (_db.Database.IsRelational() && _db.Database.CurrentTransaction == null)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            int soThuTuMoi = await DemSoThuTuTiepTheoAsync(today);
            phieu = new PhieuSoThuTu
            {
                SoThuTu         = soThuTuMoi,
                NgayCapSo       = today,
                LoaiKhach       = loaiKhach,
                MucUuTien       = mucUuTien,
                GioHen          = null,
                ThoiGianCheckIn = DateTime.Now,
                TrangThaiPhieu  = "DangCho",
                MaPhong         = maPhong,
                MaBenhNhan      = bn.MaBenhNhan,
                MaPhieuHen      = null,
            };
            _db.PhieuSoThuTus.Add(phieu);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        else
        {
            int soThuTuMoi = await DemSoThuTuTiepTheoAsync(today);
            phieu = new PhieuSoThuTu
            {
                SoThuTu         = soThuTuMoi,
                NgayCapSo       = today,
                LoaiKhach       = loaiKhach,
                MucUuTien       = mucUuTien,
                GioHen          = null,
                ThoiGianCheckIn = DateTime.Now,
                TrangThaiPhieu  = "DangCho",
                MaPhong         = maPhong,
                MaBenhNhan      = bn.MaBenhNhan,
                MaPhieuHen      = null,
            };
            _db.PhieuSoThuTus.Add(phieu);
            await _db.SaveChangesAsync();
        }

        return (phieu, isNew);
    }

    public async Task<GoiSoResultDto?> GoiSoTiepTheoAsync(int maPhong, TimeOnly? mockGioHienTai = null)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        bool dangBan = await _db.PhieuSoThuTus.AnyAsync(p =>
            p.MaPhong == maPhong &&
            p.NgayCapSo == today &&
            (p.TrangThaiPhieu == "DangGoi" || p.TrangThaiPhieu == "DangKham"));

        if (dangBan)
        {
            return new GoiSoResultDto
            {
                ErrorMessage = "Phòng đang có bệnh nhân đang gọi hoặc đang khám, vui lòng hoàn tất trước khi gọi số tiếp theo."
            };
        }

        var dangCho = await _db.PhieuSoThuTus
            .Include(p => p.BenhNhan)
            .Include(p => p.PhongKham)
                .ThenInclude(pk => pk.ChuyenKhoa)
            .Where(p => p.MaPhong == maPhong
                     && p.NgayCapSo == today
                     && p.TrangThaiPhieu == "DangCho")
            .ToListAsync();

        if (!dangCho.Any()) return null;

        var chon = SapXepHangDoi(dangCho, mockGioHienTai).FirstOrDefault();
        if (chon == null) return null;

        chon.TrangThaiPhieu = "DangGoi";
        chon.SoLanGoi       = 1;
        chon.ThoiGianGoiSo  = DateTime.Now;
        await _db.SaveChangesAsync();

        return new GoiSoResultDto
        {
            MaPhieu        = chon.MaPhieu,
            SoThuTu        = chon.SoThuTu,
            LoaiKhach      = chon.LoaiKhach,
            MucUuTien      = chon.MucUuTien,
            Prefix         = LoaiKhachToPrefix(chon.LoaiKhach),
            TenBenhNhan    = chon.BenhNhan?.TenBenhNhan ?? "",
            TenPhong       = chon.PhongKham?.TenPhong ?? "",
            TenChuyenKhoa  = chon.PhongKham?.ChuyenKhoa?.TenChuyenKhoa ?? "",
            SoLanGoi       = chon.SoLanGoi,
            TrangThaiPhieu = chon.TrangThaiPhieu,
        };
    }

    public async Task<GoiSoResultDto?> GoiLaiAsync(int maPhieu)
    {
        var phieu = await _db.PhieuSoThuTus
            .Include(p => p.BenhNhan)
            .Include(p => p.PhongKham)
                .ThenInclude(pk => pk.ChuyenKhoa)
            .Include(p => p.PhieuDatHen)
                .ThenInclude(ph => ph!.BenhNhan)
            .FirstOrDefaultAsync(p => p.MaPhieu == maPhieu);

        if (phieu == null || phieu.TrangThaiPhieu != "DangGoi")
            return null;

        if (phieu.SoLanGoi >= 3)
            return null;

        phieu.SoLanGoi++;
        phieu.ThoiGianGoiSo = DateTime.Now;
        await _db.SaveChangesAsync();

        return new GoiSoResultDto
        {
            MaPhieu        = phieu.MaPhieu,
            SoThuTu        = phieu.SoThuTu,
            LoaiKhach      = phieu.LoaiKhach,
            MucUuTien      = phieu.MucUuTien,
            Prefix         = LoaiKhachToPrefix(phieu.LoaiKhach),
            TenBenhNhan    = phieu.BenhNhan?.TenBenhNhan ?? "",
            TenPhong       = phieu.PhongKham?.TenPhong ?? "",
            TenChuyenKhoa  = phieu.PhongKham?.ChuyenKhoa?.TenChuyenKhoa ?? "",
            SoLanGoi       = phieu.SoLanGoi,
            TrangThaiPhieu = phieu.TrangThaiPhieu,
        };
    }

    public async Task<string?> QuaLuotAsync(int maPhieu)
    {
        var phieu = await _db.PhieuSoThuTus
            .Include(p => p.PhieuDatHen)
                .ThenInclude(ph => ph!.BenhNhan)
            .FirstOrDefaultAsync(p => p.MaPhieu == maPhieu);

        if (phieu == null) return "Phiếu không tồn tại.";

        if (phieu.TrangThaiPhieu != "DangGoi")
            return "Chỉ có thể qua lượt bệnh nhân đang được gọi.";

        phieu.TrangThaiPhieu = "QuaLuot";

        if (phieu.PhieuDatHen != null)
        {
            phieu.PhieuDatHen.TrangThaiHen = "VangHen";
            phieu.PhieuDatHen.BenhNhan.SoLanVangHen++;
        }

        await _db.SaveChangesAsync();
        return null;
    }

    public async Task<string?> KhoiPhucHangChoAsync(int maPhieu)
    {
        var phieu = await _db.PhieuSoThuTus
            .Include(p => p.PhieuDatHen)
                .ThenInclude(ph => ph!.BenhNhan)
            .FirstOrDefaultAsync(p => p.MaPhieu == maPhieu);

        if (phieu == null) return "Phiếu không tồn tại.";
        if (phieu.TrangThaiPhieu != "QuaLuot")
            return "Chỉ khôi phục được phiếu ở trạng thái Qua lượt.";

        phieu.TrangThaiPhieu = "DangCho";
        phieu.MucUuTien      = 3;
        phieu.SoLanGoi       = 0;

        if (phieu.PhieuDatHen?.TrangThaiHen == "VangHen")
        {
            phieu.PhieuDatHen.TrangThaiHen = "DaCheckIn";
            if (phieu.PhieuDatHen.BenhNhan != null && phieu.PhieuDatHen.BenhNhan.SoLanVangHen > 0)
            {
                phieu.PhieuDatHen.BenhNhan.SoLanVangHen--;
            }
        }

        await _db.SaveChangesAsync();
        return null;
    }

    public async Task<List<PhongChoVM>> LayThongKePhongChoAsync(int maChuyenKhoa = 0)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        var query = _db.PhongKhams
            .Where(p => p.TrangThai == "HoatDong");

        if (maChuyenKhoa > 0)
            query = query.Where(p => p.MaChuyenKhoa == maChuyenKhoa);

        var phongs = (await query
            .Include(p => p.ChuyenKhoa)
            .ToListAsync())
            .OrderBy(p => TachSoPhong(p.TenPhong))
            .ThenBy(p => p.MaPhong)
            .ToList();

        var result = new List<PhongChoVM>();

        foreach (var p in phongs)
        {
            int soCho = await _db.PhieuSoThuTus.CountAsync(x =>
                x.MaPhong == p.MaPhong &&
                x.NgayCapSo == today &&
                x.TrangThaiPhieu == "DangCho");

            int soDangGoi = await _db.PhieuSoThuTus.CountAsync(x =>
                x.MaPhong == p.MaPhong &&
                x.NgayCapSo == today &&
                x.TrangThaiPhieu == "DangGoi");

            result.Add(new PhongChoVM
            {
                MaPhong       = p.MaPhong,
                TenPhong      = p.TenPhong,
                MaChuyenKhoa  = p.MaChuyenKhoa,
                TenChuyenKhoa = p.ChuyenKhoa?.TenChuyenKhoa ?? "",
                SoDangCho     = soCho,
                SoDangGoi     = soDangGoi,
            });
        }

        return result;
    }

    public async Task<Dictionary<int, TimeOnly>> TinhGioHenDuKienTheoPhongAsync(
        int maPhong, DateOnly? ngay = null, DateTime? mockNow = null)
    {
        var today = ngay ?? DateOnly.FromDateTime(DateTime.Today);
        var now = mockNow ?? DateTime.Now;
        var nowTime = TimeOnly.FromDateTime(now);

        var caTrucs = await _db.CaTrucs
            .Where(c => c.MaPhong == maPhong && c.NgayTruc == today)
            .OrderBy(c => c.GioBatDauCa)
            .ToListAsync();

        var caHienTai = caTrucs.FirstOrDefault(c => c.GioBatDauCa <= nowTime && nowTime <= c.GioKetThucCa)
                     ?? caTrucs.FirstOrDefault(c => c.GioBatDauCa > nowTime)
                     ?? caTrucs.LastOrDefault();

        int slotMinutes = caHienTai?.ThoiLuongMoiKhungGio > 0 ? caHienTai.ThoiLuongMoiKhungGio : 15;

        var phieus = await _db.PhieuSoThuTus
            .Where(p => p.MaPhong == maPhong && p.NgayCapSo == today)
            .ToListAsync();

        var result = new Dictionary<int, TimeOnly>();
        if (phieus.Count == 0) return result;

        DateTime cursor;
        var dangKham = phieus
            .Where(p => p.TrangThaiPhieu == "DangKham")
            .OrderByDescending(p => p.ThoiGianBatDauKham ?? p.ThoiGianCheckIn)
            .FirstOrDefault();

        if (dangKham != null)
        {
            var finishEst = (dangKham.ThoiGianBatDauKham ?? now).AddMinutes(slotMinutes);
            cursor = finishEst > now ? finishEst : now;
        }
        else if (caHienTai != null)
        {
            var caStart = today.ToDateTime(caHienTai.GioBatDauCa);
            cursor = now > caStart ? now : caStart;
        }
        else
        {
            cursor = now;
        }

        var dangGoiList = phieus
            .Where(p => p.TrangThaiPhieu == "DangGoi")
            .OrderBy(p => p.ThoiGianGoiSo ?? p.ThoiGianCheckIn)
            .ToList();

        var dangChoSorted = SapXepHangDoi(
            phieus.Where(p => p.TrangThaiPhieu == "DangCho"),
            nowTime,
            now);

        foreach (var p in dangGoiList.Concat(dangChoSorted))
        {
            if (p.GioHen.HasValue)
            {
                var gioHenDt = today.ToDateTime(p.GioHen.Value);
                var baseDt = cursor > gioHenDt ? cursor : gioHenDt;
                cursor = baseDt.AddMinutes(slotMinutes);
            }
            else if (p.TrangThaiPhieu == "DangGoi")
            {
                var goiDt = p.ThoiGianGoiSo ?? now;
                result[p.MaPhieu] = TimeOnly.FromDateTime(goiDt);
                var nextDt = goiDt.AddMinutes(slotMinutes);
                if (nextDt > cursor) cursor = nextDt;
            }
            else
            {
                result[p.MaPhieu] = TimeOnly.FromDateTime(cursor);
                cursor = cursor.AddMinutes(slotMinutes);
            }
        }

        foreach (var p in phieus.Where(p => !p.GioHen.HasValue &&
            (p.TrangThaiPhieu == "DangKham" || p.TrangThaiPhieu == "HoanTat" || p.TrangThaiPhieu == "QuaLuot")))
        {
            var dt = p.ThoiGianBatDauKham ?? p.ThoiGianGoiSo ?? p.ThoiGianCheckIn;
            result[p.MaPhieu] = TimeOnly.FromDateTime(dt);
        }

        return result;
    }

    public static List<PhieuSoThuTu> SapXepHangDoi(
        IEnumerable<PhieuSoThuTu> items, TimeOnly? mockGioHienTai = null, DateTime? mockThoiDiem = null)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var thoiDiemHienTai = mockThoiDiem
            ?? (mockGioHienTai.HasValue ? today.ToDateTime(mockGioHienTai.Value) : DateTime.Now);
        var now = mockGioHienTai ?? TimeOnly.FromDateTime(thoiDiemHienTai);
        var chuaGoiLan = now.AddMinutes(15);

        return items
            .OrderBy(p =>
            {
                if (p.LoaiKhach == "KhanCap") return 0;
                if (p.MucUuTien == 3 && (thoiDiemHienTai - p.ThoiGianCheckIn).TotalMinutes >= NguongChongDoiLuotPhut) return 1;
                if (p.MucUuTien == 1 && p.LoaiKhach != "KhanCap" && p.GioHen.HasValue && p.GioHen.Value <= chuaGoiLan) return 2;
                if (p.MucUuTien == 2) return 3;
                if (p.MucUuTien == 3) return 4;
                return 5;
            })
            .ThenBy(p => (p.MucUuTien == 1 && p.LoaiKhach != "KhanCap") ? (p.GioHen ?? TimeOnly.MaxValue) : TimeOnly.MinValue)
            .ThenBy(p => p.ThoiGianCheckIn)
            .ToList();
    }

    private async Task<int> DemSoThuTuTiepTheoAsync(DateOnly ngay)
    {
        var maxSo = await _db.PhieuSoThuTus
            .Where(p => p.NgayCapSo == ngay)
            .Select(p => (int?)p.SoThuTu)
            .MaxAsync();

        return (maxSo ?? 0) + 1;
    }

    public static string LoaiKhachToPrefix(string loaiKhach) => loaiKhach switch
    {
        "KhanCap"     => "K",
        "DatTruoc"    => "A",
        "VangLai"     => "W",
        "DatTruocTre" => "L",
        "ThongThuong" => "A",
        _             => "A",
    };

    public static string FormatSoThuTu(PhieuSoThuTu p) => p.SoThuTu.ToString();

    public static int TachSoPhong(string? tenPhong)
    {
        if (string.IsNullOrWhiteSpace(tenPhong)) return int.MaxValue;
        var m = System.Text.RegularExpressions.Regex.Match(tenPhong, @"\d+");
        return m.Success && int.TryParse(m.Value, out int n) ? n : int.MaxValue;
    }
}

public class GoiSoResultDto
{
    public int    MaPhieu        { get; set; }
    public int    SoThuTu        { get; set; }
    public string LoaiKhach      { get; set; } = "";
    public int    MucUuTien      { get; set; } = 3;
    public string Prefix         { get; set; } = "A";
    public string TenBenhNhan    { get; set; } = "";
    public string TenPhong       { get; set; } = "";
    public string TenChuyenKhoa  { get; set; } = "";
    public int    SoLanGoi       { get; set; }
    public string TrangThaiPhieu { get; set; } = "";
    public string? ErrorMessage  { get; set; }
    public string MaSoThuTu => SoThuTu.ToString();
}

public class PhongChoVM
{
    public int    MaPhong       { get; set; }
    public string TenPhong      { get; set; } = "";
    public int    MaChuyenKhoa  { get; set; }
    public string TenChuyenKhoa { get; set; } = "";
    public int    SoDangCho     { get; set; }
    public int    SoDangGoi     { get; set; }
}
