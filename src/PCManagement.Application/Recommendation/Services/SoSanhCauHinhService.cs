using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Compatibility.Models;
using PCManagement.Application.Recommendation.Abstractions;
using PCManagement.Application.Recommendation.Dtos;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Application.Recommendation.Services;

/// <summary>Ghép hai phương án thành bảng so sánh theo từng nhóm linh kiện.</summary>
public class SoSanhCauHinhService(ICaiDatService caiDat, ISoSanhCauHinhExporter exporter) : ISoSanhCauHinhService
{
    private static readonly (string Ten, Func<CauHinh, IEnumerable<LinhKien?>> Lay)[] CacNhom =
    [
        ("CPU", c => [c.CPU]),
        ("Mainboard", c => [c.Mainboard]),
        ("RAM", c => c.RAMs),
        ("VGA", c => [c.VGA]),
        ("Ổ cứng", c => c.OCungs),
        ("Nguồn", c => [c.PSU]),
        ("Case", c => [c.Case]),
        ("Tản nhiệt", c => [c.TanNhiet]),
        ("Khác", c => c.Khac),
    ];

    public SoSanhCauHinhDto Lap(string tenNhuCau, decimal nganSach, PhuongAn? khuyenNghi, PhuongAn? nangCap)
    {
        if (khuyenNghi is null && nangCap is null) throw new BusinessException("Chưa có phương án nào để so sánh. Hãy bấm Đề xuất 2 phương án trước.");
        return new SoSanhCauHinhDto
        {
            TenNhuCau = tenNhuCau,
            NganSach = nganSach,
            KhuyenNghi = TomTat(khuyenNghi),
            NangCap = TomTat(nangCap),
            Dong = CacNhom
                .Select(n => new DongSoSanhDto(n.Ten, Gop(khuyenNghi, n.Lay), Gop(nangCap, n.Lay)))
                .Where(d => d.KhuyenNghi is not null || d.NangCap is not null)
                .ToList(),
        };
    }

    public async Task XuatPdfAsync(SoSanhCauHinhDto soSanh, string duongDan, CancellationToken ct = default)
        => await exporter.XuatPdfAsync(soSanh, await caiDat.LayThongTinInAsync(ct).ConfigureAwait(false), duongDan, ct).ConfigureAwait(false);

    /// <summary>Gộp linh kiện trùng: hai thanh RAM giống nhau thành "… ×2".</summary>
    private static OSoSanhDto? Gop(PhuongAn? pa, Func<CauHinh, IEnumerable<LinhKien?>> lay)
    {
        if (pa is null) return null;
        var ds = lay(pa.CauHinh).OfType<LinhKien>().ToList();
        if (ds.Count == 0) return null;
        var ten = ds.GroupBy(l => l.MaLK).Select(g => g.Count() > 1 ? $"{g.First().TenLK} ×{g.Count()}" : g.First().TenLK);
        return new OSoSanhDto(string.Join(" + ", ten), ds.Sum(l => l.GiaBan));
    }

    private static TomTatPhuongAnDto? TomTat(PhuongAn? pa) => pa is null ? null : new TomTatPhuongAnDto(
        pa.TongTien,
        pa.CauHinh.RAMs.Sum(r => r.DungLuongGB),
        pa.CauHinh.OCungs.Sum(o => o.DungLuongGB),
        pa.CauHinh.CPU?.DiemHieuNang ?? 0,
        pa.CauHinh.VGA?.DiemHieuNang ?? 0,
        pa.KetQuaKiemTra);
}
