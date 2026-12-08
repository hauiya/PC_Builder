using PCManagement.Application.Catalog.Dtos;
using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Application.Catalog.Abstractions;

/// <summary>Hợp đồng module Danh mục (CAT). REC, CMP, QUO, IMP chỉ dùng interface này.</summary>
public interface ILinhKienService
{
    Task<IReadOnlyList<LinhKienDto>> TimKiemAsync(BoLocLinhKien boLoc, CancellationToken ct = default);
    Task<LinhKienChiTietDto?> LayChiTietAsync(string maLK, CancellationToken ct = default);
    Task<IReadOnlyList<LichSuGiaDto>> LayLichSuGiaAsync(string maLK, CancellationToken ct = default);

    /// <summary>Ứng viên cho thuật toán đề xuất: chưa ẩn, còn hàng, giá ≤ giaToiDa, kèm thông số (entity con).</summary>
    Task<IReadOnlyList<LinhKien>> LayUngVienAsync(string maNhom, decimal giaToiDa, CancellationToken ct = default);

    Task<string> ThemAsync(LinhKienChiTietDto dto, CancellationToken ct = default);
    Task SuaAsync(LinhKienChiTietDto dto, CancellationToken ct = default);
    Task AnAsync(string maLK, bool an = true, CancellationToken ct = default);
    Task<string> NhanBanAsync(string maLK, CancellationToken ct = default);
}
