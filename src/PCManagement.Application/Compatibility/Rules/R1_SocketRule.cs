using PCManagement.Application.Compatibility.Models;
using PCManagement.Domain.Common;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Compatibility.Rules;

/// <summary>R1 – Socket CPU phải khớp socket mainboard. Sai → lỗi đỏ.</summary>
public class R1_SocketRule : QuyTacCoSo
{
    public override string MaQuyTac => "R1";
    public override string TenQuyTac => "Socket CPU – Mainboard";

    public override IEnumerable<KetQuaKiemTra> KiemTra(CauHinh ch, BoiCanhKiemTra bc)
    {
        if (ch.CPU is not { } cpu || ch.Mainboard is not { } main) yield break;

        if (string.IsNullOrWhiteSpace(cpu.MaSocket) || string.IsNullOrWhiteSpace(main.MaSocket))
            yield return CanhBao("Chưa có thông số socket của CPU hoặc mainboard – không kiểm tra được.", MaNhomLinhKien.CPU, MaNhomLinhKien.Mainboard);
        else if (!Trung(cpu.MaSocket, main.MaSocket))
            yield return Loi($"CPU dùng socket {cpu.MaSocket} nhưng mainboard là socket {main.MaSocket}.", MaNhomLinhKien.CPU, MaNhomLinhKien.Mainboard);
    }
}
