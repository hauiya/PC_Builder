using PCManagement.Application.Import.Models;
using PCManagement.Domain.Entities.Import;

namespace PCManagement.Application.Import.Abstractions;

/// <summary>Hợp đồng module Nhập dữ liệu (IMP) – tương ứng wizard 5 bước. Không ghi CSDL trước bước 5.</summary>
public interface IImportService
{
    Task<IReadOnlyList<NhaPhanPhoi>> LayNhaPhanPhoiAsync(CancellationToken ct = default);
    Task<NhaPhanPhoi> ThemNhaPhanPhoiAsync(string tenNPP, CancellationToken ct = default);

    /// <summary>Bước 1: đọc .xlsx / .xls / .csv, tự tìm dòng tiêu đề.</summary>
    Task<BangDuLieuTho> DocFileAsync(string duongDan, CancellationToken ct = default);

    /// <summary>Bước 2: lấy mẫu ánh xạ đã lưu của NPP (nếu khớp file) hoặc đoán theo tên cột.</summary>
    Task<AnhXaCot> GoiYAnhXaAsync(BangDuLieuTho bang, string maNPP, CancellationToken ct = default);

    /// <summary>Bước 3–4: ghép trùng và phân loại Mới / Đổi giá / Không đổi / Lỗi. KHÔNG ghi CSDL.</summary>
    Task<IReadOnlyList<DongXemTruoc>> XemTruocAsync(BangDuLieuTho bang, AnhXaCot anhXa,
        IProgress<int>? tienDo = null, CancellationToken ct = default);

    /// <summary>
    /// Bước 5: ghi các dòng có DuocChon = true trong 1 transaction, kèm LichSuGia, LanNhapFile
    /// và lưu mẫu ánh xạ cho NPP.
    /// </summary>
    Task<KetQuaNhap> GhiVaoCsdlAsync(IReadOnlyList<DongXemTruoc> dongXemTruoc, AnhXaCot anhXa, string maNPP,
        string tenFile, CancellationToken ct = default);
}

/// <summary>Đọc 1 loại file thành bảng thô. Cài đặt ở Infrastructure/Import (xlsx, xls, csv).</summary>
public interface IFileReader
{
    /// <param name="duoiFile">".xlsx", ".xls", ".csv" (chữ thường)</param>
    bool HoTro(string duoiFile);
    Task<BangDuLieuTho> DocAsync(string duongDan, CancellationToken ct = default);
}

/// <summary>Truy cập dữ liệu của module Nhập. Cài đặt ở Infrastructure/Repositories/Import.</summary>
public interface IImportRepository
{
    Task<IReadOnlyList<NhaPhanPhoi>> LayNhaPhanPhoiAsync(CancellationToken ct = default);
    Task<NhaPhanPhoi> ThemNhaPhanPhoiAsync(string tenNPP, CancellationToken ct = default);
    Task<string?> LayMauAnhXaAsync(string maNPP, CancellationToken ct = default);

    /// <summary>Tất cả linh kiện (kể cả đã ẩn) để ghép trùng.</summary>
    Task<IReadOnlyList<LinhKienDeGhep>> LayLinhKienDeGhepAsync(CancellationToken ct = default);

    Task<KetQuaNhap> GhiAsync(GoiGhiNhap goi, CancellationToken ct = default);
}
