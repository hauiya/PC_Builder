using PCManagement.Application.Catalog.Dtos;
using PCManagement.Application.Compatibility.Models;
using PCManagement.Application.Recommendation.Dtos;

namespace PCManagement.Application.Recommendation.Abstractions;

/// <summary>Hợp đồng module Đề xuất (REC).</summary>
public interface IRecommendationService
{
    Task<KetQuaDeXuat> DeXuatAsync(YeuCauDeXuat yeuCau, CancellationToken ct = default);

    /// <summary>Danh sách linh kiện thay thế cho 1 nhóm trong cấu hình (dùng khi nhân viên đổi linh kiện).</summary>
    Task<IReadOnlyList<LinhKienDto>> LayDanhSachThayTheAsync(CauHinh cauHinh, string maNhom, CancellationToken ct = default);
}
