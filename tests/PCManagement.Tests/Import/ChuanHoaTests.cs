using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using PCManagement.Application.Import.Services;

namespace PCManagement.Tests.Import;

public class ChuanHoaTests
{
    [Theory]
    [InlineData("Intel Core  i5-12400F", "intel core i5 12400f")]
    [InlineData("Giá đại lý (VNĐ)", "gia dai ly vnd")]
    [InlineData("  Ổ cứng SSD ", "o cung ssd")]
    [InlineData(null, "")]
    public void Chu_BoDauVaKyTuDacBiet(string? vao, string ra) => Assert.Equal(ra, ChuanHoa.Chu(vao));

    [Theory]
    [InlineData("15.990.000", 15_990_000)]
    [InlineData("15,990,000", 15_990_000)]
    [InlineData("15990000", 15_990_000)]
    [InlineData("15990000.0", 15_990_000)]
    [InlineData("15.990.000 đ", 15_990_000)]
    [InlineData("15 990 000 VNĐ", 15_990_000)]
    [InlineData("1.599E7", 15_990_000)]
    [InlineData("590000", 590_000)]
    public void Gia_DocDuocNhieuDinhDang(string vao, double ra) => Assert.Equal((decimal)ra, ChuanHoa.Gia(vao));

    [Theory]
    [InlineData("Liên hệ")]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-500000")]
    [InlineData(null)]
    public void Gia_KhongHopLe_TraVeNull(string? vao) => Assert.Null(ChuanHoa.Gia(vao));

    [Theory]
    [InlineData("36", 36)]
    [InlineData("36 tháng", 36)]
    [InlineData("3 năm", 36)]
    [InlineData("36T", 36)]
    public void BaoHanh_DoiRaThang(string vao, int ra) => Assert.Equal(ra, ChuanHoa.BaoHanh(vao));

    [Fact]
    public void LamTronGia_LenBoi10Nghin() => Assert.Equal(10_250_000m, ChuanHoa.LamTronGia(10_248_000m));

    [Fact]
    public void MaHang_TuTenHang() => Assert.Equal("GSKILL", ChuanHoa.MaHang("G.Skill"));

    /// <summary>
    /// Khóa ghép trùng của dữ liệu đã nhập phụ thuộc hàm này, nên đổi cách viết cho nhanh thì kết quả phải y như cũ
    /// (cách cũ: bỏ dấu, rồi hai lần thay bằng biểu thức chính quy).
    /// </summary>
    [Fact]
    public void Chu_KetQuaNhuCachVietCu_TrenChuoiNgauNhien()
    {
        static string CachCu(string s)
        {
            var boDau = string.Concat(s.Normalize(NormalizationForm.FormD)
                .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                .Select(c => c is 'đ' or 'Đ' ? 'd' : char.ToLowerInvariant(c)));
            return Regex.Replace(Regex.Replace(boDau, "[^a-z0-9]+", " "), @"\s+", " ").Trim();
        }
        const string KyTu = "aZ09đĐ  \t\u00A0-_/.,()\"'ăâêôơưĂẾệữỹĩÌßñ中文①Ⅷ€™\u0301";
        var r = new Random(5);
        for (var i = 0; i < 3000; i++)
        {
            var s = string.Concat(Enumerable.Range(0, r.Next(25)).Select(_ => KyTu[r.Next(KyTu.Length)]));
            Assert.Equal((s, CachCu(s)), (s, ChuanHoa.Chu(s)));
        }
    }
}
