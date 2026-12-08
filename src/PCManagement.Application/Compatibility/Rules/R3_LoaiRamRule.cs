using PCManagement.Application.Compatibility.Models;
using PCManagement.Domain.Common;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Compatibility.Rules;

/// <summary>R3 – RAM phải đúng chuẩn DDR của mainboard và được CPU hỗ trợ. Sai → lỗi đỏ.</summary>
public class R3_LoaiRamRule : QuyTacCoSo
{
    public override string MaQuyTac => "R3";
    public override string TenQuyTac => "Loại RAM (DDR4/DDR5)";

    public override IEnumerable<KetQuaKiemTra> KiemTra(CauHinh ch, BoiCanhKiemTra bc)
    {
        foreach (var loai in ch.RAMs.Select(r => r.LoaiRAM).Distinct())
        {
            if (ch.Mainboard is { } main && main.LoaiRAM != loai)
                yield return Loi($"Mainboard chỉ nhận {main.LoaiRAM}, nhưng RAM là {loai}.", MaNhomLinhKien.RAM, MaNhomLinhKien.Mainboard);

            if (ch.CPU is { } cpu && !string.IsNullOrWhiteSpace(cpu.LoaiRAMHoTro)
                && !cpu.LoaiRAMHoTro.Split(',', StringSplitOptions.TrimEntries).Contains(loai.ToString(), StringComparer.OrdinalIgnoreCase))
                yield return Loi($"CPU chỉ hỗ trợ {cpu.LoaiRAMHoTro}, không dùng được RAM {loai}.", MaNhomLinhKien.RAM, MaNhomLinhKien.CPU);
        }
    }
}
