using PCManagement.Application.Compatibility.Models;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Compatibility.Abstractions;

/// <summary>Hợp đồng module Tương thích (CMP). REC và màn Tư vấn dùng interface này.</summary>
public interface ICompatibilityEngine
{
    IReadOnlyList<KetQuaKiemTra> KiemTra(CauHinh cauHinh, BoiCanhKiemTra boiCanh);
    /// <summary>Như <see cref="KiemTra"/> nhưng trả dần, chưa sắp xếp. Dùng khi chỉ cần biết có vướng gì không: gặp cái đầu tiên là dừng.</summary>
    IEnumerable<KetQuaKiemTra> Duyet(CauHinh cauHinh, BoiCanhKiemTra boiCanh);
    MucDoLoi TrangThaiTongHop(IReadOnlyList<KetQuaKiemTra> ketQua);
}

/// <summary>Nạp BoiCanhKiemTra từ CSDL (bảng ChipsetDoiCPU, TanNhiet_Socket, CaiDat).</summary>
public interface IBoiCanhKiemTraProvider
{
    Task<BoiCanhKiemTra> LayAsync(string? maHoSo = null, CancellationToken ct = default);
}
