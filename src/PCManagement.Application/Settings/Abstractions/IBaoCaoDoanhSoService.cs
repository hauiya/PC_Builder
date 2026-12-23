using PCManagement.Application.Quotation.Dtos;
using PCManagement.Application.Settings.Dtos;

namespace PCManagement.Application.Settings.Abstractions;

/// <summary>Báo cáo doanh số theo tháng (màn Tổng quan).</summary>
public interface IBaoCaoDoanhSoService
{
    /// <param name="thang">Ngày bất kỳ trong tháng cần báo cáo.</param>
    Task<BaoCaoDoanhSoDto> LapAsync(DateTime thang, CancellationToken ct = default);
    /// <summary>Ném BusinessException nếu tháng đó chưa có báo giá nào.</summary>
    Task XuatPdfAsync(DateTime thang, string duongDan, CancellationToken ct = default);
    Task XuatExcelAsync(DateTime thang, string duongDan, CancellationToken ct = default);
}

/// <summary>Ghi báo cáo ra file. Cài đặt ở Infrastructure/Export.</summary>
public interface IBaoCaoDoanhSoExporter
{
    Task XuatPdfAsync(BaoCaoDoanhSoDto baoCao, ThongTinCuaHangDto cuaHang, string duongDan, CancellationToken ct = default);
    Task XuatExcelAsync(BaoCaoDoanhSoDto baoCao, ThongTinCuaHangDto cuaHang, string duongDan, CancellationToken ct = default);
}
