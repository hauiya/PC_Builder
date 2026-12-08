using PCManagement.Domain.Entities.Recommendation;

namespace PCManagement.Application.Recommendation.Abstractions;

/// <summary>Quản lý hồ sơ nhu cầu và phần mềm (màn Cài đặt dùng).</summary>
public interface IHoSoNhuCauService
{
    Task<IReadOnlyList<HoSoNhuCau>> LayTatCaAsync(bool chiDangDung = true, CancellationToken ct = default);
    Task<HoSoNhuCau?> LayAsync(string maHoSo, CancellationToken ct = default);
    /// <summary>Ném ValidationException nếu tổng tỷ lệ phân bổ ≠ 100.</summary>
    Task LuuAsync(HoSoNhuCau hoSo, CancellationToken ct = default);
    Task<IReadOnlyList<PhanMem>> LayPhanMemAsync(CancellationToken ct = default);
    Task LuuPhanMemAsync(PhanMem phanMem, CancellationToken ct = default);
}
