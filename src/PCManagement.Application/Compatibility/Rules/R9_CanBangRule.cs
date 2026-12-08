using PCManagement.Application.Compatibility.Models;
using PCManagement.Domain.Common;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Compatibility.Rules;

/// <summary>
/// R9 – Cân bằng cấu hình (cảnh báo vàng): CPU quá yếu so với VGA (nghẽn cổ chai);
/// không có VGA rời khi CPU không có GPU tích hợp, hoặc khi nhu cầu khách cần VGA rời.
/// </summary>
public class R9_CanBangRule : QuyTacCoSo
{
    /// <summary>Điểm CPU / điểm VGA dưới ngưỡng này thì coi là nghẽn cổ chai.</summary>
    public const decimal NguongNghen = 0.35m;

    public override string MaQuyTac => "R9";
    public override string TenQuyTac => "Cân bằng cấu hình";

    public override IEnumerable<KetQuaKiemTra> KiemTra(CauHinh ch, BoiCanhKiemTra bc)
    {
        if (ch.CPU is not { } cpu) yield break;

        if (ch.VGA is null)
        {
            if (!cpu.CoIGPU)
                yield return CanhBao("CPU không có GPU tích hợp và chưa chọn VGA rời – máy sẽ không xuất được hình.", MaNhomLinhKien.CPU, MaNhomLinhKien.VGA);
            else if (bc.HoSoNhuCau is { CanVGARoi: true } hs)
                yield return CanhBao($"Nhu cầu \"{hs.TenHoSo}\" cần VGA rời.", MaNhomLinhKien.VGA);
            yield break;
        }

        var vga = ch.VGA;
        if (cpu.DiemHieuNang > 0 && vga.DiemHieuNang > 0 && (decimal)cpu.DiemHieuNang / vga.DiemHieuNang < NguongNghen)
            yield return CanhBao($"CPU ({cpu.DiemHieuNang} điểm) quá yếu so với VGA ({vga.DiemHieuNang} điểm) – dễ nghẽn cổ chai, phí hiệu năng VGA.",
                MaNhomLinhKien.CPU, MaNhomLinhKien.VGA);
    }
}
