using PCManagement.Application.Compatibility.Models;

namespace PCManagement.Application.Recommendation.Dtos;

/// <summary>Linh kiện của một phương án trong một nhóm.</summary>
public record OSoSanhDto(string TenLK, decimal ThanhTien);

/// <summary>Một nhóm linh kiện, đặt hai phương án cạnh nhau. null = phương án không có linh kiện nhóm này.</summary>
public record DongSoSanhDto(string Nhom, OSoSanhDto? KhuyenNghi, OSoSanhDto? NangCap)
{
    public bool Khac => KhuyenNghi?.TenLK != NangCap?.TenLK;
    public decimal ChenhLech => (NangCap?.ThanhTien ?? 0) - (KhuyenNghi?.ThanhTien ?? 0);
}

/// <summary>Số liệu chung của một phương án.</summary>
public record TomTatPhuongAnDto(
    decimal TongTien, int RamGB, int LuuTruGB, int DiemCPU, int DiemVGA, IReadOnlyList<KetQuaKiemTra> KetQuaKiemTra);

/// <summary>Bảng so sánh hai phương án Khuyến nghị / Nâng cấp để đưa cho khách.</summary>
public class SoSanhCauHinhDto
{
    public DateTime LapLuc { get; init; } = DateTime.Now;
    public string TenNhuCau { get; init; } = "";
    public decimal NganSach { get; init; }
    /// <summary>null khi ngân sách không đủ cho cấu hình nào.</summary>
    public TomTatPhuongAnDto? KhuyenNghi { get; init; }
    /// <summary>null khi kho không có cấu hình mạnh hơn.</summary>
    public TomTatPhuongAnDto? NangCap { get; init; }
    public IReadOnlyList<DongSoSanhDto> Dong { get; init; } = [];

    public bool DuHaiPhuongAn => KhuyenNghi is not null && NangCap is not null;
    public int SoNhomKhac => DuHaiPhuongAn ? Dong.Count(d => d.Khac) : 0;
    /// <summary>Nâng cấp trừ Khuyến nghị; null khi thiếu một phương án.</summary>
    public decimal? ChenhLech => DuHaiPhuongAn ? NangCap!.TongTien - KhuyenNghi!.TongTien : null;
}
