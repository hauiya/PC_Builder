using System.Globalization;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Compatibility.Abstractions;
using PCManagement.Application.Compatibility.Models;
using PCManagement.Application.Recommendation.Abstractions;
using PCManagement.Application.Recommendation.Dtos;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Domain.Entities.Recommendation;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Recommendation.Services;

/// <summary>Đề xuất cấu hình 3 mức (REC). Nạp dữ liệu rồi giao cho <see cref="BoChonLinhKien"/>.</summary>
public class RecommendationService(
    ILinhKienService linhKienService,
    IHoSoNhuCauService hoSoService,
    IBoiCanhKiemTraProvider boiCanhProvider,
    ICompatibilityEngine engine,
    IRepository<CaiDat> caiDatRepo) : IRecommendationService
{
    private static readonly string[] CacNhom =
    [
        MaNhomLinhKien.CPU, MaNhomLinhKien.Mainboard, MaNhomLinhKien.RAM, MaNhomLinhKien.VGA,
        MaNhomLinhKien.OCung, MaNhomLinhKien.PSU, MaNhomLinhKien.Case, MaNhomLinhKien.TanNhiet,
    ];

    public async Task<KetQuaDeXuat> DeXuatAsync(YeuCauDeXuat yeuCau, CancellationToken ct = default)
    {
        if (yeuCau.NganSach <= 0) throw new ValidationException("Ngân sách phải lớn hơn 0.");
        if (yeuCau.NganSach > 10_000_000_000m) throw new ValidationException("Ngân sách quá lớn.");

        var hoSo = await hoSoService.LayAsync(yeuCau.MaHoSo, ct).ConfigureAwait(false)
                   ?? throw new ValidationException("Chưa chọn nhu cầu sử dụng.");
        var phanMems = (await hoSoService.LayPhanMemAsync(ct).ConfigureAwait(false))
            .Where(p => yeuCau.DanhSachMaPhanMem.Contains(p.MaPM)).ToList();
        var yc = BoTinhYeuCau.Gop(hoSo, phanMems);

        var ungVien = new Dictionary<string, IReadOnlyList<LinhKien>>();
        foreach (var nhom in CacNhom)
            ungVien[nhom] = await linhKienService.LayUngVienAsync(nhom, decimal.MaxValue, ct).ConfigureAwait(false);

        var boiCanh = await boiCanhProvider.LayAsync(hoSo.MaHoSo, ct).ConfigureAwait(false);
        var tyLeCaoCap = await LayTyLeCaoCapAsync(ct).ConfigureAwait(false);
        var nganSachCaoCap = Math.Round(yeuCau.NganSach * (1 + tyLeCaoCap / 100m), 0);

        // Thử nhiều tổ hợp tốn CPU → chạy nền để giao diện không đơ
        return await Task.Run(() =>
        {
            var bo = new BoChonLinhKien(ungVien, yc, engine, boiCanh);
            var toiThieu = bo.TimReNhat();
            if (toiThieu is null)
            {
                return new KetQuaDeXuat
                {
                    DuNganSach = false,
                    ThongBao = "Kho chưa có đủ linh kiện tương thích đáp ứng yêu cầu của nhu cầu này " +
                               "(kiểm tra linh kiện đang ẩn / hết hàng, hoặc giảm yêu cầu trong hồ sơ nhu cầu).",
                };
            }

            if (toiThieu.TongTien > yeuCau.NganSach)
            {
                // Mục 3.4: không ép ra cấu hình kém – báo số tiền thiếu và đưa cấu hình rẻ nhất để khách cân nhắc
                return new KetQuaDeXuat
                {
                    DuNganSach = false,
                    SoTienThieu = toiThieu.TongTien - yeuCau.NganSach,
                    ToiThieu = toiThieu,
                    NganSachCaoCap = nganSachCaoCap,
                };
            }

            return new KetQuaDeXuat
            {
                DuNganSach = true,
                ToiThieu = toiThieu,
                KhuyenNghi = bo.TimTotNhat(yeuCau.NganSach, MucCauHinh.KhuyenNghi),
                CaoCap = bo.TimTotNhat(nganSachCaoCap, MucCauHinh.CaoCap),
                NganSachCaoCap = nganSachCaoCap,
            };
        }, ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<LuaChonThayThe>> LayDanhSachThayTheAsync(CauHinh cauHinh, string maNhom, string? maHoSo,
        CancellationToken ct = default)
    {
        var ungVien = await linhKienService.LayUngVienAsync(maNhom, decimal.MaxValue, ct).ConfigureAwait(false);
        var boiCanh = await boiCanhProvider.LayAsync(maHoSo, ct).ConfigureAwait(false);
        var giaHienTai = cauHinh.TinhTongTien();

        return ungVien.Select(lk =>
            {
                var thu = cauHinh.SaoChep();
                BoChonLinhKien.DatNhom(thu, maNhom, lk);
                var lienQuan = engine.KiemTra(thu, boiCanh).Where(k => k.LienQuan(maNhom)).ToList();
                var mucDo = lienQuan.Count == 0 ? MucDoLoi.Hop : lienQuan.Max(k => k.MucDo);
                var lyDo = lienQuan.Count == 0 ? null : string.Join("\n", lienQuan.Select(k => $"[{k.MaQuyTac}] {k.LyDo}"));
                return new LuaChonThayThe(lk, mucDo, lyDo, thu.TinhTongTien() - giaHienTai);
            })
            .OrderBy(l => l.MucDo)
            .ThenBy(l => l.LinhKien.GiaBan)
            .ToList();
    }

    public async Task<PhuongAn> DanhGiaAsync(CauHinh cauHinh, string? maHoSo, CancellationToken ct = default)
    {
        var boiCanh = await boiCanhProvider.LayAsync(maHoSo, ct).ConfigureAwait(false);
        return new PhuongAn { Muc = cauHinh.Muc, CauHinh = cauHinh, KetQuaKiemTra = engine.KiemTra(cauHinh, boiCanh) };
    }

    private async Task<decimal> LayTyLeCaoCapAsync(CancellationToken ct)
    {
        var giaTri = (await caiDatRepo.GetByIdAsync([KhoaCaiDat.TyLeCaoCap], ct).ConfigureAwait(false))?.GiaTri;
        return decimal.TryParse(giaTri, NumberStyles.Number, CultureInfo.InvariantCulture, out var t) && t is >= 0 and <= 200 ? t : 30m;
    }
}
