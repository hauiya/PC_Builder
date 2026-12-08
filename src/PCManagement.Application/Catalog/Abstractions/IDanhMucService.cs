using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Application.Catalog.Abstractions;

/// <summary>Danh mục phụ: nhóm, hãng, socket (dùng cho cây nhóm và combobox lọc).</summary>
public interface IDanhMucService
{
    Task<IReadOnlyList<NhomLinhKien>> LayNhomAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Hang>> LayHangAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Socket>> LaySocketAsync(CancellationToken ct = default);
}
