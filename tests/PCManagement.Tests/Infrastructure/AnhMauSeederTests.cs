using Microsoft.EntityFrameworkCore;
using PCManagement.Infrastructure.Persistence.Seed;
using PCManagement.Tests.TestData;

namespace PCManagement.Tests.Infrastructure;

public class AnhMauSeederTests : IDisposable
{
    private readonly string _thuMuc = Path.Combine(Path.GetTempPath(), "AnhMau_" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_thuMuc)) Directory.Delete(_thuMuc, true);
    }

    [Fact]
    public void MoiLinhKienMau_DeuCoAnh()
    {
        var anh = AnhMauSeeder.DanhSachAnhMau();
        var thieu = DuLieuMauLinhKien.TaoDanhSach().Where(l => !anh.ContainsKey(l.MaLK)).Select(l => $"{l.MaLK} {l.TenLK}");
        Assert.Empty(thieu);
    }

    [Fact]
    public async Task GanAnh_CoFileThat_VaKhongGanLaiAnhDaXoa()
    {
        var factory = new InMemoryDbFactory();
        await using (var db = factory.CreateDbContext())
        {
            await DataSeeder.SeedAsync(db);
            (await db.LinhKiens.FirstAsync(l => l.MaLK == "CPU002")).Anh = "anh-rieng.png";
            (await db.LinhKiens.FirstAsync(l => l.MaLK == "CPU003")).TenLK = "Tên đã sửa";
            await db.SaveChangesAsync();
            await AnhMauSeeder.GanAnhAsync(db, _thuMuc);
        }

        await using (var db = factory.CreateDbContext())
        {
            var cpu1 = await db.LinhKiens.FirstAsync(l => l.MaLK == "CPU001");
            Assert.True(new FileInfo(Path.Combine(_thuMuc, cpu1.Anh!)).Length > 0);
            Assert.Equal("anh-rieng.png", (await db.LinhKiens.FirstAsync(l => l.MaLK == "CPU002")).Anh);
            Assert.Null((await db.LinhKiens.FirstAsync(l => l.MaLK == "CPU003")).Anh);

            var mb = await db.LinhKiens.FirstAsync(l => l.MaLK == "MB001");
            mb.Anh = null;                                              // người dùng xóa ảnh
            await db.SaveChangesAsync();
            File.Delete(Path.Combine(_thuMuc, cpu1.Anh!));              // file ảnh bị mất
            await AnhMauSeeder.GanAnhAsync(db, _thuMuc);
            Assert.True(File.Exists(Path.Combine(_thuMuc, cpu1.Anh!)));
        }

        await using var kt = factory.CreateDbContext();
        Assert.Null((await kt.LinhKiens.FirstAsync(l => l.MaLK == "MB001")).Anh);
    }
}
