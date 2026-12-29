using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Catalog.Dtos;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Settings.Abstractions;

namespace PCManagement.Application.Catalog.Services;

/// <summary>Lập báo cáo tồn kho: số lượng, giá trị theo giá nhập / giá bán, hàng sắp hết và đã hết.</summary>
public class BaoCaoTonKhoService(ILinhKienRepository repo, ICaiDatService caiDat, IBaoCaoTonKhoExporter exporter) : IBaoCaoTonKhoService
{
    public async Task<BaoCaoTonKhoDto> LapAsync(BoLocLinhKien boLoc, string phamVi, CancellationToken ct = default)
    {
        // Repository đã sắp theo thứ tự nhóm, GroupBy giữ nguyên thứ tự đó
        var dong = (await repo.TimKiemAsync(boLoc, ct).ConfigureAwait(false))
            .Select(l => new DongTonKhoDto(l.MaLK, l.TenLK, l.NhomLinhKien?.TenNhom ?? l.MaNhom, l.Hang?.TenHang ?? l.MaHang,
                l.SoLuongTon, l.GiaNhap, l.GiaBan, l.DaAn))
            .ToList();
        return new BaoCaoTonKhoDto
        {
            PhamVi = phamVi,
            Dong = dong,
            TheoNhom = dong.GroupBy(d => d.Nhom).Select(g => new TonKhoTheoNhomDto(
                g.Key, g.Count(), g.Sum(d => d.SoLuongTon),
                g.Count(d => d.TinhTrang == TinhTrangTon.SapHet), g.Count(d => d.TinhTrang == TinhTrangTon.HetHang),
                g.Sum(d => d.GiaTriNhap), g.Sum(d => d.GiaTriBan))).ToList(),
        };
    }

    public async Task XuatPdfAsync(BoLocLinhKien boLoc, string phamVi, string duongDan, CancellationToken ct = default)
        => await exporter.XuatPdfAsync(await LapDeXuatAsync(boLoc, phamVi, ct).ConfigureAwait(false),
            await caiDat.LayThongTinInAsync(ct).ConfigureAwait(false), duongDan, ct).ConfigureAwait(false);

    public async Task XuatExcelAsync(BoLocLinhKien boLoc, string phamVi, string duongDan, CancellationToken ct = default)
        => await exporter.XuatExcelAsync(await LapDeXuatAsync(boLoc, phamVi, ct).ConfigureAwait(false),
            await caiDat.LayThongTinInAsync(ct).ConfigureAwait(false), duongDan, ct).ConfigureAwait(false);

    private async Task<BaoCaoTonKhoDto> LapDeXuatAsync(BoLocLinhKien boLoc, string phamVi, CancellationToken ct)
    {
        var bc = await LapAsync(boLoc, phamVi, ct).ConfigureAwait(false);
        return bc.Dong.Count > 0 ? bc : throw new BusinessException("Không có linh kiện nào khớp bộ lọc để lập báo cáo.");
    }
}
