using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Infrastructure.Persistence;

namespace PCManagement.Infrastructure.Repositories;

/// <summary>
/// Repository generic. Mỗi thao tác tạo 1 DbContext mới từ factory (phù hợp ứng dụng WPF sống lâu,
/// tránh lỗi theo dõi entity cũ và lỗi 2 thao tác song song trên cùng context).
/// Đọc dùng AsNoTracking.
/// </summary>
public class Repository<T>(IDbContextFactory<AppDbContext> factory) : IRepository<T> where T : class
{
    protected IDbContextFactory<AppDbContext> Factory { get; } = factory;

    public async Task<T?> GetByIdAsync(object[] khoa, CancellationToken ct = default)
    {
        await using var db = await Factory.CreateDbContextAsync(ct);
        return await db.Set<T>().FindAsync(khoa, ct);
    }

    public async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = await Factory.CreateDbContextAsync(ct);
        return await db.Set<T>().AsNoTracking().ToListAsync(ct);
    }

    public async Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> dieuKien, CancellationToken ct = default)
    {
        await using var db = await Factory.CreateDbContextAsync(ct);
        return await db.Set<T>().AsNoTracking().Where(dieuKien).ToListAsync(ct);
    }

    public async Task<int> CountAsync(Expression<Func<T, bool>>? dieuKien = null, CancellationToken ct = default)
    {
        await using var db = await Factory.CreateDbContextAsync(ct);
        return dieuKien is null ? await db.Set<T>().CountAsync(ct) : await db.Set<T>().CountAsync(dieuKien, ct);
    }

    public async Task<bool> ExistsAsync(Expression<Func<T, bool>> dieuKien, CancellationToken ct = default)
    {
        await using var db = await Factory.CreateDbContextAsync(ct);
        return await db.Set<T>().AnyAsync(dieuKien, ct);
    }

    public async Task AddAsync(T entity, CancellationToken ct = default)
    {
        await using var db = await Factory.CreateDbContextAsync(ct);
        db.Set<T>().Add(entity);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(T entity, CancellationToken ct = default)
    {
        await using var db = await Factory.CreateDbContextAsync(ct);
        db.Set<T>().Update(entity);
        await db.SaveChangesAsync(ct);
    }

    public async Task<T?> SuaAsync(object[] khoa, Action<T> sua, CancellationToken ct = default)
    {
        await using var db = await Factory.CreateDbContextAsync(ct);
        var entity = await db.Set<T>().FindAsync(khoa, ct);
        if (entity is null) return null;
        sua(entity);
        await db.SaveChangesAsync(ct);
        return entity;
    }

    public async Task DeleteAsync(T entity, CancellationToken ct = default)
    {
        await using var db = await Factory.CreateDbContextAsync(ct);
        db.Set<T>().Remove(entity);
        await db.SaveChangesAsync(ct);
    }
}
