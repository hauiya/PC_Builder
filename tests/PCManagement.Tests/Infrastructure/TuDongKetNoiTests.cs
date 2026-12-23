using System.Data.Common;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Infrastructure;
using PCManagement.Infrastructure.KetNoi;

namespace PCManagement.Tests.Infrastructure;

public class TuDongKetNoiTests : IDisposable
{
    private const string LocalDb = DependencyInjection.ConnectionStringMacDinh;
    private readonly string _file = Path.Combine(Path.GetTempPath(), "TuDong_" + Guid.NewGuid().ToString("N"), "ketnoi.json");
    private readonly MayGia _may = new();
    private readonly KhoCauHinhKetNoi _kho;

    public TuDongKetNoiTests() => _kho = new KhoCauHinhKetNoi(_file, new KhongMaHoa());

    public void Dispose()
    {
        var thuMuc = Path.GetDirectoryName(_file)!;
        if (Directory.Exists(thuMuc)) Directory.Delete(thuMuc, true);
    }

    private sealed class KhongMaHoa : IBaoVeMatKhau
    {
        public string MaHoa(string s) => s;
        public string? GiaiMa(string s) => s;
    }

    private sealed class ChuaNoiDuoc : DbException;

    /// <summary>Máy giả: mỗi lần KiemTra lấy một kết quả trong kịch bản (null = chưa nối được); hết kịch bản thì sẵn sàng.</summary>
    private sealed class MayGia : ISqlTrenMay
    {
        public bool CoLocalDb { get; set; }
        public Dictionary<string, TrangThaiSql> DichVu { get; } = [];
        public Dictionary<string, Queue<MucSanSang?>> KichBan { get; } = [];
        public List<string> DaBat { get; } = [];
        public List<string> DaKiemTra { get; } = [];
        public Action<string>? KhiBat { get; set; }

        public IReadOnlyList<string> CacInstance() => [.. DichVu.Keys];
        public TrangThaiSql TrangThai(string instance) => DichVu[instance];

        public Task BatAsync(string instance, CancellationToken ct)
        {
            DaBat.Add(instance);
            if (KhiBat is not null) KhiBat(instance); else DichVu[instance] = TrangThaiSql.DangChay;
            return Task.CompletedTask;
        }

        public Task<MucSanSang> KiemTraAsync(string chuoiKetNoi, CancellationToken ct)
        {
            var server = new SqlConnectionStringBuilder(chuoiKetNoi).DataSource;
            DaKiemTra.Add(server);
            if (!KichBan.TryGetValue(server, out var kq) || kq.Count == 0) return Task.FromResult(MucSanSang.SanSang);
            return kq.Dequeue() is { } muc ? Task.FromResult(muc) : throw new ChuaNoiDuoc();
        }
    }

    private async Task<string> ChayAsync(string chuoi = LocalDb, KieuKetNoi kieu = KieuKetNoi.MotMay, CancellationToken ct = default, IProgress<string>? tienDo = null)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = chuoi, [KhoCauHinhKetNoi.KhoaKieu] = kieu.ToString(),
        }).Build();
        await new TuDongKetNoi(config, _kho, _may)
        {
            NghiGiuaHaiLan = TimeSpan.FromMilliseconds(1), ToiDaChoKetNoi = TimeSpan.FromMilliseconds(200), ToiDaChoBat = TimeSpan.FromMilliseconds(200),
        }.ChuanBiAsync(tienDo, ct);
        return config.GetConnectionString("Default")!;
    }

    private static string Server(string chuoi) => new SqlConnectionStringBuilder(chuoi).DataSource;

    [Fact]
    public async Task CoLocalDb_GiuNguyen_KhongDungToiSqlServerKhac()
    {
        _may.CoLocalDb = true;
        _may.DichVu["MSSQLSERVER"] = TrangThaiSql.DaDung;
        Assert.Equal(LocalDb, await ChayAsync());
        Assert.Empty(_may.DaBat);
        Assert.Empty(_may.DaKiemTra);
        Assert.False(File.Exists(_file));
    }

    [Theory]
    [InlineData("MSSQLSERVER", "localhost")]
    [InlineData("SQLEXPRESS", @".\SQLEXPRESS")]
    public async Task KhongCoLocalDb_DungSqlServerDaCai_VaGiuCacThietLapKhac(string instance, string server)
    {
        _may.DichVu[instance] = TrangThaiSql.DangChay;
        var kq = new SqlConnectionStringBuilder(await ChayAsync());
        Assert.Equal(server, kq.DataSource);
        Assert.Equal("PCComponentDB", kq.InitialCatalog);
        Assert.True(kq.IntegratedSecurity && kq.MultipleActiveResultSets && kq.TrustServerCertificate);
        Assert.Equal(server, _kho.Doc().ServerMotMay);
    }

    [Fact]
    public async Task NhieuSqlServer_UuTienBanDangChay_RoiToiBanMacDinh()
    {
        _may.DichVu["MSSQLSERVER"] = TrangThaiSql.DaDung;
        _may.DichVu["KETOAN"] = TrangThaiSql.DangChay;
        _may.DichVu["SQLEXPRESS"] = TrangThaiSql.DangChay;
        Assert.Equal(@".\SQLEXPRESS", Server(await ChayAsync()));
        Assert.Empty(_may.DaBat);
    }

    [Fact]
    public async Task KhongDuQuyenOServerDau_ThuServerTiepTheo()
    {
        _may.DichVu["MSSQLSERVER"] = TrangThaiSql.DangChay;
        _may.DichVu["SQLEXPRESS"] = TrangThaiSql.DangChay;
        _may.KichBan["localhost"] = new([MucSanSang.KhongDuQuyen]);
        Assert.Equal(@".\SQLEXPRESS", Server(await ChayAsync()));
    }

    [Fact]
    public async Task DichVuDangTat_BatDungMotLan_RoiChoToiKhiMoXongCSDL()
    {
        _may.DichVu["MSSQLSERVER"] = TrangThaiSql.DaDung;
        _may.KichBan["localhost"] = new([null, null, MucSanSang.DangPhucHoi]);
        Assert.Equal("localhost", Server(await ChayAsync()));
        Assert.Equal(["MSSQLSERVER"], _may.DaBat);
        Assert.Equal(4, _may.DaKiemTra.Count);
    }

    [Fact]
    public async Task DichVuDangKhoiDong_ChiCho_KhongBatLai()
    {
        _may.DichVu["MSSQLSERVER"] = TrangThaiSql.DangChuyen;
        _may.KichBan["localhost"] = new([null, null, null]);
        Assert.Equal("localhost", Server(await ChayAsync()));
        Assert.Empty(_may.DaBat);
    }

    [Fact]
    public async Task BatXongLaiTuTat_BaoLoi_KhongLapVoHan()
    {
        _may.DichVu["MSSQLSERVER"] = TrangThaiSql.DaDung;
        _may.KichBan["localhost"] = new([null, null]);
        _may.KhiBat = _ => { };
        await Assert.ThrowsAsync<BusinessException>(() => ChayAsync());
        Assert.Single(_may.DaBat);
        Assert.False(File.Exists(_file));
    }

    [Theory]
    [InlineData(TrangThaiSql.DangChay)]
    [InlineData(TrangThaiSql.DangChuyen)]
    public async Task ChoQuaLau_BaoLoi(TrangThaiSql trangThai)
    {
        _may.DichVu["MSSQLSERVER"] = trangThai;
        _may.KichBan["localhost"] = new(Enumerable.Repeat<MucSanSang?>(null, 100_000));
        await Assert.ThrowsAsync<BusinessException>(() => ChayAsync());
    }

    [Fact]
    public async Task KhongCoSqlServerNao_BaoCanCai()
        => Assert.Contains("chưa có SQL Server", (await Assert.ThrowsAsync<BusinessException>(() => ChayAsync())).Message);

    [Fact]
    public async Task DaDungSqlServer_SauDoMayCoThemLocalDb_VanGiuServerCu()
    {
        _may.DichVu["MSSQLSERVER"] = TrangThaiSql.DangChay;
        await ChayAsync();
        _may.CoLocalDb = true;
        _may.DichVu["ABC"] = TrangThaiSql.DangChay;
        Assert.Equal("localhost", Server(await ChayAsync()));
    }

    [Fact]
    public async Task ServerCuDaGo_TimLaiTuDau()
    {
        _kho.Ghi(new CauHinhKetNoi { ServerMotMay = @".\DAGO" });
        _may.DichVu["SQLEXPRESS"] = TrangThaiSql.DangChay;
        Assert.Equal(@".\SQLEXPRESS", Server(await ChayAsync()));
        Assert.Equal(@".\SQLEXPRESS", _kho.Doc().ServerMotMay);
    }

    [Theory]
    [InlineData("localhost")]
    [InlineData(".")]
    [InlineData("(local)")]
    public async Task ServerGhiTrongAppsettings_ChiChoSanSang_KhongDoiServer(string server)
    {
        var chuoi = $"Server={server};Database=X;Trusted_Connection=True";
        _may.CoLocalDb = true;
        _may.DichVu["MSSQLSERVER"] = TrangThaiSql.DaDung;
        _may.KichBan[server] = new([null]);
        Assert.Equal(chuoi, await ChayAsync(chuoi));
        Assert.Equal(["MSSQLSERVER"], _may.DaBat);
        Assert.False(File.Exists(_file));
    }

    [Theory]
    [InlineData("Server=192.168.1.10;Database=X", KieuKetNoi.MotMay)]
    [InlineData(@"Server=MAYKHAC\SQLEXPRESS;Database=X", KieuKetNoi.MotMay)]
    [InlineData("Server=tcp:localhost,1433;Database=X", KieuKetNoi.MayNhanVien)]
    [InlineData(LocalDb, KieuKetNoi.MayNhanVien)]
    public async Task CSDLOMayKhac_KhongDungToiMayNay(string chuoi, KieuKetNoi kieu)
    {
        _may.DichVu["MSSQLSERVER"] = TrangThaiSql.DaDung;
        _may.DichVu["SQLEXPRESS"] = TrangThaiSql.DaDung;
        Assert.Equal(chuoi, await ChayAsync(chuoi, kieu));
        Assert.Empty(_may.DaBat);
        Assert.Empty(_may.DaKiemTra);
    }

    [Fact]
    public async Task BamThoatTrongLucCho_DungLai()
    {
        using var huy = new CancellationTokenSource();
        _may.DichVu["MSSQLSERVER"] = TrangThaiSql.DangChuyen;
        _may.KichBan["localhost"] = new(Enumerable.Repeat<MucSanSang?>(null, 100_000));
        var tienDo = new ThoatKhi("đang khởi động", huy);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ChayAsync(ct: huy.Token, tienDo: tienDo));
    }

    private sealed class ThoatKhi(string noiDung, CancellationTokenSource huy) : IProgress<string>
    {
        public void Report(string value)
        {
            if (value.Contains(noiDung)) huy.Cancel();
        }
    }
}
