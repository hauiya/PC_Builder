using PCManagement.Application.Catalog.Dtos;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Application.Catalog.Abstractions;

public interface ILinhKienRepository : IRepository<LinhKien>
{
    /// <summary>Tìm theo bộ lọc, kèm Hang và NhomLinhKien. Chỉ có các cột chung; cần thông số riêng của nhóm thì dùng <see cref="LayDayDuAsync"/>.</summary>
    Task<IReadOnlyList<LinhKien>> TimKiemAsync(BoLocLinhKien boLoc, CancellationToken ct = default);

    /// <summary>Đầy đủ thông số (entity con), Hang, NhomLinhKien và socket của tản nhiệt.</summary>
    Task<LinhKien?> LayDayDuAsync(string maLK, CancellationToken ct = default);

    Task<IReadOnlyList<LinhKien>> LayUngVienAsync(string maNhom, decimal giaToiDa, CancellationToken ct = default);

    /// <summary>Thêm linh kiện với mã tiếp theo của nhóm (ví dụ CPU013); trả về mã. Hai máy thêm cùng lúc vẫn ra hai mã khác nhau.</summary>
    Task<string> ThemMoiAsync(LinhKien linhKien, CancellationToken ct = default);

    /// <summary>Cập nhật linh kiện; nếu giá bán/giá nhập đổi thì ghi LichSuGia trong cùng transaction.</summary>
    Task CapNhatAsync(LinhKien linhKien, string maND, CancellationToken ct = default);

    Task DatTrangThaiAnAsync(string maLK, bool an, CancellationToken ct = default);

    Task<IReadOnlyList<LichSuGia>> LayLichSuGiaAsync(string maLK, CancellationToken ct = default);
}
