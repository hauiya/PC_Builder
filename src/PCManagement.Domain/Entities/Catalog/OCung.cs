using PCManagement.Domain.Enums;

namespace PCManagement.Domain.Entities.Catalog;

public class OCung : LinhKien
{
    public GiaoTiepOCung GiaoTiep { get; set; }
    public LoaiOCung LoaiOCung { get; set; }
    public int DungLuongGB { get; set; }
}
