using System.Globalization;
using ClosedXML.Excel;
using PCManagement.Application.Quotation.Dtos;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Application.Settings.Dtos;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace PCManagement.Infrastructure.Export;

/// <summary>Xuất báo cáo doanh số tháng ra PDF (QuestPDF) và Excel (ClosedXML).</summary>
public class BaoCaoDoanhSoExporter : IBaoCaoDoanhSoExporter
{
    private static readonly CultureInfo Vi = new("vi-VN");

    public Task XuatPdfAsync(BaoCaoDoanhSoDto bc, ThongTinCuaHangDto ch, string duongDan, CancellationToken ct = default)
        => Task.Run(() => DinhDang.Ghi(duongDan, p => TaoTaiLieu(bc, ch).GeneratePdf(p)), ct);

    public Task XuatExcelAsync(BaoCaoDoanhSoDto bc, ThongTinCuaHangDto ch, string duongDan, CancellationToken ct = default)
        => Task.Run(() => DinhDang.Ghi(duongDan, p =>
        {
            using var wb = TaoWorkbook(bc, ch);
            wb.SaveAs(p);
        }), ct);

    private static string TieuDe(BaoCaoDoanhSoDto bc) => $"Báo cáo doanh số tháng {bc.Thang:MM/yyyy}";
    private static string DongPhu(BaoCaoDoanhSoDto bc) => $"Lập lúc {bc.LapLuc:HH:mm dd/MM/yyyy}. Doanh số tính trên báo giá khách đã chốt, gồm VAT, theo ngày lập báo giá.";
    private static string PhanTram(decimal v) => (v * 100).ToString("0.#", Vi) + "%";

    private static string SoVoiThangTruoc(BaoCaoDoanhSoDto bc) => bc.TangTruong switch
    {
        null => "Tháng trước chưa có doanh số",
        0 => "Bằng tháng trước",
        > 0 => $"Tăng {PhanTram(bc.TangTruong.Value)}",
        _ => $"Giảm {PhanTram(-bc.TangTruong.Value)}",
    };

    public static IDocument TaoTaiLieu(BaoCaoDoanhSoDto bc, ThongTinCuaHangDto ch) => MauBaoCaoPdf.Tao(ch, TieuDe(bc), DongPhu(bc), col =>
    {
        col.HangSoLieu(
            ("Doanh số", DinhDang.Tien(bc.DoanhSo)),
            ("Số đơn đã chốt", $"{bc.SoDaChot}/{bc.TongSoBaoGia} báo giá"),
            ("Tỷ lệ chốt", PhanTram(bc.TyLeChot)),
            ("Trung bình mỗi đơn", DinhDang.Tien(bc.TrungBinhMoiDon)));
        col.Item().Text(t =>
        {
            t.Span("So với tháng trước: ").SemiBold();
            t.Span($"{SoVoiThangTruoc(bc)} (tháng trước {DinhDang.Tien(bc.DoanhSoThangTruoc)}).");
        });

        col.Bang("Báo giá theo trạng thái", [new("Trạng thái"), new("Số báo giá", 100, true), new("Tỷ lệ", 80, true)],
            TheoTrangThai(bc).Select(t => new[] { t.Ten, t.So.ToString(), PhanTram(bc.TongSoBaoGia == 0 ? 0 : (decimal)t.So / bc.TongSoBaoGia) }),
            ["Tổng", bc.TongSoBaoGia.ToString(), ""]);

        col.Bang("Theo nhân viên", [new("Nhân viên"), new("Số báo giá", 80, true), new("Đã chốt", 70, true), new("Tỷ lệ chốt", 75, true), new("Doanh số", 110, true)],
            bc.TheoNguoi.Select(n => new[] { n.HoTen, n.SoBaoGia.ToString(), n.SoDaChot.ToString(), PhanTram(n.TyLeChot), DinhDang.Tien(n.DoanhSo) }));

        if (bc.DonDaChot.Count == 0)
        {
            col.Item().Text("Trong tháng chưa có báo giá nào được khách chốt.").Italic();
            return;
        }

        col.Bang("Doanh số theo ngày", [new("Ngày"), new("Số đơn", 80, true), new("Doanh số", 130, true)],
            bc.TheoNgay.Select(n => new[] { DinhDang.Ngay(n.Ngay), n.SoDon.ToString(), DinhDang.Tien(n.DoanhSo) }),
            ["Tổng", bc.SoDaChot.ToString(), DinhDang.Tien(bc.DoanhSo)]);

        col.Bang("Danh sách đơn đã chốt", [new("Ngày", 65), new("Số báo giá", 105), new("Khách hàng"), new("Người lập", 110), new("Tổng tiền", 95, true)],
            bc.DonDaChot.Select(d => new[] { DinhDang.Ngay(d.Ngay), d.SoBaoGia, d.KhachHang, d.NguoiLap, DinhDang.Tien(d.TongTien) }),
            ["Tổng", "", "", "", DinhDang.Tien(bc.DoanhSo)]);
    });

    private static (string Ten, int So)[] TheoTrangThai(BaoCaoDoanhSoDto bc) =>
        [("Nháp", bc.SoNhap), ("Đã gửi khách", bc.SoDaGui), ("Khách đã chốt", bc.SoDaChot), ("Đã hủy", bc.SoHuy)];

    /// <summary>Sheet "Don da chot" là dữ liệu gốc; doanh số ở sheet "Tong hop" là công thức cộng từ đó.</summary>
    public static XLWorkbook TaoWorkbook(BaoCaoDoanhSoDto bc, ThongTinCuaHangDto ch)
    {
        var wb = new XLWorkbook();
        var th = wb.ThemSheet("Tong hop", ch, TieuDe(bc), DongPhu(bc));
        var ds = wb.ThemSheet("Don da chot", ch, "Danh sách đơn đã chốt", $"Tháng {bc.Thang:MM/yyyy}");

        // ---------- Đơn đã chốt ----------
        ds.DongTieuDe(5, "Ngày", "Số báo giá", "Khách hàng", "Người lập", "Tổng tiền");
        var r = 5;
        foreach (var d in bc.DonDaChot)
        {
            r++;
            ds.Cell(r, 1).Value = d.Ngay.Date;
            ds.Cell(r, 2).Value = d.SoBaoGia;
            ds.Cell(r, 3).Value = d.KhachHang;
            ds.Cell(r, 4).Value = d.NguoiLap;
            ds.Cell(r, 5).Value = d.TongTien;
        }
        var cuoi = Math.Max(r, 6);
        ds.Range(6, 1, cuoi, 1).Style.DateFormat.Format = "dd/MM/yyyy";
        ds.Range(6, 5, cuoi, 5).Style.NumberFormat.Format = MauBaoCaoExcel.Tien;
        ds.KeKhung(5, r, 5);
        ds.DoRongCot(13, 20, 32, 26, 20);
        ds.SheetView.FreezeRows(5);
        const string sheetDon = "'Don da chot'!";

        // ---------- Tổng hợp ----------
        th.Cell("A5").Value = "Doanh số";
        th.Cell("B5").FormulaA1 = $"SUM({sheetDon}E6:E{cuoi})";
        th.Cell("A6").Value = "Doanh số tháng trước";
        th.Cell("B6").Value = bc.DoanhSoThangTruoc;
        th.Cell("A7").Value = "Tăng / giảm";
        th.Cell("B7").FormulaA1 = "IF(B6=0,\"Tháng trước chưa có doanh số\",(B5-B6)/B6)";
        th.Cell("A8").Value = "Trung bình mỗi đơn";
        th.Cell("B8").FormulaA1 = "IF(B13=0,0,ROUND(B5/B13,0))";
        th.Range("A5:A8").Style.Font.SetBold();
        th.Range("B5:B8").Style.NumberFormat.Format = MauBaoCaoExcel.Tien;
        th.Cell("B7").Style.NumberFormat.Format = MauBaoCaoExcel.PhanTram;
        th.KeKhung(5, 8, 2);

        th.DongTieuDe(10, "Trạng thái", "Số báo giá");
        r = 10;
        foreach (var (ten, so) in TheoTrangThai(bc))
        {
            r++;
            th.Cell(r, 1).Value = ten;
            th.Cell(r, 2).Value = so;
        }
        th.Cell(15, 1).Value = "Tổng";
        th.Cell(15, 2).FormulaA1 = "SUM(B11:B14)";
        th.Range("A15:B15").Style.Font.SetBold();
        th.KeKhung(10, 15, 2);

        th.DongTieuDe(17, "Nhân viên", "Số báo giá", "Đã chốt", "Tỷ lệ chốt", "Doanh số");
        r = 17;
        foreach (var n in bc.TheoNguoi)
        {
            r++;
            th.Cell(r, 1).Value = n.HoTen;
            th.Cell(r, 2).Value = n.SoBaoGia;
            th.Cell(r, 3).Value = n.SoDaChot;
            th.Cell(r, 4).FormulaA1 = $"IF(B{r}=0,0,C{r}/B{r})";
            th.Cell(r, 5).Value = n.DoanhSo;
            th.Cell(r, 4).Style.NumberFormat.Format = MauBaoCaoExcel.PhanTram;
            th.Cell(r, 5).Style.NumberFormat.Format = MauBaoCaoExcel.Tien;
        }
        th.KeKhung(17, r, 5);

        r += 2;
        var dauNgay = r;
        th.DongTieuDe(r, "Ngày", "Số đơn", "Doanh số");
        foreach (var n in bc.TheoNgay)
        {
            r++;
            th.Cell(r, 1).Value = n.Ngay;
            th.Cell(r, 2).Value = n.SoDon;
            th.Cell(r, 3).FormulaA1 = $"SUMIF({sheetDon}A$6:A${cuoi},A{r},{sheetDon}E$6:E${cuoi})";
            th.Cell(r, 1).Style.DateFormat.Format = "dd/MM/yyyy";
            th.Cell(r, 1).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Left);
            th.Cell(r, 3).Style.NumberFormat.Format = MauBaoCaoExcel.Tien;
        }
        th.KeKhung(dauNgay, r, 3);
        th.DoRongCot(26, 20, 20, 14, 20);
        return wb;
    }
}
