using Microsoft.EntityFrameworkCore;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Recommendation.Abstractions;
using PCManagement.Domain.Entities.Recommendation;
using PCManagement.Infrastructure.Persistence;

namespace PCManagement.Infrastructure.Repositories.Recommendation;

public class HoSoNhuCauRepository(IDbContextFactory<AppDbContext> factory) : IHoSoNhuCauRepository
{
    public async Task<IReadOnlyList<HoSoNhuCau>> LayTatCaAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.HoSoNhuCaus.AsNoTracking().Include(h => h.PhanBoNganSachs).ToListAsync(ct);
    }

    public async Task<HoSoNhuCau?> LayAsync(string maHoSo, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.HoSoNhuCaus.AsNoTracking().Include(h => h.PhanBoNganSachs)
            .FirstOrDefaultAsync(h => h.MaHoSo == maHoSo, ct);
    }

    /// <summary>Lưu hồ sơ và THAY toàn bộ phân bổ ngân sách, trong 1 lần SaveChanges.</summary>
    public async Task LuuAsync(HoSoNhuCau hoSo, bool laThemMoi, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var phanBoMoi = hoSo.PhanBoNganSachs
            .Select(p => new PhanBoNganSach { MaHoSo = hoSo.MaHoSo, MaNhom = p.MaNhom, TyLe = p.TyLe, MucDoUuTien = p.MucDoUuTien })
            .ToList();

        if (laThemMoi)
        {
            db.HoSoNhuCaus.Add(new HoSoNhuCau
            {
                MaHoSo = hoSo.MaHoSo, TenHoSo = hoSo.TenHoSo, MoTa = hoSo.MoTa, CanVGARoi = hoSo.CanVGARoi,
                RAMToiThieuGB = hoSo.RAMToiThieuGB, SSDToiThieuGB = hoSo.SSDToiThieuGB,
                DiemCPUToiThieu = hoSo.DiemCPUToiThieu, DiemVGAToiThieu = hoSo.DiemVGAToiThieu,
                DangDung = hoSo.DangDung, PhanBoNganSachs = phanBoMoi,
            });
        }
        else
        {
            var cu = await db.HoSoNhuCaus.Include(h => h.PhanBoNganSachs).FirstOrDefaultAsync(h => h.MaHoSo == hoSo.MaHoSo, ct)
                     ?? throw new NotFoundException("hồ sơ nhu cầu", hoSo.MaHoSo);
            cu.TenHoSo = hoSo.TenHoSo;
            cu.MoTa = hoSo.MoTa;
            cu.CanVGARoi = hoSo.CanVGARoi;
            cu.RAMToiThieuGB = hoSo.RAMToiThieuGB;
            cu.SSDToiThieuGB = hoSo.SSDToiThieuGB;
            cu.DiemCPUToiThieu = hoSo.DiemCPUToiThieu;
            cu.DiemVGAToiThieu = hoSo.DiemVGAToiThieu;
            cu.DangDung = hoSo.DangDung;
            db.PhanBoNganSachs.RemoveRange(cu.PhanBoNganSachs);
            db.PhanBoNganSachs.AddRange(phanBoMoi);
        }
        await db.SaveChangesAsync(ct);
    }
}
