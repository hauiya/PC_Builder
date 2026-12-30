using System.IO;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Infrastructure.Persistence;

namespace PCAdvisor.Mau;

/// <summary>
/// Gắn ảnh cho linh kiện mẫu. Ảnh nằm trong thư mục AnhMau (nhúng vào file chạy), tên file = mã linh kiện, ví dụ CPU001.jpg.
/// - Chỉ gắn một lần cho mỗi CSDL, nên ảnh người dùng tự đổi hoặc tự xóa không bị ghi đè lại.
/// - Chỉ gắn khi mã và tên còn đúng với dữ liệu mẫu và linh kiện chưa có ảnh.
/// </summary>
public static class AnhMauSeeder
{
    private const string TienToTaiNguyen = "AnhMau.";
    private const string TienToFile = "mau_";
    /// <summary>Khóa trong bảng CaiDat, "1" = đã gắn ảnh cho linh kiện mẫu.</summary>
    private const string KhoaDaGan = "DaGanAnhMau";

    public static async Task GanAnhAsync(AppDbContext db, string thuMucAnh, CancellationToken ct = default)
    {
        var anhMau = DanhSachAnhMau();
        if (anhMau.Count == 0) return;

        if (!await db.CaiDats.AnyAsync(c => c.Khoa == KhoaDaGan, ct))
        {
            var tenMau = DuLieuMauLinhKien.TaoDanhSach().ToDictionary(l => l.MaLK, l => l.TenLK);
            foreach (var lk in await db.LinhKiens.Where(l => l.Anh == null || l.Anh == "").ToListAsync(ct))
            {
                if (anhMau.TryGetValue(lk.MaLK, out var taiNguyen)
                    && tenMau.TryGetValue(lk.MaLK, out var ten) && ten == lk.TenLK)
                {
                    lk.Anh = TenFile(taiNguyen);
                }
            }
            db.CaiDats.Add(new CaiDat { Khoa = KhoaDaGan, GiaTri = "1" });
            await db.SaveChangesAsync(ct);
        }

        await ChepFileAsync(db, thuMucAnh, ct);
    }

    /// <summary>Chép file còn thiếu ra thư mục ảnh (lần đầu, hoặc khi thư mục ảnh bị xóa).</summary>
    private static async Task ChepFileAsync(AppDbContext db, string thuMucAnh, CancellationToken ct)
    {
        var anhMau = DanhSachAnhMau();
        var dangDung = (await db.LinhKiens.Where(l => l.Anh != null && l.Anh.StartsWith(TienToFile))
            .Select(l => l.Anh!).Distinct().ToListAsync(ct)).ToHashSet();
        try
        {
            foreach (var taiNguyen in anhMau.Values.Where(t => dangDung.Contains(TenFile(t))))
            {
                var dich = Path.Combine(thuMucAnh, TenFile(taiNguyen));
                if (File.Exists(dich)) continue;
                Directory.CreateDirectory(thuMucAnh);
                await using var nguon = typeof(AnhMauSeeder).Assembly.GetManifestResourceStream(taiNguyen)!;
                await using var file = File.Create(dich);
                await nguon.CopyToAsync(file, ct);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Thiếu ảnh thì giao diện hiện biểu tượng thay thế, không chặn việc mở ứng dụng.
        }
    }

    /// <summary>Mã linh kiện → tên tài nguyên nhúng.</summary>
    internal static IReadOnlyDictionary<string, string> DanhSachAnhMau() =>
        Assembly.GetExecutingAssembly().GetManifestResourceNames()
            .Where(t => t.StartsWith(TienToTaiNguyen, StringComparison.Ordinal))
            .ToDictionary(t => Path.GetFileNameWithoutExtension(t[TienToTaiNguyen.Length..]), t => t);

    private static string TenFile(string taiNguyen) => TienToFile + taiNguyen[TienToTaiNguyen.Length..];
}
