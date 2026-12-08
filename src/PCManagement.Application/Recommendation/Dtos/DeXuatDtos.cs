using PCManagement.Application.Compatibility.Models;

namespace PCManagement.Application.Recommendation.Dtos;

public class YeuCauDeXuat
{
    public decimal NganSach { get; set; }
    public string MaHoSo { get; set; } = "";
    public IReadOnlyList<string> DanhSachMaPhanMem { get; set; } = Array.Empty<string>();
}

/// <summary>Một phương án (1 cột trên màn Tư vấn).</summary>
public class PhuongAn
{
    public CauHinh CauHinh { get; init; } = new();
    public decimal TongTien => CauHinh.TinhTongTien();
    public IReadOnlyList<KetQuaKiemTra> KetQuaKiemTra { get; init; } = Array.Empty<KetQuaKiemTra>();
    public int TongDiem { get; init; }
}

public class KetQuaDeXuat
{
    /// <summary>false: ngân sách thấp hơn cấu hình rẻ nhất đạt yêu cầu tối thiểu.</summary>
    public bool DuNganSach { get; init; }
    public decimal SoTienThieu { get; init; }
    public PhuongAn? ToiThieu { get; init; }
    public PhuongAn? KhuyenNghi { get; init; }
    public PhuongAn? CaoCap { get; init; }
}
