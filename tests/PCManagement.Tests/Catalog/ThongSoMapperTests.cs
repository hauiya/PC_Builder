using PCManagement.Application.Catalog.Dtos;
using PCManagement.Application.Catalog.Services;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Infrastructure.Persistence.Seed;

namespace PCManagement.Tests.Catalog;

public class ThongSoMapperTests
{
    private static LinhKienChiTietDto DtoCPU(Dictionary<string, string> thongSo) => new()
    {
        MaLK = "CPU999", MaNhom = MaNhomLinhKien.CPU, MaHang = "AMD", TenLK = "Ryzen thử", GiaBan = 1, GiaNhap = 1,
        ThongSo = thongSo,
    };

    private static Dictionary<string, string> ThongSoCPUHopLe() => new()
    {
        ["MaSocket"] = "AM5", ["DoiCPU"] = "Ryzen 7000", ["SoNhan"] = "6", ["SoLuongXuLy"] = "12", ["TDP"] = "65",
        ["LoaiRAMHoTro"] = "DDR5", ["DiemHieuNang"] = "2900", ["CoIGPU"] = "false", ["KemTanNhiet"] = "true",
    };

    [Fact]
    public void TaoEntity_CPUDuThongSo_TaoDungLopCon()
    {
        var lk = ThongSoMapper.TaoEntity(DtoCPU(ThongSoCPUHopLe()));

        var cpu = Assert.IsType<CPU>(lk);
        Assert.Equal("AM5", cpu.MaSocket);
        Assert.Equal(65, cpu.TDP);
        Assert.True(cpu.KemTanNhiet);
        Assert.False(cpu.CoIGPU);
    }

    [Fact]
    public void TaoEntity_ThieuSocket_BaoLoiBangNhanTiengViet()
    {
        var ts = ThongSoCPUHopLe();
        ts.Remove("MaSocket");

        var ex = Assert.Throws<ValidationException>(() => ThongSoMapper.TaoEntity(DtoCPU(ts)));
        Assert.Contains("Socket", ex.Message);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("-5")]
    [InlineData("6.5")]
    public void TaoEntity_TDPKhongPhaiSoNguyenKhongAm_BaoLoi(string tdp)
    {
        var ts = ThongSoCPUHopLe();
        ts["TDP"] = tdp;

        Assert.Throws<ValidationException>(() => ThongSoMapper.TaoEntity(DtoCPU(ts)));
    }

    [Fact]
    public void TaoEntity_PSUKhongNhapChuanHieuSuat_VanHopLe()
    {
        var dto = new LinhKienChiTietDto
        {
            MaLK = "PSU999", MaNhom = MaNhomLinhKien.PSU, MaHang = "CORSAIR", TenLK = "Nguồn thử",
            ThongSo = new() { ["CongSuatW"] = "650", ["SoDauPCIe"] = "2", ["ChuanHieuSuat"] = "" },
        };

        var psu = Assert.IsType<PSU>(ThongSoMapper.TaoEntity(dto));
        Assert.Null(psu.ChuanHieuSuat);
    }

    [Fact]
    public void TaoEntity_TanNhietKhongChonSocket_BaoLoi()
    {
        var dto = new LinhKienChiTietDto
        {
            MaLK = "TAN999", MaNhom = MaNhomLinhKien.TanNhiet, MaHang = "NOCTUA", TenLK = "Tản thử",
            ThongSo = new() { ["Loai"] = "Khi", ["ChieuCaoMM"] = "150", ["TDPToiDa"] = "200", ["Sockets"] = "" },
        };

        Assert.Throws<ValidationException>(() => ThongSoMapper.TaoEntity(dto));
    }

    /// <summary>Đọc thông số của toàn bộ dữ liệu mẫu rồi tạo lại entity: không được mất hay sai thông số nào.</summary>
    [Fact]
    public void DocThongSoRoiTaoLai_ToanBoDuLieuMau_KhongMatThongSo()
    {
        foreach (var goc in DuLieuMauLinhKien.TaoDanhSach())
        {
            var thongSo = ThongSoMapper.DocThongSo(goc);
            var dto = new LinhKienChiTietDto
            {
                MaLK = goc.MaLK, MaNhom = goc.MaNhom, MaHang = goc.MaHang, TenLK = goc.TenLK, ThongSo = thongSo,
            };

            var taoLai = ThongSoMapper.TaoEntity(dto);

            Assert.Equal(goc.GetType(), taoLai.GetType());
            Assert.Equal(thongSo, ThongSoMapper.DocThongSo(taoLai));
        }
    }

    [Fact]
    public void DinhNghia_MoiKhoaDuocDocRa_DeuCoTrongDinhNghia()
    {
        foreach (var lk in DuLieuMauLinhKien.TaoDanhSach())
        {
            var khoa = ThongSoMapper.DinhNghia(lk.MaNhom, []).Select(t => t.Khoa).ToHashSet();
            Assert.All(ThongSoMapper.DocThongSo(lk).Keys, k => Assert.Contains(k, khoa));
        }
    }
}
