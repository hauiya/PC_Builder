using PCManagement.Application.Compatibility.Models;
using PCManagement.Application.Quotation.Dtos;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Quotation.Abstractions;

/// <summary>Hợp đồng module Báo giá (QUO).</summary>
public interface IBaoGiaService
{
    /// <summary>Tạo báo giá nháp (chưa lưu) từ cấu hình được chọn ở màn Tư vấn.</summary>
    Task<BaoGiaDto> TaoTuCauHinhAsync(CauHinh cauHinh, string? maHoSo, MucCauHinh? muc, CancellationToken ct = default);
    Task<string> LuuAsync(BaoGiaDto baoGia, CancellationToken ct = default);
    Task<BaoGiaDto?> LayAsync(string maBG, CancellationToken ct = default);
    Task<IReadOnlyList<BaoGiaDto>> TimKiemAsync(string? khach, string? soDienThoai, DateTime? ngay, CancellationToken ct = default);
    Task DoiTrangThaiAsync(string maBG, TrangThaiBaoGia moi, CancellationToken ct = default);
    Task<BaoGiaDto> NhanBanAsync(string maBG, CancellationToken ct = default);
    Task XuatPdfAsync(string maBG, string duongDan, CancellationToken ct = default);
    Task XuatExcelAsync(string maBG, string duongDan, CancellationToken ct = default);
}

/// <summary>Cài đặt ở Infrastructure/Export (QuestPDF).</summary>
public interface IPdfExporter
{
    Task XuatBaoGiaAsync(BaoGiaDto baoGia, ThongTinCuaHangDto cuaHang, string duongDan, CancellationToken ct = default);
}

/// <summary>Cài đặt ở Infrastructure/Export (ClosedXML).</summary>
public interface IExcelExporter
{
    Task XuatBaoGiaAsync(BaoGiaDto baoGia, ThongTinCuaHangDto cuaHang, string duongDan, CancellationToken ct = default);
}
