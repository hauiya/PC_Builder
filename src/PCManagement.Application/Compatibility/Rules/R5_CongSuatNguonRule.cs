using PCManagement.Application.Compatibility.Models;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Compatibility.Rules;

/// <summary>
/// R5 – Công suất PSU ≥ (TDP CPU + TDP VGA + 100W linh kiện khác) × hệ số dự phòng,
/// và đủ đầu cấp nguồn PCIe cho VGA. Thiếu → lỗi đỏ.
/// </summary>
public class R5_CongSuatNguonRule : QuyTacCoSo
{
    /// <summary>Ước lượng điện năng mainboard, RAM, ổ cứng, quạt…</summary>
    public const int CongSuatKhac = 100;

    public override string MaQuyTac => "R5";
    public override string TenQuyTac => "Công suất và đầu cấp nguồn";

    public static int CongSuatCan(CauHinh ch, decimal heSo) => CongSuatCan(ch.CPU, ch.VGA, heSo);

    public static int CongSuatCan(CPU? cpu, VGA? vga, decimal heSo)
        => (int)Math.Ceiling(((cpu?.TDP ?? 0) + (vga?.TDP ?? 0) + CongSuatKhac) * heSo);

    public override IEnumerable<KetQuaKiemTra> KiemTra(CauHinh ch, BoiCanhKiemTra bc)
    {
        if (ch.PSU is not { } psu || (ch.CPU is null && ch.VGA is null)) yield break;

        var can = CongSuatCan(ch, bc.HeSoDuPhongNguon);
        if (psu.CongSuatW < can)
            yield return Loi($"Nguồn {psu.CongSuatW}W không đủ: cần tối thiểu {can}W (đã tính dự phòng ×{bc.HeSoDuPhongNguon:0.##}).",
                MaNhomLinhKien.PSU, MaNhomLinhKien.VGA);   // không tô đỏ CPU: cách sửa là đổi nguồn (hoặc VGA)

        if (ch.VGA is { } vga && vga.SoDauNguonPhu > psu.SoDauPCIe)
            yield return Loi($"VGA cần {vga.SoDauNguonPhu} đầu nguồn PCIe, nguồn chỉ có {psu.SoDauPCIe}.", MaNhomLinhKien.PSU, MaNhomLinhKien.VGA);
    }
}
