using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using DACN_HTQL.Data;

namespace DACN_HTQL.Services;

public class VangHenService
{
    private readonly ClinicDbContext _db;
    private readonly ILogger<VangHenService> _logger;

    public VangHenService(ClinicDbContext db, ILogger<VangHenService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<(int SoVangHen, int SoNhacLich)> QuetVaXuLyAsync(CancellationToken cancellationToken = default)
    {
        if (_db.Database.IsRelational() && _db.Database.CurrentTransaction == null)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            try
            {
                var result = await ThucHienQuetAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);
                return result;
            }
            catch (SqlException ex) when (ex.Number == 1205)
            {
                await tx.RollbackAsync(cancellationToken);
                _logger.LogWarning(ex, "[VangHenService] Xung đột đồng thời (Deadlock 1205), bỏ qua lượt quét hiện tại.");
                return (0, 0);
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx && sqlEx.Number == 1205)
            {
                await tx.RollbackAsync(cancellationToken);
                _logger.LogWarning(ex, "[VangHenService] Xung đột đồng thời (Deadlock 1205), bỏ qua lượt quét hiện tại.");
                return (0, 0);
            }
        }

        return await ThucHienQuetAsync(cancellationToken);
    }

    private async Task<(int SoVangHen, int SoNhacLich)> ThucHienQuetAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);
        var tomorrow = today.AddDays(1);

        int soVangHen = 0;
        int soNhacLich = 0;

        var phieuQuaHan = await _db.PhieuDatHens
            .Include(p => p.KhungGio)
                .ThenInclude(k => k.CaTruc)
            .Include(p => p.BenhNhan)
            .Include(p => p.PhieuSoThuTu)
            .Where(p => (p.TrangThaiHen == "ChoXacNhan" || p.TrangThaiHen == "DaXacNhan")
                     && p.PhieuSoThuTu == null
                     && p.KhungGio != null
                     && p.KhungGio.CaTruc != null)
            .ToListAsync(cancellationToken);

        foreach (var p in phieuQuaHan)
        {
            if (p.TrangThaiHen is not ("ChoXacNhan" or "DaXacNhan") || p.PhieuSoThuTu != null)
                continue;

            var thoiDiemHen = p.KhungGio.CaTruc.NgayTruc.ToDateTime(p.KhungGio.GioBatDau);
            if (now > thoiDiemHen.AddMinutes(30))
            {
                p.TrangThaiHen = "VangHen";
                if (p.BenhNhan != null)
                {
                    p.BenhNhan.SoLanVangHen += 1;
                    p.BenhNhan.CoCanhBao = p.BenhNhan.SoLanVangHen >= 2;
                }
                soVangHen++;
                _logger.LogWarning("[VangHenService] Phiếu hẹn {MaDatHen} của bệnh nhân {TenBN} đã quá hạn 30 phút -> Đánh dấu VangHen (Số lần vắng: {SoLan})",
                    p.MaDatHen, p.BenhNhan?.TenBenhNhan, p.BenhNhan?.SoLanVangHen);
            }
        }

        var phieuNhacLich = await _db.PhieuDatHens
            .Include(p => p.KhungGio)
                .ThenInclude(k => k.CaTruc)
            .Include(p => p.BenhNhan)
            .Where(p => p.GuiNhacLich == false
                     && (p.TrangThaiHen == "ChoXacNhan" || p.TrangThaiHen == "DaXacNhan")
                     && p.KhungGio != null
                     && p.KhungGio.CaTruc != null
                     && p.KhungGio.CaTruc.NgayTruc == tomorrow)
            .ToListAsync(cancellationToken);

        foreach (var p in phieuNhacLich)
        {
            p.GuiNhacLich = true;
            soNhacLich++;
            _logger.LogInformation("[VangHenService - NHẮC LỊCH] Đã gửi thông báo nhắc lịch cho {TenBN} (SĐT: {SDT}) - Giờ khám: {Gio} ngày {Ngay}",
                p.BenhNhan?.TenBenhNhan, p.BenhNhan?.SoDienThoai, p.KhungGio.GioBatDau.ToString(@"hh\:mm"), tomorrow.ToString("dd/MM/yyyy"));
        }

        if (soVangHen > 0 || soNhacLich > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        return (soVangHen, soNhacLich);
    }
}
