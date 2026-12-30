using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Settings.Dtos;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Domain.Entities.Import;
using PCManagement.Domain.Entities.Quotation;
using PCManagement.Domain.Enums;
using PCManagement.DuLieu;
using PCManagement.Infrastructure.Backup;
using PCManagement.Infrastructure.Persistence;
using PCManagement.Infrastructure.Persistence.Seed;
using PCManagement.Infrastructure.Repositories.Catalog;
using PCManagement.Infrastructure.Repositories.Quotation;
using PCManagement.Infrastructure.Storage;
using PCManagement.Tests.TestData;

namespace PCManagement.Tests.Settings;

/// <summary>
/// Nạp nhanh 95 linh kiện từ file PCManagement.DuLieu.dll vào CSDL trống, và dọn chúng đi (kể cả phần bản 2.x tự nạp)
/// mà không được mất thứ cửa hàng đã dùng.
/// </summary>
public class DuLieuCoSanTests : IDisposable
{
    private readonly string _goc = Path.Combine(Path.GetTempPath(), "DuLieuCoSan_" + Guid.NewGuid().ToString("N"));
    private readonly InMemoryDbFactory _db = new();
    private string ThuMucAnh => Path.Combine(_goc, "Images");

    public void Dispose()
    {
        if (Directory.Exists(_goc)) Directory.Delete(_goc, true);
    }

    private ImageStorageService KhoAnh() => new(new ConfigurationBuilder().AddInMemoryCollection(
        new Dictionary<string, string?> { ["App:ImageFolder"] = ThuMucAnh }).Build(), _db);

    private DuLieuCoSanService TaoService(string maND = "ND001", bool coFile = true)
    {
        var phien = new PhienGia();
        phien.DatNguoiDung(maND, "x", "Người nạp", VaiTro.QuanLy);
        return new DuLieuCoSanService(_db, KhoAnh(), new SaoLuuService(_db, KhoAnh(), Path.Combine(_goc, "tudong")), phien,
            () => coFile ? new GoiDuLieu() : null);
    }

    /// <summary>CSDL y như bản 2.7 để lại: ảnh "mau_…" chỉ nằm trong thư mục ảnh, và bảng CaiDat có dấu "đã gắn ảnh".</summary>
    private async Task<DuLieuCoSanService> TaoCSDLBan27Async()
    {
        await using (var db = _db.CreateDbContext())
        {
            await DuLieuMau.NapAsync(db);
            db.CaiDats.Add(new CaiDat { Khoa = "DaGanAnhMau", GiaTri = "1" });
            await db.SaveChangesAsync();
            Directory.CreateDirectory(ThuMucAnh);
            foreach (var ten in await db.LinhKiens.Select(l => l.Anh!).ToListAsync()) File.WriteAllBytes(Path.Combine(ThuMucAnh, ten), [1, 2, 3]);
        }
        return TaoService();
    }

    // ======================= Nạp nhanh =======================
    [Fact]
    public async Task NapNhanh_VaoCSDLTrong_DuLinhKienAnhLichSuGia_ConTaiKhoanGiuNguyen()
    {
        await using (var db = _db.CreateDbContext()) await DataSeeder.SeedAsync(db);
        var matKhau = await DocAsync(d => d.NguoiDungs.Select(n => n.MatKhauHash).SingleAsync());
        var sv = TaoService();
        Assert.Equal(95, await sv.SoNapDuocAsync());

        var kq = await sv.NapAsync();

        Assert.Equal(new KetQuaNapNhanh(95, 95, 2), kq);
        Assert.Equal(12, await DocAsync(d => d.CPUs.CountAsync(c => c.MaSocket != null && c.DiemHieuNang > 0)));
        Assert.Equal(36, await DocAsync(d => d.TanNhietSockets.CountAsync()));
        Assert.All(await DocAsync(d => d.LichSuGias.ToListAsync()), l => Assert.Equal("ND001", l.MaND));
        Assert.Equal(95, await DocAsync(d => d.AnhLuuTrus.CountAsync()));   // máy nhân viên lấy ảnh từ đây
        Assert.Equal(95, Directory.GetFiles(ThuMucAnh, "mau_*.jpg").Length);
        Assert.Equal(matKhau, await DocAsync(d => d.NguoiDungs.Select(n => n.MatKhauHash).SingleAsync()));
        Assert.Equal(0, await DocAsync(d => d.KhachHangs.CountAsync()) + await DocAsync(d => d.BaoGias.CountAsync()));
        Assert.Equal(0, await sv.SoNapDuocAsync());
    }

    [Fact]
    public async Task NapNhanh_KhiCuaHangDaNhapLinhKien_KhongDungToi()
    {
        await using (var db = _db.CreateDbContext())
        {
            await DataSeeder.SeedAsync(db);
            db.LinhKiens.Add(new CPU { MaLK = "CPU001", MaNhom = "CPU", MaHang = "INTEL", TenLK = "CPU của cửa hàng", DaAn = true });
            await db.SaveChangesAsync();
        }
        var sv = TaoService();

        Assert.Equal(0, await sv.SoNapDuocAsync());
        await Assert.ThrowsAsync<BusinessException>(() => sv.NapAsync());

        Assert.Equal("CPU của cửa hàng", await DocAsync(d => d.LinhKiens.Select(l => l.TenLK).SingleAsync()));
    }

    [Fact]
    public async Task KhongCoFileDuLieu_KhongMoiNap_BaoLoiRoKhiGoi()
    {
        await using (var db = _db.CreateDbContext()) await DataSeeder.SeedAsync(db);
        var sv = TaoService(coFile: false);
        Assert.Equal(0, await sv.SoNapDuocAsync());
        Assert.Contains("PCManagement.DuLieu.dll", (await Assert.ThrowsAsync<BusinessException>(() => sv.NapAsync())).Message);
    }

    /// <summary>Người dùng tự bấm nạp thì Tổng quan không được nhắc xóa như với dữ liệu bản 2.x tự nạp. Xóa xong thì nạp lại được.</summary>
    [Fact]
    public async Task NapNhanhXong_KhongBiCoiLaDuLieuBanCu_XoaXongNapLaiDuoc()
    {
        await using (var db = _db.CreateDbContext()) await DataSeeder.SeedAsync(db);
        var sv = TaoService();
        await sv.NapAsync();
        Assert.Equal(new LinhKienCoSan(95, TuBanCu: false), await sv.DemAsync());

        await sv.XoaAsync();
        Assert.Equal(0, await DocAsync(d => d.AnhLuuTrus.CountAsync()));
        Assert.Equal(95, (await sv.NapAsync()).SoLinhKien);
    }

    [Fact]
    public void FileDuLieuCanhPhanMem_MoDuoc_CoDuAnh()
    {
        var goi = TimGoiDuLieu.Tim(AppContext.BaseDirectory);   // project test tham chiếu nên file nằm sẵn cạnh test
        Assert.NotNull(goi);
        Assert.All(goi.TaoLinhKien(), l =>
        {
            using var anh = goi.MoAnh(l.Anh!);
            Assert.True(anh?.Length > 1000, l.MaLK);
        });
    }

    [Fact]
    public void KhongCoFileHoacFileHong_BoQua_KhongLamHongPhanMem()
    {
        Directory.CreateDirectory(_goc);
        Assert.Null(TimGoiDuLieu.Tim(_goc));
        File.WriteAllText(Path.Combine(_goc, TimGoiDuLieu.TenFile), "không phải dll");
        Assert.Null(TimGoiDuLieu.Tim(_goc));
    }

    // ======================= Dọn đi =======================

    private async Task<T> DocAsync<T>(Func<AppDbContext, Task<T>> doc)
    {
        await using var db = _db.CreateDbContext();
        return await doc(db);
    }

    [Fact]
    public async Task ChuaDungToi_XoaHet_ConLaiDanhMucNen()
    {
        var sv = await TaoCSDLBan27Async();
        Assert.Equal(new LinhKienCoSan(95, TuBanCu: true), await sv.DemAsync());

        var kq = await sv.XoaAsync();

        Assert.Equal((95, 0), (kq.DaXoa, kq.GiuLai));
        Assert.True(File.Exists(kq.FileSaoLuu));
        Assert.Equal(0, await DocAsync(d => d.LinhKiens.CountAsync()));
        Assert.Equal(0, await DocAsync(d => d.LichSuGias.CountAsync()));
        Assert.Equal(0, await DocAsync(d => d.TanNhietSockets.CountAsync()));
        Assert.Equal(0, await DocAsync(d => d.NhaPhanPhois.CountAsync()));
        Assert.Equal(10, await DocAsync(d => d.NhomLinhKiens.CountAsync()));
        Assert.Equal(7, await DocAsync(d => d.HoSoNhuCaus.CountAsync()));
        Assert.Equal(1, await DocAsync(d => d.NguoiDungs.CountAsync()));
        Assert.Empty(Directory.GetFiles(ThuMucAnh, "mau_*"));
        Assert.Equal(0, (await sv.DemAsync()).SoLuong);
    }

    [Fact]
    public async Task BanSaoLuuTruocKhiXoa_KhoiPhucLaiDuDuLieuMau()
    {
        var sv = await TaoCSDLBan27Async();
        var kq = await sv.XoaAsync();

        await new SaoLuuService(_db, KhoAnh(), Path.Combine(_goc, "tudong")).KhoiPhucAsync(kq.FileSaoLuu);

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
        var sv = TaoService();

        Assert.Equal(0, (await sv.DemAsync()).SoLuong);
    }
}
