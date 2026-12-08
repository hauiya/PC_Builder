using PCManagement.Application.Compatibility;
using PCManagement.Application.Compatibility.Abstractions;
using PCManagement.Application.Compatibility.Models;
using PCManagement.Domain.Enums;

namespace PCManagement.Tests.Compatibility;

public class CompatibilityEngineTests
{
    private sealed class QuyTacGia(string ma, params KetQuaKiemTra[] ketQua) : ICompatibilityRule
    {
        public string MaQuyTac => ma;
        public string TenQuyTac => "Giả lập";
        public IEnumerable<KetQuaKiemTra> KiemTra(CauHinh cauHinh, BoiCanhKiemTra boiCanh) => ketQua;
    }

    [Fact]
    public void KiemTra_KhongCoQuyTacNaoBaoLoi_TrangThaiHop()
    {
        var engine = new CompatibilityEngine([new QuyTacGia("R1")]);

        var kq = engine.KiemTra(new CauHinh(), new BoiCanhKiemTra());

        Assert.Empty(kq);
        Assert.Equal(MucDoLoi.Hop, engine.TrangThaiTongHop(kq));
    }

    [Fact]
    public void KiemTra_CoCanhBaoVaLoi_LoiXepTruocVaTrangThaiLaLoi()
    {
        var engine = new CompatibilityEngine([
            new QuyTacGia("R7", new KetQuaKiemTra("R7", MucDoLoi.CanhBao, "Tản không hỗ trợ socket")),
            new QuyTacGia("R1", new KetQuaKiemTra("R1", MucDoLoi.Loi, "Socket không khớp")),
        ]);

        var kq = engine.KiemTra(new CauHinh(), new BoiCanhKiemTra());

        Assert.Equal(2, kq.Count);
        Assert.Equal(MucDoLoi.Loi, kq[0].MucDo);
        Assert.Equal(MucDoLoi.Loi, engine.TrangThaiTongHop(kq));
    }
}
