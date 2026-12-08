using PCManagement.Application.Compatibility.Models;
using PCManagement.Application.Recommendation.Dtos;

namespace PCManagement.Application.Recommendation.Abstractions;

/// <summary>Hợp đồng module Đề xuất (REC).</summary>
public interface IRecommendationService
{
    /// <summary>Đề xuất 2 phương án Khuyến nghị (≤ ngân sách) / Nâng cấp (+20–30%), hoặc báo số tiền còn thiếu.</summary>
    Task<KetQuaDeXuat> DeXuatAsync(YeuCauDeXuat yeuCau, CancellationToken ct = default);

    /// <summary>
    /// Mọi linh kiện cùng nhóm có thể thay vào cấu hình (kể cả không tương thích – kèm trạng thái để nhân viên thấy),
    /// sắp xếp: tương thích trước, rồi theo giá.
    /// </summary>
    Task<IReadOnlyList<LuaChonThayThe>> LayDanhSachThayTheAsync(CauHinh cauHinh, string maNhom, string? maHoSo,
        CancellationToken ct = default);

    /// <summary>Kiểm tra lại một cấu hình sau khi nhân viên đổi linh kiện.</summary>
    Task<PhuongAn> DanhGiaAsync(CauHinh cauHinh, string? maHoSo, CancellationToken ct = default);
}
