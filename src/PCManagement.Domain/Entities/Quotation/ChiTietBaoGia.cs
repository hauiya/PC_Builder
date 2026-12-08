using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Domain.Entities.Quotation;

/// <summary>Dòng báo giá. Tên và đơn giá được "chụp" lại lúc lập để không đổi khi giá linh kiện thay đổi.</summary>
public class ChiTietBaoGia
{
    public string MaBG { get; set; } = "";
    public string MaLK { get; set; } = "";
    public string TenLKLuuLai { get; set; } = "";
    public decimal DonGia { get; set; }
    public int SoLuong { get; set; } = 1;
    public int BaoHanhThang { get; set; }

    public BaoGia? BaoGia { get; set; }
    public LinhKien? LinhKien { get; set; }

    public decimal TinhThanhTien() => DonGia * SoLuong;
}
