using System.Globalization;
using System.IO;
using System.Linq.Expressions;
using System.Reflection;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Application.Settings.Dtos;
using PCManagement.Domain.Common;
using PCManagement.DuLieu;
using PCManagement.Infrastructure.Backup;
using PCManagement.Infrastructure.Persistence;
using PCManagement.Infrastructure.Persistence.Seed;

namespace PCAdvisor.Demo;

public static class LuuTruXmlExtensions
{
    /// <summary>
    /// Thay đăng ký SQL Server của AddInfrastructure bằng EF Core InMemory; mỗi lần SaveChanges
    /// thì ghi toàn bộ dữ liệu ra file XML. Khi mở app, nạp lại từ file XML.
    /// </summary>
    public static IServiceCollection DungLuuTruXml(this IServiceCollection services, string thuMucDuLieu)
    {
        Directory.CreateDirectory(thuMucDuLieu);
        var kho = new KhoFileXml(Path.Combine(thuMucDuLieu, KhoFileXml.TenFile));
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("PCAdvisorDemo", new InMemoryDatabaseRoot())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .AddInterceptors(new GhiFileSauKhiLuu(kho), new TimKhongPhanBietHoaThuong())
            .Options;
        kho.TaoContext = () => new AppDbContext(options);

        services.RemoveAll<DbContextOptions<AppDbContext>>();
        services.RemoveAll<DbContextOptions>();
        services.RemoveAll<IDbContextFactory<AppDbContext>>();
        services.RemoveAll<AppDbContext>();
        services.AddSingleton(options);
        services.AddSingleton<DbContextOptions>(options);
        services.AddSingleton<IDbContextFactory<AppDbContext>>(new DemoDbFactory(options));
        services.AddTransient(_ => new AppDbContext(options));

        services.AddSingleton(kho);
        services.RemoveAll<IDatabaseInitializer>();
        services.AddSingleton<IDatabaseInitializer, KhoiTaoTuFileXml>();

        services.RemoveAll<IBackupService>();
        services.AddTransient<IBackupService>(sp => new SaoLuuService(
            sp.GetRequiredService<IDbContextFactory<AppDbContext>>(), sp.GetRequiredService<IImageStorage>(),
            Path.Combine(thuMucDuLieu, "SaoLuuTuDong")));
        services.RemoveAll<IDuLieuCoSanService>();
        services.AddSingleton<IDuLieuCoSanService, GiuDuLieuCoSan>();
        return services;
    }
}

internal sealed class DemoDbFactory(DbContextOptions<AppDbContext> options) : IDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext() => new(options);
}

/// <summary>Bản chạy thử luôn tự nạp dữ liệu có sẵn để xem thử, nên không mời nạp hay xóa.</summary>
internal sealed class GiuDuLieuCoSan : IDuLieuCoSanService
{
    public Task<int> SoNapDuocAsync(CancellationToken ct = default) => Task.FromResult(0);
    public Task<KetQuaNapNhanh> NapAsync(CancellationToken ct = default) => throw new NotSupportedException();
    public Task<LinhKienCoSan> DemAsync(CancellationToken ct = default) => Task.FromResult(new LinhKienCoSan(0, false));
    public Task<KetQuaXoaCoSan> XoaAsync(CancellationToken ct = default) => throw new NotSupportedException();
}

/// <summary>Mở app: nạp file XML (nếu có) vào bộ nhớ, rồi nạp dữ liệu mẫu nếu chưa có.</summary>
internal sealed class KhoiTaoTuFileXml(KhoFileXml kho, IDbContextFactory<AppDbContext> factory, IImageStorage anh) : IDatabaseInitializer
{
    public async Task KhoiTaoAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        await db.Database.EnsureCreatedAsync(ct);
        kho.Nap(db);
        await DataSeeder.SeedAsync(db, ct);   // danh mục nền + admin/admin123
        if (!await db.LinhKiens.AnyAsync(ct))   // lần đầu: thêm 95 linh kiện để có cái xem thử
        {
            var goi = new GoiDuLieu();
            (await db.CaiDats.FirstAsync(c => c.Khoa == KhoaCaiDat.TenCuaHang, ct)).GiaTri = "Cửa hàng linh kiện PC";
            await DuLieuCoSanService.GhiAsync(db, goi, "ND001", anhTrongCSDL: false, ct);
            DuLieuCoSanService.ChepAnh(goi, anh.ThuMucAnh);
        }
        kho.Ghi();
    }
}

/// <summary>Sau mỗi lần SaveChanges có thay đổi → ghi lại file XML.</summary>
internal sealed class GhiFileSauKhiLuu(KhoFileXml kho) : SaveChangesInterceptor
{
    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        if (result > 0) kho.Ghi();
        return result;
    }

    public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken ct = default)
    {
        if (result > 0) kho.Ghi();
        return ValueTask.FromResult(result);
    }
}

/// <summary>
/// SQL Server so sánh chuỗi không phân biệt hoa/thường, InMemory thì có. Để ô tìm kiếm chạy như bản thật,
/// đổi mọi a.Contains(b) / a.StartsWith(b) trong truy vấn thành bản OrdinalIgnoreCase.
/// </summary>
internal sealed class TimKhongPhanBietHoaThuong : IQueryExpressionInterceptor
{
    public Expression QueryCompilationStarting(Expression queryExpression, QueryExpressionEventData eventData)
        => new DoiSoSanh().Visit(queryExpression);

    private sealed class DoiSoSanh : ExpressionVisitor
    {
        private static readonly MethodInfo Contains = typeof(string).GetMethod(nameof(string.Contains), [typeof(string)])!;
        private static readonly MethodInfo StartsWith = typeof(string).GetMethod(nameof(string.StartsWith), [typeof(string)])!;
        private static readonly MethodInfo ContainsIc = typeof(string).GetMethod(nameof(string.Contains), [typeof(string), typeof(StringComparison)])!;
        private static readonly MethodInfo StartsWithIc = typeof(string).GetMethod(nameof(string.StartsWith), [typeof(string), typeof(StringComparison)])!;

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            var thay = node.Method == Contains ? ContainsIc : node.Method == StartsWith ? StartsWithIc : null;
            if (thay is null) return base.VisitMethodCall(node);
            return Expression.Call(Visit(node.Object), thay, Visit(node.Arguments[0]), Expression.Constant(StringComparison.OrdinalIgnoreCase));
        }
    }
}

/// <summary>
/// Đọc/ghi toàn bộ dữ liệu ra 1 file XML dễ đọc:
/// &lt;PCAdvisor&gt;&lt;Bang ten="LinhKien"&gt;&lt;Dong loai="CPU"&gt;&lt;MaLK&gt;…&lt;/MaLK&gt;…&lt;/Dong&gt;&lt;/Bang&gt;…&lt;/PCAdvisor&gt;
/// Ghi qua file tạm rồi thay thế (file cũ giữ lại thành .bak) để không hỏng file khi tắt máy giữa chừng.
/// </summary>
public sealed class KhoFileXml(string duongDan)
{
    public const string TenFile = "PCAdvisor_DuLieu.xml";
    private readonly object _khoa = new();
    private bool _dangNap;

    public string DuongDan { get; } = duongDan;
    internal Func<AppDbContext> TaoContext { get; set; } = () => throw new InvalidOperationException("Chưa cấu hình context.");

    private static IEnumerable<IEntityType> BangGoc(IModel model)
        => model.GetEntityTypes().Where(e => e.BaseType is null).OrderBy(e => e.ClrType.Name, StringComparer.Ordinal);

    // ------------------------------------------------------------------ GHI
    public void Ghi()
    {
        if (_dangNap) return;
        lock (_khoa)
        {
            using var db = TaoContext();
            var goc = new XElement("PCAdvisor",
                new XAttribute("phienBan", 1),
                new XAttribute("luuLuc", DateTime.Now.ToString("s", CultureInfo.InvariantCulture)));

            foreach (var bang in BangGoc(db.Model))
            {
                var xBang = new XElement("Bang", new XAttribute("ten", bang.ClrType.Name));
                foreach (var obj in TatCa(db, bang.ClrType))
                {
                    var loai = db.Model.FindEntityType(obj.GetType()) ?? bang;
                    var dong = new XElement("Dong");
                    if (loai != bang) dong.Add(new XAttribute("loai", loai.ClrType.Name));
                    var entry = db.Entry(obj);
                    foreach (var p in loai.GetProperties())
                    {
                        var v = entry.Property(p.Name).CurrentValue;
                        if (v is not null) dong.Add(new XElement(p.Name, SangChuoi(v)));
                    }
                    xBang.Add(dong);
                }
                goc.Add(xBang);
            }

            var tam = DuongDan + ".tmp";
            new XDocument(new XDeclaration("1.0", "utf-8", null), goc).Save(tam);
            if (File.Exists(DuongDan)) File.Replace(tam, DuongDan, DuongDan + ".bak");
            else File.Move(tam, DuongDan);
        }
    }

    private static IEnumerable<object> TatCa(DbContext db, Type clr)
    {
        var set = typeof(DbContext).GetMethod(nameof(DbContext.Set), Type.EmptyTypes)!.MakeGenericMethod(clr).Invoke(db, null)!;
        return ((IEnumerable<object>)set).ToList();   // có tracking để đọc được cả thuộc tính ẩn (shadow)
    }

    private static string SangChuoi(object v) => v switch
    {
        DateTime d => d.ToString("o", CultureInfo.InvariantCulture),
        bool b => b ? "true" : "false",
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => v.ToString() ?? "",
    };

    // ------------------------------------------------------------------ NẠP
    /// <summary>Nạp file XML vào context (rỗng). Không có file → không làm gì (lần chạy đầu).</summary>
    public void Nap(AppDbContext db)
    {
        if (!File.Exists(DuongDan)) return;
        var xml = XDocument.Load(DuongDan);
        var theoTen = db.Model.GetEntityTypes().ToDictionary(e => e.ClrType.Name, StringComparer.Ordinal);

        foreach (var xBang in xml.Root!.Elements("Bang"))
        foreach (var dong in xBang.Elements("Dong"))
        {
            var ten = (string?)dong.Attribute("loai") ?? (string)xBang.Attribute("ten")!;
            if (!theoTen.TryGetValue(ten, out var loai)) continue;   // bảng không còn trong phiên bản này → bỏ qua
            var obj = Activator.CreateInstance(loai.ClrType, nonPublic: true)!;
            var ganSau = new List<(IProperty P, object? V)>();
            foreach (var p in loai.GetProperties())
            {
                var x = dong.Element(p.Name);
                var v = x is null ? null : TuChuoi(x.Value, p.ClrType);
                if (p.IsShadowProperty()) ganSau.Add((p, v));
                else if (p.PropertyInfo is { CanWrite: true } pi) pi.SetValue(obj, v ?? MacDinh(p.ClrType));
                else p.FieldInfo?.SetValue(obj, v ?? MacDinh(p.ClrType));
            }
            var entry = db.Add(obj);
            foreach (var (p, v) in ganSau) entry.Property(p.Name).CurrentValue = v;
        }

        _dangNap = true;
        try { db.SaveChanges(); }
        finally { _dangNap = false; }
        db.ChangeTracker.Clear();
    }

    private static object? MacDinh(Type t) => t.IsValueType && Nullable.GetUnderlyingType(t) is null ? Activator.CreateInstance(t) : null;

    private static object? TuChuoi(string s, Type t)
    {
        var u = Nullable.GetUnderlyingType(t) ?? t;
        if (u == typeof(string)) return s;
        if (u.IsEnum) return Enum.Parse(u, s);
        if (u == typeof(DateTime)) return DateTime.Parse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        if (u == typeof(Guid)) return Guid.Parse(s);
        if (u == typeof(bool)) return s == "true";
        return Convert.ChangeType(s, u, CultureInfo.InvariantCulture);
    }
}
