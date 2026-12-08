using System.Globalization;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Quotation.Dtos;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Application.Settings.Dtos;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.HeThong;

namespace PCManagement.Application.Settings.Services;

/// <summary>Đọc / ghi bảng CaiDat (khóa – giá trị). Logo lưu bằng IImageStorage.</summary>
public class CaiDatService(IRepository<CaiDat> repo, IImageStorage anh) : ICaiDatService
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public async Task<CaiDatCuaHangDto> LayAsync(CancellationToken ct = default)
    {
        var ds = (await repo.GetAllAsync(ct).ConfigureAwait(false)).ToDictionary(c => c.Khoa, c => c.GiaTri);
        string Chu(string khoa) => ds.GetValueOrDefault(khoa) ?? "";
        decimal So(string khoa, decimal macDinh) => decimal.TryParse(ds.GetValueOrDefault(khoa), NumberStyles.Number, Inv, out var v) ? v : macDinh;

        return new CaiDatCuaHangDto
        {
            TenCuaHang = Chu(KhoaCaiDat.TenCuaHang),
            DiaChi = Chu(KhoaCaiDat.DiaChi),
            SoDienThoai = Chu(KhoaCaiDat.SoDienThoai),
            Logo = string.IsNullOrWhiteSpace(Chu(KhoaCaiDat.Logo)) ? null : Chu(KhoaCaiDat.Logo),
            TyLeCaoCap = So(KhoaCaiDat.TyLeCaoCap, 30),
            HeSoDuPhongNguon = So(KhoaCaiDat.HeSoDuPhongNguon, 1.3m),
            ThueVAT = So(KhoaCaiDat.ThueVAT, 10),
            HieuLucBaoGiaNgay = (int)So(KhoaCaiDat.HieuLucBaoGiaNgay, 7),
        };
    }

    public async Task LuuAsync(CaiDatCuaHangDto dto, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(dto.TenCuaHang)) throw new ValidationException("Chưa nhập tên cửa hàng.");
        if (dto.TyLeCaoCap is < 20 or > 30) throw new ValidationException("Mức Nâng cấp đắt hơn Khuyến nghị phải từ 20 đến 30%.");
        if (dto.HeSoDuPhongNguon is < 1 or > 3) throw new ValidationException("Hệ số dự phòng nguồn phải từ 1 đến 3.");
        if (dto.ThueVAT is < 0 or > 100) throw new ValidationException("Thuế VAT phải từ 0 đến 100%.");
        if (dto.HieuLucBaoGiaNgay is < 1 or > 365) throw new ValidationException("Hiệu lực báo giá phải từ 1 đến 365 ngày.");

        var giaTri = new Dictionary<string, string>
        {
            [KhoaCaiDat.TenCuaHang] = dto.TenCuaHang.Trim(),
            [KhoaCaiDat.DiaChi] = dto.DiaChi?.Trim() ?? "",
            [KhoaCaiDat.SoDienThoai] = dto.SoDienThoai?.Trim() ?? "",
            [KhoaCaiDat.Logo] = dto.Logo ?? "",
            [KhoaCaiDat.TyLeCaoCap] = dto.TyLeCaoCap.ToString(Inv),
            [KhoaCaiDat.HeSoDuPhongNguon] = dto.HeSoDuPhongNguon.ToString(Inv),
            [KhoaCaiDat.ThueVAT] = dto.ThueVAT.ToString(Inv),
            [KhoaCaiDat.HieuLucBaoGiaNgay] = dto.HieuLucBaoGiaNgay.ToString(Inv),
        };
        var daCo = (await repo.GetAllAsync(ct).ConfigureAwait(false)).Select(c => c.Khoa).ToHashSet();
        foreach (var (khoa, gt) in giaTri)
        {
            var cd = new CaiDat { Khoa = khoa, GiaTri = gt };
            if (daCo.Contains(khoa)) await repo.UpdateAsync(cd, ct).ConfigureAwait(false);
            else await repo.AddAsync(cd, ct).ConfigureAwait(false);
        }
    }

    /// <summary>Thông tin in trên báo giá (logo là đường dẫn đầy đủ, null nếu chưa có).</summary>
    public async Task<ThongTinCuaHangDto> LayThongTinInAsync(CancellationToken ct = default)
    {
        var cd = await LayAsync(ct).ConfigureAwait(false);
        return new ThongTinCuaHangDto(cd.TenCuaHang, cd.DiaChi, cd.SoDienThoai, anh.LayDuongDanDayDu(cd.Logo));
    }
}
