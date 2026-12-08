using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Application.Settings.Dtos;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.Quotation;
using PCManagement.Domain.Entities.Recommendation;

namespace PCManagement.Application.Settings.Services;

/// <summary>Số liệu tổng quan cho Dashboard.</summary>
public class DashboardService(
    IRepository<LinhKien> linhKienRepo,
    IRepository<BaoGia> baoGiaRepo,
    IRepository<HoSoNhuCau> hoSoRepo,
    IRepository<LichSuGia> lichSuGiaRepo) : IDashboardService
{
    public async Task<DashboardDto> LayTongQuanAsync(CancellationToken ct = default)
    {
        var dauTuan = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
        var bayNgayTruoc = DateTime.Today.AddDays(-7);

        return new DashboardDto
        {
            SoLinhKien = await linhKienRepo.CountAsync(l => !l.DaAn, ct).ConfigureAwait(false),
            SoLinhKienHetHang = await linhKienRepo.CountAsync(l => !l.DaAn && l.SoLuongTon <= 0, ct).ConfigureAwait(false),
            SoBaoGiaTuanNay = await baoGiaRepo.CountAsync(b => b.NgayBaoGia >= dauTuan, ct).ConfigureAwait(false),
            SoHoSoNhuCau = await hoSoRepo.CountAsync(h => h.DangDung, ct).ConfigureAwait(false),
            SoLanDoiGia7Ngay = await lichSuGiaRepo.CountAsync(l => l.NgayThayDoi >= bayNgayTruoc, ct).ConfigureAwait(false),
        };
    }
}
