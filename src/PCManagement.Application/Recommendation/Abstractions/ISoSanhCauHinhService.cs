using PCManagement.Application.Quotation.Dtos;
using PCManagement.Application.Recommendation.Dtos;

namespace PCManagement.Application.Recommendation.Abstractions;

/// <summary>Bảng so sánh hai phương án ở màn Tư vấn cấu hình.</summary>
public interface ISoSanhCauHinhService
{
    /// <summary>Ném BusinessException nếu không có phương án nào.</summary>
    SoSanhCauHinhDto Lap(string tenNhuCau, decimal nganSach, PhuongAn? khuyenNghi, PhuongAn? nangCap);
    Task XuatPdfAsync(SoSanhCauHinhDto soSanh, string duongDan, CancellationToken ct = default);
}

/// <summary>Ghi bảng so sánh ra file. Cài đặt ở Infrastructure/Export.</summary>
public interface ISoSanhCauHinhExporter
{
    Task XuatPdfAsync(SoSanhCauHinhDto soSanh, ThongTinCuaHangDto cuaHang, string duongDan, CancellationToken ct = default);
}
