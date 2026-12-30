using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Import.Abstractions;
using PCManagement.Application.Quotation.Abstractions;
using PCManagement.Application.Recommendation.Abstractions;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Infrastructure.Backup;
using PCManagement.Infrastructure.Export;
using PCManagement.Infrastructure.GoCaiDat;
using PCManagement.Infrastructure.Import;
using PCManagement.Infrastructure.KetNoi;
using PCManagement.Infrastructure.Persistence;
using PCManagement.Infrastructure.Persistence.Seed;
using PCManagement.Infrastructure.Repositories;
using PCManagement.Infrastructure.Repositories.Catalog;
using PCManagement.Infrastructure.Repositories.Import;
using PCManagement.Infrastructure.Repositories.Quotation;
using PCManagement.Infrastructure.Repositories.Recommendation;
using PCManagement.Infrastructure.Storage;

namespace PCManagement.Infrastructure;

/// <summary>
/// Đăng ký hạ tầng. Repository/Exporter/Reader riêng của module được thêm
/// vào khối tương ứng bên dưới (mỗi người chỉ sửa đúng khối của mình).
/// </summary>
public static class DependencyInjection
{
    public const string ConnectionStringMacDinh =
        "Server=(localdb)\\MSSQLLocalDB;Database=PCComponentDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        // Đọc chuỗi kết nối bên trong lambda (chạy khi mở CSDL lần đầu), vì TuDongKetNoi có thể đổi server trước lúc đó
        services.AddDbContextFactory<AppDbContext>(o => o.UseSqlServer(config.GetConnectionString("Default") ?? ConnectionStringMacDinh));
        services.AddSingleton<IDatabaseInitializer, DatabaseInitializer>();
        services.AddTransient(typeof(IRepository<>), typeof(Repository<>));

        // ---- Catalog (CAT) ----
        services.AddTransient<ILinhKienRepository, LinhKienRepository>();
        services.AddSingleton<IImageStorage, ImageStorageService>();
        services.AddSingleton<IBaoCaoTonKhoExporter, BaoCaoTonKhoExporter>();
        // ---- Import (IMP) ----
        services.AddSingleton<IFileReader, ExcelFileReader>();
        services.AddSingleton<IFileReader, XlsFileReader>();
        services.AddSingleton<IFileReader, CsvFileReader>();
        services.AddTransient<IImportRepository, ImportRepository>();
        // ---- Recommendation (REC) ----
        services.AddTransient<IHoSoNhuCauRepository, HoSoNhuCauRepository>();
        services.AddSingleton<ISoSanhCauHinhExporter, SoSanhCauHinhExporter>();
        // ---- Quotation (QUO) ----
        services.AddTransient<IBaoGiaRepository, BaoGiaRepository>();
        services.AddSingleton<IPdfExporter, QuestPdfBaoGiaExporter>();
        services.AddSingleton<IExcelExporter, ClosedXmlBaoGiaExporter>();
        // ---- Settings (UI) ----
        services.AddSingleton<IBaoCaoDoanhSoExporter, BaoCaoDoanhSoExporter>();
        services.AddTransient<IBackupService>(sp => new SaoLuuService(
            sp.GetRequiredService<IDbContextFactory<AppDbContext>>(), sp.GetRequiredService<IImageStorage>()));
        services.AddTransient<IDuLieuCoSanService>(sp => new DuLieuCoSanService(
            sp.GetRequiredService<IDbContextFactory<AppDbContext>>(), sp.GetRequiredService<IImageStorage>(), sp.GetRequiredService<IBackupService>(),
            sp.GetRequiredService<INguoiDungHienTai>(), () => TimGoiDuLieu.Tim(AppContext.BaseDirectory)));
        services.AddTransient<IGoCaiDatService>(sp => new GoCaiDatService(config, sp.GetRequiredService<IDbContextFactory<AppDbContext>>(),
            sp.GetRequiredService<IBackupService>(), AppContext.BaseDirectory, ThuMucMayNay.Goc,
            () => sp.GetService<KhoCauHinhKetNoi>()?.Doc().DaChonVaiTro ?? true));
        return services;
    }
}
