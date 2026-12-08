using PCManagement.Application.Compatibility.Models;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Compatibility.Abstractions;

/// <summary>Hợp đồng module Tương thích (CMP). REC và màn Tư vấn dùng interface này.</summary>
public interface ICompatibilityEngine
{
    IReadOnlyList<KetQuaKiemTra> KiemTra(CauHinh cauHinh, BoiCanhKiemTra boiCanh);
    MucDoLoi TrangThaiTongHop(IReadOnlyList<KetQuaKiemTra> ketQua);
}

/// <summary>Nạp BoiCanhKiemTra từ CSDL (bảng ChipsetDoiCPU, TanNhiet_Socket, CaiDat).</summary>
public interface IBoiCanhKiemTraProvider
{
    Task<BoiCanhKiemTra> LayAsync(string? maHoSo = null, CancellationToken ct = default);
}
