using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Infrastructure.Persistence.Seed;

/// <summary>Chipset nào chạy được đời CPU nào. Là thông số của nhà sản xuất nên CSDL nào cũng cần, không phải dữ liệu của cửa hàng.</summary>
internal static class BangChipset
{
    /// <summary>Bảng chipset mainboard ↔ đời CPU (quy tắc R2). CanCapNhatBIOS = true → cảnh báo vàng.</summary>
    public static IReadOnlyList<ChipsetDoiCPU> Tao()
    {
        var ds = new List<ChipsetDoiCPU>();
        void Them(string chipset, string doi, bool bios = false) =>
            ds.Add(new ChipsetDoiCPU { Chipset = chipset, DoiCPU = doi, CanCapNhatBIOS = bios });

        // Intel LGA1700: dòng 600 cần BIOS mới cho Core 13th/14th
        foreach (var c in new[] { "H610", "B660", "H670", "Z690" })
        {
            Them(c, "Core 12th");
            Them(c, "Core 13th", true);
            Them(c, "Core 14th", true);
        }
        foreach (var c in new[] { "B760", "H770", "Z790" })
        {
            Them(c, "Core 12th");
            Them(c, "Core 13th");
            Them(c, "Core 14th");
        }
        // Intel LGA1851
        foreach (var c in new[] { "H810", "B860", "Z890" }) Them(c, "Core Ultra 200S");

        // AMD AM4
        Them("A520", "Ryzen 3000"); Them("A520", "Ryzen 5000");
        Them("B450", "Ryzen 3000"); Them("B450", "Ryzen 5000", true);
        Them("B550", "Ryzen 3000"); Them("B550", "Ryzen 5000");
        Them("X570", "Ryzen 3000"); Them("X570", "Ryzen 5000");

        // AMD AM5: dòng 600 cần BIOS mới cho Ryzen 9000
        foreach (var c in new[] { "A620", "B650", "B650E", "X670", "X670E" })
        {
            Them(c, "Ryzen 7000");
            Them(c, "Ryzen 8000");
            Them(c, "Ryzen 9000", true);
        }
        foreach (var c in new[] { "B840", "B850", "X870", "X870E" })
        {
            Them(c, "Ryzen 7000");
            Them(c, "Ryzen 8000");
            Them(c, "Ryzen 9000");
        }
        return ds;
    }
}
