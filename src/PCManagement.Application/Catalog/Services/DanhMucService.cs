using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Catalog.Dtos;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Application.Catalog.Services;

public class DanhMucService(
    IRepository<NhomLinhKien> nhomRepo,
    IRepository<Hang> hangRepo,
    IRepository<Socket> socketRepo) : IDanhMucService
{
    public async Task<IReadOnlyList<NhomLinhKien>> LayNhomAsync(CancellationToken ct = default)
        => (await nhomRepo.GetAllAsync(ct).ConfigureAwait(false)).OrderBy(n => n.ThuTu).ToList();

    public async Task<IReadOnlyList<Hang>> LayHangAsync(CancellationToken ct = default)
        => (await hangRepo.GetAllAsync(ct).ConfigureAwait(false)).OrderBy(h => h.TenHang).ToList();

    public async Task<IReadOnlyList<Socket>> LaySocketAsync(CancellationToken ct = default)
        => (await socketRepo.GetAllAsync(ct).ConfigureAwait(false)).OrderBy(s => s.MaSocket).ToList();

    public async Task<IReadOnlyList<TruongThongSo>> LayTruongThongSoAsync(string maNhom, CancellationToken ct = default)
    {
        var sockets = (await LaySocketAsync(ct).ConfigureAwait(false)).Select(s => s.MaSocket).ToList();
        return ThongSoMapper.DinhNghia(maNhom, sockets);
    }
}
