using Microsoft.EntityFrameworkCore;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.Import;
using PCManagement.Domain.Enums;
using PCManagement.Infrastructure.Persistence;
using PCManagement.Infrastructure.Persistence.Seed;

namespace PCAdvisor.Mau;

/// <summary>
/// 95 linh kiện, vài lần đổi giá và 2 nhà phân phối để xem thử phần mềm và chạy test.
/// Chỉ bản chạy thử (demo) và project test biên dịch thư mục này; phần mềm chính tạo CSDL trống.
/// </summary>
public static class DuLieuMau
{
    /// <summary>Nạp danh mục nền rồi tới dữ liệu mẫu. Bảng nào đã có dữ liệu thì bỏ qua.</summary>
    public static async Task NapAsync(AppDbContext db, CancellationToken ct = default)
    {
        await DataSeeder.SeedAsync(db, ct);

        var tenCuaHang = await db.CaiDats.FirstAsync(c => c.Khoa == KhoaCaiDat.TenCuaHang, ct);
        if (tenCuaHang.GiaTri.Length == 0) tenCuaHang.GiaTri = "Cửa hàng linh kiện PC";

        if (!await db.NhaPhanPhois.AnyAsync(ct))
        {
            db.NhaPhanPhois.AddRange(
                new NhaPhanPhoi { MaNPP = "NPP001", TenNPP = "Nhà phân phối A (mẫu)" },
                new NhaPhanPhoi { MaNPP = "NPP002", TenNPP = "Nhà phân phối B (mẫu)" });
        }

        if (!await db.LinhKiens.AnyAsync(ct))
        {
            var linhKiens = DuLieuMauLinhKien.TaoDanhSach();
            db.LinhKiens.AddRange(linhKiens);
            db.LichSuGias.AddRange(TaoLichSuGia(linhKiens));
        }
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Vài lần đổi giá trong quá khứ để màn chi tiết và Tổng quan có dữ liệu.</summary>
    private static IEnumerable<LichSuGia> TaoLichSuGia(IReadOnlyList<LinhKien> linhKiens)
    {
        (string MaLK, decimal GiaCu1, decimal GiaCu2, int NgayTruoc1, int NgayTruoc2)[] mau =
        [
            ("CPU002", 3_290_000, 3_090_000, 45, 12),
            ("VGA004", 8_690_000, 8_290_000, 30, 3),
            ("RAM006", 2_490_000, 2_990_000, 20, 5),
        ];

        foreach (var (maLK, giaCu1, giaCu2, ngay1, ngay2) in mau)
        {
            var lk = linhKiens.First(l => l.MaLK == maLK);
            yield return DoiGia(maLK, giaCu1, giaCu2, ngay1);
            yield return DoiGia(maLK, giaCu2, lk.GiaBan, ngay2);
        }
    }

    private static LichSuGia DoiGia(string maLK, decimal cu, decimal moi, int ngayTruoc) => new()
    {
        MaLK = maLK, LoaiGia = LoaiGia.Ban, GiaCu = cu, GiaMoi = moi, Nguon = NguonThayDoiGia.Tay,
        MaND = "ND001", NgayThayDoi = DateTime.Now.AddDays(-ngayTruoc),
    };
}
