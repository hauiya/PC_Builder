using PCManagement.Application.Import.Models;

namespace PCManagement.Application.Import.Abstractions;

/// <summary>Hợp đồng module Nhập dữ liệu (IMP) – tương ứng wizard 5 bước.</summary>
public interface IImportService
{
    /// <summary>Bước 1.</summary>
    Task<BangDuLieuTho> DocFileAsync(string duongDan, CancellationToken ct = default);
    /// <summary>Bước 2: gợi ý từ mẫu đã lưu của NPP hoặc đoán theo tên cột.</summary>
    Task<AnhXaCot> GoiYAnhXaAsync(BangDuLieuTho bang, string maNPP, CancellationToken ct = default);
    /// <summary>Bước 3–4: ghép trùng và phân loại Mới / Đổi giá / Không đổi / Lỗi. KHÔNG ghi CSDL.</summary>
    Task<IReadOnlyList<DongXemTruoc>> XemTruocAsync(BangDuLieuTho bang, AnhXaCot anhXa, string maNPP,
        IProgress<int>? tienDo = null, CancellationToken ct = default);
    /// <summary>Bước 5: ghi các dòng đã chọn trong 1 transaction + LichSuGia + LanNhapFile.</summary>
    Task<KetQuaNhap> GhiVaoCsdlAsync(IReadOnlyList<DongXemTruoc> dongDaChon, AnhXaCot anhXa, string maNPP,
        string tenFile, CancellationToken ct = default);
}

/// <summary>Đọc 1 loại file thành bảng thô. Cài đặt ở Infrastructure/Import (xlsx, xls, csv).</summary>
public interface IFileReader
{
    /// <param name="duoiFile">".xlsx", ".xls", ".csv"</param>
    bool HoTro(string duoiFile);
    Task<BangDuLieuTho> DocAsync(string duongDan, CancellationToken ct = default);
}
