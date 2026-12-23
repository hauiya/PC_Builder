using Microsoft.EntityFrameworkCore;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Quotation.Abstractions;
using PCManagement.Domain.Entities.Quotation;
using PCManagement.Domain.Enums;
using PCManagement.Infrastructure.KetNoi;
using PCManagement.Infrastructure.Persistence;

namespace PCManagement.Infrastructure.Repositories.Quotation;

/// <summary>Truy cập dữ liệu báo giá (QUO).</summary>
public class BaoGiaRepository(IDbContextFactory<AppDbContext> factory) : IBaoGiaRepository
{
    public async Task<BaoGia?> LayAsync(string maBG, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.BaoGias.AsNoTracking()
            .Include(b => b.KhachHang)
            .Include(b => b.NguoiDung)
            .Include(b => b.ChiTietBaoGias).ThenInclude(c => c.LinhKien)
            .FirstOrDefaultAsync(b => b.MaBG == maBG, ct);
    }

    public async Task<IReadOnlyList<BaoGia>> TimKiemAsync(string? khach, string? soDienThoai, DateTime? ngay, int toiDa,
        CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var q = db.BaoGias.AsNoTracking().Include(b => b.KhachHang).Include(b => b.NguoiDung).Include(b => b.ChiTietBaoGias).AsQueryable();
        if (!string.IsNullOrWhiteSpace(khach))
        {
            var tk = khach.Trim();
            q = q.Where(b => b.KhachHang!.HoTen.Contains(tk) || b.SoBaoGia.Contains(tk));
        }
        if (!string.IsNullOrWhiteSpace(soDienThoai))
        {
            var sdt = soDienThoai.Trim();
            q = q.Where(b => b.KhachHang!.SoDienThoai != null && b.KhachHang.SoDienThoai.Contains(sdt));
        }
        if (ngay is { } n)
        {
            var tu = n.Date;
            var den = tu.AddDays(1);
            q = q.Where(b => b.NgayBaoGia >= tu && b.NgayBaoGia < den);
        }
        return await q.OrderByDescending(b => b.NgayBaoGia).Take(toiDa).ToListAsync(ct);
    }

    public async Task<KhachHang?> TimKhachHangAsync(string soDienThoai, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.KhachHangs.AsNoTracking().FirstOrDefaultAsync(k => k.SoDienThoai == soDienThoai, ct);
    }

    public async Task<string> LuuAsync(BaoGia baoGia, KhachHang khachHang, CancellationToken ct = default)
    {
        // Hai máy cùng lưu báo giá mới có thể sinh ra cùng một mã → máy lưu sau lấy số kế tiếp rồi lưu lại.
        var laMoi = string.IsNullOrEmpty(baoGia.MaBG);
        for (var lan = 1; ; lan++)
        {
            try
            {
                return await LuuMotLanAsync(baoGia, khachHang, ct);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                throw new XungDotException("Báo giá", ex);
            }
            catch (DbUpdateException ex) when (LoiKetNoi.LaTrungKhoa(ex) && lan < TrungMa.SoLanThu)
            {
                if (laMoi) baoGia.MaBG = baoGia.SoBaoGia = "";
                baoGia.KhachHang = null;
                await TrungMa.ChoAsync(ct);
            }
        }
    }

    private async Task<string> LuuMotLanAsync(BaoGia baoGia, KhachHang khachHang, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        // ---- Khách hàng: tìm theo mã, rồi theo SĐT; không có thì thêm mới ----
        KhachHang? kh = null;
        if (!string.IsNullOrEmpty(khachHang.MaKH)) kh = await db.KhachHangs.FirstOrDefaultAsync(k => k.MaKH == khachHang.MaKH, ct);
        if (kh is null && khachHang.SoDienThoai is { } sdt) kh = await db.KhachHangs.FirstOrDefaultAsync(k => k.SoDienThoai == sdt, ct);
        if (kh is null)
        {
            var maDaCo = await db.KhachHangs.Select(k => k.MaKH).ToListAsync(ct);
            var so = maDaCo.Select(m => int.TryParse(m.Replace("KH", ""), out var x) ? x : 0).DefaultIfEmpty(0).Max() + 1;
            kh = new KhachHang { MaKH = $"KH{so:0000}" };
            db.KhachHangs.Add(kh);
        }
        kh.HoTen = khachHang.HoTen;
        kh.SoDienThoai = khachHang.SoDienThoai ?? kh.SoDienThoai;
        kh.Email = khachHang.Email ?? kh.Email;
        kh.DiaChi = khachHang.DiaChi ?? kh.DiaChi;
        baoGia.MaKH = kh.MaKH;

        if (string.IsNullOrEmpty(baoGia.MaBG))
        {
            // ---- Báo giá mới: BG + ngày + số thứ tự trong ngày ----
            var ngay = baoGia.NgayBaoGia.ToString("yyyyMMdd");
            var tienTo = "BG" + ngay;
            var maTrongNgay = await db.BaoGias.Where(b => b.MaBG.StartsWith(tienTo)).Select(b => b.MaBG).ToListAsync(ct);
            var stt = maTrongNgay.Select(m => int.TryParse(m[tienTo.Length..], out var x) ? x : 0).DefaultIfEmpty(0).Max() + 1;
            baoGia.MaBG = $"{tienTo}{stt:000}";
            baoGia.SoBaoGia = $"BG-{ngay}-{stt:000}";
            foreach (var c in baoGia.ChiTietBaoGias) c.MaBG = baoGia.MaBG;
            db.BaoGias.Add(baoGia);
        }
        else
        {
            var cu = await db.BaoGias.Include(b => b.ChiTietBaoGias).FirstOrDefaultAsync(b => b.MaBG == baoGia.MaBG, ct)
                     ?? throw new NotFoundException("báo giá", baoGia.MaBG);
            if (cu.PhienBan != baoGia.PhienBan) throw new XungDotException("Báo giá");
            cu.PhienBan++;
            cu.MaKH = baoGia.MaKH;
            cu.MaHoSo = baoGia.MaHoSo;
            cu.MucCauHinh = baoGia.MucCauHinh;
            cu.NgayBaoGia = baoGia.NgayBaoGia;
            cu.HieuLucDen = baoGia.HieuLucDen;
            cu.BaoHanhDen = baoGia.BaoHanhDen;
            cu.ChietKhau = baoGia.ChietKhau;
            cu.ThueVAT = baoGia.ThueVAT;
            cu.TrangThai = baoGia.TrangThai;
            cu.GhiChu = baoGia.GhiChu;
            cu.TongTien = baoGia.TongTien;
            db.ChiTietBaoGias.RemoveRange(cu.ChiTietBaoGias);
            foreach (var c in baoGia.ChiTietBaoGias)
            {
                c.MaBG = cu.MaBG;
                db.ChiTietBaoGias.Add(c);
            }
        }

        await db.SaveChangesAsync(ct);
        return baoGia.MaBG;
    }

    public async Task DoiTrangThaiAsync(string maBG, TrangThaiBaoGia moi, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var bg = await db.BaoGias.FirstOrDefaultAsync(b => b.MaBG == maBG, ct) ?? throw new NotFoundException("báo giá", maBG);
        bg.TrangThai = moi;
        bg.PhienBan++;
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new XungDotException("Báo giá", ex);
        }
    }
}
