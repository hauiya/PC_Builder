namespace PCManagement.Application.Import.Models;

/// <summary>Bước 1: nội dung file đọc thô (chưa biết cột nào là gì).</summary>
public class BangDuLieuTho
{
    public string TenFile { get; init; } = "";
    public IReadOnlyList<string> TieuDeCot { get; init; } = Array.Empty<string>();
    public IReadOnlyList<IReadOnlyList<string?>> Dong { get; init; } = Array.Empty<IReadOnlyList<string?>>();
}

/// <summary>Bước 2: trường của phần mềm → tên cột trong file NPP.</summary>
public class AnhXaCot
{
    public const string MaLK = "MaLK", PartNumber = "PartNumber", TenLK = "TenLK", MaNhom = "MaNhom",
        Hang = "Hang", GiaNhap = "GiaNhap", GiaBan = "GiaBan", SoLuong = "SoLuong", BaoHanh = "BaoHanh";

    public Dictionary<string, string> TruongSangCot { get; set; } = new();
}

public enum LoaiThayDoi { Moi, DoiGia, KhongDoi, Loi }

/// <summary>Bước 3–4: một dòng trong bảng xem trước.</summary>
public class DongXemTruoc
{
    public int SoDong { get; init; }
    public LoaiThayDoi Loai { get; init; }
    public bool DuocChon { get; set; } = true;
    public string? MaLKKhop { get; init; }
    public string TenLK { get; init; } = "";
    public string? PartNumber { get; init; }
    public string? MaNhom { get; init; }
    public string? MaHang { get; init; }
    public decimal? GiaNhapCu { get; init; }
    public decimal? GiaNhapMoi { get; init; }
    public decimal? GiaBanCu { get; init; }
    public decimal? GiaBanMoi { get; init; }
    public int? SoLuong { get; init; }
    public string? LyDoLoi { get; init; }
}

/// <summary>Bước 5: tổng kết sau khi ghi.</summary>
public record KetQuaNhap(string MaLan, int SoDongMoi, int SoDongDoiGia, int SoDongLoi);
