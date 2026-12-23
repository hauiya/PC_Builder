using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Application.Settings.Dtos;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Domain.Entities.Quotation;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Settings.Services;

/// <summary>Tổng hợp doanh số một tháng từ các báo giá, tính theo ngày lập báo giá (giống ô "Đã chốt tháng này" ở Tổng quan).</summary>
public class BaoCaoDoanhSoService(
    IRepository<BaoGia> baoGiaRepo,
    IRepository<KhachHang> khachHangRepo,
    IRepository<NguoiDung> nguoiDungRepo,
    ICaiDatService caiDat,
    IBaoCaoDoanhSoExporter exporter) : IBaoCaoDoanhSoService
{
    public async Task<BaoCaoDoanhSoDto> LapAsync(DateTime thang, CancellationToken ct = default)
    {
        var dau = new DateTime(thang.Year, thang.Month, 1);
        var cuoi = dau.AddMonths(1);
        var dauThangTruoc = dau.AddMonths(-1);

        var trongThang = await baoGiaRepo.FindAsync(b => b.NgayBaoGia >= dau && b.NgayBaoGia < cuoi, ct).ConfigureAwait(false);
        var chotThangTruoc = await baoGiaRepo.FindAsync(
            b => b.TrangThai == TrangThaiBaoGia.DaChot && b.NgayBaoGia >= dauThangTruoc && b.NgayBaoGia < dau, ct).ConfigureAwait(false);
        var tenKhach = (await khachHangRepo.GetAllAsync(ct).ConfigureAwait(false)).ToDictionary(k => k.MaKH, k => k.HoTen);
        var tenNguoi = (await nguoiDungRepo.GetAllAsync(ct).ConfigureAwait(false)).ToDictionary(n => n.MaND, n => n.HoTen);

        var daChot = trongThang.Where(b => b.TrangThai == TrangThaiBaoGia.DaChot).OrderBy(b => b.NgayBaoGia).ToList();
        int Dem(TrangThaiBaoGia t) => trongThang.Count(b => b.TrangThai == t);

        return new BaoCaoDoanhSoDto
        {
            Thang = dau,
            SoNhap = Dem(TrangThaiBaoGia.Nhap),
            SoDaGui = Dem(TrangThaiBaoGia.DaGui),
            SoDaChot = daChot.Count,
            SoHuy = Dem(TrangThaiBaoGia.Huy),
            DoanhSo = daChot.Sum(b => b.TongTien),
            DoanhSoThangTruoc = chotThangTruoc.Sum(b => b.TongTien),
            TheoNgay = daChot.GroupBy(b => b.NgayBaoGia.Date)
                .Select(g => new DoanhSoTheoNgayDto(g.Key, g.Count(), g.Sum(b => b.TongTien))).ToList(),
            TheoNguoi = trongThang.GroupBy(b => b.MaND)
                .Select(g =>
                {
                    var chot = g.Where(b => b.TrangThai == TrangThaiBaoGia.DaChot).ToList();
                    return new DoanhSoTheoNguoiDto(tenNguoi.GetValueOrDefault(g.Key, g.Key), g.Count(), chot.Count, chot.Sum(b => b.TongTien));
                })
                .OrderByDescending(n => n.DoanhSo).ThenBy(n => n.HoTen).ToList(),
            DonDaChot = daChot.Select(b => new DonDaChotDto(b.NgayBaoGia, b.SoBaoGia.Trim(),
                tenKhach.GetValueOrDefault(b.MaKH, ""), tenNguoi.GetValueOrDefault(b.MaND, b.MaND), b.TongTien)).ToList(),
        };
    }

    public async Task XuatPdfAsync(DateTime thang, string duongDan, CancellationToken ct = default)
        => await exporter.XuatPdfAsync(await LapDeXuatAsync(thang, ct).ConfigureAwait(false),
            await caiDat.LayThongTinInAsync(ct).ConfigureAwait(false), duongDan, ct).ConfigureAwait(false);

    public async Task XuatExcelAsync(DateTime thang, string duongDan, CancellationToken ct = default)
        => await exporter.XuatExcelAsync(await LapDeXuatAsync(thang, ct).ConfigureAwait(false),
            await caiDat.LayThongTinInAsync(ct).ConfigureAwait(false), duongDan, ct).ConfigureAwait(false);

    private async Task<BaoCaoDoanhSoDto> LapDeXuatAsync(DateTime thang, CancellationToken ct)
    {
        var bc = await LapAsync(thang, ct).ConfigureAwait(false);
        return bc.TongSoBaoGia > 0 ? bc : throw new BusinessException($"Tháng {bc.Thang:MM/yyyy} chưa có báo giá nào để lập báo cáo.");
    }
}
