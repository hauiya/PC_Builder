namespace PCManagement.Domain.Entities.Catalog;

/// <summary>Chipset mainboard hỗ trợ đời CPU nào (quy tắc R2).</summary>
public class ChipsetDoiCPU
{
    public string Chipset { get; set; } = "";
    public string DoiCPU { get; set; } = "";
    /// <summary>true: hỗ trợ nhưng cần cập nhật BIOS → cảnh báo vàng.</summary>
    public bool CanCapNhatBIOS { get; set; }
}
