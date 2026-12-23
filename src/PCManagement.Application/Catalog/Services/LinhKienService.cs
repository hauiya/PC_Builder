using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Catalog.Dtos;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Catalog.Services;

/// <summary>Nghiệp vụ module Danh mục (CAT).</summary>
public class LinhKienService(
    ILinhKienRepository repo,
    IRepository<NhomLinhKien> nhomRepo,
    IRepository<Hang> hangRepo,
    IImageStorage anh,
    INguoiDungHienTai nguoiDung) : ILinhKienService
{
    public async Task<IReadOnlyList<LinhKienDto>> TimKiemAsync(BoLocLinhKien boLoc, CancellationToken ct = default)
    {
        var ds = await repo.TimKiemAsync(boLoc, ct).ConfigureAwait(false);
        return ds.Select(l => new LinhKienDto(
                l.MaLK, l.TenLK, l.MaNhom, l.Hang?.TenHang ?? l.MaHang, anh.LayDuongDanDayDu(l.Anh),
                l.GiaBan, l.SoLuongTon, l.BaoHanhThang, l.DaAn, l.NgayCapNhatGia, l.NhomLinhKien?.TenNhom))
            .ToList();
    }

    public async Task<LinhKienChiTietDto?> LayChiTietAsync(string maLK, CancellationToken ct = default)
    {
        var lk = await repo.LayDayDuAsync(maLK, ct).ConfigureAwait(false);
        return lk is null ? null : SangDto(lk);
    }

    public async Task<IReadOnlyList<LichSuGiaDto>> LayLichSuGiaAsync(string maLK, CancellationToken ct = default)
    {
        var ds = await repo.LayLichSuGiaAsync(maLK, ct).ConfigureAwait(false);
        return ds.Select(l => new LichSuGiaDto(
                l.NgayThayDoi,
                l.LoaiGia == LoaiGia.Ban ? "Giá bán" : "Giá nhập",
                l.GiaCu, l.GiaMoi,
                l.Nguon == NguonThayDoiGia.File ? "Nhập file" : "Sửa tay"))
            .ToList();
    }

    public Task<IReadOnlyList<LinhKien>> LayUngVienAsync(string maNhom, decimal giaToiDa, CancellationToken ct = default)
        => repo.LayUngVienAsync(maNhom, giaToiDa, ct);

    public async Task<string> ThemAsync(LinhKienChiTietDto dto, CancellationToken ct = default)
    {
        await KiemTraAsync(dto, laThemMoi: true, ct).ConfigureAwait(false);

        var lk = ThongSoMapper.TaoEntity(dto);
        lk.NgayTao = DateTime.Now;
        lk.NgayCapNhatGia = DateTime.Now;
        dto.MaLK = await repo.ThemMoiAsync(lk, ct).ConfigureAwait(false);
        return dto.MaLK;
    }

    public async Task SuaAsync(LinhKienChiTietDto dto, CancellationToken ct = default)
    {
        var cu = await repo.LayDayDuAsync(dto.MaLK, ct).ConfigureAwait(false)
                 ?? throw new NotFoundException("linh kiện", dto.MaLK);
        if (cu.MaNhom != dto.MaNhom)
            throw new ValidationException("Không được đổi nhóm của linh kiện đã có. Hãy nhân bản sang nhóm mới.");

        await KiemTraAsync(dto, laThemMoi: false, ct).ConfigureAwait(false);
        var moi = ThongSoMapper.TaoEntity(dto);
        moi.PhienBan = dto.PhienBan;
        await repo.CapNhatAsync(moi, nguoiDung.MaND, ct).ConfigureAwait(false);
    }

    public async Task AnAsync(string maLK, bool an = true, CancellationToken ct = default)
    {
        if (!await repo.ExistsAsync(l => l.MaLK == maLK, ct).ConfigureAwait(false))
            throw new NotFoundException("linh kiện", maLK);
        await repo.DatTrangThaiAnAsync(maLK, an, ct).ConfigureAwait(false);
    }

    /// <summary>Nhân bản nhanh khi có đời sản phẩm mới: giữ thông số, bỏ PartNumber, tồn kho = 0.</summary>
    public async Task<string> NhanBanAsync(string maLK, CancellationToken ct = default)
    {
        var goc = await repo.LayDayDuAsync(maLK, ct).ConfigureAwait(false)
                  ?? throw new NotFoundException("linh kiện", maLK);

        var dto = SangDto(goc);
        dto.TenLK = goc.TenLK + " (bản sao)";
        dto.PartNumber = null;
        dto.SoLuongTon = 0;
        dto.DaAn = false;
        return await ThemAsync(dto, ct).ConfigureAwait(false);
    }

    private LinhKienChiTietDto SangDto(LinhKien lk) => new()
    {
        MaLK = lk.MaLK, MaNhom = lk.MaNhom, MaHang = lk.MaHang, PartNumber = lk.PartNumber, TenLK = lk.TenLK,
        Anh = lk.Anh, GiaBan = lk.GiaBan, GiaNhap = lk.GiaNhap, BaoHanhThang = lk.BaoHanhThang,
        SoLuongTon = lk.SoLuongTon, ThongSoKhac = lk.ThongSoKhac, DaAn = lk.DaAn,
        ThongSo = ThongSoMapper.DocThongSo(lk), PhienBan = lk.PhienBan,
        AnhHienThi = anh.LayDuongDanDayDu(lk.Anh), TenHang = lk.Hang?.TenHang, TenNhom = lk.NhomLinhKien?.TenNhom,
        NgayCapNhatGia = lk.NgayCapNhatGia,
    };

    private async Task KiemTraAsync(LinhKienChiTietDto dto, bool laThemMoi, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.TenLK))
            throw new ValidationException("Chưa nhập tên linh kiện.");
        if (dto.TenLK.Trim().Length > 200)
            throw new ValidationException("Tên linh kiện tối đa 200 ký tự.");
        if (dto.GiaBan < 0 || dto.GiaNhap < 0)
            throw new ValidationException("Giá bán và giá nhập không được âm.");
        if (dto.BaoHanhThang < 0 || dto.SoLuongTon < 0)
            throw new ValidationException("Bảo hành và số lượng tồn không được âm.");
        if (!await nhomRepo.ExistsAsync(n => n.MaNhom == dto.MaNhom, ct).ConfigureAwait(false))
            throw new ValidationException("Chưa chọn nhóm linh kiện.");
        if (!await hangRepo.ExistsAsync(h => h.MaHang == dto.MaHang, ct).ConfigureAwait(false))
            throw new ValidationException("Chưa chọn hãng sản xuất.");

        if (!string.IsNullOrWhiteSpace(dto.PartNumber))
        {
            var pn = dto.PartNumber.Trim();
            var maLK = laThemMoi ? null : dto.MaLK;
            if (await repo.ExistsAsync(l => l.PartNumber == pn && l.MaLK != maLK, ct).ConfigureAwait(false))
                throw new ValidationException($"PartNumber \"{pn}\" đã có ở linh kiện khác.");
        }
    }
}
