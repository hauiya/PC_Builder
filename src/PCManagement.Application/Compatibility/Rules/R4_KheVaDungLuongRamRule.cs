using PCManagement.Application.Compatibility.Models;
using PCManagement.Domain.Common;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Compatibility.Rules;

/// <summary>
/// R4 – Tổng số thanh RAM không vượt số khe, tổng dung lượng không vượt mức tối đa của mainboard (lỗi đỏ).
/// Trộn nhiều loại RAM khác nhau → cảnh báo vàng.
/// </summary>
public class R4_KheVaDungLuongRamRule : QuyTacCoSo
{
    public override string MaQuyTac => "R4";
    public override string TenQuyTac => "Số khe và dung lượng RAM";

    public override IEnumerable<KetQuaKiemTra> KiemTra(CauHinh ch, BoiCanhKiemTra bc)
    {
        if (ch.RAMs.Count == 0) yield break;

        if (ch.Mainboard is { } main)
        {
            var soThanh = ch.RAMs.Sum(r => Math.Max(1, r.SoThanh));
            if (main.SoKheRAM > 0 && soThanh > main.SoKheRAM)
                yield return Loi($"Cần {soThanh} khe RAM nhưng mainboard chỉ có {main.SoKheRAM} khe.", MaNhomLinhKien.RAM, MaNhomLinhKien.Mainboard);

            var tongGB = ch.RAMs.Sum(r => r.DungLuongGB);
            if (main.RAMToiDaGB > 0 && tongGB > main.RAMToiDaGB)
                yield return Loi($"Tổng {tongGB} GB RAM vượt mức tối đa {main.RAMToiDaGB} GB của mainboard.", MaNhomLinhKien.RAM, MaNhomLinhKien.Mainboard);
        }

        if (ch.RAMs.Select(r => r.MaLK).Distinct().Count() > 1)
            yield return CanhBao("Đang trộn nhiều mẫu RAM khác nhau – có thể không chạy được bus cao / dual-channel ổn định.", MaNhomLinhKien.RAM);
    }
}
