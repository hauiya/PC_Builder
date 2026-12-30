using Microsoft.EntityFrameworkCore;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Application.Settings.Dtos;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.HeThong;

namespace PCManagement.Infrastructure.Persistence.Seed;

/// <summary>
/// Nhận ra linh kiện có sẵn bằng ảnh "mau_&lt;mã linh kiện&gt;.jpg" gắn cho chúng lúc nạp. Linh kiện nhân bản từ chúng có mã khác
/// nên không bị nhầm, dù còn dùng chung ảnh.
/// </summary>
/// <param name="timGoi">Tìm file nạp nhanh; trả về null nếu không có.</param>
public class DuLieuCoSanService(IDbContextFactory<AppDbContext> factory, IImageStorage anh, IBackupService saoLuu,
    INguoiDungHienTai nguoiDung, Func<IGoiDuLieu?> timGoi) : IDuLieuCoSanService
{
    private static readonly string[] NhaPhanPhoiMau = ["Nhà phân phối A (mẫu)", "Nhà phân phối B (mẫu)"];
    /// <summary>Khóa trong bảng CaiDat mà bản 2.x ghi sau khi gắn ảnh mẫu.</summary>
    private const string KhoaDaGanAnh = "DaGanAnhMau";

    private static IQueryable<LinhKien> LinhKienCoSan(AppDbContext db) => db.LinhKiens.Where(l => l.Anh == "mau_" + l.MaLK + ".jpg");

    /// <summary>PhienBan tăng sau mỗi lần sửa. Bản 1 chưa có cột này nên xem thêm ngày đổi giá.</summary>
    private static IQueryable<LinhKien> ConNguyen(AppDbContext db) => LinhKienCoSan(db).Where(l =>
        l.PhienBan == 0 && l.NgayCapNhatGia <= l.NgayTao.AddMinutes(1) && !db.ChiTietBaoGias.Any(c => c.MaLK == l.MaLK));

    // ======================= Nạp nhanh =======================
    public async Task<int> SoNapDuocAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.LinhKiens.AnyAsync(ct) ? 0 : timGoi()?.TaoLinhKien().Count ?? 0;
    }

    public async Task<KetQuaNapNhanh> NapAsync(CancellationToken ct = default)
    {
        var goi = timGoi() ?? throw new BusinessException($"Không tìm thấy file {TimGoiDuLieu.TenFile} cạnh phần mềm, hoặc file không cùng phiên bản.");
        await using var db = await factory.CreateDbContextAsync(ct);
        if (await db.LinhKiens.AnyAsync(ct))
            throw new BusinessException("Danh mục đã có linh kiện nên không nạp nhanh được nữa, để khỏi trùng mã với linh kiện của cửa hàng.");
        KetQuaNapNhanh kq;
        try
        {
            kq = await GhiAsync(db, goi, nguoiDung.MaND, anh.LuuTrongCSDL, ct);
        }
        catch (DbUpdateException ex)
        {
            throw new BusinessException("Có người vừa thêm linh kiện ở máy khác. Chưa nạp gì, hãy mở lại màn Danh mục để xem.", ex);
        }
        ChepAnh(goi, anh.ThuMucAnh);
        return kq;
    }

    /// <summary>Ghi cả gói bằng một lần SaveChanges: lỗi giữa chừng thì không ghi gì.</summary>
    /// <param name="anhTrongCSDL">true để máy khác cùng nối vào CSDL cũng thấy ảnh.</param>
    public static async Task<KetQuaNapNhanh> GhiAsync(AppDbContext db, IGoiDuLieu goi, string maND, bool anhTrongCSDL, CancellationToken ct = default)
    {
        var linhKiens = goi.TaoLinhKien();
        var lichSu = goi.TaoLichSuGia();
        foreach (var l in lichSu) l.MaND = maND;
        var nppDaCo = await db.NhaPhanPhois.Select(n => n.MaNPP).ToListAsync(ct);
        var nppMoi = goi.TaoNhaPhanPhoi().Where(n => !nppDaCo.Contains(n.MaNPP)).ToList();
        db.LinhKiens.AddRange(linhKiens);
        db.LichSuGias.AddRange(lichSu);
        db.NhaPhanPhois.AddRange(nppMoi);

        var tenAnh = linhKiens.Select(l => l.Anh).OfType<string>().Distinct().ToList();
        if (anhTrongCSDL)
        {
            var daCo = await db.AnhLuuTrus.Select(a => a.TenFile).ToListAsync(ct);
            foreach (var ten in tenAnh.Except(daCo))
            {
                using var bo = new MemoryStream();
                await using var nguon = goi.MoAnh(ten);
                if (nguon is null) continue;
                await nguon.CopyToAsync(bo, ct);
                db.AnhLuuTrus.Add(new AnhLuuTru { TenFile = ten, NoiDung = bo.ToArray() });
            }
        }
        await db.SaveChangesAsync(ct);
        return new KetQuaNapNhanh(linhKiens.Count, tenAnh.Count, nppMoi.Count);
    }

    /// <summary>Chép ảnh ra thư mục ảnh của máy này, để lần hiện đầu tiên khỏi tải từng ảnh từ CSDL.</summary>
    public static void ChepAnh(IGoiDuLieu goi, string thuMucAnh)
    {
        try
        {
            Directory.CreateDirectory(thuMucAnh);
            foreach (var ten in goi.TaoLinhKien().Select(l => l.Anh).OfType<string>().Distinct())
            {
                var dich = Path.Combine(thuMucAnh, ten);
                using var nguon = File.Exists(dich) ? null : goi.MoAnh(ten);
                if (nguon is null) continue;
                using var file = File.Create(dich);
                nguon.CopyTo(file);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Thiếu file thì ImageStorageService tải lại từ CSDL khi cần hiện.
        }
    }

    // ======================= Dọn đi =======================
    public async Task<LinhKienCoSan> DemAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return new LinhKienCoSan(await ConNguyen(db).CountAsync(ct), await db.CaiDats.AnyAsync(c => c.Khoa == KhoaDaGanAnh, ct));
    }

    public async Task<KetQuaXoaCoSan> XoaAsync(CancellationToken ct = default)
    {
        var banSaoLuu = await saoLuu.SaoLuuAsync(saoLuu.ThuMucTuDong, ct);

        await using var db = await factory.CreateDbContextAsync(ct);
        var tong = await LinhKienCoSan(db).CountAsync(ct);
        var xoa = await ConNguyen(db).Include(l => ((TanNhiet)l).TanNhietSockets).ToListAsync(ct);
        var ma = xoa.Select(l => l.MaLK).ToList();
        db.LichSuGias.RemoveRange(await db.LichSuGias.Where(l => ma.Contains(l.MaLK)).ToListAsync(ct));
        db.LinhKiens.RemoveRange(xoa);
        db.NhaPhanPhois.RemoveRange(await db.NhaPhanPhois.Where(n => NhaPhanPhoiMau.Contains(n.TenNPP) && !n.LanNhapFiles.Any()).ToListAsync(ct));
        db.CaiDats.RemoveRange(await db.CaiDats.Where(c => c.Khoa == KhoaDaGanAnh).ToListAsync(ct));

        // Ảnh còn được linh kiện khác dùng (bản nhân ra từ linh kiện có sẵn) thì giữ
        var anhCuaChung = xoa.Select(l => l.Anh!).ToList();
        var conDung = await db.LinhKiens.Where(l => anhCuaChung.Contains(l.Anh!) && !ma.Contains(l.MaLK)).Select(l => l.Anh!).ToListAsync(ct);
        var anhBo = anhCuaChung.Except(conDung).ToList();
        var trongCSDL = await db.AnhLuuTrus.Where(a => anhBo.Contains(a.TenFile)).Select(a => a.TenFile).ToListAsync(ct);
        db.AnhLuuTrus.RemoveRange(trongCSDL.Select(t => new AnhLuuTru { TenFile = t }));

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            throw new BusinessException("Có linh kiện vừa được sửa hoặc đưa vào báo giá ở máy khác. Chưa xóa gì, hãy thử lại.", ex);
        }

        foreach (var ten in anhBo) XoaFile(Path.Combine(anh.ThuMucAnh, ten));
        return new KetQuaXoaCoSan(xoa.Count, tong - xoa.Count, banSaoLuu.DuongDan);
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
