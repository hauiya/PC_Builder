using PCManagement.Application.Compatibility.Abstractions;
using PCManagement.Application.Compatibility.Models;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Compatibility;

/// <summary>Chạy lần lượt mọi quy tắc đã đăng ký và gộp kết quả (lỗi đỏ xếp trước).</summary>
public class CompatibilityEngine(IEnumerable<ICompatibilityRule> rules) : ICompatibilityEngine
{
    private readonly IReadOnlyList<ICompatibilityRule> _rules = rules.OrderBy(r => r.MaQuyTac).ToList();

    public IReadOnlyList<KetQuaKiemTra> KiemTra(CauHinh cauHinh, BoiCanhKiemTra boiCanh)
        => Duyet(cauHinh, boiCanh).OrderByDescending(k => k.MucDo).ToList();

    public IEnumerable<KetQuaKiemTra> Duyet(CauHinh cauHinh, BoiCanhKiemTra boiCanh)
        => _rules.SelectMany(r => r.KiemTra(cauHinh, boiCanh));

    public MucDoLoi TrangThaiTongHop(IReadOnlyList<KetQuaKiemTra> ketQua)
        => ketQua.Count == 0 ? MucDoLoi.Hop : ketQua.Max(k => k.MucDo);
}
