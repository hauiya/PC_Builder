namespace PCManagement.Domain.Entities.Catalog;

public class NhomLinhKien
{
    public string MaNhom { get; set; } = "";
    public string TenNhom { get; set; } = "";
    public bool CoKiemTraTuongThich { get; set; } = true;
    public int ThuTu { get; set; }

    public ICollection<LinhKien> LinhKiens { get; set; } = new List<LinhKien>();
}
