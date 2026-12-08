namespace PCManagement.Domain.Entities.Catalog;

public class Hang
{
    public string MaHang { get; set; } = "";
    public string TenHang { get; set; } = "";

    public ICollection<LinhKien> LinhKiens { get; set; } = new List<LinhKien>();
}
