using Microsoft.EntityFrameworkCore;
using PCManagement.Application.Catalog.Services;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Import.Models;
using PCManagement.Application.Import.Services;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Enums;
using PCManagement.Infrastructure.Import;
using PCManagement.Infrastructure.Persistence.Seed;
using PCManagement.Infrastructure.Repositories;
using PCManagement.Infrastructure.Repositories.Import;
using PCManagement.Tests.TestData;

namespace PCManagement.Tests.Import;

/// <summary>
/// Kiểm thử toàn bộ luồng nhập với file mẫu docs/sample-data và CSDL InMemory đã seed.
/// File NPP A (17 dòng): 5 đổi giá, 3 không đổi, 5 mới, 4 lỗi.
/// </summary>
public class ImportServiceTests
{
    private sealed class NguoiDungGia : INguoiDungHienTai
    {
        public string MaND => "ND001";
        public string HoTen => "Test";
        public bool LaChuCuaHang => true;
    }

    private static async Task<(ImportService Service, InMemoryDbFactory Db)> TaoAsync()
    {
        var f = new InMemoryDbFactory();
        await using (var db = f.CreateDbContext()) await DataSeeder.SeedAsync(db);
        var danhMuc = new DanhMucService(new Repository<NhomLinhKien>(f), new Repository<Hang>(f), new Repository<Socket>(f));
        var service = new ImportService(
            [new ExcelFileReader(), new XlsFileReader(), new CsvFileReader()], new ImportRepository(f), danhMuc, new NguoiDungGia());
        return (service, f);
    }

    [Fact]
    public async Task GoiYAnhXa_DoanDungCotTheoTenTiengViet()
    {
        var (sv, _) = await TaoAsync();
        var bang = await sv.DocFileAsync(FileMau.NppA);

        var ax = await sv.GoiYAnhXaAsync(bang, "NPP001");

        Assert.Equal("Tên sản phẩm", ax.LayCot(AnhXaCot.TenLK));
        Assert.Equal("Giá đại lý (VNĐ)", ax.LayCot(AnhXaCot.GiaNhap));
        Assert.Equal("Mã hàng", ax.LayCot(AnhXaCot.PartNumber));
        Assert.Equal("Thương hiệu", ax.LayCot(AnhXaCot.Hang));
        Assert.Equal("Danh mục", ax.LayCot(AnhXaCot.MaNhom));
        Assert.Equal("Bảo hành", ax.LayCot(AnhXaCot.BaoHanh));
        Assert.Null(ax.LayCot(AnhXaCot.GiaBan));
    }

    [Fact]
    public async Task XemTruoc_FileNppA_PhanLoaiDung()
    {
        var (sv, _) = await TaoAsync();
        var bang = await sv.DocFileAsync(FileMau.NppA);
        var ax = await sv.GoiYAnhXaAsync(bang, "NPP001");

        var ds = await sv.XemTruocAsync(bang, ax);

        Assert.Equal(17, ds.Count);
        Assert.Equal(5, ds.Count(d => d.Loai == LoaiThayDoi.DoiGia));
        Assert.Equal(3, ds.Count(d => d.Loai == LoaiThayDoi.KhongDoi));
        Assert.Equal(5, ds.Count(d => d.Loai == LoaiThayDoi.Moi));
        Assert.Equal(4, ds.Count(d => d.Loai == LoaiThayDoi.Loi));

        // Tên viết thường, thừa dấu cách vẫn khớp
        var i5 = ds.Single(d => d.MaLKKhop == "CPU002");
        Assert.Equal(LoaiThayDoi.KhongDoi, i5.Loai);
        Assert.Equal("Tên", i5.CachKhop);

        // Giá dạng chữ "2.390.000"
        Assert.Equal(2_390_000m, ds.Single(d => d.MaLKKhop == "RAM006").GiaNhapMoi);

        // Nhận dạng nhóm từ chữ của NPP
        Assert.Equal("VGA", ds.Single(d => d.TenLK.Contains("RTX 5060 8G")).MaNhom);
        Assert.Equal("MANHINH", ds.Single(d => d.TenLK.StartsWith("Dell P2425H")).MaNhom);
        Assert.True(ds.Single(d => d.TenLK.StartsWith("Lexar")).HangMoi);

        // Lỗi có lý do rõ ràng
        Assert.Contains(ds, d => d.Loai == LoaiThayDoi.Loi && d.LyDoLoi!.Contains("Liên hệ"));
        Assert.Contains(ds, d => d.Loai == LoaiThayDoi.Loi && d.LyDoLoi!.Contains("Trùng với dòng"));
        Assert.Contains(ds, d => d.Loai == LoaiThayDoi.Loi && d.LyDoLoi!.Contains("nhóm"));

        // Mặc định: chọn dòng đổi giá, không chọn dòng mới
        Assert.All(ds.Where(d => d.Loai == LoaiThayDoi.DoiGia), d => Assert.True(d.DuocChon));
        Assert.All(ds.Where(d => d.Loai == LoaiThayDoi.Moi), d => Assert.False(d.DuocChon));
    }

    [Fact]
    public async Task XemTruoc_KhongGhiGiVaoCsdl()
    {
        var (sv, db) = await TaoAsync();
        var bang = await sv.DocFileAsync(FileMau.NppA);
        await sv.XemTruocAsync(bang, await sv.GoiYAnhXaAsync(bang, "NPP001"));

        await using var ctx = db.CreateDbContext();
        Assert.Equal(DuLieuMauLinhKien.TaoDanhSach().Count, await ctx.LinhKiens.CountAsync());
        Assert.Equal(6, await ctx.LichSuGias.CountAsync());
        Assert.Equal(0, await ctx.LanNhapFiles.CountAsync());
    }

    [Fact]
    public async Task Ghi_DoiGiaVaMoi_GhiLichSuGiaNguonFile_ThemLinhKienAn()
    {
        var (sv, db) = await TaoAsync();
        var bang = await sv.DocFileAsync(FileMau.NppA);
        var ax = await sv.GoiYAnhXaAsync(bang, "NPP001");
        var ds = await sv.XemTruocAsync(bang, ax);
        foreach (var d in ds.Where(d => d.Loai == LoaiThayDoi.Moi)) d.DuocChon = true;

        var kq = await sv.GhiVaoCsdlAsync(ds, ax, "NPP001", "BaoGia_NPP_A_12-2026.xlsx");

        Assert.Equal(5, kq.SoDongDoiGia);
        Assert.Equal(5, kq.SoDongMoi);
        Assert.Equal(4, kq.SoDongLoi);

        await using var ctx = db.CreateDbContext();
        var lichSuFile = await ctx.LichSuGias.Where(l => l.MaLan == kq.MaLan).ToListAsync();
        Assert.Equal(5, lichSuFile.Count);                                  // chỉ giá nhập đổi (không tick cập nhật giá bán)
        Assert.All(lichSuFile, l => Assert.Equal(NguonThayDoiGia.File, l.Nguon));
        Assert.Equal(1_890_000m, (await ctx.LinhKiens.SingleAsync(l => l.MaLK == "CPU001")).GiaNhap);

        var main = await ctx.Mainboards.SingleAsync(m => m.TenLK == "ASUS PRIME B760M-K D4");
        Assert.True(main.DaAn);                                             // cần bổ sung thông số
        Assert.Null(main.MaSocket);
        Assert.Contains("bổ sung thông số", main.ThongSoKhac);
        Assert.Equal("MB012", main.MaLK);

        var manHinh = await ctx.LinhKiens.SingleAsync(l => l.TenLK.StartsWith("Dell P2425H"));
        Assert.False(manHinh.DaAn);                                         // màn hình không cần thông số
        Assert.Equal(3_870_000m, manHinh.GiaBan);                          // 3.450.000 × 1,12 làm tròn lên 10.000

        Assert.True(await ctx.Hangs.AnyAsync(h => h.MaHang == "LEXAR"));
        var lan = await ctx.LanNhapFiles.SingleAsync();
        Assert.Equal((5, 5, 4), (lan.SoDongMoi, lan.SoDongDoiGia, lan.SoDongLoi));
        Assert.NotNull((await ctx.NhaPhanPhois.SingleAsync(n => n.MaNPP == "NPP001")).MauAnhXaCot);
    }

    [Fact]
    public async Task Ghi_RoiXemTruocLai_KhongConThayDoi_VaDungMauDaLuu()
    {
        var (sv, _) = await TaoAsync();
        var bang = await sv.DocFileAsync(FileMau.NppA);
        var ax = await sv.GoiYAnhXaAsync(bang, "NPP001");
        ax.TyLeLai = 15;
        var ds = await sv.XemTruocAsync(bang, ax);
        foreach (var d in ds.Where(d => d.Loai == LoaiThayDoi.Moi)) d.DuocChon = true;
        await sv.GhiVaoCsdlAsync(ds, ax, "NPP001", "a.xlsx");

        var axLan2 = await sv.GoiYAnhXaAsync(bang, "NPP001");
        var lan2 = await sv.XemTruocAsync(bang, axLan2);

        Assert.Equal(15, axLan2.TyLeLai);                                  // lấy từ mẫu đã lưu
        Assert.Equal(0, lan2.Count(d => d.Loai is LoaiThayDoi.DoiGia or LoaiThayDoi.Moi));
        Assert.Equal(13, lan2.Count(d => d.Loai == LoaiThayDoi.KhongDoi));
    }

    [Fact]
    public async Task Csv_KhongCoCotNhom_CanNhomMacDinh()
    {
        var (sv, _) = await TaoAsync();
        var bang = await sv.DocFileAsync(FileMau.NppB);
        var ax = await sv.GoiYAnhXaAsync(bang, "NPP002");

        var khongMacDinh = await sv.XemTruocAsync(bang, ax);
        Assert.Equal(2, khongMacDinh.Count(d => d.Loai == LoaiThayDoi.Loi));

        ax.MaNhomMacDinh = "VGA";
        ax.CapNhatGiaBan = true;
        var coMacDinh = await sv.XemTruocAsync(bang, ax);

        Assert.Equal(2, coMacDinh.Count(d => d.Loai == LoaiThayDoi.Moi));
        var vga = coMacDinh.Single(d => d.Loai == LoaiThayDoi.DoiGia);
        Assert.Equal("VGA005", vga.MaLKKhop);
        Assert.Equal(9_150_000m, vga.GiaNhapMoi);
        Assert.Equal(10_250_000m, vga.GiaBanMoi);                          // 9.150.000 × 1,12 = 10.248.000 → 10.250.000
    }

    [Fact]
    public async Task Ghi_KhongChonDongNao_BaoLoi()
    {
        var (sv, _) = await TaoAsync();
        var bang = await sv.DocFileAsync(FileMau.NppA);
        var ax = await sv.GoiYAnhXaAsync(bang, "NPP001");
        var ds = await sv.XemTruocAsync(bang, ax);
        foreach (var d in ds) d.DuocChon = false;

        await Assert.ThrowsAsync<ValidationException>(() => sv.GhiVaoCsdlAsync(ds, ax, "NPP001", "a.xlsx"));
    }

    [Fact]
    public async Task XemTruoc_ChuaChonCotGia_BaoLoi()
    {
        var (sv, _) = await TaoAsync();
        var bang = await sv.DocFileAsync(FileMau.NppA);
        var ax = await sv.GoiYAnhXaAsync(bang, "NPP001");
        ax.TruongSangCot.Remove(AnhXaCot.GiaNhap);

        await Assert.ThrowsAsync<ValidationException>(() => sv.XemTruocAsync(bang, ax));
    }

    [Fact]
    public async Task DocFile_DuoiKhongHoTro_BaoLoi()
    {
        var (sv, _) = await TaoAsync();
        await Assert.ThrowsAsync<ValidationException>(() => sv.DocFileAsync("bao-gia.pdf"));
    }

    [Fact]
    public async Task ThemNhaPhanPhoi_SinhMaTiepTheo_VaKhongChoTrungTen()
    {
        var (sv, _) = await TaoAsync();

        var npp = await sv.ThemNhaPhanPhoiAsync("Nhà phân phối C");

        Assert.Equal("NPP003", npp.MaNPP);
        await Assert.ThrowsAsync<ValidationException>(() => sv.ThemNhaPhanPhoiAsync("Nhà phân phối C"));
    }
}
