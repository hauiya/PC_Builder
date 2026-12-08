using Microsoft.EntityFrameworkCore;
using PCManagement.Infrastructure.Persistence;

namespace PCManagement.Tests.TestData;

/// <summary>Tạo AppDbContext dùng EF InMemory (mỗi test 1 DB riêng theo tên).</summary>
public sealed class InMemoryDbFactory(string? ten = null) : IDbContextFactory<AppDbContext>
{
    private readonly DbContextOptions<AppDbContext> _options = new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase(ten ?? Guid.NewGuid().ToString())
        .Options;

    public AppDbContext CreateDbContext() => new(_options);
}
