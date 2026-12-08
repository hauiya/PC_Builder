using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Import.Services;
using PCManagement.Application.Recommendation.Abstractions;
using PCManagement.Domain.Entities.Recommendation;

namespace PCManagement.Application.Recommendation.Services;

public class HoSoNhuCauService(IHoSoNhuCauRepository hoSoRepo, IRepository<PhanMem> phanMemRepo) : IHoSoNhuCauService
{
    public async Task<IReadOnlyList<HoSoNhuCau>> LayTatCaAsync(bool chiDangDung = true, CancellationToken ct = default)
        => (await hoSoRepo.LayTatCaAsync(ct).ConfigureAwait(false))
            .Where(h => !chiDangDung || h.DangDung).OrderBy(h => h.TenHoSo).ToList();

    public Task<HoSoNhuCau?> LayAsync(string maHoSo, CancellationToken ct = default) => hoSoRepo.LayAsync(maHoSo, ct);

    public async Task<string> LuuAsync(HoSoNhuCau hoSo, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(hoSo.TenHoSo)) throw new ValidationException("Chưa nhập tên hồ sơ nhu cầu.");
        if (hoSo.TenHoSo.Trim().Length > 100) throw new ValidationException("Tên hồ sơ tối đa 100 ký tự.");
        if (hoSo.RAMToiThieuGB < 0 || hoSo.SSDToiThieuGB < 0 || hoSo.DiemCPUToiThieu < 0 || hoSo.DiemVGAToiThieu < 0)
            throw new ValidationException("Yêu cầu tối thiểu không được âm.");
        if (hoSo.PhanBoNganSachs.Any(p => p.TyLe is < 0 or > 100))
            throw new ValidationException("Tỷ lệ mỗi nhóm phải từ 0 đến 100%.");
        var tong = hoSo.PhanBoNganSachs.Sum(p => p.TyLe);
        if (tong != 100m)
            throw new ValidationException($"Tổng tỷ lệ phân bổ đang là {tong:0.##}%, phải đúng 100%.");

        var tatCa = await hoSoRepo.LayTatCaAsync(ct).ConfigureAwait(false);
        var laThemMoi = string.IsNullOrWhiteSpace(hoSo.MaHoSo);
        if (tatCa.Any(h => h.MaHoSo != hoSo.MaHoSo && string.Equals(h.TenHoSo, hoSo.TenHoSo.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new ValidationException($"Đã có hồ sơ tên \"{hoSo.TenHoSo.Trim()}\".");

        if (laThemMoi) hoSo.MaHoSo = TaoMa(hoSo.TenHoSo, tatCa.Select(h => h.MaHoSo));
        hoSo.TenHoSo = hoSo.TenHoSo.Trim();
        foreach (var p in hoSo.PhanBoNganSachs) p.MaHoSo = hoSo.MaHoSo;
        hoSo.PhanBoNganSachs = hoSo.PhanBoNganSachs.Where(p => p.TyLe > 0).ToList();

        await hoSoRepo.LuuAsync(hoSo, laThemMoi, ct).ConfigureAwait(false);
        return hoSo.MaHoSo;
    }

    public async Task<IReadOnlyList<PhanMem>> LayPhanMemAsync(CancellationToken ct = default)
        => (await phanMemRepo.GetAllAsync(ct).ConfigureAwait(false)).OrderBy(p => p.TenPM).ToList();

    public async Task<string> LuuPhanMemAsync(PhanMem phanMem, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(phanMem.TenPM)) throw new ValidationException("Chưa nhập tên phần mềm.");
        if (phanMem.RAMToiThieuGB < 0 || phanMem.DiemCPUToiThieu < 0 || phanMem.DiemVGAToiThieu < 0 || phanMem.VRAMToiThieuGB < 0)
            throw new ValidationException("Yêu cầu của phần mềm không được âm.");

        phanMem.TenPM = phanMem.TenPM.Trim();
        if (string.IsNullOrWhiteSpace(phanMem.MaPM))
        {
            var daCo = (await phanMemRepo.GetAllAsync(ct).ConfigureAwait(false)).Select(p => p.MaPM);
            phanMem.MaPM = TaoMa(phanMem.TenPM, daCo);
            await phanMemRepo.AddAsync(phanMem, ct).ConfigureAwait(false);
        }
        else
        {
            await phanMemRepo.UpdateAsync(phanMem, ct).ConfigureAwait(false);
        }
        return phanMem.MaPM;
    }

    /// <summary>"Chơi game MOBA" → "CHOIGAMEMOBA" (tối đa 20 ký tự, thêm số nếu trùng).</summary>
    private static string TaoMa(string ten, IEnumerable<string> daCo)
    {
        var goc = ChuanHoa.MaHang(ten);
        if (goc.Length == 0) goc = "HS";
        if (goc.Length > 17) goc = goc[..17];
        var tapDaCo = daCo.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var ma = goc;
        for (var i = 2; tapDaCo.Contains(ma); i++) ma = $"{goc}{i}";
        return ma;
    }
}
