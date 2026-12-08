using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Compatibility.Models;

/// <summary>
/// Một bộ PC trong bộ nhớ (không lưu bảng riêng). Dùng chung cho Tương thích, Đề xuất và Báo giá.
/// </summary>
public class CauHinh
{
    public MucCauHinh Muc { get; set; } = MucCauHinh.ThuCong;
    public decimal NganSach { get; set; }

    public CPU? CPU { get; set; }
    public Mainboard? Mainboard { get; set; }
    public List<RAM> RAMs { get; set; } = new();
    public VGA? VGA { get; set; }
    public List<OCung> OCungs { get; set; } = new();
    public PSU? PSU { get; set; }
    public CaseMayTinh? Case { get; set; }
    public TanNhiet? TanNhiet { get; set; }
    /// <summary>Màn hình, phụ kiện… (không kiểm tra tương thích).</summary>
    public List<LinhKien> Khac { get; set; } = new();

    /// <summary>Tất cả linh kiện (mỗi phần tử = 1 đơn vị).</summary>
    public IEnumerable<LinhKien> TatCaLinhKien()
    {
        if (CPU is not null) yield return CPU;
        if (Mainboard is not null) yield return Mainboard;
        foreach (var r in RAMs) yield return r;
        if (VGA is not null) yield return VGA;
        foreach (var o in OCungs) yield return o;
        if (PSU is not null) yield return PSU;
        if (Case is not null) yield return Case;
        if (TanNhiet is not null) yield return TanNhiet;
        foreach (var k in Khac) yield return k;
    }

    public decimal TinhTongTien() => TatCaLinhKien().Sum(l => l.GiaBan);

    public CauHinh SaoChep() => new()
    {
        Muc = Muc, NganSach = NganSach, CPU = CPU, Mainboard = Mainboard, RAMs = new(RAMs), VGA = VGA,
        OCungs = new(OCungs), PSU = PSU, Case = Case, TanNhiet = TanNhiet, Khac = new(Khac)
    };
}
