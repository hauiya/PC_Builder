using PCManagement.Domain.Enums;

namespace PCManagement.Domain.Entities.Catalog;

public class RAM : LinhKien
{
    public LoaiRAM LoaiRAM { get; set; }
    /// <summary>Tổng dung lượng của cả kit (kit 2x8GB = 16).</summary>
    public int DungLuongGB { get; set; }
    public int SoThanh { get; set; } = 1;
    public int BusMHz { get; set; }
}
