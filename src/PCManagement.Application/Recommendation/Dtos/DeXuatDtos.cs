using PCManagement.Application.Compatibility.Models;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Enums;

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
    public MucCauHinh Muc { get; init; }
    public CauHinh CauHinh { get; init; } = new();
    public decimal TongTien => CauHinh.TinhTongTien();
    public IReadOnlyList<KetQuaKiemTra> KetQuaKiemTra { get; init; } = Array.Empty<KetQuaKiemTra>();
    public MucDoLoi TrangThai => KetQuaKiemTra.Count == 0 ? MucDoLoi.Hop : KetQuaKiemTra.Max(k => k.MucDo);
    public int TongDiem { get; init; }
}

public class KetQuaDeXuat
{
    /// <summary>false: ngân sách thấp hơn cấu hình rẻ nhất đạt yêu cầu tối thiểu (hoặc kho không đủ linh kiện).</summary>
    public bool DuNganSach { get; init; }
    /// <summary>Ngân sách khách nhập.</summary>
    public decimal NganSach { get; init; }
    /// <summary>Khi không đủ ngân sách: số tiền cần thêm để có cấu hình rẻ nhất đạt yêu cầu.</summary>
    public decimal SoTienThieu { get; init; }
    /// <summary>Thông báo cho nhân viên khi không đề xuất được (kho thiếu linh kiện…).</summary>
    public string? ThongBao { get; init; }
    /// <summary>Thông báo khi không có phương án Nâng cấp (kho không có cấu hình mạnh hơn Khuyến nghị).</summary>
    public string? ThongBaoNangCap { get; init; }

    /// <summary>
    /// Khuyến nghị: tổng ≤ ngân sách (được bằng), dùng sát ngân sách nhất có thể.
    /// null khi ngân sách thấp hơn cấu hình rẻ nhất đạt yêu cầu.
    /// </summary>
    public PhuongAn? KhuyenNghi { get; init; }

    /// <summary>
    /// Nâng cấp: linh kiện tốt hơn cho nhu cầu, đắt hơn Khuyến nghị khoảng 20–30% (vượt ngân sách).
    /// Khi không đủ ngân sách: là cấu hình rẻ nhất đạt yêu cầu (khách cần thêm <see cref="SoTienThieu"/>).
    /// </summary>
    public PhuongAn? NangCap { get; init; }

    /// <summary>Số tiền khách cần thêm so với ngân sách để lấy phương án Nâng cấp (0 nếu không vượt).</summary>
    public decimal SoTienCanThemNangCap => NangCap is null ? 0 : Math.Max(0, NangCap.TongTien - NganSach);
}

/// <summary>Một linh kiện có thể thay vào cấu hình, kèm trạng thái tương thích nếu thay.</summary>
public record LuaChonThayThe(LinhKien LinhKien, MucDoLoi MucDo, string? LyDo, decimal ChenhLech);

/// <summary>Yêu cầu đã gộp từ hồ sơ nhu cầu và các phần mềm khách chọn (lấy mức cao nhất).</summary>
public record YeuCauCauHinh
{
    public int RAMToiThieuGB { get; init; }
    public int SSDToiThieuGB { get; init; }
    public int DiemCPUToiThieu { get; init; }
    public int DiemVGAToiThieu { get; init; }
    public int VRAMToiThieuGB { get; init; }
    public bool CanVGARoi { get; init; }
    /// <summary>Mã nhóm → % ngân sách.</summary>
    public IReadOnlyDictionary<string, decimal> TyLe { get; init; } = new Dictionary<string, decimal>();
    /// <summary>Mã nhóm → mức ưu tiên (cao = nâng cấp trước).</summary>
    public IReadOnlyDictionary<string, int> UuTien { get; init; } = new Dictionary<string, int>();

    public bool CanVGA => CanVGARoi || DiemVGAToiThieu > 0 || VRAMToiThieuGB > 0;
}
