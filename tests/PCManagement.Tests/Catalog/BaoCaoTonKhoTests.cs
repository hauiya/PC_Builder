using ClosedXML.Excel;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Catalog.Dtos;
using PCManagement.Application.Catalog.Services;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Settings.Services;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Infrastructure.Export;
using PCManagement.Infrastructure.Repositories;
using PCManagement.Infrastructure.Repositories.Catalog;
using PCManagement.Tests.TestData;

namespace PCManagement.Tests.Catalog;

public class BaoCaoTonKhoTests
{
    static BaoCaoTonKhoTests() => QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

    private sealed class AnhGia : IImageStorage
    {
        public string ThuMucAnh => "";
        public Task<string> LuuAnhAsync(string duongDanNguon, CancellationToken ct = default) => Task.FromResult("");
        public string? LayDuongDanDayDu(string? tenFile) => null;
    }

    /// <summary>Nhóm N1: tồn 0, 3, 4 và một cái đã ẩn tồn 5. Nhóm N2: tồn 1.</summary>
    private static async Task<BaoCaoTonKhoService> TaoAsync()
    {
        var f = new InMemoryDbFactory();
        await using (var db = f.CreateDbContext())
        {
            db.NhomLinhKiens.AddRange(new NhomLinhKien { MaNhom = "N1", TenNhom = "Màn hình", ThuTu = 1 },
                new NhomLinhKien { MaNhom = "N2", TenNhom = "Phụ kiện", ThuTu = 2 });
            db.Hangs.Add(new Hang { MaHang = "H1", TenHang = "Dell" });
            LinhKien Tao(string ma, string nhom, int ton, bool an = false) => new()
            {
                MaLK = ma, TenLK = "Linh kiện " + ma, MaNhom = nhom, MaHang = "H1", SoLuongTon = ton, GiaNhap = 1_000_000, GiaBan = 1_500_000, DaAn = an,
            };
            db.LinhKiens.AddRange(Tao("A1", "N1", 0), Tao("A2", "N1", 3), Tao("A3", "N1", 4), Tao("A4", "N1", 5, an: true), Tao("B1", "N2", 1));
            await db.SaveChangesAsync();
        }
        return new BaoCaoTonKhoService(new LinhKienRepository(f), new CaiDatService(new Repository<CaiDat>(f), new AnhGia()), new BaoCaoTonKhoExporter());
    }

    [Fact]
    public async Task Lap_TinhSoLuongGiaTriVaTinhTrang()
    {
        var bc = await (await TaoAsync()).LapAsync(new BoLocLinhKien(), "tất cả linh kiện");

        Assert.Equal(4, bc.Dong.Count);     // không tính linh kiện đã ẩn
        Assert.Equal((8, 2, 1), (bc.TongTon, bc.SoSapHet, bc.SoHetHang));
        Assert.Equal((8_000_000m, 12_000_000m), (bc.GiaTriNhap, bc.GiaTriBan));
        Assert.Equal(TinhTrangTon.HetHang, bc.Dong.Single(d => d.MaLK == "A1").TinhTrang);
        Assert.Equal(TinhTrangTon.SapHet, bc.Dong.Single(d => d.MaLK == "A2").TinhTrang);
        Assert.Equal(TinhTrangTon.ConHang, bc.Dong.Single(d => d.MaLK == "A3").TinhTrang);
        Assert.Equal([("Màn hình", 3, 7), ("Phụ kiện", 1, 1)], bc.TheoNhom.Select(n => (n.Nhom, n.SoMatHang, n.TongTon)));
    }

    [Fact]
    public async Task Lap_TheoBoLoc()
    {
        var sv = await TaoAsync();
        Assert.Equal("B1", Assert.Single((await sv.LapAsync(new BoLocLinhKien { MaNhom = "N2" }, "")).Dong).MaLK);
        var coAn = await sv.LapAsync(new BoLocLinhKien { BaoGomDaAn = true }, "");
        Assert.Equal("Còn hàng (đã ẩn)", coAn.Dong.Single(d => d.MaLK == "A4").TenTinhTrang);
    }

    [Fact]
    public async Task Xuat_KhongCoLinhKien_BaoLoi()
    {
        var sv = await TaoAsync();
        await Assert.ThrowsAsync<BusinessException>(() => sv.XuatExcelAsync(new BoLocLinhKien { TuKhoa = "không có" }, "", "khong-ghi.xlsx"));
        Assert.False(File.Exists("khong-ghi.xlsx"));
    }

    [Fact]
    public async Task XuatPdfVaExcel_RaFileDung_CongThucKhopSoLieu()
    {
        var sv = await TaoAsync();
        var thuMuc = Path.Combine(Path.GetTempPath(), "PCM_TonKho_" + Guid.NewGuid().ToString("N"));
        try
        {
            var pdf = Path.Combine(thuMuc, "bc.pdf");
            var excel = Path.Combine(thuMuc, "bc.xlsx");
            await sv.XuatPdfAsync(new BoLocLinhKien(), "tất cả linh kiện", pdf);
            await sv.XuatExcelAsync(new BoLocLinhKien(), "tất cả linh kiện", excel);

            Assert.Equal("%PDF"u8.ToArray(), (await File.ReadAllBytesAsync(pdf))[..4]);
            using var wb = new XLWorkbook(excel);
            var tn = wb.Worksheet("Theo nhom");
            Assert.Equal([3, 7, 1, 1, 7_000_000, 10_500_000], "BCDEFG".Select(c => tn.Cell($"{c}6").Value.GetNumber()));
            Assert.Equal([4, 8, 2, 1, 8_000_000, 12_000_000], "BCDEFG".Select(c => tn.Cell($"{c}8").Value.GetNumber()));
        }
        finally
        {
            if (Directory.Exists(thuMuc)) Directory.Delete(thuMuc, true);
        }
    }
}
