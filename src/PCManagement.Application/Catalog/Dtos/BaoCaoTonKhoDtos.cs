namespace PCManagement.Application.Catalog.Dtos;

public enum TinhTrangTon { ConHang, SapHet, HetHang }

/// <summary>Một linh kiện trong báo cáo tồn kho.</summary>
public record DongTonKhoDto(string MaLK, string TenLK, string Nhom, string Hang, int SoLuongTon, decimal GiaNhap, decimal GiaBan, bool DaAn)
{
    public decimal GiaTriNhap => SoLuongTon * GiaNhap;
    public decimal GiaTriBan => SoLuongTon * GiaBan;

    public TinhTrangTon TinhTrang => SoLuongTon <= 0 ? TinhTrangTon.HetHang
        : SoLuongTon <= BaoCaoTonKhoDto.NguongSapHet ? TinhTrangTon.SapHet
        : TinhTrangTon.ConHang;

    public string TenTinhTrang => TinhTrang switch
    {
        TinhTrangTon.HetHang => "Hết hàng",
        TinhTrangTon.SapHet => "Sắp hết",
        _ => "Còn hàng",
    } + (DaAn ? " (đã ẩn)" : "");
}

/// <summary>Cộng theo một nhóm linh kiện.</summary>
public record TonKhoTheoNhomDto(string Nhom, int SoMatHang, int TongTon, int SoSapHet, int SoHetHang, decimal GiaTriNhap, decimal GiaTriBan);

/// <summary>Số liệu báo cáo tồn kho tại thời điểm lập.</summary>
public class BaoCaoTonKhoDto
{
    /// <summary>Còn từ 1 tới số này là "Sắp hết".</summary>
    public const int NguongSapHet = 3;

    public DateTime LapLuc { get; init; } = DateTime.Now;
    /// <summary>Bộ lọc đang dùng, ghi ở đầu báo cáo.</summary>
    public string PhamVi { get; init; } = "";
    public IReadOnlyList<DongTonKhoDto> Dong { get; init; } = [];
    public IReadOnlyList<TonKhoTheoNhomDto> TheoNhom { get; init; } = [];

    public int TongTon => Dong.Sum(d => d.SoLuongTon);
    public int SoSapHet => Dong.Count(d => d.TinhTrang == TinhTrangTon.SapHet);
    public int SoHetHang => Dong.Count(d => d.TinhTrang == TinhTrangTon.HetHang);
    public decimal GiaTriNhap => Dong.Sum(d => d.GiaTriNhap);
    public decimal GiaTriBan => Dong.Sum(d => d.GiaTriBan);
}
