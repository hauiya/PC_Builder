using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Application.Import.Models;

/// <summary>Bước 1: nội dung file đọc thô (chưa biết cột nào là gì).</summary>
public class BangDuLieuTho
{
    public string TenFile { get; init; } = "";
    /// <summary>Số thứ tự (từ 1) của dòng tiêu đề trong file.</summary>
    public int DongTieuDe { get; init; }
    public IReadOnlyList<string> TieuDeCot { get; init; } = Array.Empty<string>();
    public IReadOnlyList<IReadOnlyList<string?>> Dong { get; init; } = Array.Empty<IReadOnlyList<string?>>();
    /// <summary>Số dòng thật trong file của từng phần tử trong <see cref="Dong"/> (để báo lỗi "dòng 15").</summary>
    public IReadOnlyList<int> SoDongGoc { get; init; } = Array.Empty<int>();
}

/// <summary>Bước 2: trường của phần mềm → tên cột trong file NPP, kèm tùy chọn nhập.</summary>
public class AnhXaCot
{
    public const string MaLK = "MaLK", PartNumber = "PartNumber", TenLK = "TenLK", MaNhom = "MaNhom",
        Hang = "Hang", GiaNhap = "GiaNhap", GiaBan = "GiaBan", BaoHanh = "BaoHanh";

    /// <summary>Các trường có thể ánh xạ, theo thứ tự hiển thị trên màn hình.</summary>
    public static readonly IReadOnlyList<(string Khoa, string Nhan, bool BatBuoc)> DanhSachTruong =
    [
        (TenLK, "Tên linh kiện", true),
        (GiaNhap, "Giá nhập (giá NPP)", true),
        (PartNumber, "PartNumber / mã hàng NPP", false),
        (MaLK, "Mã linh kiện của cửa hàng", false),
        (MaNhom, "Nhóm / danh mục", false),
        (Hang, "Hãng / thương hiệu", false),
        (GiaBan, "Giá bán lẻ", false),
        (BaoHanh, "Bảo hành", false),
    ];

    public Dictionary<string, string> TruongSangCot { get; set; } = new();

    /// <summary>Nhóm dùng cho dòng mới khi file không có cột nhóm (ví dụ bảng giá chỉ toàn VGA).</summary>
    public string? MaNhomMacDinh { get; set; }

    /// <summary>% lãi để tự tính giá bán = giá nhập × (1 + lãi), làm tròn lên 10.000đ.</summary>
    public decimal TyLeLai { get; set; } = 12;

    /// <summary>Linh kiện đã có: true thì tính lại giá bán theo tỷ lệ lãi (khi file không có cột giá bán).</summary>
    public bool CapNhatGiaBan { get; set; }

    public string? LayCot(string truong)
        => TruongSangCot.TryGetValue(truong, out var cot) && !string.IsNullOrWhiteSpace(cot) ? cot : null;
}

public enum LoaiThayDoi { Moi, DoiGia, KhongDoi, Loi }

/// <summary>Bước 3–4: một dòng trong bảng xem trước.</summary>
public class DongXemTruoc
{
    public int SoDong { get; init; }
    public LoaiThayDoi Loai { get; init; }
    /// <summary>Người dùng chọn ghi dòng này. Mặc định: dòng đổi giá được chọn, dòng mới thì không.</summary>
    public bool DuocChon { get; set; }

    public string? MaLKKhop { get; init; }
    /// <summary>Khớp với linh kiện có sẵn theo: "PartNumber", "Mã", "Tên".</summary>
    public string? CachKhop { get; init; }

    public string TenLK { get; init; } = "";
    public string? PartNumber { get; init; }
    public string? MaNhom { get; init; }
    public string? TenNhom { get; init; }
    public string? MaHang { get; init; }
    public string? TenHang { get; init; }
    /// <summary>Hãng chưa có trong CSDL, sẽ được thêm khi ghi.</summary>
    public bool HangMoi { get; init; }

    public decimal? GiaNhapCu { get; init; }
    public decimal? GiaNhapMoi { get; init; }
    public decimal? GiaBanCu { get; init; }
    /// <summary>null = giữ nguyên giá bán.</summary>
    public decimal? GiaBanMoi { get; init; }
    public int? BaoHanhThang { get; init; }

    public string? LyDoLoi { get; init; }

    public bool CoTheGhi => Loai is LoaiThayDoi.Moi or LoaiThayDoi.DoiGia;
}

/// <summary>Bước 5: tổng kết sau khi ghi.</summary>
public record KetQuaNhap(string MaLan, int SoDongMoi, int SoDongDoiGia, int SoDongLoi);

/// <summary>Dữ liệu tối thiểu của linh kiện có sẵn để ghép trùng.</summary>
public record LinhKienDeGhep(string MaLK, string? PartNumber, string TenLK, string MaNhom,
    decimal GiaNhap, decimal GiaBan);

public record CapNhatGiaNhap(string MaLK, decimal GiaNhapMoi, decimal? GiaBanMoi);

/// <summary>Mọi thứ cần ghi của một lần nhập – repository ghi trong 1 transaction.</summary>
public class GoiGhiNhap
{
    public string MaNPP { get; init; } = "";
    public string MaND { get; init; } = "";
    public string TenFile { get; init; } = "";
    public int SoDongLoi { get; init; }
    public string? MauAnhXaJson { get; init; }
    public IReadOnlyList<CapNhatGiaNhap> CapNhatGia { get; init; } = [];
    /// <summary>MaLK để trống – repository tự sinh mã theo nhóm.</summary>
    public IReadOnlyList<LinhKien> LinhKienMoi { get; init; } = [];
    public IReadOnlyList<Hang> HangMoi { get; init; } = [];
}
