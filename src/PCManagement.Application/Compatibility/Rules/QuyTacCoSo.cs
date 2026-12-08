using PCManagement.Application.Compatibility.Abstractions;
using PCManagement.Application.Compatibility.Models;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Compatibility.Rules;

/// <summary>Lớp cha tiện dụng: tạo kết quả Lỗi / Cảnh báo có sẵn mã quy tắc.</summary>
public abstract class QuyTacCoSo : ICompatibilityRule
{
    public abstract string MaQuyTac { get; }
    public abstract string TenQuyTac { get; }
    public abstract IEnumerable<KetQuaKiemTra> KiemTra(CauHinh cauHinh, BoiCanhKiemTra boiCanh);

    protected KetQuaKiemTra Loi(string lyDo, params string[] nhom) => new(MaQuyTac, MucDoLoi.Loi, lyDo, nhom);
    protected KetQuaKiemTra CanhBao(string lyDo, params string[] nhom) => new(MaQuyTac, MucDoLoi.CanhBao, lyDo, nhom);

    protected static bool Trung(string? a, string? b) => string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);
}
