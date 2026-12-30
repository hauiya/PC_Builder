using System.Reflection;
using PCManagement.Application.Settings.Abstractions;

namespace PCManagement.Infrastructure.Persistence.Seed;

/// <summary>Mở file nạp nhanh dữ liệu đặt cạnh phần mềm.</summary>
public static class TimGoiDuLieu
{
    public const string TenFile = "PCManagement.DuLieu.dll";

    /// <summary>null nếu không có file, file hỏng, hoặc file của phiên bản khác.</summary>
    public static IGoiDuLieu? Tim(string thuMuc)
    {
        var file = Path.Combine(thuMuc, TenFile);
        if (!File.Exists(file)) return null;
        try
        {
            var lop = Assembly.LoadFrom(file).GetExportedTypes().FirstOrDefault(t => t is { IsClass: true, IsAbstract: false } && typeof(IGoiDuLieu).IsAssignableFrom(t));
            return lop is null ? null : (IGoiDuLieu?)Activator.CreateInstance(lop);
        }
        catch (Exception ex) when (ex is IOException or BadImageFormatException or TypeLoadException or MissingMethodException or TargetInvocationException)
        {
            return null;
        }
    }
}
