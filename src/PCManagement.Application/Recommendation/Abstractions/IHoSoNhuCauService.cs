using PCManagement.Domain.Entities.Recommendation;

namespace PCManagement.Application.Recommendation.Abstractions;

/// <summary>Quản lý hồ sơ nhu cầu và phần mềm (màn Cài đặt + màn Tư vấn dùng).</summary>
public interface IHoSoNhuCauService
{
    /// <summary>Kèm danh sách phân bổ ngân sách.</summary>
    Task<IReadOnlyList<HoSoNhuCau>> LayTatCaAsync(bool chiDangDung = true, CancellationToken ct = default);
    Task<HoSoNhuCau?> LayAsync(string maHoSo, CancellationToken ct = default);
    /// <summary>Thêm mới (MaHoSo trống) hoặc cập nhật. Ném ValidationException nếu tổng tỷ lệ phân bổ ≠ 100.</summary>
    Task<string> LuuAsync(HoSoNhuCau hoSo, CancellationToken ct = default);
    Task<IReadOnlyList<PhanMem>> LayPhanMemAsync(CancellationToken ct = default);
    Task<string> LuuPhanMemAsync(PhanMem phanMem, CancellationToken ct = default);
}

/// <summary>Repository hồ sơ nhu cầu: lưu kèm thay toàn bộ phân bổ ngân sách trong 1 transaction.</summary>
public interface IHoSoNhuCauRepository
{
    Task<IReadOnlyList<HoSoNhuCau>> LayTatCaAsync(CancellationToken ct = default);
    Task<HoSoNhuCau?> LayAsync(string maHoSo, CancellationToken ct = default);
    Task LuuAsync(HoSoNhuCau hoSo, bool laThemMoi, CancellationToken ct = default);
}
