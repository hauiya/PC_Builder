using Microsoft.Extensions.Configuration;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Common.Exceptions;

namespace PCManagement.Infrastructure.Storage;

/// <summary>Lưu ảnh linh kiện vào thư mục cấu hình "App:ImageFolder" (mặc định %AppData%\PCManagement\Images).</summary>
public class ImageStorageService : IImageStorage
{
    private static readonly string[] DuoiHopLe = [".jpg", ".jpeg", ".png", ".bmp", ".gif"];
    private const long KichThuocToiDa = 5 * 1024 * 1024;

    public ImageStorageService(IConfiguration config)
    {
        var cauHinh = config["App:ImageFolder"];
        ThuMucAnh = string.IsNullOrWhiteSpace(cauHinh)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PCManagement", "Images")
            : Environment.ExpandEnvironmentVariables(cauHinh);
    }

    public string ThuMucAnh { get; }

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
        return tenFile;
    }

    public string? LayDuongDanDayDu(string? tenFile)
    {
        if (string.IsNullOrWhiteSpace(tenFile)) return null;
        var duongDan = Path.Combine(ThuMucAnh, tenFile);
        return File.Exists(duongDan) ? duongDan : null;
    }
}
