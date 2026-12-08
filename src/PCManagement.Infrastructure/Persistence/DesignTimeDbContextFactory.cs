using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace PCManagement.Infrastructure.Persistence;

/// <summary>
/// Dùng khi chạy Add-Migration / Update-Database (Package Manager Console) với
/// -StartupProject PCManagement.WPF. Đọc connection string từ appsettings(.Local).json của WPF.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Local.json", optional: true)
            .Build();

        var cs = config.GetConnectionString("Default") ?? DependencyInjection.ConnectionStringMacDinh;
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(cs).Options;
        return new AppDbContext(options);
    }
}
