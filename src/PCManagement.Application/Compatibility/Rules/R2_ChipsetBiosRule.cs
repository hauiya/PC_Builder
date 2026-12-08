using PCManagement.Application.Compatibility.Models;
using PCManagement.Domain.Common;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Compatibility.Rules;

/// <summary>
/// R2 – Chipset mainboard phải hỗ trợ đời CPU (bảng ChipsetDoiCPU). Không hỗ trợ → lỗi đỏ;
/// hỗ trợ nhưng cần cập nhật BIOS → cảnh báo vàng. Bỏ qua khi socket đã sai (R1 đã báo).
/// </summary>
public class R2_ChipsetBiosRule : QuyTacCoSo
{
    public override string MaQuyTac => "R2";
    public override string TenQuyTac => "Chipset / BIOS";

    public override IEnumerable<KetQuaKiemTra> KiemTra(CauHinh ch, BoiCanhKiemTra bc)
    {
        if (ch.CPU is not { } cpu || ch.Mainboard is not { } main) yield break;
        if (!Trung(cpu.MaSocket, main.MaSocket)) yield break;
        if (string.IsNullOrWhiteSpace(main.Chipset) || string.IsNullOrWhiteSpace(cpu.DoiCPU)) yield break;

        var cap = bc.ChipsetDoiCPUs.FirstOrDefault(c => Trung(c.Chipset, main.Chipset) && Trung(c.DoiCPU, cpu.DoiCPU));
        if (cap is null)
            yield return Loi($"Chipset {main.Chipset} không hỗ trợ CPU {cpu.DoiCPU}.", MaNhomLinhKien.CPU, MaNhomLinhKien.Mainboard);
        else if (cap.CanCapNhatBIOS)
            yield return CanhBao($"Chipset {main.Chipset} cần cập nhật BIOS mới để chạy CPU {cpu.DoiCPU}.", MaNhomLinhKien.CPU, MaNhomLinhKien.Mainboard);
    }
}
