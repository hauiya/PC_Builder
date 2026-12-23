using ClosedXML.Excel;
using PCManagement.Application.Quotation.Dtos;

namespace PCManagement.Infrastructure.Export;

/// <summary>Định dạng chung cho các báo cáo Excel.</summary>
internal static class MauBaoCaoExcel
{
    public const string Tien = "#,##0 \"₫\"";
    public const string PhanTram = "0.0%";

    /// <summary>Tạo sheet có tên cửa hàng, tiêu đề báo cáo ở 3 dòng đầu. Nội dung bắt đầu từ dòng 5.</summary>
    public static IXLWorksheet ThemSheet(this XLWorkbook wb, string tenSheet, ThongTinCuaHangDto ch, string tieuDe, string dongPhu)
    {
        var ws = wb.Worksheets.Add(tenSheet);
        ws.Style.Font.FontName = "Segoe UI";
        ws.Style.Font.FontSize = 11;
        ws.Cell("A1").Value = string.IsNullOrWhiteSpace(ch.TenCuaHang) ? "Cửa hàng linh kiện PC" : ch.TenCuaHang;
        ws.Cell("A1").Style.Font.SetBold();
        ws.Cell("A2").Value = tieuDe;
        ws.Cell("A2").Style.Font.SetBold().Font.SetFontSize(16).Font.SetFontColor(XLColor.FromHtml(MauBaoCaoPdf.MauChinh));
        ws.Cell("A3").Value = dongPhu;
        ws.Cell("A3").Style.Font.SetFontColor(XLColor.FromHtml(MauBaoCaoPdf.MauPhu));
        ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
        ws.PageSetup.FitToPages(1, 0);
        return ws;
    }

    public static void DongTieuDe(this IXLWorksheet ws, int dong, params string[] ten)
    {
        for (var i = 0; i < ten.Length; i++) ws.Cell(dong, i + 1).Value = ten[i];
        ws.Range(dong, 1, dong, ten.Length).Style.Font.SetBold().Font.SetFontColor(XLColor.White)
            .Fill.SetBackgroundColor(XLColor.FromHtml(MauBaoCaoPdf.MauChinh));
    }

    /// <summary>Kẻ khung vùng dữ liệu (gồm dòng tiêu đề).</summary>
    public static void KeKhung(this IXLWorksheet ws, int tuDong, int denDong, int soCot)
        => ws.Range(tuDong, 1, denDong, soCot).Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin)
            .Border.SetInsideBorder(XLBorderStyleValues.Thin)
            .Border.SetInsideBorderColor(XLColor.FromHtml(MauBaoCaoPdf.MauVien));

    public static void DoRongCot(this IXLWorksheet ws, params double[] rong)
    {
        for (var i = 0; i < rong.Length; i++) ws.Column(i + 1).Width = rong[i];
    }
}
