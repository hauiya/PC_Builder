using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Domain.Entities.Import;
using PCManagement.Domain.Entities.Recommendation;
using PCManagement.Domain.Enums;

namespace PCManagement.Infrastructure.Persistence.Seed;

/// <summary>
/// ★ DB Lead. Seed dữ liệu danh mục nền (chạy lặp lại không bị trùng).
/// GĐ1: nhóm, hãng, socket, cài đặt, tài khoản admin, hồ sơ nhu cầu.
/// GĐ2: ≥ 10 linh kiện/nhóm (DuLieuMauLinhKien), bảng ChipsetDoiCPU, lịch sử giá mẫu.
/// </summary>
public static class DataSeeder
{
    /// <summary>Tài khoản thử nghiệm cho môi trường phát triển. Đổi mật khẩu trước khi giao cửa hàng.</summary>
    public const string AdminTenDangNhap = "admin";
    public const string AdminMatKhauMacDinh = "admin123";

    public static async Task SeedAsync(AppDbContext db, CancellationToken ct = default)
    {
        if (!await db.NhomLinhKiens.AnyAsync(ct))
        {
            db.NhomLinhKiens.AddRange(
                Nhom(MaNhomLinhKien.CPU, "CPU", 1),
                Nhom(MaNhomLinhKien.Mainboard, "Mainboard", 2),
                Nhom(MaNhomLinhKien.RAM, "RAM", 3),
                Nhom(MaNhomLinhKien.VGA, "Card đồ họa (VGA)", 4),
                Nhom(MaNhomLinhKien.OCung, "Ổ cứng / SSD", 5),
                Nhom(MaNhomLinhKien.PSU, "Nguồn (PSU)", 6),
                Nhom(MaNhomLinhKien.Case, "Case", 7),
                Nhom(MaNhomLinhKien.TanNhiet, "Tản nhiệt", 8),
                Nhom(MaNhomLinhKien.ManHinh, "Màn hình", 9, false),
                Nhom(MaNhomLinhKien.PhuKien, "Phụ kiện", 10, false));
        }

        if (!await db.Hangs.AnyAsync(ct))
        {
            foreach (var ten in new[] { "Intel", "AMD", "NVIDIA", "ASUS", "MSI", "Gigabyte", "ASRock", "Corsair",
                         "Kingston", "G.Skill", "Samsung", "Western Digital", "Seagate", "Cooler Master",
                         "DeepCool", "Noctua", "Thermalright", "NZXT", "Lian Li", "Xigmatek", "Seasonic", "LG", "Dell" })
            {
                db.Hangs.Add(new Hang { MaHang = TaoMa(ten), TenHang = ten });
            }
        }

        if (!await db.Sockets.AnyAsync(ct))
        {
            db.Sockets.AddRange(
                new Socket { MaSocket = "LGA1700", TenSocket = "Intel LGA1700" },
                new Socket { MaSocket = "LGA1851", TenSocket = "Intel LGA1851" },
                new Socket { MaSocket = "AM4", TenSocket = "AMD AM4" },
                new Socket { MaSocket = "AM5", TenSocket = "AMD AM5" });
        }

        if (!await db.CaiDats.AnyAsync(ct))
        {
            db.CaiDats.AddRange(
                new CaiDat { Khoa = KhoaCaiDat.TenCuaHang, GiaTri = "Cửa hàng linh kiện PC" },
                new CaiDat { Khoa = KhoaCaiDat.DiaChi, GiaTri = "" },
                new CaiDat { Khoa = KhoaCaiDat.SoDienThoai, GiaTri = "" },
                new CaiDat { Khoa = KhoaCaiDat.Logo, GiaTri = "" },
                new CaiDat { Khoa = KhoaCaiDat.TyLeCaoCap, GiaTri = "30" },
                new CaiDat { Khoa = KhoaCaiDat.HeSoDuPhongNguon, GiaTri = "1.3" },
                new CaiDat { Khoa = KhoaCaiDat.ThueVAT, GiaTri = "10" },
                new CaiDat { Khoa = KhoaCaiDat.HieuLucBaoGiaNgay, GiaTri = "7" });
        }

        if (!await db.NguoiDungs.AnyAsync(ct))
        {
            var salt = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
            db.NguoiDungs.Add(new NguoiDung
            {
                MaND = "ND001",
                TenDangNhap = AdminTenDangNhap,
                Salt = salt,
                MatKhauHash = BamMatKhau(AdminMatKhauMacDinh, salt),
                HoTen = "Chủ cửa hàng",
                VaiTro = VaiTro.ChuCuaHang,
            });
        }

        if (!await db.HoSoNhuCaus.AnyAsync(ct))
        {
            // Tỷ lệ phân bổ theo thứ tự: CPU, MAIN, RAM, VGA, OCUNG, PSU, CASE, TANNHIET (tổng = 100)
            db.HoSoNhuCaus.AddRange(
                HoSo("VANPHONG", "Văn phòng", false, 8, 256, 1000, 0, [30, 18, 12, 0, 15, 10, 10, 5]),
                HoSo("LAPTRINH", "Lập trình", false, 16, 512, 2000, 0, [30, 15, 15, 10, 12, 8, 6, 4]),
                HoSo("GAMEAAA", "Chơi game AAA", true, 16, 512, 2500, 4000, [20, 12, 8, 40, 7, 6, 4, 3]),
                HoSo("GAMEFPS", "Chơi game FPS/eSports", true, 16, 512, 3000, 2500, [35, 12, 8, 25, 7, 6, 4, 3]),
                HoSo("DOHOA", "Đồ họa / Thiết kế", true, 32, 1000, 3000, 3000, [28, 12, 12, 28, 8, 6, 3, 3]),
                HoSo("DUNGPHIM", "Dựng phim", true, 32, 1000, 3500, 3500, [30, 12, 12, 26, 8, 6, 3, 3]),
                HoSo("AIRENDER", "AI / Render", true, 32, 1000, 3500, 5000, [22, 10, 12, 38, 7, 6, 3, 2]));
        }

        if (!await db.PhanMems.AnyAsync(ct))
        {
            db.PhanMems.AddRange(
                new PhanMem { MaPM = "PHOTOSHOP", TenPM = "Adobe Photoshop", RAMToiThieuGB = 16, DiemCPUToiThieu = 2500, DiemVGAToiThieu = 1500, VRAMToiThieuGB = 4 },
                new PhanMem { MaPM = "AUTOCAD", TenPM = "AutoCAD", RAMToiThieuGB = 16, DiemCPUToiThieu = 3000, DiemVGAToiThieu = 1500, VRAMToiThieuGB = 4 },
                new PhanMem { MaPM = "PREMIERE", TenPM = "Adobe Premiere Pro", CanVGARoi = true, RAMToiThieuGB = 32, DiemCPUToiThieu = 3500, DiemVGAToiThieu = 3000, VRAMToiThieuGB = 8 },
                new PhanMem { MaPM = "BLENDER", TenPM = "Blender", CanVGARoi = true, RAMToiThieuGB = 32, DiemCPUToiThieu = 3500, DiemVGAToiThieu = 4000, VRAMToiThieuGB = 8 });
        }

        if (!await db.NhaPhanPhois.AnyAsync(ct))
        {
            db.NhaPhanPhois.AddRange(
                new NhaPhanPhoi { MaNPP = "NPP001", TenNPP = "Nhà phân phối A (mẫu)" },
                new NhaPhanPhoi { MaNPP = "NPP002", TenNPP = "Nhà phân phối B (mẫu)" });
        }

        if (!await db.ChipsetDoiCPUs.AnyAsync(ct))
        {
            db.ChipsetDoiCPUs.AddRange(DuLieuMauLinhKien.TaoChipsetDoiCPU());
        }

        // Lưu danh mục nền trước để linh kiện tham chiếu được nhóm / hãng / socket / người dùng.
        await db.SaveChangesAsync(ct);

        if (!await db.LinhKiens.AnyAsync(ct))
        {
            var linhKiens = DuLieuMauLinhKien.TaoDanhSach();
            db.LinhKiens.AddRange(linhKiens);
            db.LichSuGias.AddRange(TaoLichSuGiaMau(linhKiens));
            await db.SaveChangesAsync(ct);
        }
    }

    /// <summary>Vài lần đổi giá trong quá khứ để màn hình chi tiết và Dashboard có dữ liệu demo.</summary>
    private static IEnumerable<LichSuGia> TaoLichSuGiaMau(IReadOnlyList<LinhKien> linhKiens)
    {
        (string MaLK, decimal GiaCu1, decimal GiaCu2, int NgayTruoc1, int NgayTruoc2)[] mau =
        [
            ("CPU002", 3_290_000, 3_090_000, 45, 12),
            ("VGA004", 8_690_000, 8_290_000, 30, 3),
            ("RAM006", 2_490_000, 2_990_000, 20, 5),
        ];

        foreach (var (maLK, giaCu1, giaCu2, ngay1, ngay2) in mau)
        {
            var lk = linhKiens.FirstOrDefault(l => l.MaLK == maLK);
            if (lk is null) continue;

            yield return new LichSuGia
            {
                MaLK = maLK, LoaiGia = LoaiGia.Ban, GiaCu = giaCu1, GiaMoi = giaCu2, Nguon = NguonThayDoiGia.Tay,
                MaND = "ND001", NgayThayDoi = DateTime.Now.AddDays(-ngay1),
            };
            yield return new LichSuGia
            {
                MaLK = maLK, LoaiGia = LoaiGia.Ban, GiaCu = giaCu2, GiaMoi = lk.GiaBan, Nguon = NguonThayDoiGia.Tay,
                MaND = "ND001", NgayThayDoi = DateTime.Now.AddDays(-ngay2),
            };
        }
    }

    public static string BamMatKhau(string matKhau, string salt)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(salt + matKhau)));

    private static NhomLinhKien Nhom(string ma, string ten, int thuTu, bool kiemTra = true)
        => new() { MaNhom = ma, TenNhom = ten, ThuTu = thuTu, CoKiemTraTuongThich = kiemTra };

    private static string TaoMa(string ten)
        => new string(ten.ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());

    private static HoSoNhuCau HoSo(string ma, string ten, bool canVga, int ram, int ssd, int diemCpu, int diemVga, decimal[] tyLe)
    {
        string[] nhom = [MaNhomLinhKien.CPU, MaNhomLinhKien.Mainboard, MaNhomLinhKien.RAM, MaNhomLinhKien.VGA,
                         MaNhomLinhKien.OCung, MaNhomLinhKien.PSU, MaNhomLinhKien.Case, MaNhomLinhKien.TanNhiet];
        var hoSo = new HoSoNhuCau
        {
            MaHoSo = ma, TenHoSo = ten, CanVGARoi = canVga, RAMToiThieuGB = ram, SSDToiThieuGB = ssd,
            DiemCPUToiThieu = diemCpu, DiemVGAToiThieu = diemVga,
        };
        for (var i = 0; i < nhom.Length; i++)
        {
            if (tyLe[i] <= 0) continue;
            hoSo.PhanBoNganSachs.Add(new PhanBoNganSach { MaNhom = nhom[i], TyLe = tyLe[i], MucDoUuTien = (int)tyLe[i] });
        }
        return hoSo;
    }
}
