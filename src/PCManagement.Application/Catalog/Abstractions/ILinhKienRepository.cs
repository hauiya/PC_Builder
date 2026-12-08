using PCManagement.Application.Catalog.Dtos;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Application.Catalog.Abstractions;

public interface ILinhKienRepository : IRepository<LinhKien>
{
    Task<IReadOnlyList<LinhKien>> TimKiemAsync(BoLocLinhKien boLoc, CancellationToken ct = default);
    Task<LinhKien?> LayDayDuAsync(string maLK, CancellationToken ct = default);
    Task<IReadOnlyList<LinhKien>> LayUngVienAsync(string maNhom, decimal giaToiDa, CancellationToken ct = default);
    Task<string> SinhMaMoiAsync(CancellationToken ct = default);
}
