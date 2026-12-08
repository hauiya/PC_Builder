using System.Linq.Expressions;

namespace PCManagement.Application.Common.Abstractions;

/// <summary>
/// Repository dùng chung cho thao tác đơn giản. Truy vấn đặc thù của module
/// thì khai báo interface riêng (ví dụ ILinhKienRepository) kế thừa interface này.
/// </summary>
public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(object[] khoa, CancellationToken ct = default);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> dieuKien, CancellationToken ct = default);
    Task<int> CountAsync(Expression<Func<T, bool>>? dieuKien = null, CancellationToken ct = default);
    Task<bool> ExistsAsync(Expression<Func<T, bool>> dieuKien, CancellationToken ct = default);
    Task AddAsync(T entity, CancellationToken ct = default);
    Task UpdateAsync(T entity, CancellationToken ct = default);
    Task DeleteAsync(T entity, CancellationToken ct = default);
}
