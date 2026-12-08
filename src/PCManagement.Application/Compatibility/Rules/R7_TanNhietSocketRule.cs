using PCManagement.Application.Compatibility.Models;
using PCManagement.Domain.Common;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Compatibility.Rules;

/// <summary>
/// R7 – Tản nhiệt phải hỗ trợ socket CPU và đủ TDP; CPU không kèm tản mà chưa chọn tản. Tất cả là cảnh báo vàng.
/// </summary>
public class R7_TanNhietSocketRule : QuyTacCoSo
{
    public override string MaQuyTac => "R7";
    public override string TenQuyTac => "Tản nhiệt";

    public override IEnumerable<KetQuaKiemTra> KiemTra(CauHinh ch, BoiCanhKiemTra bc)
    {
        if (ch.CPU is not { } cpu) yield break;

        if (ch.TanNhiet is not { } tan)
        {
            if (!cpu.KemTanNhiet)
                yield return CanhBao("CPU không kèm tản nhiệt – cần chọn thêm tản rời.", MaNhomLinhKien.CPU, MaNhomLinhKien.TanNhiet);
            yield break;
        }

        var sockets = tan.TanNhietSockets.Count > 0
            ? tan.TanNhietSockets.Select(s => s.MaSocket).ToList()
            : bc.SocketTanNhiet.GetValueOrDefault(tan.MaLK)?.ToList() ?? [];
        if (!string.IsNullOrWhiteSpace(cpu.MaSocket) && sockets.Count > 0 && !sockets.Any(s => Trung(s, cpu.MaSocket)))
            yield return CanhBao($"Tản nhiệt không hỗ trợ socket {cpu.MaSocket} (hỗ trợ: {string.Join(", ", sockets)}).", MaNhomLinhKien.TanNhiet, MaNhomLinhKien.CPU);

        if (tan.TDPToiDa > 0 && cpu.TDP > tan.TDPToiDa)
            yield return CanhBao($"Tản nhiệt chịu tối đa {tan.TDPToiDa}W, CPU có TDP {cpu.TDP}W – dễ quá nhiệt.", MaNhomLinhKien.TanNhiet, MaNhomLinhKien.CPU);
    }
}
