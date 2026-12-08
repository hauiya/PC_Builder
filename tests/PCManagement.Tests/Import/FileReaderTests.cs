using System.Text;
using PCManagement.Infrastructure.Import;
using PCManagement.Tests.TestData;

namespace PCManagement.Tests.Import;

public class FileReaderTests
{
    [Fact]
    public async Task Xlsx_BoQuaDongTieuDeCongTy_TimDungDongTieuDeBang()
    {
        var bang = await new ExcelFileReader().DocAsync(FileMau.NppA);

        Assert.Equal(5, bang.DongTieuDe);
        Assert.Contains("Tên sản phẩm", bang.TieuDeCot);
        Assert.Contains("Giá đại lý (VNĐ)", bang.TieuDeCot);
        Assert.Equal(17, bang.Dong.Count);
        Assert.Equal(6, bang.SoDongGoc[0]);
        Assert.Equal("1890000", bang.Dong[0][bang.TieuDeCot.ToList().IndexOf("Giá đại lý (VNĐ)")]);
    }

    [Fact]
    public async Task ExcelDataReader_DocCungFile_ChoCungKetQua()
    {
        // XlsFileReader dùng ExcelDataReader – thư viện này đọc được cả .xlsx nên kiểm tra được mà không cần file .xls
        var a = await new ExcelFileReader().DocAsync(FileMau.NppA);
        var b = await new XlsFileReader().DocAsync(FileMau.NppA);

        Assert.Equal(a.TieuDeCot, b.TieuDeCot);
        Assert.Equal(a.Dong.Count, b.Dong.Count);
        Assert.Equal(a.Dong[2][2], b.Dong[2][2]);
    }

    [Fact]
    public async Task Csv_DauChamPhay_Utf8Bom_DocDungTiengViet()
    {
        var bang = await new CsvFileReader().DocAsync(FileMau.NppB);

        Assert.Equal(["PN", "Tên hàng", "Hãng", "Đơn giá"], bang.TieuDeCot);
        Assert.Equal(3, bang.Dong.Count);
        Assert.Equal("9,150,000", bang.Dong[0][3]);
    }

    [Fact]
    public async Task Csv_BangMaWindows1258_VanDocDungTiengViet()
    {
        // Windows-1258 lưu dấu thanh (huyền, sắc, hỏi…) thành ký tự rời như Excel tiếng Việt xuất CSV.
        // Chỉ dùng chữ mà dạng tách dấu (FormD) nằm trọn trong bảng mã 1258.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var duongDan = Path.Combine(Path.GetTempPath(), $"npp-{Guid.NewGuid():N}.csv");
        var noiDung = "Hàng,Giá\r\nMàn hình Dell,1000000\r\n".Normalize(NormalizationForm.FormD);
        await File.WriteAllBytesAsync(duongDan, Encoding.GetEncoding(1258).GetBytes(noiDung));
        try
        {
            var bang = await new CsvFileReader().DocAsync(duongDan);
            Assert.Equal(["Hàng", "Giá"], bang.TieuDeCot);
            Assert.Equal("Màn hình Dell", bang.Dong[0][0]);
        }
        finally
        {
            File.Delete(duongDan);
        }
    }

    [Fact]
    public async Task Csv_ChuDauRoi_DuocChuanHoaVeDangDungSan()
    {
        var duongDan = Path.Combine(Path.GetTempPath(), $"npp-{Guid.NewGuid():N}.csv");
        var tenDauRoi = "Ổ cứng thử".Normalize(NormalizationForm.FormD);
        await File.WriteAllTextAsync(duongDan, $"Tên hàng,Giá\r\n{tenDauRoi},1000000\r\n", new UTF8Encoding(true));
        try
        {
            var bang = await new CsvFileReader().DocAsync(duongDan);
            Assert.Equal("Ổ cứng thử", bang.Dong[0][0]);
            Assert.True(bang.Dong[0][0]!.IsNormalized(NormalizationForm.FormC));
        }
        finally
        {
            File.Delete(duongDan);
        }
    }
}
