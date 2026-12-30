using System.Data.Common;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Infrastructure.Backup;
using PCManagement.Infrastructure.GoCaiDat;
using PCManagement.Infrastructure.KetNoi;
using PCManagement.Infrastructure.Persistence;
using PCManagement.Infrastructure.Storage;
using PCManagement.Tests.TestData;

namespace PCManagement.Tests.Infrastructure;

/// <summary>
/// Gỡ cài đặt phải sạch, nhưng tuyệt đối không xóa thứ không phải của phần mềm.
/// Mọi test chạy trong thư mục tạm có dấu cách, dấu tiếng Việt và ký tự &amp;, giống tên thư mục người dùng hay đặt.
/// </summary>
public class GoCaiDatTests : IDisposable
{
    private readonly string _goc = Path.Combine(Path.GetTempPath(), "Gỡ cài đặt & thử_" + Guid.NewGuid().ToString("N"));
    private string PhanMem => Path.Combine(_goc, "PC Advisor");
    private string Rieng => Path.Combine(_goc, "PCManagement");

    public GoCaiDatTests() => Directory.CreateDirectory(PhanMem);
    public void Dispose()
    {
        if (Directory.Exists(_goc)) Directory.Delete(_goc, true);
    }

    private static string Tao(string thuMuc, params string[] files)
    {
        foreach (var f in files)
        {
            var file = Path.Combine(thuMuc, f);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, "x");
        }
        return thuMuc;
    }

    private void TaoGoi()
    {
        string[] files = ["PCManagement.exe", "appsettings.json", @"CaiDat\SqlLocalDB.msi", @"anh\so sanh\a.png"];
        Tao(PhanMem, files);
        File.WriteAllLines(Path.Combine(PhanMem, DonMay.TenDanhSach), files);
    }

    private string[] ConLai(string thuMuc) => Directory.Exists(thuMuc)
        ? [.. Directory.GetFileSystemEntries(thuMuc, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(thuMuc, f)).Order(StringComparer.Ordinal)]
        : ["(đã xóa cả thư mục)"];

    // ================= File của phần mềm =================
    [Fact]
    public void GiaiNenChungVoiFileKhac_ChiXoaFileCuaPhanMem()
    {
        TaoGoi();
        Tao(PhanMem, "luan-van.docx", @"CaiDat\cua-toi.txt", @"Anh gia dinh\1.jpg");

        var chuaXoa = DonMay.XoaFile(PhanMem, DonMay.FileCuaPhanMem(PhanMem));

        Assert.Empty(chuaXoa);
        Assert.Equal(["Anh gia dinh", @"Anh gia dinh\1.jpg", "CaiDat", @"CaiDat\cua-toi.txt", "luan-van.docx"], ConLai(PhanMem));
    }

    [Fact]
    public void ThuMucRieng_XoaCaThuMucCon()
    {
        TaoGoi();
        Tao(PhanMem, "appsettings.Local.json");   // cửa hàng tự tạo từ file mẫu, không có trong danh sách
        DonMay.XoaFile(PhanMem, DonMay.FileCuaPhanMem(PhanMem));
        Assert.Empty(ConLai(PhanMem));
    }

    /// <summary>Danh sách bị sửa hoặc hỏng cũng không được xóa ra ngoài thư mục phần mềm.</summary>
    [Fact]
    public void DanhSachCoDuongDanRaNgoai_BoQua()
    {
        var ngoai = Path.Combine(Tao(_goc, "ngoai.txt"), "ngoai.txt");
        Tao(PhanMem, "PCManagement.exe");
        File.WriteAllLines(Path.Combine(PhanMem, DonMay.TenDanhSach), ["PCManagement.exe", @"..\ngoai.txt", ngoai, "", "  ", @"C:\Windows\notepad.exe"]);

        DonMay.XoaFile(PhanMem, DonMay.FileCuaPhanMem(PhanMem));

        Assert.True(File.Exists(ngoai));
        Assert.Empty(ConLai(PhanMem));
    }

    /// <summary>Chạy từ Visual Studio thì không có danh sách file: không đoán, không xóa gì trong thư mục đó.</summary>
    [Fact]
    public void KhongCoDanhSach_KhongXoaGi()
    {
        Tao(PhanMem, "PCManagement.exe", "Program.cs");
        Assert.Empty(DonMay.FileCuaPhanMem(PhanMem));
    }

    // ================= Thư mục %AppData%\PCManagement =================
    [Fact]
    public void ThuMucDuLieuRieng_XoaDungMucCuaPhanMem()
    {
        Tao(Rieng, "ketnoi.json", @"Images\a.jpg", @"logs\loi.txt", @"SaoLuuTuDong\s.zip");
        Assert.Empty(DonMay.XoaThuMucRieng(Rieng));
        Assert.False(Directory.Exists(Rieng));

        Tao(Rieng, "ketnoi.json", "khong-phai-cua-phan-mem.txt");
        DonMay.XoaThuMucRieng(Rieng);
        Assert.Equal(["khong-phai-cua-phan-mem.txt"], ConLai(Rieng));
    }

    // ================= Dọn nốt sau khi phần mềm đã đóng =================
    private static void Chay(ProcessStartInfo lenh, Action? trongLucCho = null)
    {
        using var p = Process.Start(lenh)!;
        trongLucCho?.Invoke();
        Assert.True(p.WaitForExit(20_000));
    }

    /// <summary>File exe đang chạy không tự xóa được: lệnh dọn phải chờ tới khi nó được nhả ra.</summary>
    [Fact]
    public void FileDangChay_XoaSauKhiDong_RoiXoaThuMucTrong()
    {
        TaoGoi();
        var giaiNen = Tao(Path.Combine(_goc, ".net", "PCManagement"), @"abc\D3DCompiler_47_cor3.dll");
        var exe = Path.Combine(PhanMem, "PCManagement.exe");
        var dangChay = new FileStream(exe, FileMode.Open, FileAccess.Read, FileShare.Read);

        var conLai = DonMay.XoaFile(PhanMem, DonMay.FileCuaPhanMem(PhanMem));
        Assert.Equal([exe], conLai);
        Chay(DonMay.LenhDonNot(conLai, PhanMem + Path.DirectorySeparatorChar, giaiNen), () =>   // AppContext.BaseDirectory luôn có dấu \ ở cuối
        {
            Thread.Sleep(700);
            Assert.True(File.Exists(exe));
            dangChay.Dispose();
        });

        Assert.False(Directory.Exists(PhanMem));
        Assert.False(Directory.Exists(giaiNen));
    }

    [Fact]
    public void LenhDonNot_ThuMucConFileKhac_KhongXoaThuMuc()
    {
        Tao(PhanMem, "PCManagement.exe", "luan-van.docx");
        Chay(DonMay.LenhDonNot([Path.Combine(PhanMem, "PCManagement.exe")], PhanMem, Path.Combine(_goc, "khong co")));
        Assert.Equal(["luan-van.docx"], ConLai(PhanMem));
    }

    // ================= Dịch vụ =================
    private readonly InMemoryDbFactory _db = new();

    private GoCaiDatService Service(KieuKetNoi kieu, string server = "localhost", bool daChonVaiTro = true, IDbContextFactory<AppDbContext>? csdl = null)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [KhoCauHinhKetNoi.KhoaKieu] = kieu.ToString(), ["App:ImageFolder"] = Path.Combine(Rieng, "Images"),
            ["ConnectionStrings:Default"] = $"Server={server};Database=PCComponentDB;Trusted_Connection=True",
        }).Build();
        var anh = new ImageStorageService(config, _db);
        return new GoCaiDatService(config, csdl ?? _db, new SaoLuuService(_db, anh, Path.Combine(Rieng, "SaoLuuTuDong")), PhanMem, Rieng, () => daChonVaiTro);
    }

    /// <summary>SQL Server không có hoặc đang tắt. Cổng 1 không có gì nghe nên bị từ chối ngay.</summary>
    private sealed class KhongMoDuocCSDL : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => new(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=tcp:127.0.0.1,1;Database=PCComponentDB;Connect Timeout=1;TrustServerCertificate=True").Options);
    }

    /// <summary>Máy mới tinh, vừa chọn "Máy nhân viên", chưa nhập địa chỉ đã muốn gỡ: chưa có CSDL nào thì không được đòi mở CSDL.</summary>
    [Fact]
    public async Task ChuaChonVaiTro_ChuaCoCSDL_VanGoDuoc()
    {
        Tao(Rieng, @"logs\loi.txt");
        var sv = Service(KieuKetNoi.MotMay, daChonVaiTro: false, csdl: new KhongMoDuocCSDL());
        Assert.Null((await sv.XemTruocAsync()).TenCSDL);

        Assert.Empty((await sv.XoaDuLieuAsync(null)).ChuaXoaDuoc);
        Assert.False(Directory.Exists(Rieng));
    }

    /// <summary>Máy từng dùng bản 2.x chưa được hỏi vai trò nhưng đã có dữ liệu.</summary>
    [Fact]
    public async Task ChuaChonVaiTro_DaCoCSDLCuaBanCu_VanThayCSDL()
        => Assert.Equal("PCComponentDB", (await Service(KieuKetNoi.MotMay, daChonVaiTro: false).XemTruocAsync()).TenCSDL);

    /// <summary>Máy chủ mà SQL Server đang tắt: phải báo lỗi, không được coi như không có CSDL rồi xóa phần mềm.</summary>
    [Fact]
    public async Task MayChu_KhongMoDuocCSDL_BaoLoi_KhongXoaGi()
    {
        Tao(Rieng, "ketnoi.json");
        var sv = Service(KieuKetNoi.MotMay, csdl: new KhongMoDuocCSDL());

        await Assert.ThrowsAnyAsync<DbException>(() => sv.XemTruocAsync());
        await Assert.ThrowsAsync<BusinessException>(() => sv.XoaDuLieuAsync(null));
        Assert.Equal(["ketnoi.json"], ConLai(Rieng));
    }

    /// <summary>
    /// Phần mềm diệt virus có thể không cho xóa .txt, .zip, .jpg: phải kể ra file còn sót, không được báo đã gỡ sạch.
    /// File .dll dữ liệu thì bị chính phần mềm giữ, đóng lại là xóa được nên không kể.
    /// </summary>
    [Fact]
    public void FileBiChan_PhaiKeRa_FileDangDungThiKhong()
    {
        string[] files = ["PCManagement.DuLieu.dll", "DieuKhoan.txt", "appsettings.json"];
        Tao(PhanMem, files);
        File.WriteAllLines(Path.Combine(PhanMem, DonMay.TenDanhSach), files);
        using var giuDll = File.Open(Path.Combine(PhanMem, "PCManagement.DuLieu.dll"), FileMode.Open, FileAccess.Read, FileShare.None);
        using var giuTxt = File.Open(Path.Combine(PhanMem, "DieuKhoan.txt"), FileMode.Open, FileAccess.Read, FileShare.None);

        var conSot = Service(KieuKetNoi.MayNhanVien).XoaPhanMem();

        Assert.Equal([Path.Combine(PhanMem, "DieuKhoan.txt")], conSot);
        Assert.Equal(["DieuKhoan.txt", "PCManagement.DuLieu.dll"], ConLai(PhanMem));
    }

    /// <summary>Máy nhân viên: chỉ dọn máy này, không được đụng tới dữ liệu trên máy chủ.</summary>
    [Fact]
    public async Task MayNhanVien_KhongDungToiCSDLTrenMayChu()
    {
        TaoGoi();
        Tao(Rieng, "ketnoi.json");
        await using (var db = _db.CreateDbContext()) await DuLieuMau.NapAsync(db);
        var sv = Service(KieuKetNoi.MayNhanVien, "tcp:192.168.1.10,1433");
        Assert.Null((await sv.XemTruocAsync()).TenCSDL);

        await sv.XoaDuLieuAsync(null);

        await using var kt = _db.CreateDbContext();
        Assert.Equal(95, await kt.LinhKiens.CountAsync());
        Assert.False(Directory.Exists(Rieng));
    }

    /// <summary>Chuỗi kết nối tự sửa trỏ sang máy khác thì cũng không được xóa CSDL của máy đó.</summary>
    [Theory]
    [InlineData("localhost", true)]
    [InlineData(@".\SQLEXPRESS", true)]
    [InlineData("(local)", true)]
    [InlineData(@"(localdb)\MSSQLLocalDB", true)]
    [InlineData("tcp:127.0.0.1,1433", true)]
    [InlineData("192.168.1.10", false)]
    [InlineData(@"MAYKHAC\SQLEXPRESS", false)]
    [InlineData("tcp:may-chu,1433", false)]
    public async Task ChiXoaCSDLNamTrenMayNay(string server, bool xoa)
        => Assert.Equal(xoa ? "PCComponentDB" : null, (await Service(KieuKetNoi.MotMay, server).XemTruocAsync()).TenCSDL);

    [Fact]
    public async Task MayChu_SaoLuuRaNoiKhac_RoiXoaCSDLVaThuMucRieng()
    {
        Tao(Rieng, "ketnoi.json", @"SaoLuuTuDong\cu.zip");
        await using (var db = _db.CreateDbContext()) await DuLieuMau.NapAsync(db);
        var noiCat = Path.Combine(_goc, "USB");
        var sv = Service(KieuKetNoi.MayQuanLy);
        Assert.Equal(("PCComponentDB", 95), ((await sv.XemTruocAsync()).TenCSDL, (await sv.XemTruocAsync()).SoLinhKien));

        var kq = await sv.XoaDuLieuAsync(noiCat);

        Assert.True(File.Exists(kq.FileSaoLuu));
        await using var kt = _db.CreateDbContext();
        Assert.Equal(0, await kt.LinhKiens.CountAsync());
        Assert.False(Directory.Exists(Rieng));
    }

    /// <summary>Cất bản sao lưu vào chỗ sắp bị xóa thì mất luôn cả bản sao lưu.</summary>
    [Fact]
    public async Task SaoLuuVaoChoSapXoa_BaoLoi_KhongXoaGi()
    {
        TaoGoi();
        await using (var db = _db.CreateDbContext()) await DuLieuMau.NapAsync(db);
        var sv = Service(KieuKetNoi.MotMay);

        await Assert.ThrowsAsync<ValidationException>(() => sv.XoaDuLieuAsync(Path.Combine(PhanMem, "sao luu")));
        await Assert.ThrowsAsync<ValidationException>(() => sv.XoaDuLieuAsync(Rieng));

        await using var kt = _db.CreateDbContext();
        Assert.Equal(95, await kt.LinhKiens.CountAsync());
    }
}
