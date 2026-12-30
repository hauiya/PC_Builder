using System.Globalization;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Quotation.Abstractions;
using PCManagement.Application.Quotation.Dtos;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Application.Settings.Dtos;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Domain.Entities.Quotation;
using PCManagement.Domain.Entities.Recommendation;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Settings.Services;

/// <summary>Số liệu tổng quan và các việc cần chú ý cho màn Tổng quan.</summary>
public class DashboardService(
    IRepository<LinhKien> linhKienRepo,
    IRepository<BaoGia> baoGiaRepo,
    IBaoGiaRepository baoGiaChiTietRepo,
    IRepository<HoSoNhuCau> hoSoRepo,
    IRepository<LichSuGia> lichSuGiaRepo,
    IRepository<CaiDat> caiDatRepo) : IDashboardService
{
    public async Task<DashboardDto> LayTongQuanAsync(CancellationToken ct = default)
    {
        var homNay = DateTime.Today;
        var dauTuan = homNay.AddDays(-(((int)homNay.DayOfWeek + 6) % 7));
        var dauThang = new DateTime(homNay.Year, homNay.Month, 1);
        var bayNgayTruoc = homNay.AddDays(-7);
        var haiNgayToi = homNay.AddDays(2);

        var hetHang = await linhKienRepo.FindAsync(l => !l.DaAn && l.SoLuongTon <= 0, ct).ConfigureAwait(false);
        var chotThangNay = await baoGiaRepo.FindAsync(b => b.TrangThai == TrangThaiBaoGia.DaChot && b.NgayBaoGia >= dauThang, ct).ConfigureAwait(false);
        var ganDay = await baoGiaChiTietRepo.TimKiemAsync(null, null, null, 5, ct).ConfigureAwait(false);
        var saoLuu = (await caiDatRepo.GetByIdAsync([KhoaCaiDat.LanSaoLuuCuoi], ct).ConfigureAwait(false))?.GiaTri;
        var tenCuaHang = (await caiDatRepo.GetByIdAsync([KhoaCaiDat.TenCuaHang], ct).ConfigureAwait(false))?.GiaTri;

        return new DashboardDto
        {
            SoLinhKien = await linhKienRepo.CountAsync(l => !l.DaAn, ct).ConfigureAwait(false),
            SoLinhKienHetHang = hetHang.Count,
            LinhKienHetHang = hetHang.OrderBy(l => l.TenLK).Take(5).Select(l => l.TenLK).ToList(),
            SoLinhKienChoBoSung = await linhKienRepo.CountAsync(
                l => l.DaAn && l.ThongSoKhac != null && l.ThongSoKhac.Contains("bổ sung thông số"), ct).ConfigureAwait(false),
            SoBaoGiaTuanNay = await baoGiaRepo.CountAsync(b => b.NgayBaoGia >= dauTuan, ct).ConfigureAwait(false),
            SoBaoGiaSapHetHan = await baoGiaRepo.CountAsync(
                b => b.TrangThai == TrangThaiBaoGia.DaGui && b.HieuLucDen <= haiNgayToi, ct).ConfigureAwait(false),
            DoanhSoChotThangNay = chotThangNay.Sum(b => b.TongTien),
            SoHoSoNhuCau = await hoSoRepo.CountAsync(h => h.DangDung, ct).ConfigureAwait(false),
            SoLanDoiGia7Ngay = await lichSuGiaRepo.CountAsync(l => l.NgayThayDoi >= bayNgayTruoc, ct).ConfigureAwait(false),
            LanSaoLuuCuoi = DateTime.TryParse(saoLuu, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var t) ? t : null,
            ChuaCoTenCuaHang = string.IsNullOrWhiteSpace(tenCuaHang),
            BaoGiaGanDay = ganDay.Select(b => new BaoGiaGanDayDto(
                b.MaBG, b.SoBaoGia.Trim(), b.KhachHang?.HoTen ?? "", b.TongTien, TrangThaiBaoGiaText.Ten(b.TrangThai), b.NgayBaoGia)).ToList(),
        };
    }
}
