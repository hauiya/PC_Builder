using System.Globalization;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Compatibility.Abstractions;
using PCManagement.Application.Compatibility.Models;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Domain.Entities.Recommendation;

namespace PCManagement.Application.Compatibility.Services;

/// <summary>Nạp dữ liệu tham chiếu cho các quy tắc: bảng chipset, hệ số dự phòng nguồn, hồ sơ nhu cầu.</summary>
public class BoiCanhKiemTraProvider(
    IRepository<ChipsetDoiCPU> chipsetRepo,
    IRepository<CaiDat> caiDatRepo,
    IRepository<HoSoNhuCau> hoSoRepo) : IBoiCanhKiemTraProvider
{
    public async Task<BoiCanhKiemTra> LayAsync(string? maHoSo = null, CancellationToken ct = default)
    {
        var chipsets = await chipsetRepo.GetAllAsync(ct).ConfigureAwait(false);
        var heSo = (await caiDatRepo.GetByIdAsync([KhoaCaiDat.HeSoDuPhongNguon], ct).ConfigureAwait(false))?.GiaTri;
        var hoSo = string.IsNullOrWhiteSpace(maHoSo) ? null : await hoSoRepo.GetByIdAsync([maHoSo], ct).ConfigureAwait(false);

        return new BoiCanhKiemTra
        {
            ChipsetDoiCPUs = chipsets,
            HeSoDuPhongNguon = decimal.TryParse(heSo, NumberStyles.Number, CultureInfo.InvariantCulture, out var h) && h >= 1 ? h : 1.3m,
            HoSoNhuCau = hoSo,
        };
    }
}
