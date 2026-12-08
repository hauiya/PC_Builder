using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Enums;

namespace PCManagement.Infrastructure.Persistence.Seed;

/// <summary>
/// ★ DB Lead. Dữ liệu linh kiện mẫu để phát triển và demo (giá tham khảo, không phải báo giá thật).
/// Mỗi nhóm có ≥ 10 linh kiện với đủ thông số cho kiểm tra tương thích và đề xuất.
/// Mã hãng = tên hãng viết hoa bỏ ký tự đặc biệt (xem DataSeeder.TaoMa): "G.Skill" → "GSKILL".
/// </summary>
internal static class DuLieuMauLinhKien
{
    private static readonly string[] TatCaSocket = ["LGA1700", "LGA1851", "AM4", "AM5"];

    public static IReadOnlyList<LinhKien> TaoDanhSach()
    {
        var ds = new List<LinhKien>();

        // ===== CPU: tên, hãng, socket, đời, nhân, luồng, TDP, iGPU, kèm tản, RAM hỗ trợ, điểm, giá bán, tồn
        var cpu = 0;
        void Cpu(string ten, string hang, string socket, string doi, int nhan, int luong, int tdp, bool igpu, bool kemTan,
                 string ram, int diem, decimal gia, int ton) =>
            ds.Add(Chung(new CPU
            {
                MaSocket = socket, DoiCPU = doi, SoNhan = nhan, SoLuongXuLy = luong, TDP = tdp, CoIGPU = igpu,
                KemTanNhiet = kemTan, LoaiRAMHoTro = ram, DiemHieuNang = diem,
            }, $"CPU{++cpu:000}", MaNhomLinhKien.CPU, ten, hang, gia, ton, 36));

        Cpu("Intel Core i3-12100F", "INTEL", "LGA1700", "Core 12th", 4, 8, 58, false, true, "DDR4,DDR5", 1400, 2_190_000, 12);
        Cpu("Intel Core i5-12400F", "INTEL", "LGA1700", "Core 12th", 6, 12, 65, false, true, "DDR4,DDR5", 1950, 2_890_000, 20);
        Cpu("Intel Core i5-13400F", "INTEL", "LGA1700", "Core 13th", 10, 16, 65, false, true, "DDR4,DDR5", 2550, 4_190_000, 15);
        Cpu("Intel Core i5-14600K", "INTEL", "LGA1700", "Core 14th", 14, 20, 125, true, false, "DDR4,DDR5", 3900, 7_990_000, 8);
        Cpu("Intel Core i7-14700K", "INTEL", "LGA1700", "Core 14th", 20, 28, 125, true, false, "DDR4,DDR5", 5300, 10_490_000, 6);
        Cpu("Intel Core Ultra 5 245K", "INTEL", "LGA1851", "Core Ultra 200S", 14, 14, 125, true, false, "DDR5", 4300, 7_690_000, 5);
        Cpu("AMD Ryzen 5 5600", "AMD", "AM4", "Ryzen 5000", 6, 12, 65, false, true, "DDR4", 2200, 2_790_000, 18);
        Cpu("AMD Ryzen 5 8600G", "AMD", "AM5", "Ryzen 8000", 6, 12, 65, true, true, "DDR5", 2600, 5_290_000, 9);
        Cpu("AMD Ryzen 5 7500F", "AMD", "AM5", "Ryzen 7000", 6, 12, 65, false, true, "DDR5", 2900, 3_990_000, 14);
        Cpu("AMD Ryzen 7 7800X3D", "AMD", "AM5", "Ryzen 7000", 8, 16, 120, true, false, "DDR5", 4200, 9_990_000, 4);
        Cpu("AMD Ryzen 7 9700X", "AMD", "AM5", "Ryzen 9000", 8, 16, 65, true, false, "DDR5", 4400, 8_490_000, 7);
        Cpu("AMD Ryzen 9 9950X", "AMD", "AM5", "Ryzen 9000", 16, 32, 170, true, false, "DDR5", 6800, 16_990_000, 0);

        // ===== Mainboard: tên, hãng, socket, chipset, form factor, RAM, khe RAM, RAM tối đa, khe M.2, cổng SATA, giá, tồn
        var mb = 0;
        void Main(string ten, string hang, string socket, string chipset, FormFactor ff, LoaiRAM ram, int kheRam,
                  int ramMax, int m2, int sata, decimal gia, int ton) =>
            ds.Add(Chung(new Mainboard
            {
                MaSocket = socket, Chipset = chipset, FormFactor = ff, LoaiRAM = ram, SoKheRAM = kheRam,
                RAMToiDaGB = ramMax, SoKheM2 = m2, SoCongSATA = sata,
            }, $"MB{++mb:000}", MaNhomLinhKien.Mainboard, ten, hang, gia, ton, 36));

        Main("ASUS PRIME H610M-E D4", "ASUS", "LGA1700", "H610", FormFactor.mATX, LoaiRAM.DDR4, 2, 64, 1, 4, 1_890_000, 15);
        Main("MSI PRO B760M-A DDR4", "MSI", "LGA1700", "B760", FormFactor.mATX, LoaiRAM.DDR4, 4, 128, 2, 4, 2_990_000, 12);
        Main("Gigabyte B760M AORUS ELITE AX", "GIGABYTE", "LGA1700", "B760", FormFactor.mATX, LoaiRAM.DDR5, 4, 192, 2, 4, 4_290_000, 8);
        Main("ASUS ROG STRIX Z790-F GAMING WIFI", "ASUS", "LGA1700", "Z790", FormFactor.ATX, LoaiRAM.DDR5, 4, 192, 5, 4, 9_490_000, 3);
        Main("MSI PRO B860M-A WIFI", "MSI", "LGA1851", "B860", FormFactor.mATX, LoaiRAM.DDR5, 4, 256, 3, 4, 4_590_000, 5);
        Main("ASRock B550M Pro4", "ASROCK", "AM4", "B550", FormFactor.mATX, LoaiRAM.DDR4, 4, 128, 2, 6, 2_490_000, 10);
        Main("Gigabyte A620M GAMING X", "GIGABYTE", "AM5", "A620", FormFactor.mATX, LoaiRAM.DDR5, 2, 96, 1, 4, 2_390_000, 11);
        Main("MSI MAG B650 TOMAHAWK WIFI", "MSI", "AM5", "B650", FormFactor.ATX, LoaiRAM.DDR5, 4, 192, 3, 6, 5_490_000, 7);
        Main("ASUS TUF GAMING B850-PLUS WIFI", "ASUS", "AM5", "B850", FormFactor.ATX, LoaiRAM.DDR5, 4, 192, 3, 4, 6_190_000, 6);
        Main("ASUS ROG STRIX B850-I GAMING WIFI", "ASUS", "AM5", "B850", FormFactor.ITX, LoaiRAM.DDR5, 2, 96, 2, 2, 7_490_000, 2);
        Main("Gigabyte X870E AORUS ELITE WIFI7", "GIGABYTE", "AM5", "X870E", FormFactor.ATX, LoaiRAM.DDR5, 4, 256, 4, 4, 9_990_000, 3);

        // ===== RAM: tên, hãng, loại, tổng GB, số thanh, bus, giá, tồn
        var ram = 0;
        void Ram(string ten, string hang, LoaiRAM loai, int gb, int thanh, int bus, decimal gia, int ton) =>
            ds.Add(Chung(new RAM { LoaiRAM = loai, DungLuongGB = gb, SoThanh = thanh, BusMHz = bus },
                $"RAM{++ram:000}", MaNhomLinhKien.RAM, ten, hang, gia, ton, 36));

        Ram("Kingston Fury Beast 8GB DDR4 3200", "KINGSTON", LoaiRAM.DDR4, 8, 1, 3200, 590_000, 30);
        Ram("Kingston Fury Beast 16GB (2x8) DDR4 3200", "KINGSTON", LoaiRAM.DDR4, 16, 2, 3200, 1_190_000, 25);
        Ram("G.Skill Ripjaws V 16GB DDR4 3600", "GSKILL", LoaiRAM.DDR4, 16, 1, 3600, 990_000, 20);
        Ram("Corsair Vengeance LPX 32GB (2x16) DDR4 3200", "CORSAIR", LoaiRAM.DDR4, 32, 2, 3200, 2_290_000, 10);
        Ram("Kingston Fury Beast 16GB DDR5 5600", "KINGSTON", LoaiRAM.DDR5, 16, 1, 5600, 1_390_000, 22);
        Ram("Kingston Fury Beast 32GB (2x16) DDR5 6000", "KINGSTON", LoaiRAM.DDR5, 32, 2, 6000, 2_790_000, 16);
        Ram("G.Skill Flare X5 32GB (2x16) DDR5 6000", "GSKILL", LoaiRAM.DDR5, 32, 2, 6000, 2_990_000, 9);
        Ram("Corsair Vengeance RGB 32GB (2x16) DDR5 6000", "CORSAIR", LoaiRAM.DDR5, 32, 2, 6000, 3_190_000, 8);
        Ram("G.Skill Trident Z5 RGB 64GB (2x32) DDR5 6000", "GSKILL", LoaiRAM.DDR5, 64, 2, 6000, 5_990_000, 4);
        Ram("Corsair Vengeance 96GB (2x48) DDR5 5600", "CORSAIR", LoaiRAM.DDR5, 96, 2, 5600, 7_990_000, 0);

        // ===== VGA: tên, hãng, VRAM, dài mm, TDP, số đầu nguồn phụ, điểm, giá, tồn
        var vga = 0;
        void Vga(string ten, string hang, int vram, int dai, int tdp, int dau, int diem, decimal gia, int ton) =>
            ds.Add(Chung(new VGA { VRAMGB = vram, ChieuDaiMM = dai, TDP = tdp, SoDauNguonPhu = dau, DiemHieuNang = diem },
                $"VGA{++vga:000}", MaNhomLinhKien.VGA, ten, hang, gia, ton, 36));

        Vga("ASUS Dual GeForce GTX 1650 4GB", "ASUS", 4, 200, 75, 0, 900, 3_490_000, 6);
        Vga("MSI GeForce RTX 3050 VENTUS 2X 6G", "MSI", 6, 189, 70, 0, 1500, 4_590_000, 10);
        Vga("Gigabyte Radeon RX 7600 GAMING OC 8G", "GIGABYTE", 8, 282, 165, 1, 3400, 7_490_000, 5);
        Vga("Gigabyte GeForce RTX 4060 WINDFORCE OC 8G", "GIGABYTE", 8, 199, 115, 1, 3200, 7_990_000, 14);
        Vga("ASUS Dual GeForce RTX 4060 Ti 8G", "ASUS", 8, 227, 160, 1, 4000, 10_490_000, 8);
        Vga("MSI GeForce RTX 5060 Ti 16G VENTUS 2X", "MSI", 16, 230, 180, 1, 4600, 12_990_000, 9);
        Vga("ASUS TUF GeForce RTX 5070 12G", "ASUS", 12, 329, 250, 1, 6000, 17_490_000, 5);
        Vga("MSI GeForce RTX 4070 SUPER GAMING X SLIM", "MSI", 12, 307, 220, 1, 6300, 17_990_000, 3);
        Vga("Gigabyte Radeon RX 9070 XT GAMING OC 16G", "GIGABYTE", 16, 288, 304, 2, 7200, 19_990_000, 4);
        Vga("ASUS ROG Astral GeForce RTX 5080 16G", "ASUS", 16, 358, 360, 1, 8800, 39_990_000, 2);
        Vga("MSI GeForce RTX 5090 SUPRIM 32G", "MSI", 32, 359, 575, 1, 11000, 79_990_000, 1);

        // ===== Ổ cứng: tên, hãng, giao tiếp, loại, GB, giá, tồn, bảo hành
        var oc = 0;
        void Ocung(string ten, string hang, GiaoTiepOCung gt, LoaiOCung loai, int gb, decimal gia, int ton, int bh) =>
            ds.Add(Chung(new OCung { GiaoTiep = gt, LoaiOCung = loai, DungLuongGB = gb },
                $"SSD{++oc:000}", MaNhomLinhKien.OCung, ten, hang, gia, ton, bh));

        Ocung("Kingston A400 480GB SATA", "KINGSTON", GiaoTiepOCung.SATA, LoaiOCung.SSD, 480, 790_000, 20, 36);
        Ocung("Kingston NV3 500GB M.2 NVMe", "KINGSTON", GiaoTiepOCung.M2, LoaiOCung.SSD, 500, 990_000, 25, 36);
        Ocung("Samsung PM9A1 512GB M.2 NVMe", "SAMSUNG", GiaoTiepOCung.M2, LoaiOCung.SSD, 512, 1_190_000, 15, 36);
        Ocung("Kingston NV3 1TB M.2 NVMe", "KINGSTON", GiaoTiepOCung.M2, LoaiOCung.SSD, 1000, 1_690_000, 22, 36);
        Ocung("WD Blue SN580 1TB M.2 NVMe", "WESTERNDIGITAL", GiaoTiepOCung.M2, LoaiOCung.SSD, 1000, 1_790_000, 12, 60);
        Ocung("Samsung 990 EVO Plus 1TB M.2 NVMe", "SAMSUNG", GiaoTiepOCung.M2, LoaiOCung.SSD, 1000, 2_390_000, 10, 60);
        Ocung("Samsung 870 EVO 1TB SATA", "SAMSUNG", GiaoTiepOCung.SATA, LoaiOCung.SSD, 1000, 2_290_000, 6, 60);
        Ocung("WD Black SN850X 2TB M.2 NVMe", "WESTERNDIGITAL", GiaoTiepOCung.M2, LoaiOCung.SSD, 2000, 4_590_000, 5, 60);
        Ocung("Samsung 990 PRO 2TB M.2 NVMe", "SAMSUNG", GiaoTiepOCung.M2, LoaiOCung.SSD, 2000, 4_990_000, 4, 60);
        Ocung("WD Blue 1TB HDD 7200rpm", "WESTERNDIGITAL", GiaoTiepOCung.SATA, LoaiOCung.HDD, 1000, 1_090_000, 9, 24);
        Ocung("Seagate BarraCuda 2TB HDD", "SEAGATE", GiaoTiepOCung.SATA, LoaiOCung.HDD, 2000, 1_590_000, 7, 24);

        // ===== PSU: tên, hãng, công suất, số đầu PCIe, chuẩn, giá, tồn, bảo hành
        var psu = 0;
        void Psu(string ten, string hang, int w, int pcie, string? chuan, decimal gia, int ton, int bh) =>
            ds.Add(Chung(new PSU { CongSuatW = w, SoDauPCIe = pcie, ChuanHieuSuat = chuan },
                $"PSU{++psu:000}", MaNhomLinhKien.PSU, ten, hang, gia, ton, bh));

        Psu("Xigmatek Z-Power 500W", "XIGMATEK", 500, 1, null, 590_000, 18, 24);
        Psu("Cooler Master MWE 550 Bronze V2", "COOLERMASTER", 550, 2, "80+ Bronze", 1_190_000, 14, 60);
        Psu("DeepCool PK650D 650W", "DEEPCOOL", 650, 2, "80+ Bronze", 1_390_000, 12, 60);
        Psu("Corsair CX650 650W", "CORSAIR", 650, 2, "80+ Bronze", 1_590_000, 10, 60);
        Psu("MSI MAG A750GL PCIE5", "MSI", 750, 3, "80+ Gold", 2_290_000, 9, 84);
        Psu("Corsair RM750e", "CORSAIR", 750, 3, "80+ Gold", 2_790_000, 8, 84);
        Psu("Cooler Master MWE Gold 850 V2", "COOLERMASTER", 850, 4, "80+ Gold", 2_890_000, 6, 60);
        Psu("Seasonic Focus GX-850", "SEASONIC", 850, 4, "80+ Gold", 3_590_000, 5, 120);
        Psu("Corsair RM1000x", "CORSAIR", 1000, 6, "80+ Gold", 4_790_000, 3, 120);
        Psu("Seasonic Prime TX-1300", "SEASONIC", 1300, 8, "80+ Titanium", 9_990_000, 1, 144);

        // ===== Case: tên, hãng, form factor tối đa, VGA tối đa mm, tản tối đa mm, giá, tồn
        var cs = 0;
        void Case(string ten, string hang, FormFactor ff, int vgaMax, int tanMax, decimal gia, int ton) =>
            ds.Add(Chung(new CaseMayTinh { FormFactorToiDa = ff, VGAToiDaMM = vgaMax, TanNhietToiDaMM = tanMax },
                $"CASE{++cs:000}", MaNhomLinhKien.Case, ten, hang, gia, ton, 12));

        Case("Xigmatek Gaming X 3FX", "XIGMATEK", FormFactor.mATX, 300, 155, 650_000, 20);
        Case("DeepCool CC360 ARGB", "DEEPCOOL", FormFactor.mATX, 320, 155, 990_000, 15);
        Case("Cooler Master MasterBox Q300L", "COOLERMASTER", FormFactor.mATX, 360, 157, 1_090_000, 10);
        Case("DeepCool CH560", "DEEPCOOL", FormFactor.ATX, 380, 175, 2_090_000, 8);
        Case("NZXT H5 Flow", "NZXT", FormFactor.ATX, 365, 165, 2_190_000, 9);
        Case("Corsair 4000D Airflow", "CORSAIR", FormFactor.ATX, 360, 170, 2_390_000, 11);
        Case("Cooler Master MasterBox NR200P", "COOLERMASTER", FormFactor.ITX, 330, 155, 2_190_000, 4);
        Case("Lian Li A4-H2O", "LIANLI", FormFactor.ITX, 322, 55, 3_690_000, 2);
        Case("Corsair 5000D Airflow", "CORSAIR", FormFactor.EATX, 420, 170, 3_890_000, 5);
        Case("Lian Li O11 Dynamic EVO", "LIANLI", FormFactor.EATX, 422, 167, 4_290_000, 6);

        // ===== Tản nhiệt: tên, hãng, loại, cao mm, TDP tối đa, socket hỗ trợ, giá, tồn, bảo hành
        var tn = 0;
        void Tan(string ten, string hang, LoaiTanNhiet loai, int cao, int tdp, string[] sockets, decimal gia, int ton, int bh)
        {
            var ma = $"TAN{++tn:000}";
            var t = new TanNhiet { Loai = loai, ChieuCaoMM = cao, TDPToiDa = tdp };
            foreach (var s in sockets) t.TanNhietSockets.Add(new TanNhietSocket { MaLK = ma, MaSocket = s });
            ds.Add(Chung(t, ma, MaNhomLinhKien.TanNhiet, ten, hang, gia, ton, bh));
        }

        Tan("Thermalright Assassin X 120 Refined SE", "THERMALRIGHT", LoaiTanNhiet.Khi, 148, 220, TatCaSocket, 450_000, 25, 24);
        Tan("DeepCool AG400", "DEEPCOOL", LoaiTanNhiet.Khi, 150, 220, TatCaSocket, 490_000, 20, 12);
        Tan("Cooler Master Hyper 212 Black", "COOLERMASTER", LoaiTanNhiet.Khi, 159, 180, TatCaSocket, 790_000, 12, 24);
        Tan("Thermalright Peerless Assassin 120 SE", "THERMALRIGHT", LoaiTanNhiet.Khi, 155, 245, TatCaSocket, 890_000, 15, 24);
        Tan("Noctua NH-L9i-17xx", "NOCTUA", LoaiTanNhiet.Khi, 37, 95, ["LGA1700", "LGA1851"], 1_390_000, 3, 72);
        Tan("Noctua NH-L9a-AM5", "NOCTUA", LoaiTanNhiet.Khi, 37, 95, ["AM4", "AM5"], 1_390_000, 3, 72);
        Tan("Noctua NH-D15 G2", "NOCTUA", LoaiTanNhiet.Khi, 168, 250, TatCaSocket, 3_990_000, 2, 72);
        Tan("DeepCool LE360 V2", "DEEPCOOL", LoaiTanNhiet.Nuoc, 0, 300, TatCaSocket, 1_990_000, 8, 36);
        Tan("Corsair iCUE H100i ELITE", "CORSAIR", LoaiTanNhiet.Nuoc, 0, 280, TatCaSocket, 3_490_000, 4, 60);
        Tan("NZXT Kraken 360", "NZXT", LoaiTanNhiet.Nuoc, 0, 300, TatCaSocket, 4_490_000, 3, 72);

        // ===== Màn hình & phụ kiện (không có bảng con, thông số ghi vào ThongSoKhac)
        var mh = 0;
        void ManHinh(string ten, string hang, string thongSo, decimal gia, int ton) =>
            ds.Add(Chung(new LinhKien { ThongSoKhac = thongSo }, $"MH{++mh:000}", MaNhomLinhKien.ManHinh, ten, hang, gia, ton, 36));

        ManHinh("LG 24MR400 24\" IPS 100Hz", "LG", "24 inch, IPS, Full HD, 100Hz, 5ms", 2_290_000, 10);
        ManHinh("Dell S2425HS 24\" IPS 100Hz", "DELL", "24 inch, IPS, Full HD, 100Hz, loa tích hợp", 2_990_000, 8);
        ManHinh("ASUS TUF Gaming VG249Q3A 24\" 180Hz", "ASUS", "24 inch, Fast IPS, Full HD, 180Hz, 1ms", 3_490_000, 7);
        ManHinh("MSI MAG 275QF 27\" 2K 180Hz", "MSI", "27 inch, Rapid IPS, 2560x1440, 180Hz", 4_990_000, 5);
        ManHinh("LG UltraGear 27GR93U 27\" 4K 144Hz", "LG", "27 inch, IPS, 3840x2160, 144Hz", 9_990_000, 2);

        var pk = 0;
        void PhuKien(string ten, string hang, string thongSo, decimal gia, int ton, int bh) =>
            ds.Add(Chung(new LinhKien { ThongSoKhac = thongSo }, $"PK{++pk:000}", MaNhomLinhKien.PhuKien, ten, hang, gia, ton, bh));

        PhuKien("Corsair K55 RGB PRO", "CORSAIR", "Bàn phím membrane, RGB", 1_090_000, 12, 24);
        PhuKien("Corsair Harpoon RGB Wireless", "CORSAIR", "Chuột không dây, 10.000 DPI", 990_000, 10, 24);
        PhuKien("DeepCool FC120 (bộ 3 quạt)", "DEEPCOOL", "Quạt 120mm ARGB, kèm hub", 690_000, 15, 12);
        PhuKien("Cooler Master MasterGel Pro", "COOLERMASTER", "Keo tản nhiệt 1.5ml", 190_000, 30, 0);
        PhuKien("ASUS PCE-AX3000", "ASUS", "Card WiFi 6 PCIe + Bluetooth 5.0", 990_000, 6, 36);

        return ds;
    }

    /// <summary>Bảng chipset mainboard ↔ đời CPU (quy tắc R2). CanCapNhatBIOS = true → cảnh báo vàng.</summary>
    public static IReadOnlyList<ChipsetDoiCPU> TaoChipsetDoiCPU()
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

    private static T Chung<T>(T lk, string ma, string maNhom, string ten, string maHang, decimal giaBan, int ton, int baoHanh)
        where T : LinhKien
    {
        lk.MaLK = ma;
        lk.MaNhom = maNhom;
        lk.MaHang = maHang;
        lk.TenLK = ten;
        lk.GiaBan = giaBan;
        lk.GiaNhap = Math.Round(giaBan * 0.88m / 10_000m, 0) * 10_000m;   // giá nhập ≈ 88% giá bán
        lk.SoLuongTon = ton;
        lk.BaoHanhThang = baoHanh;
        lk.NgayTao = DateTime.Now;
        lk.NgayCapNhatGia = DateTime.Now;
        return lk;
    }
}
