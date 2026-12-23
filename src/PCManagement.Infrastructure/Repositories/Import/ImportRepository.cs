using Microsoft.EntityFrameworkCore;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Import.Abstractions;
using PCManagement.Application.Import.Models;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.Import;
using PCManagement.Domain.Enums;
using PCManagement.Infrastructure.Persistence;

namespace PCManagement.Infrastructure.Repositories.Import;

/// <summary>Truy cập dữ liệu của module Nhập (IMP).</summary>
public class ImportRepository(IDbContextFactory<AppDbContext> factory) : IImportRepository
{
    public async Task<IReadOnlyList<NhaPhanPhoi>> LayNhaPhanPhoiAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.NhaPhanPhois.AsNoTracking().OrderBy(n => n.TenNPP).ToListAsync(ct);
    }

    public async Task<NhaPhanPhoi> ThemNhaPhanPhoiAsync(string tenNPP, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        if (await db.NhaPhanPhois.AnyAsync(n => n.TenNPP == tenNPP, ct))
            throw new ValidationException($"Đã có nhà phân phối \"{tenNPP}\".");

        var maDaCo = await db.NhaPhanPhois.Select(n => n.MaNPP).ToListAsync(ct);
        var so = maDaCo.Select(m => int.TryParse(m.Replace("NPP", ""), out var x) ? x : 0).DefaultIfEmpty(0).Max() + 1;
        var npp = new NhaPhanPhoi { MaNPP = $"NPP{so:000}", TenNPP = tenNPP };
        db.NhaPhanPhois.Add(npp);
        await db.SaveChangesAsync(ct);
        return npp;
    }

    public async Task<string?> LayMauAnhXaAsync(string maNPP, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.NhaPhanPhois.Where(n => n.MaNPP == maNPP).Select(n => n.MauAnhXaCot).FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<LinhKienDeGhep>> LayLinhKienDeGhepAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.LinhKiens.AsNoTracking()
            .Select(l => new LinhKienDeGhep(l.MaLK, l.PartNumber, l.TenLK, l.MaNhom, l.GiaNhap, l.GiaBan))
            .ToListAsync(ct);
    }

    /// <summary>Ghi toàn bộ lần nhập bằng MỘT lần SaveChanges (EF bọc trong 1 transaction): lỗi giữa chừng thì không ghi gì.</summary>
    public async Task<KetQuaNhap> GhiAsync(GoiGhiNhap goi, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var npp = await db.NhaPhanPhois.FirstOrDefaultAsync(n => n.MaNPP == goi.MaNPP, ct)
                  ?? throw new ValidationException("Nhà phân phối không tồn tại.");

        var bayGio = DateTime.Now;
        var maLan = "LN" + bayGio.ToString("yyyyMMddHHmmssff");
        db.LanNhapFiles.Add(new LanNhapFile
        {
            MaLan = maLan, MaNPP = goi.MaNPP, MaND = goi.MaND, TenFile = TatTen(goi.TenFile), ThoiGian = bayGio,
            SoDongMoi = goi.LinhKienMoi.Count, SoDongDoiGia = goi.CapNhatGia.Count, SoDongLoi = goi.SoDongLoi,
        });

        // Hãng mới
        var hangDaCo = await db.Hangs.Select(h => h.MaHang).ToListAsync(ct);
        foreach (var h in goi.HangMoi.Where(h => !hangDaCo.Contains(h.MaHang))) db.Hangs.Add(h);

        // Cập nhật giá + lịch sử giá (nguồn File, gắn với lần nhập)
        var maCanSua = goi.CapNhatGia.Select(c => c.MaLK).ToList();
        var canSua = await db.LinhKiens.Where(l => maCanSua.Contains(l.MaLK)).ToDictionaryAsync(l => l.MaLK, ct);
        foreach (var c in goi.CapNhatGia)
        {
            if (!canSua.TryGetValue(c.MaLK, out var lk))
                throw new BusinessException($"Linh kiện {c.MaLK} không còn tồn tại – hãy xem trước lại.");

            var doi = false;
            if (lk.GiaNhap != c.GiaNhapMoi)
            {
                db.LichSuGias.Add(LichSu(lk.MaLK, LoaiGia.Nhap, lk.GiaNhap, c.GiaNhapMoi, goi.MaND, maLan, bayGio));
                lk.GiaNhap = c.GiaNhapMoi;
                doi = true;
            }
            if (c.GiaBanMoi is { } giaBan && lk.GiaBan != giaBan)
            {
                db.LichSuGias.Add(LichSu(lk.MaLK, LoaiGia.Ban, lk.GiaBan, giaBan, goi.MaND, maLan, bayGio));
                lk.GiaBan = giaBan;
                doi = true;
            }
            if (doi)
            {
                lk.NgayCapNhatGia = bayGio;
                lk.PhienBan++;
            }
        }

        // Linh kiện mới: sinh mã liên tiếp theo nhóm
        var maDaCo = await db.LinhKiens.Select(l => l.MaLK).ToListAsync(ct);
        var soTiepTheo = new Dictionary<string, int>();
        foreach (var lk in goi.LinhKienMoi)
        {
            var tienTo = MaNhomLinhKien.TienToMa(lk.MaNhom);
            if (!soTiepTheo.TryGetValue(tienTo, out var so))
            {
                so = maDaCo.Where(m => m.StartsWith(tienTo, StringComparison.Ordinal))
                    .Select(m => int.TryParse(m[tienTo.Length..], out var x) ? x : 0).DefaultIfEmpty(0).Max();
            }
            soTiepTheo[tienTo] = ++so;
            lk.MaLK = $"{tienTo}{so:000}";
            db.LinhKiens.Add(lk);
        }

        npp.MauAnhXaCot = goi.MauAnhXaJson;

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new BusinessException("Có linh kiện vừa được sửa ở máy khác – hãy xem trước lại rồi ghi. Không có thay đổi nào được lưu.", ex);
        }
        catch (DbUpdateException ex)
        {
            throw new BusinessException("Không ghi được dữ liệu (có thể PartNumber đã tồn tại). Không có thay đổi nào được lưu.", ex);
        }
        return new KetQuaNhap(maLan, goi.LinhKienMoi.Count, goi.CapNhatGia.Count, goi.SoDongLoi);
    }

    private static string TatTen(string ten) => ten.Length <= 260 ? ten : ten[..260];

    private static LichSuGia LichSu(string maLK, LoaiGia loai, decimal cu, decimal moi, string maND, string maLan, DateTime luc) => new()
    {
        MaLK = maLK, LoaiGia = loai, GiaCu = cu, GiaMoi = moi, Nguon = NguonThayDoiGia.File, MaLan = maLan, MaND = maND,
        NgayThayDoi = luc,
    };
}
