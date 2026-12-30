using PCManagement.Application.Catalog.Dtos;
using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Application.Catalog.Abstractions;

/// <summary>Danh mục phụ: nhóm, hãng, socket (dùng cho cây nhóm và combobox lọc) và định nghĩa thông số.</summary>
public interface IDanhMucService
{
    Task<IReadOnlyList<NhomLinhKien>> LayNhomAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Hang>> LayHangAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Socket>> LaySocketAsync(CancellationToken ct = default);

    /// <summary>Hãng có tên này (không phân biệt hoa thường, dấu, khoảng trắng); chưa có thì thêm mới.</summary>
    Task<Hang> LayHoacThemHangAsync(string tenHang, CancellationToken ct = default);

    /// <summary>Các ô thông số kỹ thuật của nhóm (rỗng với màn hình / phụ kiện).</summary>
    Task<IReadOnlyList<TruongThongSo>> LayTruongThongSoAsync(string maNhom, CancellationToken ct = default);
}
