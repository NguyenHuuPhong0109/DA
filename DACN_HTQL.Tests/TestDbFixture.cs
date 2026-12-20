using Microsoft.EntityFrameworkCore;
using DACN_HTQL.Data;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace DACN_HTQL.Tests;

public static class TestDbFixture
{
    public const string ConnectionString = "Server=(localdb)\\MSSQLLocalDB;Database=DACN_HTQL;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;";

    private static readonly object _lock = new();
    private static bool _initialized = false;

    public static ClinicDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ClinicDbContext>()
            .UseSqlServer(ConnectionString)
            .EnableSensitiveDataLogging()
            .Options;

        return new ClinicDbContext(options);
    }

    public static async Task EnsureDatabaseInitializedAsync()
    {
        if (_initialized) return;

        lock (_lock)
        {
            if (_initialized) return;
        }

        using var db = CreateContext();
        await db.Database.EnsureCreatedAsync();
        await DbInitializer.InitializeAsync(db);

        lock (_lock)
        {
            _initialized = true;
        }
    }

    /// <summary>
    /// Dọn sạch dữ liệu tạm do unit test tạo ra để không để lại bản ghi rác trong DB DACN_HTQL.
    /// </summary>
    public static async Task CleanupTestDataAsync(
        int? maPhong = null,
        IEnumerable<int>? maBenhNhans = null,
        IEnumerable<string>? soDienThoais = null)
    {
        using var db = CreateContext();
        var bnIds = (maBenhNhans ?? Enumerable.Empty<int>()).Where(id => id > 0).Distinct().ToList();

        if (soDienThoais != null)
        {
            var sdts = soDienThoais.Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().ToList();
            if (sdts.Count > 0)
            {
                var foundIds = await db.BenhNhans
                    .Where(b => sdts.Contains(b.SoDienThoai))
                    .Select(b => b.MaBenhNhan)
                    .ToListAsync();
                foreach (var id in foundIds)
                {
                    if (!bnIds.Contains(id)) bnIds.Add(id);
                }
            }
        }

        if (maPhong.HasValue || bnIds.Count > 0)
        {
            var stts = await db.PhieuSoThuTus
                .Where(p => (maPhong.HasValue && p.MaPhong == maPhong.Value) || bnIds.Contains(p.MaBenhNhan))
                .ToListAsync();
            if (stts.Count > 0) db.PhieuSoThuTus.RemoveRange(stts);

            var pdhs = await db.PhieuDatHens
                .Where(p => bnIds.Contains(p.MaBenhNhan) || (maPhong.HasValue && p.KhungGio.CaTruc.MaPhong == maPhong.Value))
                .ToListAsync();
            if (pdhs.Count > 0) db.PhieuDatHens.RemoveRange(pdhs);

            await db.SaveChangesAsync();
        }

        if (maPhong.HasValue)
        {
            var cas = await db.CaTrucs
                .Where(c => c.MaPhong == maPhong.Value)
                .ToListAsync();
            if (cas.Count > 0) db.CaTrucs.RemoveRange(cas);
            await db.SaveChangesAsync();

            var pk = await db.PhongKhams.FindAsync(maPhong.Value);
            if (pk != null)
            {
                db.PhongKhams.Remove(pk);
                await db.SaveChangesAsync();
            }
        }

        if (bnIds.Count > 0)
        {
            var bns = await db.BenhNhans
                .Where(b => bnIds.Contains(b.MaBenhNhan))
                .ToListAsync();
            if (bns.Count > 0)
            {
                db.BenhNhans.RemoveRange(bns);
                await db.SaveChangesAsync();
            }
        }
    }
}
