using Microsoft.EntityFrameworkCore;
using PCManagement.Application.Settings.Services;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.Quotation;
using PCManagement.Domain.Entities.Recommendation;
using PCManagement.Infrastructure.Persistence.Seed;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Infrastructure.Repositories;
using PCManagement.Infrastructure.Repositories.Quotation;
using PCManagement.Tests.TestData;

namespace PCManagement.Tests.Infrastructure;

public class DataSeederTests
{
    [Fact]
    public async Task Seed_ChayHaiLan_KhongTaoTrung()
    {
        var factory = new InMemoryDbFactory();
        await using (var db = factory.CreateDbContext()) await DataSeeder.SeedAsync(db);
        await using (var db = factory.CreateDbContext()) await DataSeeder.SeedAsync(db);

        await using var kt = factory.CreateDbContext();
        Assert.Equal(10, await kt.NhomLinhKiens.CountAsync());
        Assert.Equal(1, await kt.NguoiDungs.CountAsync());
    }

    [Fact]
    public async Task Seed_MoiHoSoNhuCau_TongTyLeBang100()
    {
        var factory = new InMemoryDbFactory();
        await using (var db = factory.CreateDbContext()) await DataSeeder.SeedAsync(db);

        await using var kt = factory.CreateDbContext();
        var hoSos = await kt.HoSoNhuCaus.Include(h => h.PhanBoNganSachs).ToListAsync();
        Assert.NotEmpty(hoSos);
        Assert.All(hoSos, h => Assert.True(h.KiemTraTongTyLe(), $"Hồ sơ {h.MaHoSo} có tổng tỷ lệ ≠ 100"));
    }

    [Fact]
    public async Task Dashboard_SauKhiSeed_DemDungHoSoVaLinhKien()
    {
        var factory = new InMemoryDbFactory();
        await using (var db = factory.CreateDbContext()) await DataSeeder.SeedAsync(db);

        var service = new DashboardService(
            new Repository<LinhKien>(factory), new Repository<BaoGia>(factory), new BaoGiaRepository(factory),
            new Repository<HoSoNhuCau>(factory), new Repository<LichSuGia>(factory), new Repository<CaiDat>(factory));

        var tq = await service.LayTongQuanAsync();

        Assert.Equal(DuLieuMauLinhKien.TaoDanhSach().Count, tq.SoLinhKien);
        Assert.Equal(2, tq.SoLinhKienHetHang);       // Ryzen 9 9950X, Corsair 96GB
        Assert.Equal(7, tq.SoHoSoNhuCau);
        Assert.Equal(2, tq.SoLanDoiGia7Ngay);        // VGA004 (3 ngày), RAM006 (5 ngày)
    }
}
