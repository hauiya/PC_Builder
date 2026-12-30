using Microsoft.Data.SqlClient;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Infrastructure.KetNoi;

namespace PCManagement.Tests.Infrastructure;

public class KetNoiTests : IDisposable
{
    private readonly string _file = Path.Combine(Path.GetTempPath(), "KetNoi_" + Guid.NewGuid().ToString("N"), "ketnoi.json");

    private sealed class DaoChuoi : IBaoVeMatKhau
    {
        public string MaHoa(string s) => new(s.Reverse().ToArray());
        public string? GiaiMa(string s) => MaHoa(s);
    }

    private sealed class KhongGiaiMaDuoc : IBaoVeMatKhau
    {
        public string MaHoa(string s) => s;
        public string? GiaiMa(string s) => null;
    }

    private static CauHinhKetNoi NhanVien => new()
    {
        Kieu = KieuKetNoi.MayNhanVien, DiaChi = " 192.168.1.10 ", TaiKhoan = "nhanvien_app", MatKhau = "a;b=c'\"d",
    };

    public void Dispose()
    {
        var thuMuc = Path.GetDirectoryName(_file)!;
        if (Directory.Exists(thuMuc)) Directory.Delete(thuMuc, true);
    }

    [Fact]
    public void MayNhanVien_TaoChuoiKetNoiTcp_GiuNguyenMatKhauCoKyTuDacBiet()
    {
        var b = new SqlConnectionStringBuilder(NhanVien.TaoChuoiKetNoi());
        Assert.Equal("tcp:192.168.1.10,1433", b.DataSource);
        Assert.Equal("PCComponentDB", b.InitialCatalog);
        Assert.Equal(NhanVien.MatKhau, b.Password);
        Assert.False(b.IntegratedSecurity);
    }

    [Theory]
    [InlineData("")]
    [InlineData("192.168.1.10,1433")]
    [InlineData("MAY\\SQLEXPRESS")]
    [InlineData("a;Database=master")]
    public void DiaChiSai_BaoLoi(string diaChi)
        => Assert.Throws<ValidationException>(() => (NhanVien with { DiaChi = diaChi }).TaoChuoiKetNoi());

    [Fact]
    public void MayQuanLy_KhongNhanLocalDb()
        => Assert.Throws<ValidationException>(() => new CauHinhKetNoi { Kieu = KieuKetNoi.MayQuanLy, TenServer = @"(localdb)\MSSQLLocalDB" }.TaoChuoiKetNoi());

    [Fact]
    public void ChuaCauHinh_KhongGhiDeChuoiKetNoi()
        => Assert.False(new KhoCauHinhKetNoi(_file, new DaoChuoi()).TaoGhiDe().ContainsKey("ConnectionStrings:Default"));

    [Fact]
    public void GhiRoiDoc_DungLai_VaFileKhongChuaMatKhauGoc()
    {
        var kho = new KhoCauHinhKetNoi(_file, new DaoChuoi());
        var c = NhanVien with { MatKhau = "MatKhauThat1" };
        kho.Ghi(c);
        Assert.Equal(c, kho.Doc());
        Assert.DoesNotContain("MatKhauThat1", File.ReadAllText(_file));
        Assert.Equal(nameof(KieuKetNoi.MayNhanVien), kho.TaoGhiDe()[KhoCauHinhKetNoi.KhoaKieu]);
    }

    [Fact]
    public void MayNhanVien_MatMatKhau_KhongQuayVeDuLieuTrenMayNay()
    {
        var kho = new KhoCauHinhKetNoi(_file, new KhongGiaiMaDuoc());
        kho.Ghi(NhanVien);
        Assert.Contains("chua-cau-hinh", kho.TaoGhiDe()["ConnectionStrings:Default"]);
    }

    // ================= Tài khoản SQL mặc định =================
    [Fact]
    public void MayNhanVienChuaNhapGi_DienSanTaiKhoan_ChiConPhaiGoDiaChi()
    {
        var c = new CauHinhKetNoi { Kieu = KieuKetNoi.MayNhanVien }.DienTaiKhoanMacDinh() with { DiaChi = "192.168.1.10" };
        var b = new SqlConnectionStringBuilder(c.TaoChuoiKetNoi());
        Assert.Equal(("nhanvien_app", "123456"), (b.UserID, b.Password));
    }

    [Fact]
    public void DaNhapTaiKhoanKhac_KhongBiGhiDe()
    {
        var c = new CauHinhKetNoi { TaiKhoan = "rieng", MatKhau = "bi-mat" };
        Assert.Equal(c, c.DienTaiKhoanMacDinh());
        Assert.Equal("", (c with { MatKhau = "" }).DienTaiKhoanMacDinh().MatKhau);   // tài khoản riêng mà mất mật khẩu thì phải tự nhập lại
    }

    /// <summary>Phần mềm điền sẵn thứ mà script tạo ra: đổi một bên mà quên bên kia thì máy nhân viên không nối được.</summary>
    [Fact]
    public void ScriptTaoTaiKhoanTrenMayChu_KhopVoiGiaTriDienSan()
    {
        var goc = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(goc.FullName, "PCManagement.sln"))) goc = goc.Parent!;
        var sql = File.ReadAllText(Path.Combine(goc.FullName, "database", "02_TaoTaiKhoanNhanVien.sql"));

        Assert.Contains($"CREATE LOGIN [{CauHinhKetNoi.TaiKhoanMacDinh}] WITH PASSWORD = N'{CauHinhKetNoi.MatKhauMacDinh}'", sql);
        Assert.Contains($"ALTER LOGIN [{CauHinhKetNoi.TaiKhoanMacDinh}] WITH PASSWORD = N'{CauHinhKetNoi.MatKhauMacDinh}'", sql);
        Assert.Equal(2, sql.Split("CHECK_POLICY = OFF").Length - 1);   // không tắt thì máy bật chính sách mật khẩu mạnh sẽ từ chối 123456
    }
}
