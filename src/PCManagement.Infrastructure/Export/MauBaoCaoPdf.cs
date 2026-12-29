using PCManagement.Application.Quotation.Dtos;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace PCManagement.Infrastructure.Export;

/// <summary>Một cột của bảng trong báo cáo PDF. Rong = 0 thì cột tự giãn.</summary>
internal record CotPdf(string Ten, float Rong = 0, bool CanhPhai = false);

/// <summary>Khung chung cho các báo cáo PDF: đầu trang có tên cửa hàng, chân trang có số trang, tiêu đề mục, ô số liệu, bảng.</summary>
internal static class MauBaoCaoPdf
{
    public const string MauChinh = "#1F5FAD";
    public const string MauPhu = "#6B7387";
    public const string MauVien = "#E1E5EE";
    public const string MauNen = "#F4F6FA";

    public static IDocument Tao(ThongTinCuaHangDto ch, string tieuDe, string dongPhu, Action<ColumnDescriptor> noiDung) => Document.Create(doc =>
        doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(32);
            page.DefaultTextStyle(t => t.FontFamily("Segoe UI", "Arial").FontSize(9.5f).FontColor("#1E2433"));

            page.Header().PaddingBottom(12).Column(c =>
            {
                c.Item().Text(string.IsNullOrWhiteSpace(ch.TenCuaHang) ? "Cửa hàng linh kiện PC" : ch.TenCuaHang).FontSize(11).SemiBold();
                var lienHe = string.Join(" · ", new[] { ch.DiaChi, ch.SoDienThoai }.Where(s => !string.IsNullOrWhiteSpace(s)));
                if (lienHe.Length > 0) c.Item().Text(lienHe).FontSize(8.5f).FontColor(MauPhu);
                c.Item().PaddingTop(10).Text(tieuDe).FontSize(18).Bold().FontColor(MauChinh);
                c.Item().Text(dongPhu).FontColor(MauPhu);
            });

            page.Content().Column(col =>
            {
                col.Spacing(12);
                noiDung(col);
            });

            page.Footer().AlignCenter().Text(t =>
            {
                t.DefaultTextStyle(s => s.FontSize(8).FontColor(MauPhu));
                t.Span($"{tieuDe} · Trang ");
                t.CurrentPageNumber();
                t.Span("/");
                t.TotalPages();
            });
        }));

    public static void TieuDeMuc(this ColumnDescriptor col, string ten)
        => col.Item().PaddingTop(4).Text(ten).FontSize(12).SemiBold().FontColor(MauChinh);

    /// <summary>Hàng các ô số liệu lớn.</summary>
    public static void HangSoLieu(this ColumnDescriptor col, params (string Nhan, string GiaTri)[] o)
        => col.Item().Row(row =>
        {
            row.Spacing(8);
            foreach (var (nhan, giaTri) in o)
            {
                row.RelativeItem().Background(MauNen).Padding(8).Column(c =>
                {
                    c.Item().Text(nhan).FontSize(8.5f).FontColor(MauPhu);
                    c.Item().Text(giaTri).FontSize(12).Bold();
                });
            }
        });

    /// <summary>Bảng có tiêu đề mục. Cuối trang không còn đủ chỗ cho vài dòng thì cả tiêu đề và bảng sang trang mới.</summary>
    /// <param name="tong">Dòng tổng in đậm ở cuối bảng.</param>
    /// <param name="mauNen">Màu nền của dòng thứ i (từ 0), null = không tô.</param>
    public static void Bang(this ColumnDescriptor col, string tieuDe, CotPdf[] cot, IEnumerable<string[]> dong, string[]? tong = null,
        Func<int, string?>? mauNen = null)
        => col.Item().EnsureSpace(110).Column(muc =>
        {
            muc.Spacing(8);
            muc.TieuDeMuc(tieuDe);
            muc.Item().Table(table => VeBang(table, cot, dong, tong, mauNen));
        });

    private static void VeBang(TableDescriptor table, CotPdf[] cot, IEnumerable<string[]> dong, string[]? tong, Func<int, string?>? mauNen)
    {
        table.ColumnsDefinition(cd =>
        {
            foreach (var c in cot)
            {
                if (c.Rong > 0) cd.ConstantColumn(c.Rong);
                else cd.RelativeColumn();
            }
        });
        table.Header(h =>
        {
            foreach (var c in cot) Canh(h.Cell().Background(MauChinh).Padding(5), c).Text(c.Ten).FontColor(Colors.White).SemiBold();
        });
        var stt = 0;
        foreach (var d in dong)
        {
            var nen = mauNen?.Invoke(stt++) ?? Colors.Transparent;
            for (var i = 0; i < cot.Length; i++)
                Canh(table.Cell().Background(nen).BorderBottom(0.5f).BorderColor(MauVien).Padding(5).AlignMiddle(), cot[i]).Text(d[i]);
        }
        if (tong is null) return;
        for (var i = 0; i < cot.Length; i++)
            Canh(table.Cell().BorderTop(1).BorderColor(MauChinh).Padding(5), cot[i]).Text(tong[i]).Bold();
    }

    private static IContainer Canh(IContainer o, CotPdf cot) => cot.CanhPhai ? o.AlignRight() : o;
}
