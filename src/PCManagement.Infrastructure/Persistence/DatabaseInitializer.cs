using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Infrastructure.KetNoi;
using PCManagement.Infrastructure.Persistence.Seed;
using PCManagement.Infrastructure.Storage;

namespace PCManagement.Infrastructure.Persistence;

/// <summary>Gọi khi ứng dụng khởi động: áp dụng migration còn thiếu + seed dữ liệu danh mục.</summary>
public interface IDatabaseInitializer
{
    Task KhoiTaoAsync(CancellationToken ct = default);
}

public class DatabaseInitializer(IDbContextFactory<AppDbContext> factory, IImageStorage anh, IConfiguration config) : IDatabaseInitializer
{
    public async Task KhoiTaoAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        if (config[KhoCauHinhKetNoi.KhoaKieu] == nameof(KieuKetNoi.MayNhanVien))
        {
            // Máy nhân viên chỉ dùng CSDL có sẵn trên máy quản lý, không tự tạo hay nâng cấp bảng.
            await KiemTraPhienBanAsync(db, ct);
            await AnhMauSeeder.ChepFileAsync(db, anh.ThuMucAnh, ct);
            return;
        }

        await db.Database.MigrateAsync(ct);
        await DataSeeder.SeedAsync(db, ct);
        await AnhMauSeeder.GanAnhAsync(db, anh.ThuMucAnh, ct);
        if (anh.LuuTrongCSDL) await DuaAnhLenCSDLAsync(db, anh.ThuMucAnh, ct);
    }

    internal static async Task KiemTraPhienBanAsync(AppDbContext db, CancellationToken ct)
    {
        await db.Database.OpenConnectionAsync(ct);   // không nối được thì ném đúng lỗi của SQL Server
        var daCo = (await db.Database.GetAppliedMigrationsAsync(ct)).ToHashSet();
        var canCo = db.Database.GetMigrations().ToHashSet();
        if (canCo.Except(daCo).Any())
            throw new BusinessException("Cơ sở dữ liệu trên máy quản lý chưa được tạo hoặc đang ở phiên bản cũ. Hãy mở phần mềm bản mới trên máy quản lý một lần trước.");
        if (daCo.Except(canCo).Any())
            throw new BusinessException("Phần mềm trên máy này cũ hơn máy quản lý. Hãy cài cùng phiên bản với máy quản lý.");
    }

    /// <summary>Ảnh thêm từ trước khi có bảng AnhLuuTru chỉ nằm trên máy này → đưa lên CSDL cho máy khác thấy.</summary>
    internal static async Task DuaAnhLenCSDLAsync(AppDbContext db, string thuMucAnh, CancellationToken ct)
    {
        var dangDung = await db.LinhKiens.Where(l => l.Anh != null && l.Anh != "" && !l.Anh.StartsWith(AnhMauSeeder.TienToFile))
            .Select(l => l.Anh!).Distinct().ToListAsync(ct);
        var logo = await db.CaiDats.Where(c => c.Khoa == KhoaCaiDat.Logo).Select(c => c.GiaTri).FirstOrDefaultAsync(ct);
        if (!string.IsNullOrWhiteSpace(logo)) dangDung.Add(logo);

        var daCo = (await db.AnhLuuTrus.Select(a => a.TenFile).ToListAsync(ct)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var ten in dangDung.Where(t => !daCo.Contains(t) && ImageStorageService.LaTenFileAnToan(t)))
        {
            var file = Path.Combine(thuMucAnh, ten);
            if (!File.Exists(file)) continue;
            try
            {
                db.AnhLuuTrus.Add(new AnhLuuTru { TenFile = ten, NoiDung = await File.ReadAllBytesAsync(file, ct) });
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                continue;   // file đang bị khóa: lần mở sau sẽ đưa lên
            }
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();
        }
    }
}
