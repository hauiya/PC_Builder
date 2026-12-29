using PCManagement.Application.Quotation.Dtos;
using PCManagement.Application.Recommendation.Abstractions;
using PCManagement.Application.Recommendation.Dtos;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace PCManagement.Infrastructure.Export;

/// <summary>Xuất bảng so sánh hai phương án cấu hình ra PDF bằng QuestPDF.</summary>
public class SoSanhCauHinhExporter : ISoSanhCauHinhExporter
{
    private const string NenKhac = "#E8F1FC";
    private const string KhongCo = "—";

    public Task XuatPdfAsync(SoSanhCauHinhDto ss, ThongTinCuaHangDto ch, string duongDan, CancellationToken ct = default)
        => Task.Run(() => DinhDang.Ghi(duongDan, p => TaoTaiLieu(ss, ch).GeneratePdf(p)), ct);

    public static IDocument TaoTaiLieu(SoSanhCauHinhDto ss, ThongTinCuaHangDto ch) => MauBaoCaoPdf.Tao(ch, "So sánh cấu hình",
        $"Nhu cầu: {ss.TenNhuCau}. Ngân sách: {DinhDang.Tien(ss.NganSach)}. Lập lúc {ss.LapLuc:HH:mm dd/MM/yyyy}.", col =>
    {
        col.HangSoLieu(
            ("Khuyến nghị", Tien(ss.KhuyenNghi)),
            ("Nâng cấp", Tien(ss.NangCap)),
            ("Chênh lệch", ss.ChenhLech is { } cl ? CoDau(cl) : KhongCo));
        if (ss.KhuyenNghi is null) col.Item().Text("Ngân sách chưa đủ cho cấu hình nào đạt yêu cầu. Phương án Nâng cấp là cấu hình rẻ nhất đạt yêu cầu.");
        if (ss.NangCap is null) col.Item().Text("Kho hiện không có cấu hình mạnh hơn phương án Khuyến nghị.");
        foreach (var (ten, pa) in CacPhuongAn(ss))
        {
            if (pa is not null && pa.TongTien > ss.NganSach)
                col.Item().Text($"Phương án {ten} vượt ngân sách {DinhDang.Tien(pa.TongTien - ss.NganSach)}.").SemiBold();
        }

        col.Bang(ss.DuHaiPhuongAn ? $"Linh kiện ({ss.SoNhomKhac} nhóm khác nhau, nền xanh)" : "Linh kiện", [new("Nhóm", 58), new("Khuyến nghị"), new("Giá", 72, true), new("Nâng cấp"), new("Giá", 72, true), new("Chênh lệch", 76, true)],
            ss.Dong.Select(d => new[]
            {
                d.Nhom, d.KhuyenNghi?.TenLK ?? KhongCo, Tien(d.KhuyenNghi), d.NangCap?.TenLK ?? KhongCo, Tien(d.NangCap),
                ss.DuHaiPhuongAn ? CoDau(d.ChenhLech) : KhongCo,
            }),
            ["Tổng", "", Tien(ss.KhuyenNghi), "", Tien(ss.NangCap), ss.ChenhLech is { } tong ? CoDau(tong) : KhongCo],
            i => ss.DuHaiPhuongAn && ss.Dong[i].Khac ? NenKhac : null);

        string[] ThongSo(string ten, Func<TomTatPhuongAnDto, string> lay) =>
            [ten, ss.KhuyenNghi is { } kn ? lay(kn) : KhongCo, ss.NangCap is { } nc ? lay(nc) : KhongCo];
        col.Bang("Thông số chính", [new("Thông số"), new("Khuyến nghị", 130, true), new("Nâng cấp", 130, true)],
        [
            ThongSo("Tổng RAM", p => $"{p.RamGB} GB"),
            ThongSo("Tổng dung lượng ổ cứng", p => $"{p.LuuTruGB} GB"),
            ThongSo("Điểm hiệu năng CPU", p => Diem(p.DiemCPU)),
            ThongSo("Điểm hiệu năng VGA", p => p.DiemVGA > 0 ? Diem(p.DiemVGA) : "Không có VGA rời"),
        ]);

        col.TieuDeMuc("Kiểm tra tương thích");
        foreach (var (ten, pa) in CacPhuongAn(ss))
        {
            if (pa is null) continue;
            col.Item().Text(t =>
            {
                t.Span($"{ten}: ").SemiBold();
                if (pa.KetQuaKiemTra.Count == 0) t.Span("các linh kiện tương thích với nhau.");
                foreach (var k in pa.KetQuaKiemTra) t.Span($"\n• {(k.LaLoi() ? "Lỗi" : "Lưu ý")}: {k.LyDo}");
            });
        }
        col.Item().Text("Giá lấy theo giá bán lúc lập bảng, chưa gồm VAT. Điểm hiệu năng dùng để so sánh các linh kiện trong cửa hàng với nhau.")
            .FontSize(8.5f).FontColor(MauBaoCaoPdf.MauPhu);
    });

    private static (string Ten, TomTatPhuongAnDto? Pa)[] CacPhuongAn(SoSanhCauHinhDto ss) => [("Khuyến nghị", ss.KhuyenNghi), ("Nâng cấp", ss.NangCap)];
    private static string Tien(TomTatPhuongAnDto? p) => p is null ? KhongCo : DinhDang.Tien(p.TongTien);
    private static string Tien(OSoSanhDto? o) => o is null ? KhongCo : DinhDang.Tien(o.ThanhTien);
    private static string Diem(int d) => d.ToString("#,##0", new System.Globalization.CultureInfo("vi-VN"));
    private static string CoDau(decimal v) => v == 0 ? "0 ₫" : (v > 0 ? "+" : "−") + DinhDang.Tien(Math.Abs(v));
}
