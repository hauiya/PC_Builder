using PCManagement.Domain.Enums;

namespace PCManagement.Domain.Entities.Catalog;

public class CaseMayTinh : LinhKien
{
    public FormFactor FormFactorToiDa { get; set; }
    public int VGAToiDaMM { get; set; }
    public int TanNhietToiDaMM { get; set; }
}
