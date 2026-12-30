using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using PCAdvisor.Mau;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.Import;
using PCManagement.Domain.Entities.Quotation;
using PCManagement.Infrastructure.Backup;
using PCManagement.Infrastructure.Persistence;
using PCManagement.Infrastructure.Persistence.Seed;
using PCManagement.Infrastructure.Repositories.Catalog;
using PCManagement.Infrastructure.Repositories.Quotation;
using PCManagement.Infrastructure.Storage;
using PCManagement.Tests.TestData;

namespace PCManagement.Tests.Settings;

/// <summary>Cửa hàng lên V3 từ bản 2.x còn 95 linh kiện mẫu: xóa được, nhưng không được mất thứ cửa hàng đã dùng.</summary>
public class XoaDuLieuMauTests : IDisposable
{
    private readonly string _goc = Path.Combine(Path.GetTempPath(), "XoaMau_" + Guid.NewGuid().ToString("N"));
    private readonly InMemoryDbFactory _db = new();
    private string ThuMucAnh => Path.Combine(_goc, "Images");

    public void Dispose()
    {
        if (Directory.Exists(_goc)) Directory.Delete(_goc, true);
    }

    /// <summary>CSDL y như bản 2.7 để lại: linh kiện mẫu có ảnh "mau_…" chép sẵn trong thư mục ảnh.</summary>
    private async Task<DuLieuMauService> TaoCSDLBan27Async()
    {
        await using (var db = _db.CreateDbContext())
        {
            await DuLieuMau.NapAsync(db);
            await AnhMauSeeder.GanAnhAsync(db, ThuMucAnh);
        }
        var anh = new ImageStorageService(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["App:ImageFolder"] = ThuMucAnh }).Build(), _db);
        return new DuLieuMauService(_db, anh, new SaoLuuService(_db, anh, Path.Combine(_goc, "tudong")));
    }

    private async Task<T> DocAsync<T>(Func<AppDbContext, Task<T>> doc)
    {
        await using var db = _db.CreateDbContext();
        return await doc(db);
    }

    [Fact]
    public async Task ChuaDungToi_XoaHet_ConLaiDanhMucNen()
    {
        var sv = await TaoCSDLBan27Async();
        Assert.Equal(95, await sv.DemAsync());

        var kq = await sv.XoaAsync();

        Assert.Equal((95, 0), (kq.DaXoa, kq.GiuLai));
        Assert.True(File.Exists(kq.FileSaoLuu));
        Assert.Equal(0, await DocAsync(d => d.LinhKiens.CountAsync() ));
        Assert.Equal(0, await DocAsync(d => d.LichSuGias.CountAsync()));
        Assert.Equal(0, await DocAsync(d => d.TanNhietSockets.CountAsync()));
        Assert.Equal(0, await DocAsync(d => d.NhaPhanPhois.CountAsync()));
        Assert.Equal(10, await DocAsync(d => d.NhomLinhKiens.CountAsync()));
        Assert.Equal(7, await DocAsync(d => d.HoSoNhuCaus.CountAsync()));
        Assert.Equal(1, await DocAsync(d => d.NguoiDungs.CountAsync()));
        Assert.Empty(Directory.GetFiles(ThuMucAnh, "mau_*"));
        Assert.Equal(0, await sv.DemAsync());
    }

    [Fact]
    public async Task BanSaoLuuTruocKhiXoa_KhoiPhucLaiDuDuLieuMau()
    {
        var sv = await TaoCSDLBan27Async();
        var kq = await sv.XoaAsync();

        var anh = new ImageStorageService(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["App:ImageFolder"] = ThuMucAnh }).Build(), _db);
        await new SaoLuuService(_db, anh, Path.Combine(_goc, "tudong")).KhoiPhucAsync(kq.FileSaoLuu);

        Assert.Equal(95, await DocAsync(d => d.LinhKiens.CountAsync()));
    }

    [Fact]
    public async Task LinhKienMauDaSuaGia_LaCuaCuaHang_PhaiGiuLai()
    {
        var sv = await TaoCSDLBan27Async();
        var repo = new LinhKienRepository(_db);
        var lk = (await repo.LayDayDuAsync("VGA004"))!;
        lk.GiaBan = 7_500_000;
        await repo.CapNhatAsync(lk, "ND001");

        var kq = await sv.XoaAsync();

        Assert.Equal((94, 1), (kq.DaXoa, kq.GiuLai));
        Assert.Equal("VGA004", await DocAsync(d => d.LinhKiens.Select(l => l.MaLK).SingleAsync()));
        Assert.Equal(3, await DocAsync(d => d.LichSuGias.CountAsync(l => l.MaLK == "VGA004")));
        Assert.True(File.Exists(Path.Combine(ThuMucAnh, "mau_VGA004.jpg")));
    }

    [Fact]
    public async Task LinhKienMauDaCoTrongBaoGia_PhaiGiuLai()
    {
        var sv = await TaoCSDLBan27Async();
        await new BaoGiaRepository(_db).LuuAsync(new BaoGia
        {
            MaND = "ND001", HieuLucDen = DateTime.Today.AddDays(7),
            ChiTietBaoGias = [new ChiTietBaoGia { MaLK = "CPU001", TenLKLuuLai = "x", SoLuong = 1, DonGia = 1 }],
        }, new KhachHang { HoTen = "Khách" });

        var kq = await sv.XoaAsync();

        Assert.Equal((94, 1), (kq.DaXoa, kq.GiuLai));
        Assert.True(await DocAsync(d => d.LinhKiens.AnyAsync(l => l.MaLK == "CPU001")));
    }

    /// <summary>Linh kiện tự thêm không bị đụng tới, kể cả bản nhân ra từ linh kiện mẫu và còn dùng chung ảnh với nó.</summary>
    [Fact]
    public async Task LinhKienTuThem_VaNhanBanTuMau_KhongBiXoa_KhongMatAnh()
    {
        var sv = await TaoCSDLBan27Async();
        await using (var db = _db.CreateDbContext())
        {
            db.LinhKiens.Add(new CPU { MaLK = "CPU013", MaNhom = "CPU", MaHang = "INTEL", TenLK = "Intel Core i3-12100F (bản sao)", Anh = "mau_CPU001.jpg" });
            db.LinhKiens.Add(new PSU { MaLK = "PSU011", MaNhom = "PSU", MaHang = "MSI", TenLK = "Nguồn của cửa hàng" });
            await db.SaveChangesAsync();
        }

        await sv.XoaAsync();

        Assert.Equal(["CPU013", "PSU011"], await DocAsync(d => d.LinhKiens.Select(l => l.MaLK).OrderBy(m => m).ToListAsync()));
        Assert.True(File.Exists(Path.Combine(ThuMucAnh, "mau_CPU001.jpg")));
        Assert.False(File.Exists(Path.Combine(ThuMucAnh, "mau_CPU002.jpg")));
    }

    [Fact]
    public async Task NhaPhanPhoiMauDaDungDeNhapFile_PhaiGiuLai()
    {
        var sv = await TaoCSDLBan27Async();
        await using (var db = _db.CreateDbContext())
        {
            db.LanNhapFiles.Add(new LanNhapFile { MaLan = "LN1", MaNPP = "NPP001", MaND = "ND001", TenFile = "a.xlsx" });
            db.NhaPhanPhois.Add(new NhaPhanPhoi { MaNPP = "NPP003", TenNPP = "Viễn Sơn" });
            await db.SaveChangesAsync();
        }

        await sv.XoaAsync();

        Assert.Equal(["NPP001", "NPP003"], await DocAsync(d => d.NhaPhanPhois.Select(n => n.MaNPP).OrderBy(m => m).ToListAsync()));
    }

    [Fact]
    public async Task CSDLMoiCuaV3_KhongCoGiDeXoa()
    {
        await using (var db = _db.CreateDbContext()) await DataSeeder.SeedAsync(db);
        var anh = new ImageStorageService(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["App:ImageFolder"] = ThuMucAnh }).Build(), _db);
        var sv = new DuLieuMauService(_db, anh, new SaoLuuService(_db, anh, Path.Combine(_goc, "tudong")));

        Assert.Equal(0, await sv.DemAsync());
    }
}
