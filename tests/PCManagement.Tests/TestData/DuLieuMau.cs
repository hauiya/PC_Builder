using Microsoft.EntityFrameworkCore;
using PCManagement.Domain.Common;
using PCManagement.DuLieu;
using PCManagement.Infrastructure.Persistence;
using PCManagement.Infrastructure.Persistence.Seed;

namespace PCManagement.Tests.TestData;

/// <summary>CSDL có sẵn 95 linh kiện để thử nghiệp vụ, dựng bằng chính gói nạp nhanh của phần mềm.</summary>
public static class DuLieuMau
{
    public static async Task NapAsync(AppDbContext db)
    {
        await DataSeeder.SeedAsync(db);
        (await db.CaiDats.FirstAsync(c => c.Khoa == KhoaCaiDat.TenCuaHang)).GiaTri = "Cửa hàng linh kiện PC";
        await DuLieuCoSanService.GhiAsync(db, new GoiDuLieu(), "ND001", anhTrongCSDL: false);
    }
}
