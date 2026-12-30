using Microsoft.EntityFrameworkCore;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Catalog.Dtos;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Enums;
using PCManagement.Infrastructure.KetNoi;
using PCManagement.Infrastructure.Persistence;

namespace PCManagement.Infrastructure.Repositories.Catalog;

/// <summary>Truy vấn đặc thù của module Danh mục (CAT).</summary>
public class LinhKienRepository(IDbContextFactory<AppDbContext> factory)
    : Repository<LinhKien>(factory), ILinhKienRepository
{
    public async Task<IReadOnlyList<LinhKien>> TimKiemAsync(BoLocLinhKien boLoc, CancellationToken ct = default)
    {
        await using var db = await Factory.CreateDbContextAsync(ct);
        IQueryable<LinhKien> q = db.LinhKiens.AsNoTracking();

        if (!boLoc.BaoGomDaAn) q = q.Where(l => !l.DaAn);
        if (!string.IsNullOrWhiteSpace(boLoc.MaNhom)) q = q.Where(l => l.MaNhom == boLoc.MaNhom);
        if (!string.IsNullOrWhiteSpace(boLoc.MaHang)) q = q.Where(l => l.MaHang == boLoc.MaHang);
        if (boLoc.GiaTu is { } tu) q = q.Where(l => l.GiaBan >= tu);
        if (boLoc.GiaDen is { } den) q = q.Where(l => l.GiaBan <= den);
        if (boLoc.ConHang == true) q = q.Where(l => l.SoLuongTon > 0);
        if (boLoc.ConHang == false) q = q.Where(l => l.SoLuongTon <= 0);

        if (!string.IsNullOrWhiteSpace(boLoc.TuKhoa))
        {
            var tk = boLoc.TuKhoa.Trim();
            q = q.Where(l => l.TenLK.Contains(tk) || l.MaLK.Contains(tk) || (l.PartNumber != null && l.PartNumber.Contains(tk)));
        }

        if (!string.IsNullOrWhiteSpace(boLoc.MaSocket))
        {
            var s = boLoc.MaSocket;
            q = q.Where(l =>
                (l is CPU && ((CPU)l).MaSocket == s) ||
                (l is Mainboard && ((Mainboard)l).MaSocket == s) ||
                (l is TanNhiet && ((TanNhiet)l).TanNhietSockets.Any(t => t.MaSocket == s)));
        }

        if (boLoc.DungLuongGB is { } gb)
        {
            q = q.Where(l =>
                (l is RAM && ((RAM)l).DungLuongGB == gb) ||
                (l is OCung && ((OCung)l).DungLuongGB == gb));
        }

        // Chỉ đọc cột của bảng LinhKien: lấy nguyên entity thì EF phải nối thêm cả 8 bảng thông số
        return await q.OrderBy(l => l.NhomLinhKien!.ThuTu).ThenBy(l => l.GiaBan).Select(l => new LinhKien
        {
            MaLK = l.MaLK, MaNhom = l.MaNhom, MaHang = l.MaHang, PartNumber = l.PartNumber, TenLK = l.TenLK, Anh = l.Anh,
            GiaBan = l.GiaBan, GiaNhap = l.GiaNhap, BaoHanhThang = l.BaoHanhThang, SoLuongTon = l.SoLuongTon,
            ThongSoKhac = l.ThongSoKhac, DaAn = l.DaAn, NgayCapNhatGia = l.NgayCapNhatGia, NgayTao = l.NgayTao, PhienBan = l.PhienBan,
            Hang = new Hang { MaHang = l.MaHang, TenHang = l.Hang!.TenHang },
            NhomLinhKien = new NhomLinhKien { MaNhom = l.MaNhom, TenNhom = l.NhomLinhKien!.TenNhom, ThuTu = l.NhomLinhKien.ThuTu },
        }).ToListAsync(ct);
    }

    public async Task<LinhKien?> LayDayDuAsync(string maLK, CancellationToken ct = default)
    {
        await using var db = await Factory.CreateDbContextAsync(ct);
        return await db.LinhKiens.AsNoTracking()
            .Include(l => l.Hang)
            .Include(l => l.NhomLinhKien)
            .Include(l => ((TanNhiet)l).TanNhietSockets)
            .FirstOrDefaultAsync(l => l.MaLK == maLK, ct);
    }

    /// <summary>Giá trần lớn hơn mức này coi như "không giới hạn" (cột tiền là DECIMAL(18,0)).</summary>
    private const decimal GiaKhongGioiHan = 999_999_999_999_999m;

    public async Task<IReadOnlyList<LinhKien>> LayUngVienAsync(string maNhom, decimal giaToiDa, CancellationToken ct = default)
    {
        await using var db = await Factory.CreateDbContextAsync(ct);
        var q = CuaNhom(db, maNhom).AsNoTracking().Where(l => l.MaNhom == maNhom && !l.DaAn && l.SoLuongTon > 0);

        // decimal.MaxValue không vừa tham số SQL DECIMAL(18,0) → bỏ điều kiện giá thay vì truyền xuống CSDL
        if (giaToiDa < GiaKhongGioiHan) q = q.Where(l => l.GiaBan <= giaToiDa);

        return await q.OrderBy(l => l.GiaBan).ToListAsync(ct);
    }

    /// <summary>Hỏi đúng lớp con của nhóm thì EF chỉ nối bảng LinhKien với một bảng thông số, thay vì cả 8 bảng.</summary>
    private static IQueryable<LinhKien> CuaNhom(AppDbContext db, string maNhom) => maNhom switch
    {
        MaNhomLinhKien.CPU => db.CPUs,
        MaNhomLinhKien.Mainboard => db.Mainboards,
        MaNhomLinhKien.RAM => db.RAMs,
        MaNhomLinhKien.VGA => db.VGAs,
        MaNhomLinhKien.OCung => db.OCungs,
        MaNhomLinhKien.PSU => db.PSUs,
        MaNhomLinhKien.Case => db.Cases,
        MaNhomLinhKien.TanNhiet => db.TanNhiets.Include(t => t.TanNhietSockets),
        _ => db.LinhKiens,
    };

    public async Task<string> ThemMoiAsync(LinhKien linhKien, CancellationToken ct = default)
    {
        for (var lan = 1; ; lan++)
        {
            linhKien.MaLK = await SinhMaMoiAsync(linhKien.MaNhom, ct);
            try
            {
                await AddAsync(linhKien, ct);
                return linhKien.MaLK;
            }
            catch (DbUpdateException ex) when (LoiKetNoi.LaTrungKhoaChinh(ex) && lan < TrungMa.SoLanThu)
            {
                await TrungMa.ChoAsync(ct);   // máy khác vừa lấy mã này → lấy mã kế tiếp
            }
            catch (DbUpdateException ex) when (LoiKetNoi.LaTrungKhoa(ex) && !LoiKetNoi.LaTrungKhoaChinh(ex))
            {
                throw new BusinessException($"PartNumber \"{linhKien.PartNumber}\" vừa được thêm ở máy khác.", ex);
            }
        }
    }

    private async Task<string> SinhMaMoiAsync(string maNhom, CancellationToken ct)
    {
        var tienTo = MaNhomLinhKien.TienToMa(maNhom);
        await using var db = await Factory.CreateDbContextAsync(ct);
        var maDaCo = await db.LinhKiens.Where(l => l.MaLK.StartsWith(tienTo)).Select(l => l.MaLK).ToListAsync(ct);

        var lonNhat = maDaCo
            .Select(m => int.TryParse(m[tienTo.Length..], out var so) ? so : 0)
            .DefaultIfEmpty(0)
            .Max();
        return $"{tienTo}{lonNhat + 1:000}";
    }

    public async Task CapNhatAsync(LinhKien linhKien, string maND, CancellationToken ct = default)
    {
        await using var db = await Factory.CreateDbContextAsync(ct);
        var cu = await db.LinhKiens
                     .Include(l => ((TanNhiet)l).TanNhietSockets)
                     .FirstOrDefaultAsync(l => l.MaLK == linhKien.MaLK, ct)
                 ?? throw new NotFoundException("linh kiện", linhKien.MaLK);
        if (cu.PhienBan != linhKien.PhienBan) throw new XungDotException("Linh kiện");

        var bayGio = DateTime.Now;
        var doiGia = false;
        if (cu.GiaBan != linhKien.GiaBan)
        {
            db.LichSuGias.Add(TaoLichSu(cu.MaLK, LoaiGia.Ban, cu.GiaBan, linhKien.GiaBan, maND, bayGio));
            doiGia = true;
        }
        if (cu.GiaNhap != linhKien.GiaNhap)
        {
            db.LichSuGias.Add(TaoLichSu(cu.MaLK, LoaiGia.Nhap, cu.GiaNhap, linhKien.GiaNhap, maND, bayGio));
            doiGia = true;
        }

        linhKien.PhienBan = cu.PhienBan + 1;
        linhKien.NgayTao = cu.NgayTao;
        linhKien.NgayCapNhatGia = doiGia ? bayGio : cu.NgayCapNhatGia;
        db.Entry(cu).CurrentValues.SetValues(linhKien);

        if (cu is TanNhiet tanCu && linhKien is TanNhiet tanMoi)
        {
            var moi = tanMoi.TanNhietSockets.Select(s => s.MaSocket).ToHashSet();
            foreach (var s in tanCu.TanNhietSockets.Where(s => !moi.Contains(s.MaSocket)).ToList())
                tanCu.TanNhietSockets.Remove(s);
            foreach (var s in moi.Where(s => tanCu.TanNhietSockets.All(x => x.MaSocket != s)))
                tanCu.TanNhietSockets.Add(new TanNhietSocket { MaLK = cu.MaLK, MaSocket = s });
        }

        await LuuAsync(db, ct);
    }

    private static async Task LuuAsync(AppDbContext db, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new XungDotException("Linh kiện", ex);
        }
    }

    public async Task DatTrangThaiAnAsync(string maLK, bool an, CancellationToken ct = default)
    {
        await using var db = await Factory.CreateDbContextAsync(ct);
        var lk = await db.LinhKiens.FirstOrDefaultAsync(l => l.MaLK == maLK, ct)
                 ?? throw new NotFoundException("linh kiện", maLK);
        lk.DaAn = an;
        lk.PhienBan++;
        await LuuAsync(db, ct);
    }

    public async Task<IReadOnlyList<LichSuGia>> LayLichSuGiaAsync(string maLK, CancellationToken ct = default)
    {
        await using var db = await Factory.CreateDbContextAsync(ct);
        return await db.LichSuGias.AsNoTracking()
            .Where(l => l.MaLK == maLK)
            .OrderByDescending(l => l.NgayThayDoi)
            .ToListAsync(ct);
    }

    private static LichSuGia TaoLichSu(string maLK, LoaiGia loai, decimal cu, decimal moi, string maND, DateTime luc) => new()
    {
        MaLK = maLK, LoaiGia = loai, GiaCu = cu, GiaMoi = moi, Nguon = NguonThayDoiGia.Tay, MaND = maND, NgayThayDoi = luc,
    };
}
