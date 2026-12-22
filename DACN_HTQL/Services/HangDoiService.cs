using Microsoft.EntityFrameworkCore;
using DACN_HTQL.Data;
using DACN_HTQL.Models.Entities;

namespace DACN_HTQL.Services;

/// <summary>
/// Dịch vụ hàng đợi 3 mức ưu tiên (A > L > W):
///   MucUuTien=1 — DatTruoc    mã A-xxx  (đúng giờ / sớm / trễ ≤15 phút)
///   MucUuTien=2 — DatTruocTre mã L-xxx  (trễ 16–30 phút)
///   MucUuTien=3 — VangLai     mã W-xxx  (walk-in) hoặc quay lại sau QuaLuot
/// </summary>
public class HangDoiService
{
    private readonly ClinicDbContext _db;

    public HangDoiService(ClinicDbContext db) { _db = db; }

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    //  CHECK-IN: KhĂ¡ch Ä‘áº·t trÆ°á»›c
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

    /// <summary>
    /// Thá»±c hiá»‡n check-in cho bá»‡nh nhĂ¢n Ä‘Ă£ cĂ³ PhieuDatHen (DaXacNhan / ChoXacNhan).
    /// Tráº£ vá» (PhieuSoThuTu, errorMessage).
    /// </summary>
    public async Task<(PhieuSoThuTu? Phieu, string? Error)> CheckInDatTruocAsync(
        int maPhieuHen, int maPhong)
    {
        var phieuHen = await _db.PhieuDatHens
            .Include(p => p.BenhNhan)
            .Include(p => p.KhungGio)
                .ThenInclude(k => k.CaTruc)
            .FirstOrDefaultAsync(p => p.MaPhieuHen == maPhieuHen);

        if (phieuHen == null)
            return (null, "KhĂ´ng tĂ¬m tháº¥y phiáº¿u háº¹n.");

        if (phieuHen.TrangThaiHen is "DaHuy" or "DaCheckIn" or "DaKham" or "VangHen")
            return (null, $"Phieu hen dang o trang thai [{phieuHen.TrangThaiHen}], khong the check-in.");

        // TĂ­nh Ä‘á»™ trá»… so vá»›i giá» háº¹n
        var gioHen   = phieuHen.KhungGio.GioBatDau;
        var thoiDiemHen = phieuHen.KhungGio.CaTruc.NgayTruc.ToDateTime(gioHen);
        var thoiGianTre = (DateTime.Now - thoiDiemHen).TotalMinutes; // dÆ°Æ¡ng = trá»…, Ă¢m = sá»›m

        if (thoiGianTre > 30)
        {
            // Trá»… quĂ¡ 30 phĂºt â†’ quĂ¡ háº¡n
            return (null,
                $"Bá»‡nh nhĂ¢n Ä‘áº¿n trá»… hÆ¡n 30 phĂºt (giá» háº¹n {gioHen:HH\\:mm}). " +
                "Phiáº¿u Ä‘Ă£ quĂ¡ háº¡n váº¯ng háº¹n. Vui lĂ²ng tiáº¿p nháº­n theo diá»‡n khĂ¡ch vĂ£ng lai.");
        }

        // PhĂ¢n loáº¡i Æ°u tiĂªn
        string loaiKhach;
        int    mucUuTien;

        if (thoiGianTre <= 15)
        {
            loaiKhach  = "DatTruoc";
            mucUuTien  = 1;
        }
        else // 16â€“30 phĂºt
        {
            loaiKhach  = "DatTruocTre";
            mucUuTien  = 2;
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        PhieuSoThuTu phieu;

        if (_db.Database.IsRelational())
        {
            await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            int soThuTuMoi = await DemSoThuTuTiepTheoAsync(today);
            phieu = new PhieuSoThuTu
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
        }

        return (phieu, null);
    }

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    //  CHECK-IN: KhĂ¡ch vĂ£ng lai (Walk-in)
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

    public async Task<(PhieuSoThuTu Phieu, bool IsNew)> CheckInVangLaiAsync(
        string soDienThoai, int maPhong)
    {
        // TĂ¬m hoáº·c táº¡o bá»‡nh nhĂ¢n
        var bn = await _db.BenhNhans
            .FirstOrDefaultAsync(b => b.SoDienThoai == soDienThoai.Trim());

        bool isNew = false;
        if (bn == null)
        {
            bn = new BenhNhan
            {
                TenBenhNhan  = "KhĂ¡ch vĂ£ng lai",
                SoDienThoai  = soDienThoai.Trim(),
                SoLanVangHen = 0,
            };
            _db.BenhNhans.Add(bn);
            await _db.SaveChangesAsync();
            isNew = true;
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        PhieuSoThuTu phieu;

        if (_db.Database.IsRelational())
        {
            await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            int soThuTuMoi = await DemSoThuTuTiepTheoAsync(today);
            phieu = new PhieuSoThuTu
            {
                SoThuTu         = soThuTuMoi,
                NgayCapSo       = today,
                LoaiKhach       = "VangLai",
                MucUuTien       = 3,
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
                LoaiKhach       = "VangLai",
                MucUuTien       = 3,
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

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    //  THUáº¬T TOĂN Gá»ŒI Sá» TIáº¾P THEO (cá»­a sá»• kĂ­ch hoáº¡t giá» háº¹n)
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

    /// <summary>
    /// Chá»n Ä‘Ăºng ngÆ°á»i tiáº¿p theo Ä‘á»ƒ gá»i dá»±a trĂªn 4 nhĂ³m Æ°u tiĂªn.
    /// Cáº­p nháº­t DB vĂ  tráº£ vá» DTO káº¿t quáº£.
    /// </summary>
    public async Task<GoiSoResultDto?> GoiSoTiepTheoAsync(int maPhong, TimeOnly? mockGioHienTai = null)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var now   = mockGioHienTai ?? TimeOnly.FromDateTime(DateTime.Now);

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

        // Láº¥y toĂ n bá»™ phiáº¿u DangCho cá»§a phĂ²ng hĂ´m nay
        var dangCho = await _db.PhieuSoThuTus
            .Include(p => p.BenhNhan)
            .Include(p => p.PhongKham)
                .ThenInclude(pk => pk.ChuyenKhoa)
            .Where(p => p.MaPhong == maPhong
                     && p.NgayCapSo == today
                     && p.TrangThaiPhieu == "DangCho")
            .ToListAsync();

        if (!dangCho.Any()) return null;

        var chuaGoiLan = now.AddMinutes(15); // cửa sổ kích hoạt: GioHen <= Now + 15 phút

        // Nhóm 1: DatTruoc (A-xxx, MucUuTien == 1) đã vào cửa sổ kích hoạt
        var nhom1 = dangCho
            .Where(p => p.MucUuTien == 1 && p.GioHen.HasValue && p.GioHen.Value <= chuaGoiLan)
            .OrderBy(p => p.GioHen)
            .ThenBy(p => p.ThoiGianCheckIn)
            .ToList();

        // Nhóm 2: DatTruocTre (L-xxx, MucUuTien == 2 — Đặt trước đi trễ 16–30 phút)
        var nhom2 = dangCho
            .Where(p => p.MucUuTien == 2)
            .OrderBy(p => p.ThoiGianCheckIn)
            .ToList();

        // Nhóm 3: VangLai (W-xxx) & QuaLuot quay lại (MucUuTien == 3)
        var nhom3 = dangCho
            .Where(p => p.MucUuTien == 3)
            .OrderBy(p => p.ThoiGianCheckIn)
            .ToList();

        // Nhóm 4 (dự phòng): DatTruoc (A-xxx, MucUuTien == 1) đến sớm chưa vào cửa sổ
        var nhom4 = dangCho
            .Where(p => p.MucUuTien == 1 && (!p.GioHen.HasValue || p.GioHen.Value > chuaGoiLan))
            .OrderBy(p => p.GioHen)
            .ThenBy(p => p.ThoiGianCheckIn)
            .ToList();

        // Chọn người đứng đầu: A (vào cửa sổ) > L > W/Khôi phục > A (đến sớm)
        PhieuSoThuTu? chon = nhom1.FirstOrDefault()
                          ?? nhom2.FirstOrDefault()
                          ?? nhom3.FirstOrDefault()
                          ?? nhom4.FirstOrDefault();

        if (chon == null) return null;

        // Cáº­p nháº­t tráº¡ng thĂ¡i
        chon.TrangThaiPhieu = "DangGoi";
        chon.SoLanGoi       = 1;
        chon.ThoiGianGoiSo  = DateTime.Now;
        await _db.SaveChangesAsync();

        return new GoiSoResultDto
        {
            MaPhieu      = chon.MaPhieu,
            SoThuTu      = chon.SoThuTu,
            LoaiKhach    = chon.LoaiKhach,
            MucUuTien    = chon.MucUuTien,
            Prefix       = LoaiKhachToPrefix(chon.LoaiKhach),
            TenBenhNhan  = chon.BenhNhan?.TenBenhNhan ?? "",
            TenPhong     = chon.PhongKham?.TenPhong ?? "",
            TenChuyenKhoa = chon.PhongKham?.ChuyenKhoa?.TenChuyenKhoa ?? "",
            SoLanGoi     = chon.SoLanGoi,
            TrangThaiPhieu = chon.TrangThaiPhieu,
        };
    }

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    //  Gá»ŒI Láº I (Recall)
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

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
        {
            // ÄĂ£ gá»i Ä‘á»§ 3 láº§n â€” khĂ´ng gá»i thĂªm, tráº£ null bĂ¡o caller nĂªn hiá»‡n QuaLuot
            return null;
        }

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

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    //  QUA LÆ¯á»¢T
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

    public async Task<string?> QuaLuotAsync(int maPhieu)
    {
        var phieu = await _db.PhieuSoThuTus
            .Include(p => p.PhieuDatHen)
                .ThenInclude(ph => ph!.BenhNhan)
            .FirstOrDefaultAsync(p => p.MaPhieu == maPhieu);

        if (phieu == null) return "Phiáº¿u khĂ´ng tá»“n táº¡i.";

        if (phieu.TrangThaiPhieu != "DangGoi")
            return "Chỉ có thể qua lượt bệnh nhân đang được gọi.";

        phieu.TrangThaiPhieu = "QuaLuot";

        // Cáº­p nháº­t PhieuDatHen náº¿u cĂ³
        if (phieu.PhieuDatHen != null)
        {
            phieu.PhieuDatHen.TrangThaiHen = "VangHen";
            phieu.PhieuDatHen.BenhNhan.SoLanVangHen++;
        }

        await _db.SaveChangesAsync();
        return null;
    }

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    //  KHĂ”I PHá»¤C VĂ€O HĂ€NG CHá»œ (sau QuaLuot)
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

    public async Task<string?> KhoiPhucHangChoAsync(int maPhieu)
    {
        var phieu = await _db.PhieuSoThuTus
            .Include(p => p.PhieuDatHen)
                .ThenInclude(ph => ph!.BenhNhan)
            .FirstOrDefaultAsync(p => p.MaPhieu == maPhieu);

        if (phieu == null) return "Phiếu không tồn tại.";
        if (phieu.TrangThaiPhieu != "QuaLuot")
            return "Chỉ khôi phục được phiếu ở trạng thái Quá lượt.";

        // Xuống cuối hàng đợi với ưu tiên thấp nhất (Mức 3)
        phieu.TrangThaiPhieu = "DangCho";
        phieu.MucUuTien      = 3;
        phieu.SoLanGoi       = 0;

        // Nếu phiếu hẹn đã VangHen -> trả về DaCheckIn và hoàn lại SoLanVangHen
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

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    //  THá»NG KĂ: Sá»‘ ngÆ°á»i Ä‘ang chá» theo phĂ²ng (cho LeTan chá»n phĂ²ng)
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

    public async Task<List<PhongChoVM>> LayThongKePhongChoAsync(int maChuyenKhoa = 0)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        var query = _db.PhongKhams
            .Where(p => p.TrangThai == "HoatDong");

        if (maChuyenKhoa > 0)
            query = query.Where(p => p.MaChuyenKhoa == maChuyenKhoa);

        var phongs = await query
            .Include(p => p.ChuyenKhoa)
            .OrderBy(p => p.TenPhong)
            .ToListAsync();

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
                MaPhong      = p.MaPhong,
                TenPhong     = p.TenPhong,
                TenChuyenKhoa = p.ChuyenKhoa?.TenChuyenKhoa ?? "",
                SoDangCho    = soCho,
                SoDangGoi    = soDangGoi,
            });
        }

        return result;
    }

    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•
    //  HELPERS
    // â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•

    /// <summary>
    /// Sắp xếp danh sách phiếu STT theo đúng 4 nhóm gọi khám: A (cửa sổ 15p) > L > W/Khôi phục > A (đến sớm).
    /// </summary>
    public static List<PhieuSoThuTu> SapXepHangDoi(
        IEnumerable<PhieuSoThuTu> items, TimeOnly? mockGioHienTai = null)
    {
        var now = mockGioHienTai ?? TimeOnly.FromDateTime(DateTime.Now);
        var chuaGoiLan = now.AddMinutes(15);

        return items
            .OrderBy(p =>
            {
                if (p.MucUuTien == 1 && p.GioHen.HasValue && p.GioHen.Value <= chuaGoiLan) return 1;
                if (p.MucUuTien == 2) return 2;
                if (p.MucUuTien == 3) return 3;
                return 4;
            })
            .ThenBy(p => p.MucUuTien == 1 ? (p.GioHen ?? TimeOnly.MaxValue) : TimeOnly.MinValue)
            .ThenBy(p => p.ThoiGianCheckIn)
            .ToList();
    }

    /// <summary>
    /// Đếm số phiếu hôm nay của phòng theo prefix loại khách để sinh STT tiếp theo.
    /// A = DatTruoc (MucUuTien=1 đúng giờ)
    /// L = DatTruocTre (MucUuTien=2 trễ 16–30 phút)
    /// W = VangLai (MucUuTien=3)
    /// </summary>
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
        "DatTruoc"    => "A",
        "VangLai"     => "W",
        "DatTruocTre" => "L",
        "ThongThuong" => "A",   // compat cÅ©
        _             => "A",
    };

    public static string FormatSoThuTu(PhieuSoThuTu p) => p.SoThuTu.ToString();
}

// â”€â”€ DTOs â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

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
    public string TenChuyenKhoa { get; set; } = "";
    public int    SoDangCho     { get; set; }
    public int    SoDangGoi     { get; set; }
}
