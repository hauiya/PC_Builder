using Microsoft.EntityFrameworkCore;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Application.Settings.Dtos;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.HeThong;

namespace PCManagement.Infrastructure.Persistence.Seed;

/// <summary>
/// Nhận ra linh kiện mẫu bằng ảnh "mau_&lt;mã linh kiện&gt;.jpg" mà bản 2.x gắn cho chúng. Linh kiện nhân bản từ mẫu có mã khác
/// nên không bị nhầm, dù còn dùng chung ảnh.
/// </summary>
public class DuLieuMauService(IDbContextFactory<AppDbContext> factory, IImageStorage anh, IBackupService saoLuu) : IDuLieuMauService
{
    private static readonly string[] NhaPhanPhoiMau = ["Nhà phân phối A (mẫu)", "Nhà phân phối B (mẫu)"];
    /// <summary>Khóa trong bảng CaiDat mà bản 2.x ghi sau khi gắn ảnh mẫu.</summary>
    private const string KhoaDaGanAnh = "DaGanAnhMau";

    private static IQueryable<LinhKien> LinhKienMau(AppDbContext db) => db.LinhKiens.Where(l => l.Anh == "mau_" + l.MaLK + ".jpg");

    /// <summary>PhienBan tăng sau mỗi lần sửa. Bản 1 chưa có cột này nên xem thêm ngày đổi giá.</summary>
    private static IQueryable<LinhKien> ConNguyen(AppDbContext db) => LinhKienMau(db).Where(l =>
        l.PhienBan == 0 && l.NgayCapNhatGia <= l.NgayTao.AddMinutes(1) && !db.ChiTietBaoGias.Any(c => c.MaLK == l.MaLK));

    public async Task<int> DemAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await ConNguyen(db).CountAsync(ct);
    }

    public async Task<KetQuaXoaMau> XoaAsync(CancellationToken ct = default)
    {
        var banSaoLuu = await saoLuu.SaoLuuAsync(saoLuu.ThuMucTuDong, ct);

        await using var db = await factory.CreateDbContextAsync(ct);
        var tong = await LinhKienMau(db).CountAsync(ct);
        var xoa = await ConNguyen(db).Include(l => ((TanNhiet)l).TanNhietSockets).ToListAsync(ct);
        var ma = xoa.Select(l => l.MaLK).ToList();
        db.LichSuGias.RemoveRange(await db.LichSuGias.Where(l => ma.Contains(l.MaLK)).ToListAsync(ct));
        db.LinhKiens.RemoveRange(xoa);
        db.NhaPhanPhois.RemoveRange(await db.NhaPhanPhois.Where(n => NhaPhanPhoiMau.Contains(n.TenNPP) && !n.LanNhapFiles.Any()).ToListAsync(ct));
        db.CaiDats.RemoveRange(await db.CaiDats.Where(c => c.Khoa == KhoaDaGanAnh).ToListAsync(ct));

        // Ảnh mẫu còn được linh kiện khác dùng (bản nhân ra từ mẫu) thì giữ
        var anhMau = xoa.Select(l => l.Anh!).ToList();
        var conDung = await db.LinhKiens.Where(l => anhMau.Contains(l.Anh!) && !ma.Contains(l.MaLK)).Select(l => l.Anh!).ToListAsync(ct);
        var anhBo = anhMau.Except(conDung).ToList();
        var trongCSDL = await db.AnhLuuTrus.Where(a => anhBo.Contains(a.TenFile)).Select(a => a.TenFile).ToListAsync(ct);
        db.AnhLuuTrus.RemoveRange(trongCSDL.Select(t => new AnhLuuTru { TenFile = t }));

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            throw new BusinessException("Có linh kiện mẫu vừa được sửa hoặc đưa vào báo giá ở máy khác. Chưa xóa gì, hãy thử lại.", ex);
        }

        foreach (var ten in anhBo) XoaFile(Path.Combine(anh.ThuMucAnh, ten));
        return new KetQuaXoaMau(xoa.Count, tong - xoa.Count, banSaoLuu.DuongDan);
    }

    private static void XoaFile(string duongDan)
    {
        try
        {
            File.Delete(duongDan);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // File thừa không ảnh hưởng gì, vì không còn linh kiện nào trỏ tới.
        }
    }
}
