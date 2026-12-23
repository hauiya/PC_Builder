using System.Collections.Concurrent;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Infrastructure.Persistence;

namespace PCManagement.Infrastructure.Storage;

/// <summary>
/// Lưu ảnh linh kiện vào thư mục cấu hình "App:ImageFolder" (mặc định %AppData%\PCManagement\Images)
/// và bảng AnhLuuTru. Máy khác chưa có file thì tải từ CSDL về thư mục ảnh của nó trong lần hiển thị đầu.
/// Đặt "App:AnhTrongCSDL" = false để chỉ dùng thư mục (bản chạy thử lưu XML).
/// </summary>
public class ImageStorageService : IImageStorage
{
    private static readonly string[] DuoiHopLe = [".jpg", ".jpeg", ".png", ".bmp", ".gif"];
    private const long KichThuocToiDa = 5 * 1024 * 1024;

    /// <summary>Ảnh vừa tìm không có trong CSDL: tạm không hỏi lại để danh mục không bị chậm.</summary>
    private static readonly TimeSpan ThoiGianNghi = TimeSpan.FromSeconds(30);
    private readonly ConcurrentDictionary<string, DateTime> _khongTimThay = new(StringComparer.OrdinalIgnoreCase);
    private readonly IDbContextFactory<AppDbContext> _factory;

    public ImageStorageService(IConfiguration config, IDbContextFactory<AppDbContext> factory)
    {
        _factory = factory;
        LuuTrongCSDL = !string.Equals(config["App:AnhTrongCSDL"], "false", StringComparison.OrdinalIgnoreCase);
        var cauHinh = config["App:ImageFolder"];
        ThuMucAnh = string.IsNullOrWhiteSpace(cauHinh)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PCManagement", "Images")
            : Environment.ExpandEnvironmentVariables(cauHinh);
    }

    public string ThuMucAnh { get; }
    public bool LuuTrongCSDL { get; }

    public async Task<string> LuuAnhAsync(string duongDanNguon, CancellationToken ct = default)
    {
        var duoi = Path.GetExtension(duongDanNguon).ToLowerInvariant();
        if (!DuoiHopLe.Contains(duoi))
            throw new ValidationException("Chỉ hỗ trợ ảnh .jpg, .png, .bmp, .gif.");
        if (!File.Exists(duongDanNguon))
            throw new ValidationException("Không tìm thấy file ảnh đã chọn.");
        if (new FileInfo(duongDanNguon).Length > KichThuocToiDa)
            throw new ValidationException("Ảnh tối đa 5 MB.");

        Directory.CreateDirectory(ThuMucAnh);
        var tenFile = $"{Guid.NewGuid():N}{duoi}";
        try
        {
            await using var nguon = File.OpenRead(duongDanNguon);
            await using var dich = File.Create(Path.Combine(ThuMucAnh, tenFile));
            await nguon.CopyToAsync(dich, ct);
        }
        catch (IOException ex)
        {
            throw new BusinessException("Không sao chép được ảnh. Hãy đóng chương trình đang mở file rồi thử lại.", ex);
        }

        if (LuuTrongCSDL)
        {
            await using var db = await _factory.CreateDbContextAsync(ct);
            db.AnhLuuTrus.Add(new AnhLuuTru { TenFile = tenFile, NoiDung = await File.ReadAllBytesAsync(Path.Combine(ThuMucAnh, tenFile), ct) });
            await db.SaveChangesAsync(ct);
        }
        return tenFile;
    }

    public string? LayDuongDanDayDu(string? tenFile)
    {
        if (string.IsNullOrWhiteSpace(tenFile)) return null;
        var duongDan = Path.Combine(ThuMucAnh, tenFile);
        if (File.Exists(duongDan)) return duongDan;
        return LuuTrongCSDL && TaiTuCSDL(tenFile, duongDan) ? duongDan : null;
    }

    private bool TaiTuCSDL(string tenFile, string duongDan)
    {
        // Tên file đến từ CSDL dùng chung: chỉ nhận tên trơn, đuôi ảnh, để không ghi ra ngoài thư mục ảnh.
        if (!LaTenFileAnToan(tenFile)) return false;
        if (_khongTimThay.TryGetValue(tenFile, out var luc) && DateTime.UtcNow - luc < ThoiGianNghi) return false;

        var tam = $"{duongDan}.{Guid.NewGuid():N}.tmp";
        try
        {
            using var db = _factory.CreateDbContext();
            var noiDung = db.AnhLuuTrus.AsNoTracking().Where(a => a.TenFile == tenFile).Select(a => a.NoiDung).FirstOrDefault();
            if (noiDung is null)
            {
                _khongTimThay[tenFile] = DateTime.UtcNow;
                return false;
            }
            Directory.CreateDirectory(ThuMucAnh);
            File.WriteAllBytes(tam, noiDung);
            File.Move(tam, duongDan, overwrite: true);
            _khongTimThay.TryRemove(tenFile, out _);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DbException or InvalidOperationException)
        {
            // Thiếu ảnh thì giao diện hiện biểu tượng thay thế, không chặn việc đang làm.
            _khongTimThay[tenFile] = DateTime.UtcNow;
            try { File.Delete(tam); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            return false;
        }
    }

    internal static bool LaTenFileAnToan(string tenFile)
        => tenFile.IndexOfAny(['/', '\\', ':']) < 0 && DuoiHopLe.Contains(Path.GetExtension(tenFile).ToLowerInvariant());
}
