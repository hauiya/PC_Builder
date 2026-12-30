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

/// <summary>Đề xuất cấu hình 2 phương án Khuyến nghị / Nâng cấp (REC). Nạp dữ liệu rồi giao cho <see cref="BoChonLinhKien"/>.</summary>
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
        var tyLeNangCap = await LayTyLeNangCapAsync(ct).ConfigureAwait(false);
        var nganSach = yeuCau.NganSach;

        // Thử nhiều tổ hợp tốn CPU → chạy nền để giao diện không đơ
        return await Task.Run(() =>
        {
            var bo = new BoChonLinhKien(ungVien, yc, engine, boiCanh);
            var reNhat = bo.TimReNhat();
            if (reNhat is null)
            {
                return new KetQuaDeXuat
                {
                    DuNganSach = false,
                    NganSach = nganSach,
                    ThongBao = LyDoKhongRaCauHinh(bo.ConThieu()),
                };
            }

            if (reNhat.TongTien > nganSach)
            {
                // Mục 3.4: không ép ra cấu hình kém – không có Khuyến nghị; cột Nâng cấp là cấu hình rẻ nhất
                // đạt yêu cầu, kèm số tiền khách cần thêm.
                return new KetQuaDeXuat
                {
                    DuNganSach = false,
                    NganSach = nganSach,
                    SoTienThieu = reNhat.TongTien - nganSach,
                    NangCap = bo.TaoPhuongAn(reNhat.CauHinh, MucCauHinh.CaoCap, reNhat.TongTien),
                };
            }

            // Khuyến nghị: tổng ≤ ngân sách, tận dụng sát ngân sách
            var khuyenNghi = bo.TimTotNhat(nganSach, MucCauHinh.KhuyenNghi)!;

            // Nâng cấp: ngân sách = Khuyến nghị + tỷ lệ (20–30%), phải mạnh/đắt hơn Khuyến nghị rõ ràng
            var nganSachNangCap = Math.Round(khuyenNghi.TongTien * (1 + tyLeNangCap / 100m), 0);
            var nangCap = bo.TimTotNhat(nganSachNangCap, MucCauHinh.CaoCap);
            string? thongBaoNangCap = null;
            if (nangCap is null || nangCap.TongTien <= khuyenNghi.TongTien || nangCap.TongDiem < khuyenNghi.TongDiem
                || BoChonLinhKien.GiongNhau(nangCap.CauHinh, khuyenNghi.CauHinh))
            {
                nangCap = null;
                thongBaoNangCap = "Kho chưa có linh kiện nào tốt hơn cấu hình Khuyến nghị để nâng cấp.";
            }

            return new KetQuaDeXuat
            {
                DuNganSach = true,
                NganSach = nganSach,
                KhuyenNghi = khuyenNghi,
                NangCap = nangCap,
                ThongBaoNangCap = thongBaoNangCap,
            };
        }, ct).ConfigureAwait(false);
    }

    private static string LyDoKhongRaCauHinh(IReadOnlyList<string> conThieu) => conThieu.Count > 0
        ? $"Kho chưa đủ linh kiện cho nhu cầu này. Còn thiếu: {string.Join(", ", conThieu)}. Linh kiện đang ẩn hoặc hết hàng không được tính."
        : "Nhóm nào cũng có hàng nhưng không lắp được thành một bộ tương thích. Kiểm tra socket, loại RAM, công suất nguồn và kích thước case, hoặc nhập thêm lựa chọn cho các nhóm này.";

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

    /// <summary>% Nâng cấp đắt hơn Khuyến nghị (Cài đặt, khóa TyLeCaoCap). Luôn giữ trong khoảng 20–30%.</summary>
    private async Task<decimal> LayTyLeNangCapAsync(CancellationToken ct)
    {
        var giaTri = (await caiDatRepo.GetByIdAsync([KhoaCaiDat.TyLeCaoCap], ct).ConfigureAwait(false))?.GiaTri;
        var t = decimal.TryParse(giaTri, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : 30m;
        return Math.Clamp(t, 20m, 30m);
    }
}
