using PCManagement.Application.Quotation.Dtos;
using PCManagement.Domain.Entities.Quotation;

namespace PCManagement.Tests.Quotation;

public class BaoGiaTinhTienTests
{
    [Fact]
    public void TinhTongTien_CoChietKhauVaVAT_TinhDungCongThuc()
    {
        var bg = new BaoGia { ChietKhau = 1_000_000, ThueVAT = 10 };
        bg.ChiTietBaoGias.Add(new ChiTietBaoGia { DonGia = 5_000_000, SoLuong = 2 });
        bg.ChiTietBaoGias.Add(new ChiTietBaoGia { DonGia = 1_000_000, SoLuong = 1 });

        // (10tr + 1tr − 1tr) × 1,1 = 11tr
        Assert.Equal(11_000_000m, bg.TinhTongTien());
    }

    [Fact]
    public void TongTien_ChietKhauLonHonTamTinh_KhongAm()
    {
        var dto = new BaoGiaDto { ChietKhau = 5_000_000, ThueVAT = 10 };
        dto.Dong.Add(new DongBaoGiaDto { DonGia = 1_000_000, SoLuong = 1 });

        Assert.Equal(0m, dto.TongTien);
    }
}
