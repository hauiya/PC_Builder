using PCManagement.Application.Catalog.Dtos;
using PCManagement.Application.Quotation.Dtos;

namespace PCManagement.Application.Catalog.Abstractions;

/// <summary>Báo cáo tồn kho theo bộ lọc đang chọn ở màn Danh mục.</summary>
public interface IBaoCaoTonKhoService
{
    /// <param name="phamVi">Mô tả bộ lọc, in ở đầu báo cáo.</param>
    Task<BaoCaoTonKhoDto> LapAsync(BoLocLinhKien boLoc, string phamVi, CancellationToken ct = default);
    /// <summary>Ném BusinessException nếu bộ lọc không có linh kiện nào.</summary>
    Task XuatPdfAsync(BoLocLinhKien boLoc, string phamVi, string duongDan, CancellationToken ct = default);
    Task XuatExcelAsync(BoLocLinhKien boLoc, string phamVi, string duongDan, CancellationToken ct = default);
}

/// <summary>Ghi báo cáo ra file. Cài đặt ở Infrastructure/Export.</summary>
public interface IBaoCaoTonKhoExporter
{
    Task XuatPdfAsync(BaoCaoTonKhoDto baoCao, ThongTinCuaHangDto cuaHang, string duongDan, CancellationToken ct = default);
    Task XuatExcelAsync(BaoCaoTonKhoDto baoCao, ThongTinCuaHangDto cuaHang, string duongDan, CancellationToken ct = default);
}
