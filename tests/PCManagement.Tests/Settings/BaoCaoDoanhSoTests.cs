using ClosedXML.Excel;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Settings.Services;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Domain.Entities.Quotation;
using PCManagement.Domain.Enums;
using PCManagement.Infrastructure.Export;
using PCManagement.Infrastructure.Repositories;
using PCManagement.Tests.TestData;

namespace PCManagement.Tests.Settings;

public class BaoCaoDoanhSoTests
{
    static BaoCaoDoanhSoTests() => QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

    private sealed class AnhGia : IImageStorage
    {
        public string ThuMucAnh => "";
        public Task<string> LuuAnhAsync(string duongDanNguon, CancellationToken ct = default) => Task.FromResult("");
        public string? LayDuongDanDayDu(string? tenFile) => null;
    }

    private static readonly DateTime Thang12 = new(2026, 12, 1);

    /// <summary>Tháng 12: 3 đơn chốt (10 + 20 + 30 triệu), 1 nháp, 1 đã gửi, 1 hủy. Tháng 11: 1 đơn chốt 40 triệu. Tháng 1/2027: 1 đơn chốt.</summary>
    private static async Task<BaoCaoDoanhSoService> TaoAsync()
    {
        var f = new InMemoryDbFactory();
        await using (var db = f.CreateDbContext())
        {
            db.NguoiDungs.AddRange(
                new NguoiDung { MaND = "ND001", TenDangNhap = "an", HoTen = "Trần An" },
                new NguoiDung { MaND = "ND002", TenDangNhap = "binh", HoTen = "Lê Bình" });
            db.KhachHangs.Add(new KhachHang { MaKH = "KH0001", HoTen = "Nguyễn Văn Khách" });
            var so = 0;
            void Them(DateTime ngay, TrangThaiBaoGia tt, decimal tien, string maND)
            {
                so++;
                db.BaoGias.Add(new BaoGia
                {
                    MaBG = $"BG{so}", SoBaoGia = $"BG-{so}", MaKH = "KH0001", MaND = maND, NgayBaoGia = ngay,
                    HieuLucDen = ngay.AddDays(7), TrangThai = tt, TongTien = tien,
                });
            }
            Them(new(2026, 12, 1, 0, 0, 0), TrangThaiBaoGia.DaChot, 10_000_000, "ND001");
            Them(new(2026, 12, 5, 9, 0, 0), TrangThaiBaoGia.DaChot, 20_000_000, "ND002");
            Them(new(2026, 12, 5, 15, 0, 0), TrangThaiBaoGia.DaChot, 30_000_000, "ND002");
            Them(new(2026, 12, 6), TrangThaiBaoGia.Nhap, 99_000_000, "ND001");
            Them(new(2026, 12, 7), TrangThaiBaoGia.DaGui, 99_000_000, "ND001");
            Them(new(2026, 12, 31, 23, 59, 0), TrangThaiBaoGia.Huy, 99_000_000, "ND001");
            Them(new(2026, 11, 30, 23, 59, 0), TrangThaiBaoGia.DaChot, 40_000_000, "ND001");
            Them(new(2027, 1, 1), TrangThaiBaoGia.DaChot, 70_000_000, "ND001");
            await db.SaveChangesAsync();
        }
        return new BaoCaoDoanhSoService(new Repository<BaoGia>(f), new Repository<KhachHang>(f), new Repository<NguoiDung>(f),
            new CaiDatService(new Repository<CaiDat>(f), new AnhGia()), new BaoCaoDoanhSoExporter());
    }

    [Fact]
    public async Task Lap_ChiTinhDonDaChotTrongThang()
    {
        var bc = await (await TaoAsync()).LapAsync(new DateTime(2026, 12, 23));

        Assert.Equal(Thang12, bc.Thang);
        Assert.Equal((1, 1, 3, 1), (bc.SoNhap, bc.SoDaGui, bc.SoDaChot, bc.SoHuy));
        Assert.Equal(60_000_000m, bc.DoanhSo);
        Assert.Equal(20_000_000m, bc.TrungBinhMoiDon);
        Assert.Equal(0.5m, bc.TyLeChot);
        Assert.Equal(40_000_000m, bc.DoanhSoThangTruoc);
        Assert.Equal(0.5m, bc.TangTruong);
    }

    [Fact]
    public async Task Lap_GomTheoNgayVaNhanVien()
    {
        var bc = await (await TaoAsync()).LapAsync(Thang12);

        Assert.Equal([(1, 1, 10_000_000m), (5, 2, 50_000_000m)], bc.TheoNgay.Select(n => (n.Ngay.Day, n.SoDon, n.DoanhSo)));
        Assert.Equal([("Lê Bình", 2, 2, 50_000_000m), ("Trần An", 4, 1, 10_000_000m)],
            bc.TheoNguoi.Select(n => (n.HoTen, n.SoBaoGia, n.SoDaChot, n.DoanhSo)));
        Assert.All(bc.DonDaChot, d => Assert.Equal("Nguyễn Văn Khách", d.KhachHang));
    }

    [Fact]
    public async Task ThangTruocKhongCoDoanhSo_KhongTinhTangTruong()
        => Assert.Null((await (await TaoAsync()).LapAsync(new DateTime(2026, 11, 1))).TangTruong);

    [Fact]
    public async Task Xuat_ThangChuaCoBaoGia_BaoLoi()
    {
        var sv = await TaoAsync();
        var loi = await Assert.ThrowsAsync<BusinessException>(() => sv.XuatPdfAsync(new DateTime(2025, 1, 1), "khong-ghi.pdf"));
        Assert.Contains("01/2025", loi.Message);
        Assert.False(File.Exists("khong-ghi.pdf"));
    }

    [Fact]
    public async Task XuatPdfVaExcel_RaFileDung_CongThucKhopSoLieu()
    {
        var sv = await TaoAsync();
        var thuMuc = Path.Combine(Path.GetTempPath(), "PCM_DoanhSo_" + Guid.NewGuid().ToString("N"));
        try
        {
            var pdf = Path.Combine(thuMuc, "bc.pdf");
            var excel = Path.Combine(thuMuc, "bc.xlsx");
            await sv.XuatPdfAsync(Thang12, pdf);
            await sv.XuatExcelAsync(Thang12, excel);

            Assert.Equal("%PDF"u8.ToArray(), (await File.ReadAllBytesAsync(pdf))[..4]);
            using var wb = new XLWorkbook(excel);
            var th = wb.Worksheet("Tong hop");
            Assert.Equal(60_000_000, th.Cell("B5").Value.GetNumber());
            Assert.Equal(0.5, th.Cell("B7").Value.GetNumber());
            Assert.Equal(20_000_000, th.Cell("B8").Value.GetNumber());
            Assert.Equal(6, th.Cell("B15").Value.GetNumber());
            Assert.Equal(50_000_000, th.Cell("C23").Value.GetNumber());     // ngày 05/12
            Assert.Equal(8, wb.Worksheet("Don da chot").LastRowUsed()!.RowNumber());
        }
        finally
        {
            if (Directory.Exists(thuMuc)) Directory.Delete(thuMuc, true);
        }
    }
}
