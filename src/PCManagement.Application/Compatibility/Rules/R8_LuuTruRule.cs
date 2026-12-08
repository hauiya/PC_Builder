using PCManagement.Application.Compatibility.Models;
using PCManagement.Domain.Common;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Compatibility.Rules;

/// <summary>R8 – Số ổ M.2 / SATA không vượt số khe, số cổng trên mainboard. Vượt → cảnh báo vàng.</summary>
public class R8_LuuTruRule : QuyTacCoSo
{
    public override string MaQuyTac => "R8";
    public override string TenQuyTac => "Khe lưu trữ";

    public override IEnumerable<KetQuaKiemTra> KiemTra(CauHinh ch, BoiCanhKiemTra bc)
    {
        if (ch.Mainboard is not { } main || ch.OCungs.Count == 0) yield break;

        var soM2 = ch.OCungs.Count(o => o.GiaoTiep == GiaoTiepOCung.M2);
        if (soM2 > main.SoKheM2)
            yield return CanhBao($"Có {soM2} ổ M.2 nhưng mainboard chỉ có {main.SoKheM2} khe M.2.", MaNhomLinhKien.OCung, MaNhomLinhKien.Mainboard);

        var soSata = ch.OCungs.Count(o => o.GiaoTiep == GiaoTiepOCung.SATA);
        if (soSata > main.SoCongSATA)
            yield return CanhBao($"Có {soSata} ổ SATA nhưng mainboard chỉ có {main.SoCongSATA} cổng SATA.", MaNhomLinhKien.OCung, MaNhomLinhKien.Mainboard);
    }
}
