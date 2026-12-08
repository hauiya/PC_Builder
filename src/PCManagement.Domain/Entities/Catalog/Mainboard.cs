using PCManagement.Domain.Enums;

namespace PCManagement.Domain.Entities.Catalog;

public class Mainboard : LinhKien
{
    public string MaSocket { get; set; } = "";
    public string Chipset { get; set; } = "";
    public FormFactor FormFactor { get; set; }
    public LoaiRAM LoaiRAM { get; set; }
    public int SoKheRAM { get; set; }
    public int RAMToiDaGB { get; set; }
    public int SoKheM2 { get; set; }
    public int SoCongSATA { get; set; }

    public Socket? Socket { get; set; }
}
