using PCManagement.Domain.Entities.Recommendation;

namespace PCManagement.Tests.Recommendation;

public class HoSoNhuCauTests
{
    [Fact]
    public void KiemTraTongTyLe_Tong100_TraVeTrue()
    {
        var hs = new HoSoNhuCau();
        hs.PhanBoNganSachs.Add(new PhanBoNganSach { MaNhom = "CPU", TyLe = 40 });
        hs.PhanBoNganSachs.Add(new PhanBoNganSach { MaNhom = "VGA", TyLe = 60 });

        Assert.True(hs.KiemTraTongTyLe());
    }

    [Fact]
    public void TinhHanMuc_20PhanTram_Cua20Trieu_La4Trieu()
    {
        var pb = new PhanBoNganSach { TyLe = 20 };
        Assert.Equal(4_000_000m, pb.TinhHanMuc(20_000_000));
    }
}
