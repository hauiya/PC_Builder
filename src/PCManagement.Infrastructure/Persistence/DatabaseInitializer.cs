using Microsoft.EntityFrameworkCore;
using PCManagement.Infrastructure.Persistence.Seed;

namespace PCManagement.Infrastructure.Persistence;

/// <summary>Gọi khi ứng dụng khởi động: áp dụng migration còn thiếu + seed dữ liệu danh mục.</summary>
public interface IDatabaseInitializer
{
    Task KhoiTaoAsync(CancellationToken ct = default);
}

public class DatabaseInitializer(IDbContextFactory<AppDbContext> factory) : IDatabaseInitializer
{
    public async Task KhoiTaoAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        await db.Database.MigrateAsync(ct);
        await DataSeeder.SeedAsync(db, ct);
    }
}
