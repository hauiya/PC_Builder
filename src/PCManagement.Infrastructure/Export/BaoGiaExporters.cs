using System.Globalization;
using ClosedXML.Excel;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Quotation.Abstractions;
using PCManagement.Application.Quotation.Dtos;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace PCManagement.Infrastructure.Export;

internal static class DinhDang
{
    private static readonly CultureInfo Vi = new("vi-VN");
    public static string Tien(decimal v) => v.ToString("#,##0", Vi) + " ₫";
    public static string Ngay(DateTime d) => d.ToString("dd/MM/yyyy");

    /// <summary>Ghi file; báo lỗi dễ hiểu khi file đang mở trong Excel / trình đọc PDF.</summary>
    public static void Ghi(string duongDan, Action<string> ghi)
    {
        try
        {
            var thuMuc = Path.GetDirectoryName(duongDan);
            if (!string.IsNullOrEmpty(thuMuc)) Directory.CreateDirectory(thuMuc);
            ghi(duongDan);
        }
        catch (IOException ex)
        {
            throw new BusinessException("Không ghi được file. Nếu file đang mở (Excel, trình đọc PDF) hãy đóng lại rồi thử lại.", ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new BusinessException("Không có quyền ghi vào thư mục đã chọn.", ex);
        }
    }
}

/// <summary>Xuất báo giá ra PDF bằng QuestPDF (khổ A4). Font hệ thống "Segoe UI"/"Arial" có đủ dấu tiếng Việt.</summary>
public class QuestPdfBaoGiaExporter : IPdfExporter
{
    private const string MauChinh = "#1F5FAD";

    public Task XuatBaoGiaAsync(BaoGiaDto bg, ThongTinCuaHangDto ch, string duongDan, CancellationToken ct = default)
        => Task.Run(() => DinhDang.Ghi(duongDan, p => TaoTaiLieu(bg, ch).GeneratePdf(p)), ct);

    public static IDocument TaoTaiLieu(BaoGiaDto bg, ThongTinCuaHangDto ch) => Document.Create(doc =>
    {
        doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(32);
            page.DefaultTextStyle(t => t.FontFamily("Segoe UI", "Arial").FontSize(10).FontColor("#1E2433"));

            // ---------- Đầu trang: cửa hàng + số báo giá ----------
            page.Header().PaddingBottom(12).Row(row =>
            {
                if (ch.DuongDanLogo is { } logo && File.Exists(logo))
                {
                    try
                    {
                        var hinh = Image.FromFile(logo);
                        row.ConstantItem(70).PaddingRight(10).Height(60).Image(hinh).FitArea();
                    }
                    catch
                    {
                        // Ảnh logo hỏng / định dạng lạ → in không logo
                    }
                }
                row.RelativeItem().Column(c =>
                {
                    c.Item().Text(string.IsNullOrWhiteSpace(ch.TenCuaHang) ? "Cửa hàng linh kiện PC" : ch.TenCuaHang)
                        .FontSize(15).Bold().FontColor(MauChinh);
                    if (!string.IsNullOrWhiteSpace(ch.DiaChi)) c.Item().Text(ch.DiaChi);
                    if (!string.IsNullOrWhiteSpace(ch.SoDienThoai)) c.Item().Text($"Điện thoại: {ch.SoDienThoai}");
                });
                row.ConstantItem(190).AlignRight().Column(c =>
                {
                    c.Item().AlignRight().Text("BÁO GIÁ").FontSize(20).Bold().FontColor(MauChinh);
                    c.Item().AlignRight().Text($"Số: {bg.SoBaoGia}");
                    c.Item().AlignRight().Text($"Ngày: {DinhDang.Ngay(bg.NgayBaoGia)}");
                    if (bg.BaoHanhDen is { } baoHanh)
                        c.Item().AlignRight().Text($"Bảo hành đến: {DinhDang.Ngay(baoHanh)}").Bold();
                });
            });

            page.Content().Column(col =>
            {
                col.Spacing(12);

                // ---------- Khách hàng ----------
                col.Item().Background("#F4F6FA").Padding(10).Column(c =>
                {
                    c.Item().Text(t => { t.Span("Khách hàng: ").SemiBold(); t.Span(bg.TenKhachHang); });
                    if (!string.IsNullOrWhiteSpace(bg.SoDienThoai)) c.Item().Text(t => { t.Span("Điện thoại: ").SemiBold(); t.Span(bg.SoDienThoai); });
                    if (!string.IsNullOrWhiteSpace(bg.Email)) c.Item().Text(t => { t.Span("Email: ").SemiBold(); t.Span(bg.Email); });
                    if (!string.IsNullOrWhiteSpace(bg.DiaChi)) c.Item().Text(t => { t.Span("Địa chỉ: ").SemiBold(); t.Span(bg.DiaChi); });
                    if (bg.MucCauHinh is not null)
                        c.Item().Text(t => { t.Span("Phương án: ").SemiBold(); t.Span(TrangThaiBaoGiaText.Ten(bg.MucCauHinh)); });
                });

                // ---------- Bảng linh kiện ----------
                var coAnh = bg.Dong.Any(d => d.Anh is { } a && File.Exists(a));
                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(cd =>
                    {
                        cd.ConstantColumn(28);
                        if (coAnh) cd.ConstantColumn(44);
                        cd.RelativeColumn();
                        cd.ConstantColumn(50);
                        cd.ConstantColumn(34);
                        cd.ConstantColumn(78);
                        cd.ConstantColumn(86);
                    });

                    static IContainer TieuDe(IContainer c) => c.Background(MauChinh).Padding(5);
                    table.Header(h =>
                    {
                        h.Cell().Element(TieuDe).Text("STT").FontColor(Colors.White).SemiBold();
                        if (coAnh) h.Cell().Element(TieuDe).Text("Ảnh").FontColor(Colors.White).SemiBold();
                        h.Cell().Element(TieuDe).Text("Linh kiện").FontColor(Colors.White).SemiBold();
                        h.Cell().Element(TieuDe).AlignCenter().Text("BH").FontColor(Colors.White).SemiBold();
                        h.Cell().Element(TieuDe).AlignCenter().Text("SL").FontColor(Colors.White).SemiBold();
                        h.Cell().Element(TieuDe).AlignRight().Text("Đơn giá").FontColor(Colors.White).SemiBold();
                        h.Cell().Element(TieuDe).AlignRight().Text("Thành tiền").FontColor(Colors.White).SemiBold();
                    });

                    var stt = 0;
                    foreach (var d in bg.Dong)
                    {
                        stt++;
                        IContainer O(IContainer c) => c.BorderBottom(0.5f).BorderColor("#E1E5EE").PaddingVertical(5).PaddingHorizontal(4).AlignMiddle();
                        table.Cell().Element(O).Text(stt.ToString());
                        if (coAnh)
                        {
                            var o = table.Cell().Element(O).Height(34);
                            if (d.Anh is { } a && File.Exists(a))
                            {
                                try { o.Image(Image.FromFile(a)).FitArea(); } catch { /* bỏ ảnh lỗi */ }
                            }
                        }
                        table.Cell().Element(O).Text(d.TenLK);
                        table.Cell().Element(O).AlignCenter().Text(d.BaoHanhThang > 0 ? $"{d.BaoHanhThang} th" : "—");
                        table.Cell().Element(O).AlignCenter().Text(d.SoLuong.ToString());
                        table.Cell().Element(O).AlignRight().Text(DinhDang.Tien(d.DonGia));
                        table.Cell().Element(O).AlignRight().Text(DinhDang.Tien(d.ThanhTien));
                    }
                });

                // ---------- Tổng ----------
                col.Item().AlignRight().Width(260).Column(c =>
                {
                    void Dong(string nhan, string giaTri, bool dam = false)
                        => c.Item().PaddingVertical(2).Row(r =>
                        {
                            var t1 = r.RelativeItem().Text(nhan);
                            var t2 = r.ConstantItem(120).AlignRight().Text(giaTri);
                            if (dam) { t1.Bold(); t2.Bold(); }
                        });
                    Dong("Tạm tính", DinhDang.Tien(bg.TamTinh));
                    if (bg.ChietKhau > 0) Dong("Chiết khấu", "−" + DinhDang.Tien(bg.ChietKhau));
                    if (bg.ThueVAT > 0) Dong($"VAT {bg.ThueVAT:0.##}%", DinhDang.Tien(bg.TienVAT));
                    c.Item().PaddingTop(4).BorderTop(1).BorderColor(MauChinh).PaddingTop(4).Row(r =>
                    {
                        r.RelativeItem().Text("TỔNG CỘNG").Bold().FontSize(12);
                        r.ConstantItem(140).AlignRight().Text(DinhDang.Tien(bg.TongTien)).Bold().FontSize(13).FontColor(MauChinh);
                    });
                });

                if (!string.IsNullOrWhiteSpace(bg.GhiChu))
                    col.Item().Text(t => { t.Span("Ghi chú: ").SemiBold(); t.Span(bg.GhiChu); });

                col.Item().PaddingTop(8).Text(
                    $"Báo giá có hiệu lực đến hết ngày {DinhDang.Ngay(bg.HieuLucDen)}. Giá đã bao gồm VAT nếu có ghi ở trên. " +
                    "Linh kiện được bảo hành theo chính sách của hãng.").FontSize(9).FontColor("#6B7387");
                if (!string.IsNullOrWhiteSpace(bg.NguoiLap))
                    col.Item().AlignRight().PaddingTop(16).Text($"Người lập: {bg.NguoiLap}").Italic();
            });

            page.Footer().AlignCenter().Text(t =>
            {
                t.DefaultTextStyle(s => s.FontSize(8).FontColor("#6B7387"));
                t.Span($"{bg.SoBaoGia} · Trang ");
                t.CurrentPageNumber();
                t.Span("/");
                t.TotalPages();
            });
        });
    });
}

/// <summary>Xuất báo giá ra Excel bằng ClosedXML. Thành tiền và tổng dùng công thức để sửa số lượng trong Excel vẫn tự tính lại.</summary>
public class ClosedXmlBaoGiaExporter : IExcelExporter
{
    public Task XuatBaoGiaAsync(BaoGiaDto bg, ThongTinCuaHangDto ch, string duongDan, CancellationToken ct = default)
        => Task.Run(() => DinhDang.Ghi(duongDan, p =>
        {
            using var wb = TaoWorkbook(bg, ch);
            wb.SaveAs(p);
        }), ct);

    public static XLWorkbook TaoWorkbook(BaoGiaDto bg, ThongTinCuaHangDto ch)
    {
        const string fmtTien = "#,##0 \"₫\"";
        var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Bao gia");
        ws.Style.Font.FontName = "Segoe UI";
        ws.Style.Font.FontSize = 11;

        ws.Cell("A1").Value = string.IsNullOrWhiteSpace(ch.TenCuaHang) ? "Cửa hàng linh kiện PC" : ch.TenCuaHang;
        ws.Cell("A1").Style.Font.SetBold().Font.SetFontSize(15).Font.SetFontColor(XLColor.FromHtml("#1F5FAD"));
        ws.Cell("A2").Value = ch.DiaChi;
        ws.Cell("A3").Value = string.IsNullOrWhiteSpace(ch.SoDienThoai) ? "" : "Điện thoại: " + ch.SoDienThoai;

        ws.Cell("A5").Value = "BÁO GIÁ";
        ws.Cell("A5").Style.Font.SetBold().Font.SetFontSize(18);
        ws.Range("A5:F5").Merge().Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
        ws.Cell("A6").Value = $"Số: {bg.SoBaoGia}    Ngày: {DinhDang.Ngay(bg.NgayBaoGia)}" +
                              (bg.BaoHanhDen is { } baoHanh ? $"    Bảo hành đến: {DinhDang.Ngay(baoHanh)}" : "");
        ws.Range("A6:F6").Merge().Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

        var r = 8;
        void ThongTin(string nhan, string? giaTri)
        {
            if (string.IsNullOrWhiteSpace(giaTri)) return;
            ws.Cell(r, 1).Value = nhan;
            ws.Cell(r, 1).Style.Font.SetBold();
            ws.Cell(r, 2).Value = giaTri;
            r++;
        }
        ThongTin("Khách hàng", bg.TenKhachHang);
        ThongTin("Điện thoại", bg.SoDienThoai);
        ThongTin("Email", bg.Email);
        ThongTin("Địa chỉ", bg.DiaChi);
        ThongTin("Phương án", TrangThaiBaoGiaText.Ten(bg.MucCauHinh));

        r++;
        var dongTieuDe = r;
        string[] tieuDe = ["STT", "Linh kiện", "Bảo hành (tháng)", "Số lượng", "Đơn giá", "Thành tiền"];
        for (var c = 0; c < tieuDe.Length; c++) ws.Cell(r, c + 1).Value = tieuDe[c];
        var hTieuDe = ws.Range(r, 1, r, 6);
        hTieuDe.Style.Font.SetBold().Font.SetFontColor(XLColor.White).Fill.SetBackgroundColor(XLColor.FromHtml("#1F5FAD"));

        var stt = 0;
        foreach (var d in bg.Dong)
        {
            r++;
            stt++;
            ws.Cell(r, 1).Value = stt;
            ws.Cell(r, 2).Value = d.TenLK;
            ws.Cell(r, 3).Value = d.BaoHanhThang;
            ws.Cell(r, 4).Value = d.SoLuong;
            ws.Cell(r, 5).Value = d.DonGia;
            ws.Cell(r, 6).FormulaA1 = $"D{r}*E{r}";
        }
        var dauDong = dongTieuDe + 1;
        var cuoiDong = r;
        ws.Range(dongTieuDe, 1, cuoiDong, 6).Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin)
            .Border.SetInsideBorder(XLBorderStyleValues.Thin).Border.SetInsideBorderColor(XLColor.FromHtml("#E1E5EE"));
        ws.Range(dauDong, 5, cuoiDong, 6).Style.NumberFormat.Format = fmtTien;
        ws.Range(dauDong, 3, cuoiDong, 4).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

        r += 2;
        var oTamTinh = r;
        ws.Cell(r, 5).Value = "Tạm tính";
        ws.Cell(r, 6).FormulaA1 = $"SUM(F{dauDong}:F{cuoiDong})";
        r++;
        var oChietKhau = r;
        ws.Cell(r, 5).Value = "Chiết khấu";
        ws.Cell(r, 6).Value = bg.ChietKhau;
        r++;
        var oVat = r;
        ws.Cell(r, 4).Value = bg.ThueVAT / 100m;
        ws.Cell(r, 4).Style.NumberFormat.Format = "0.##%";
        ws.Cell(r, 5).Value = "VAT";
        ws.Cell(r, 6).FormulaA1 = $"ROUND(MAX(0,F{oTamTinh}-F{oChietKhau})*D{r},0)";
        r++;
        ws.Cell(r, 5).Value = "TỔNG CỘNG";
        ws.Cell(r, 6).FormulaA1 = $"MAX(0,F{oTamTinh}-F{oChietKhau})+F{oVat}";
        ws.Range(r, 5, r, 6).Style.Font.SetBold().Font.SetFontSize(13);
        ws.Range(oTamTinh, 6, r, 6).Style.NumberFormat.Format = fmtTien;
        ws.Range(oTamTinh, 5, r, 5).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);

        if (!string.IsNullOrWhiteSpace(bg.GhiChu))
        {
            r += 2;
            ws.Cell(r, 1).Value = "Ghi chú:";
            ws.Cell(r, 1).Style.Font.SetBold();
            ws.Cell(r, 2).Value = bg.GhiChu;
        }

        ws.Column(1).Width = 14;
        ws.Column(2).Width = 52;
        ws.Column(3).Width = 16;
        ws.Column(4).Width = 11;
        ws.Column(5).Width = 16;
        ws.Column(6).Width = 18;
        ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
        ws.PageSetup.FitToPages(1, 0);
        return wb;
    }
}
