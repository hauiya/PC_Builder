using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Catalog.Dtos;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Import.Services;
using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Application.Catalog.Services;

public class DanhMucService(
    IRepository<NhomLinhKien> nhomRepo,
    IRepository<Hang> hangRepo,
    IRepository<Socket> socketRepo,
    IRepository<ChipsetDoiCPU> chipsetRepo) : IDanhMucService
{
    private const int DoDaiMaHang = 20;

    public async Task<IReadOnlyList<NhomLinhKien>> LayNhomAsync(CancellationToken ct = default)
        => (await nhomRepo.GetAllAsync(ct).ConfigureAwait(false)).OrderBy(n => n.ThuTu).ToList();

    public async Task<IReadOnlyList<Hang>> LayHangAsync(CancellationToken ct = default)
        => (await hangRepo.GetAllAsync(ct).ConfigureAwait(false)).OrderBy(h => h.TenHang).ToList();

    public async Task<IReadOnlyList<Socket>> LaySocketAsync(CancellationToken ct = default)
        => (await socketRepo.GetAllAsync(ct).ConfigureAwait(false)).OrderBy(s => s.MaSocket).ToList();

    public async Task<Hang> LayHoacThemHangAsync(string tenHang, CancellationToken ct = default)
    {
        var ten = (tenHang ?? "").Trim();
        var khoa = Khoa(ten);
        if (khoa.Length == 0) throw new ValidationException("Chưa nhập hãng sản xuất.");
        if (ten.Length > 100) throw new ValidationException("Tên hãng tối đa 100 ký tự.");

        var hangs = await hangRepo.GetAllAsync(ct).ConfigureAwait(false);
        if (hangs.FirstOrDefault(h => Khoa(h.TenHang) == khoa) is { } daCo) return daCo;

        var goc = ChuanHoa.MaHang(ten);
        var ma = goc;
        for (var i = 2; hangs.Any(h => h.MaHang == ma); i++)
        {
            var duoi = i.ToString();
            ma = goc[..Math.Min(goc.Length, DoDaiMaHang - duoi.Length)] + duoi;
        }
        var moi = new Hang { MaHang = ma, TenHang = ten };
        await hangRepo.AddAsync(moi, ct).ConfigureAwait(false);
        return moi;
    }

    /// <summary>"G.Skill", "GSkill" và "g skill" là một hãng.</summary>
    private static string Khoa(string ten) => ChuanHoa.Chu(ten).Replace(" ", "");

    public async Task<IReadOnlyList<TruongThongSo>> LayTruongThongSoAsync(string maNhom, CancellationToken ct = default)
    {
        var sockets = (await LaySocketAsync(ct).ConfigureAwait(false)).Select(s => s.MaSocket).ToList();
        return ThongSoMapper.DinhNghia(maNhom, sockets, await chipsetRepo.GetAllAsync(ct).ConfigureAwait(false));
    }
}
