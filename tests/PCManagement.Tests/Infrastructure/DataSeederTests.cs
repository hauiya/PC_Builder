using Microsoft.EntityFrameworkCore;
using PCManagement.DuLieu;
using PCManagement.Application.Settings.Services;
using PCManagement.Domain.Common;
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
    /// <summary>CSDL vừa tạo chỉ có thứ phần mềm bắt buộc phải có, còn linh kiện, giá, nhà phân phối… để cửa hàng tự nhập.</summary>
    [Fact]
    public async Task CSDLMoi_KhongCoDuLieuCuaHangNao()
    {
        var factory = new InMemoryDbFactory();
        await using (var db = factory.CreateDbContext()) await DataSeeder.SeedAsync(db);

        await using var kt = factory.CreateDbContext();
        Assert.Empty(await kt.LinhKiens.ToListAsync());
        Assert.Empty(await kt.LichSuGias.ToListAsync());
        Assert.Empty(await kt.NhaPhanPhois.ToListAsync());
        Assert.Empty(await kt.KhachHangs.ToListAsync());
        Assert.Empty(await kt.BaoGias.ToListAsync());
        Assert.Empty(await kt.AnhLuuTrus.ToListAsync());
        Assert.Equal("", (await kt.CaiDats.SingleAsync(c => c.Khoa == KhoaCaiDat.TenCuaHang)).GiaTri);
    }

    [Fact]
    public async Task CSDLMoi_DuDanhMucNenDeBatDauNhap()
    {
        var factory = new InMemoryDbFactory();
        await using (var db = factory.CreateDbContext()) await DataSeeder.SeedAsync(db);

        await using var kt = factory.CreateDbContext();
        Assert.Equal(10, await kt.NhomLinhKiens.CountAsync());
        Assert.Equal(["AM4", "AM5", "LGA1700", "LGA1851"], await kt.Sockets.Select(s => s.MaSocket).OrderBy(m => m).ToListAsync());
        Assert.Contains(await kt.ChipsetDoiCPUs.ToListAsync(), c => c is { Chipset: "B760", DoiCPU: "Core 14th", CanCapNhatBIOS: false });
        Assert.NotEmpty(await kt.Hangs.ToListAsync());
        Assert.Equal(7, await kt.HoSoNhuCaus.CountAsync());
        Assert.Equal("admin", (await kt.NguoiDungs.SingleAsync()).TenDangNhap);
    }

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

    private static DashboardService TongQuan(InMemoryDbFactory f) => new(
        new Repository<LinhKien>(f), new Repository<BaoGia>(f), new BaoGiaRepository(f),
        new Repository<HoSoNhuCau>(f), new Repository<LichSuGia>(f), new Repository<CaiDat>(f));

    [Fact]
    public async Task Dashboard_CSDLMoi_NhacNhapThongTinCuaHang_ToiKhiNhapXong()
    {
        var factory = new InMemoryDbFactory();
        await using (var db = factory.CreateDbContext()) await DataSeeder.SeedAsync(db);
        Assert.True((await TongQuan(factory).LayTongQuanAsync()).ChuaCoTenCuaHang);

        await new Repository<CaiDat>(factory).SuaAsync([KhoaCaiDat.TenCuaHang], c => c.GiaTri = "PC Hoàng Long");
        Assert.False((await TongQuan(factory).LayTongQuanAsync()).ChuaCoTenCuaHang);
    }

    [Fact]
    public async Task Dashboard_CoDuLieuMau_DemDungHoSoVaLinhKien()
    {
        var factory = new InMemoryDbFactory();
        await using (var db = factory.CreateDbContext()) await DuLieuMau.NapAsync(db);

        var tq = await TongQuan(factory).LayTongQuanAsync();

        Assert.Equal(DanhSachLinhKien.TaoDanhSach().Count, tq.SoLinhKien);
        Assert.Equal(2, tq.SoLinhKienHetHang);       // Ryzen 9 9950X, Corsair 96GB
        Assert.Equal(7, tq.SoHoSoNhuCau);
        Assert.Equal(2, tq.SoLanDoiGia7Ngay);        // VGA004 (3 ngày), RAM006 (5 ngày)
    }
}
