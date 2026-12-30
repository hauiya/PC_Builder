using Microsoft.Extensions.Configuration;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Infrastructure;
using PCManagement.Infrastructure.KetNoi;
using PCManagement.Infrastructure.Persistence;

namespace PCManagement.Tests.Infrastructure;

/// <summary>Lần đầu mở phần mềm: phải hỏi vai trò của máy trước, và chỉ máy chủ mới được tạo cơ sở dữ liệu.</summary>
public class MoDuLieuTests : IDisposable
{
    private readonly string _file = Path.Combine(Path.GetTempPath(), "MoDuLieu_" + Guid.NewGuid().ToString("N"), "ketnoi.json");
    private readonly MayGia _may = new();
    private readonly CSDLGia _csdl = new();
    private readonly KhoCauHinhKetNoi _kho;

    public MoDuLieuTests() => _kho = new KhoCauHinhKetNoi(_file, new KhongMaHoa());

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

    /// <summary>Máy có sẵn một SQL Server đang chạy, ghi lại mọi lần phần mềm đụng tới.</summary>
    private sealed class MayGia : ISqlTrenMay
    {
        public int SoLanDungToi { get; private set; }
        public bool CoSqlServer { get; set; } = true;
        public bool CoLocalDb => false;
        public bool CoBoCaiLocalDb => true;
        public IReadOnlyList<string> CacInstance() { SoLanDungToi++; return CoSqlServer ? ["MSSQLSERVER"] : []; }
        public TrangThaiSql TrangThai(string instance) => TrangThaiSql.DangChay;
        public Task BatAsync(string instance, CancellationToken ct) { SoLanDungToi++; return Task.CompletedTask; }
        public Task<MucSanSang> KiemTraAsync(string chuoiKetNoi, CancellationToken ct) { SoLanDungToi++; return Task.FromResult(MucSanSang.SanSang); }
        public Task CaiLocalDbAsync(IProgress<string>? tienDo, CancellationToken ct) { SoLanDungToi++; return Task.CompletedTask; }
    }

    private sealed class CSDLGia : IDatabaseInitializer
    {
        public int SoLanMo { get; private set; }
        public Task KhoiTaoAsync(CancellationToken ct = default) { SoLanMo++; return Task.CompletedTask; }
    }

    /// <summary>Người dùng trả lời lần lượt theo kịch bản. true = máy chủ, false = máy nhân viên, null = thoát.</summary>
    private sealed class NguoiDungGia(params bool?[] traLoi) : ICuaSoCho
    {
        private readonly Queue<bool?> _traLoi = new(traLoi);
        public int SoLanHoi { get; private set; }
        public Task<bool?> HoiLaMayChuAsync() { SoLanHoi++; return Task.FromResult(_traLoi.Dequeue()); }
        public Task<bool> HoiCaiLocalDbAsync(string lyDo) => Task.FromResult(false);
        public void KhongChoThoat(string trangThai) { }
        public void Report(string value) { }
        public CancellationToken Huy => default;
    }

    private async Task<KetQuaMoDuLieu> MoAsync(NguoiDungGia nguoiDung)
    {
        // Giống lúc mở phần mềm thật: cấu hình dựng từ file ketnoi.json có tại thời điểm đó
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = DependencyInjection.ConnectionStringMacDinh,
        }).AddInMemoryCollection(_kho.TaoGhiDe()).Build();
        return await new MoDuLieu(_kho, new TuDongKetNoi(config, _kho, _may), _csdl).ChayAsync(nguoiDung);
    }

    [Fact]
    public async Task MayMoi_ChonMayNhanVien_KhongTaoKhongBatKhongCaiGi()
    {
        var kq = await MoAsync(new NguoiDungGia(false));

        Assert.Equal(KetQuaMoDuLieu.CanDiaChiMayChu, kq);
        Assert.Equal(0, _csdl.SoLanMo);
        Assert.Equal(0, _may.SoLanDungToi);
        Assert.False(File.Exists(_file));
    }

    [Fact]
    public async Task MayMoi_BamThoat_KhongTaoGi_LanSauHoiLai()
    {
        Assert.Equal(KetQuaMoDuLieu.Thoat, await MoAsync(new NguoiDungGia([null])));
        Assert.Equal(0, _csdl.SoLanMo + _may.SoLanDungToi);

        var lanSau = new NguoiDungGia([null]);
        await MoAsync(lanSau);
        Assert.Equal(1, lanSau.SoLanHoi);
    }

    [Fact]
    public async Task MayMoi_ChonMayChu_MoiTaoCSDL_VaLanSauKhongHoiNua()
    {
        Assert.Equal(KetQuaMoDuLieu.SanSang, await MoAsync(new NguoiDungGia(true)));
        Assert.Equal(1, _csdl.SoLanMo);
        Assert.True(_may.SoLanDungToi > 0);

        var lanSau = new NguoiDungGia();
        Assert.Equal(KetQuaMoDuLieu.SanSang, await MoAsync(lanSau));
        Assert.Equal(0, lanSau.SoLanHoi);
        Assert.Equal("localhost", _kho.Doc().ServerMotMay);   // vẫn nhớ SQL Server đang chứa dữ liệu
    }

    /// <summary>Máy nhân viên đã cấu hình: đi thẳng tới bước kiểm tra CSDL trên máy chủ, không dò SQL Server của máy này.</summary>
    [Fact]
    public async Task MayNhanVienDaCauHinh_KhongHoi_KhongDungToiSqlServerTrenMayNay()
    {
        _kho.Ghi(new CauHinhKetNoi { Kieu = KieuKetNoi.MayNhanVien, DiaChi = "192.168.1.10", TaiKhoan = "nhanvien_app", MatKhau = "x" });
        var nguoiDung = new NguoiDungGia();

        Assert.Equal(KetQuaMoDuLieu.SanSang, await MoAsync(nguoiDung));

        Assert.Equal(0, nguoiDung.SoLanHoi);
        Assert.Equal(0, _may.SoLanDungToi);
        Assert.Equal(1, _csdl.SoLanMo);
    }

    /// <summary>Chọn máy chủ rồi mà chưa có SQL Server: lần sau không hỏi vai trò lại, chỉ báo thiếu SQL Server.</summary>
    [Fact]
    public async Task MayChuChuaCoSqlServer_BaoLoi_KhongTaoCSDL_VaNhoVaiTro()
    {
        _may.CoSqlServer = false;
        await Assert.ThrowsAsync<BusinessException>(() => MoAsync(new NguoiDungGia(true)));
        Assert.Equal(0, _csdl.SoLanMo);
        Assert.True(_kho.Doc().DaChonVaiTro);
    }

    /// <summary>File của bản 2.x không ghi vai trò. Kiểu 0 là phần mềm tự chọn nên phải hỏi lại; kiểu 1 và 2 là người dùng đã chọn.</summary>
    [Theory]
    [InlineData("""{ "Kieu": 0, "ServerMotMay": "localhost" }""", false)]
    [InlineData("""{ "Kieu": 1, "TenServer": "localhost" }""", true)]
    [InlineData("""{ "Kieu": 2, "DiaChi": "192.168.1.10", "TaiKhoan": "a", "MatKhau": "b" }""", true)]
    [InlineData("""{ "Kieu": 0, "ServerMotMay": "localhost", "DaChon": true }""", true)]
    [InlineData("hỏng", false)]
    public void FileKetNoiBanCu_BietDaChonVaiTroChua(string noiDung, bool daChon)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
        File.WriteAllText(_file, noiDung);
        Assert.Equal(daChon, _kho.Doc().DaChonVaiTro);
    }
}
