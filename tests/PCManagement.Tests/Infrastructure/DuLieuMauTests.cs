using Microsoft.EntityFrameworkCore;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Infrastructure.Persistence.Seed;
using PCManagement.Tests.TestData;

namespace PCManagement.Tests.Infrastructure;

/// <summary>Kiểm tra dữ liệu mẫu nhất quán, để thuật toán tương thích / đề xuất có dữ liệu đúng mà chạy.</summary>
public class DuLieuMauTests
{
    private static async Task<InMemoryDbFactory> TaoDbDaSeedAsync()
    {
        var factory = new InMemoryDbFactory();
        await using var db = factory.CreateDbContext();
        await DataSeeder.SeedAsync(db);
        return factory;
    }

    [Theory]
    [InlineData(MaNhomLinhKien.CPU)]
    [InlineData(MaNhomLinhKien.Mainboard)]
    [InlineData(MaNhomLinhKien.RAM)]
    [InlineData(MaNhomLinhKien.VGA)]
    [InlineData(MaNhomLinhKien.OCung)]
    [InlineData(MaNhomLinhKien.PSU)]
    [InlineData(MaNhomLinhKien.Case)]
    [InlineData(MaNhomLinhKien.TanNhiet)]
    public async Task MoiNhomKiemTraTuongThich_CoItNhat10LinhKien(string maNhom)
    {
        var factory = await TaoDbDaSeedAsync();
        await using var db = factory.CreateDbContext();

        Assert.True(await db.LinhKiens.CountAsync(l => l.MaNhom == maNhom) >= 10);
    }

    [Fact]
    public async Task MaHangVaSocket_DeuTonTaiTrongDanhMuc()
    {
        var factory = await TaoDbDaSeedAsync();
        await using var db = factory.CreateDbContext();
        var hangs = await db.Hangs.Select(h => h.MaHang).ToListAsync();
        var sockets = await db.Sockets.Select(s => s.MaSocket).ToListAsync();

        Assert.All(await db.LinhKiens.ToListAsync(), l => Assert.Contains(l.MaHang, hangs));
        Assert.All(await db.CPUs.ToListAsync(), c => Assert.Contains(c.MaSocket, sockets));
        Assert.All(await db.Mainboards.ToListAsync(), m => Assert.Contains(m.MaSocket, sockets));
        Assert.All(await db.TanNhietSockets.ToListAsync(), t => Assert.Contains(t.MaSocket, sockets));
    }

    [Fact]
    public async Task MoiChipsetMainboardVaDoiCPU_CoTrongBangChipsetDoiCPU()
    {
        var factory = await TaoDbDaSeedAsync();
        await using var db = factory.CreateDbContext();
        var bang = await db.ChipsetDoiCPUs.ToListAsync();

        Assert.All(await db.Mainboards.ToListAsync(),
            m => Assert.Contains(bang, b => b.Chipset == m.Chipset));
        Assert.All(await db.CPUs.ToListAsync(),
            c => Assert.Contains(bang, b => b.DoiCPU == c.DoiCPU));
    }

    [Fact]
    public async Task MoiCPU_CoItNhatMotMainboardCungSocket()
    {
        var factory = await TaoDbDaSeedAsync();
        await using var db = factory.CreateDbContext();
        var socketMain = await db.Mainboards.Select(m => m.MaSocket).Distinct().ToListAsync();

        Assert.All(await db.CPUs.ToListAsync(), c => Assert.Contains(c.MaSocket, socketMain));
    }

    [Fact]
    public async Task MoiTanNhiet_HoTroItNhatMotSocket()
    {
        var factory = await TaoDbDaSeedAsync();
        await using var db = factory.CreateDbContext();

        var tans = await db.TanNhiets.Include(t => t.TanNhietSockets).ToListAsync();
        Assert.All(tans, t => Assert.NotEmpty(t.TanNhietSockets));
    }

    [Fact]
    public void MaLinhKien_KhongTrung()
    {
        var ds = DuLieuMauLinhKien.TaoDanhSach();
        Assert.Equal(ds.Count, ds.Select(l => l.MaLK).Distinct().Count());
    }

    [Fact]
    public async Task LichSuGiaMau_GiaMoiCuoiCungBangGiaBanHienTai()
    {
        var factory = await TaoDbDaSeedAsync();
        await using var db = factory.CreateDbContext();

        var lichSu = await db.LichSuGias.ToListAsync();
        Assert.Equal(6, lichSu.Count);
        foreach (var nhom in lichSu.GroupBy(l => l.MaLK))
        {
            var lk = await db.LinhKiens.SingleAsync(l => l.MaLK == nhom.Key);
            Assert.Equal(lk.GiaBan, nhom.OrderBy(l => l.NgayThayDoi).Last().GiaMoi);
        }
    }
}
