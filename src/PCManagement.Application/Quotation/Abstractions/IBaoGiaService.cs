using PCManagement.Application.Compatibility.Models;
using PCManagement.Application.Quotation.Dtos;
using PCManagement.Domain.Entities.Quotation;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Quotation.Abstractions;

/// <summary>Hợp đồng module Báo giá (QUO).</summary>
public interface IBaoGiaService
{
    /// <summary>Tạo báo giá nháp (chưa lưu) từ cấu hình được chọn ở màn Tư vấn / Ghép thủ công.</summary>
    Task<BaoGiaDto> TaoTuCauHinhAsync(CauHinh cauHinh, string? maHoSo, MucCauHinh? muc, CancellationToken ct = default);
    /// <summary>Báo giá trống (VAT, hiệu lực lấy theo Cài đặt).</summary>
    Task<BaoGiaDto> TaoTrongAsync(CancellationToken ct = default);
    /// <summary>Lưu mới (MaBG trống) hoặc cập nhật; trả về MaBG.</summary>
    Task<string> LuuAsync(BaoGiaDto baoGia, CancellationToken ct = default);
    Task<BaoGiaDto?> LayAsync(string maBG, CancellationToken ct = default);
    Task<IReadOnlyList<BaoGiaDto>> TimKiemAsync(string? khach, string? soDienThoai, DateTime? ngay, CancellationToken ct = default);
    Task DoiTrangThaiAsync(string maBG, TrangThaiBaoGia moi, CancellationToken ct = default);
    /// <summary>Bản sao CHƯA LƯU của báo giá cũ, đơn giá cập nhật theo giá bán hiện tại.</summary>
    Task<BaoGiaDto> NhanBanAsync(string maBG, CancellationToken ct = default);
    Task<KhachHangDto?> TimKhachHangAsync(string soDienThoai, CancellationToken ct = default);
    /// <summary>Dòng báo giá cho 1 linh kiện (giá bán hiện tại) để thêm tay vào báo giá.</summary>
    Task<DongBaoGiaDto> TaoDongAsync(string maLK, int soLuong = 1, CancellationToken ct = default);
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

/// <summary>Truy cập dữ liệu báo giá. Cài đặt ở Infrastructure/Repositories/Quotation.</summary>
public interface IBaoGiaRepository
{
    /// <summary>Kèm chi tiết (và ảnh linh kiện), khách hàng, người lập.</summary>
    Task<BaoGia?> LayAsync(string maBG, CancellationToken ct = default);
    Task<IReadOnlyList<BaoGia>> TimKiemAsync(string? khach, string? soDienThoai, DateTime? ngay, int toiDa, CancellationToken ct = default);
    Task<KhachHang?> TimKhachHangAsync(string soDienThoai, CancellationToken ct = default);
    /// <summary>
    /// Lưu báo giá trong 1 transaction: sinh MaBG / SoBaoGia nếu mới, thêm hoặc cập nhật khách hàng (theo SĐT),
    /// thay toàn bộ chi tiết. Trả về MaBG.
    /// </summary>
    Task<string> LuuAsync(BaoGia baoGia, KhachHang khachHang, CancellationToken ct = default);
    Task DoiTrangThaiAsync(string maBG, TrangThaiBaoGia moi, CancellationToken ct = default);
}
