using ClosedXML.Excel;
using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Catalog.Dtos;
using PCManagement.Application.Quotation.Dtos;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace PCManagement.Infrastructure.Export;

/// <summary>Xuất báo cáo tồn kho ra PDF (QuestPDF) và Excel (ClosedXML).</summary>
public class BaoCaoTonKhoExporter : IBaoCaoTonKhoExporter
{
    private const string TieuDe = "Báo cáo tồn kho linh kiện";
    private const string NenHetHang = "#FDE8E8";
    private const string NenSapHet = "#FFF4DC";

    public Task XuatPdfAsync(BaoCaoTonKhoDto bc, ThongTinCuaHangDto ch, string duongDan, CancellationToken ct = default)
        => Task.Run(() => DinhDang.Ghi(duongDan, p => TaoTaiLieu(bc, ch).GeneratePdf(p)), ct);

    public Task XuatExcelAsync(BaoCaoTonKhoDto bc, ThongTinCuaHangDto ch, string duongDan, CancellationToken ct = default)
        => Task.Run(() => DinhDang.Ghi(duongDan, p =>
        {
            using var wb = TaoWorkbook(bc, ch);
            wb.SaveAs(p);
        }), ct);

    private static string DongPhu(BaoCaoTonKhoDto bc) => $"Lập lúc {bc.LapLuc:HH:mm dd/MM/yyyy}. Phạm vi: {bc.PhamVi}.";

    private static string? MauNen(DongTonKhoDto d) => d.TinhTrang switch
    {
        TinhTrangTon.HetHang => NenHetHang,
        TinhTrangTon.SapHet => NenSapHet,
        _ => null,
    };

    public static IDocument TaoTaiLieu(BaoCaoTonKhoDto bc, ThongTinCuaHangDto ch) => MauBaoCaoPdf.Tao(ch, TieuDe, DongPhu(bc), col =>
    {
        col.HangSoLieu(
            ("Mặt hàng", bc.Dong.Count.ToString()),
            ("Tổng số lượng tồn", bc.TongTon.ToString()),
            ("Giá trị theo giá nhập", DinhDang.Tien(bc.GiaTriNhap)),
            ("Giá trị theo giá bán", DinhDang.Tien(bc.GiaTriBan)));
        col.Item().Text($"{bc.SoHetHang} mặt hàng đã hết (nền đỏ), {bc.SoSapHet} mặt hàng sắp hết, tức còn từ 1 đến {BaoCaoTonKhoDto.NguongSapHet} cái (nền vàng).");

        col.Bang("Tổng hợp theo nhóm", [new("Nhóm"), new("Mặt hàng", 58, true), new("Tồn", 45, true), new("Sắp hết", 50, true), new("Hết", 40, true),
                new("Giá trị nhập", 100, true), new("Giá trị bán", 100, true)],
            bc.TheoNhom.Select(n => new[] { n.Nhom, n.SoMatHang.ToString(), n.TongTon.ToString(), n.SoSapHet.ToString(), n.SoHetHang.ToString(),
                DinhDang.Tien(n.GiaTriNhap), DinhDang.Tien(n.GiaTriBan) }),
            ["Tổng", bc.Dong.Count.ToString(), bc.TongTon.ToString(), bc.SoSapHet.ToString(), bc.SoHetHang.ToString(),
                DinhDang.Tien(bc.GiaTriNhap), DinhDang.Tien(bc.GiaTriBan)]);

        foreach (var nhom in bc.Dong.GroupBy(d => d.Nhom))
        {
            var ds = nhom.ToList();
            col.Bang(nhom.Key, [new("Mã", 60), new("Tên linh kiện"), new("Tồn", 34, true), new("Giá nhập", 78, true), new("Giá bán", 78, true), new("Tình trạng", 82)],
                ds.Select(d => new[] { d.MaLK, d.TenLK, d.SoLuongTon.ToString(), DinhDang.Tien(d.GiaNhap), DinhDang.Tien(d.GiaBan), d.TenTinhTrang }),
                mauNen: i => MauNen(ds[i]));
        }
    });

    /// <summary>Sheet "Chi tiet" là dữ liệu gốc; sheet "Theo nhom" là công thức cộng từ đó nên sửa số tồn trong Excel vẫn tính lại.</summary>
    public static XLWorkbook TaoWorkbook(BaoCaoTonKhoDto bc, ThongTinCuaHangDto ch)
    {
        var wb = new XLWorkbook();
        var tn = wb.ThemSheet("Theo nhom", ch, TieuDe, DongPhu(bc));
        var ct = wb.ThemSheet("Chi tiet", ch, "Chi tiết tồn kho", DongPhu(bc));

        ct.DongTieuDe(5, "Mã", "Tên linh kiện", "Nhóm", "Hãng", "Tồn", "Giá nhập", "Giá bán", "Giá trị nhập", "Giá trị bán", "Tình trạng");
        var r = 5;
        foreach (var d in bc.Dong)
        {
            r++;
            ct.Cell(r, 1).Value = d.MaLK;
            ct.Cell(r, 2).Value = d.TenLK;
            ct.Cell(r, 3).Value = d.Nhom;
            ct.Cell(r, 4).Value = d.Hang;
            ct.Cell(r, 5).Value = d.SoLuongTon;
            ct.Cell(r, 6).Value = d.GiaNhap;
            ct.Cell(r, 7).Value = d.GiaBan;
            ct.Cell(r, 8).FormulaA1 = $"E{r}*F{r}";
            ct.Cell(r, 9).FormulaA1 = $"E{r}*G{r}";
            ct.Cell(r, 10).Value = d.TenTinhTrang;
            if (MauNen(d) is { } mau) ct.Range(r, 1, r, 10).Style.Fill.SetBackgroundColor(XLColor.FromHtml(mau));
        }
        var cuoi = Math.Max(r, 6);
        ct.Range(6, 6, cuoi, 9).Style.NumberFormat.Format = MauBaoCaoExcel.Tien;
        ct.KeKhung(5, r, 10);
        ct.Range(5, 1, cuoi, 10).SetAutoFilter();
        ct.SheetView.FreezeRows(5);
        ct.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ct.DoRongCot(12, 48, 16, 16, 9, 17, 17, 19, 19, 20);

        string Vung(string cot) => $"'Chi tiet'!{cot}$6:{cot}${cuoi}";
        tn.DongTieuDe(5, "Nhóm", "Mặt hàng", "Tổng tồn", "Sắp hết", "Hết hàng", "Giá trị nhập", "Giá trị bán");
        r = 5;
        foreach (var n in bc.TheoNhom)
        {
            r++;
            tn.Cell(r, 1).Value = n.Nhom;
            tn.Cell(r, 2).FormulaA1 = $"COUNTIF({Vung("C")},A{r})";
            tn.Cell(r, 3).FormulaA1 = $"SUMIF({Vung("C")},A{r},{Vung("E")})";
            tn.Cell(r, 4).FormulaA1 = $"COUNTIFS({Vung("C")},A{r},{Vung("E")},\">0\",{Vung("E")},\"<={BaoCaoTonKhoDto.NguongSapHet}\")";
            tn.Cell(r, 5).FormulaA1 = $"COUNTIFS({Vung("C")},A{r},{Vung("E")},\"<=0\")";
            tn.Cell(r, 6).FormulaA1 = $"SUMIF({Vung("C")},A{r},{Vung("H")})";
            tn.Cell(r, 7).FormulaA1 = $"SUMIF({Vung("C")},A{r},{Vung("I")})";
        }
        var cuoiNhom = r;
        r++;
        tn.Cell(r, 1).Value = "Tổng";
        foreach (var cot in "BCDEFG") tn.Cell($"{cot}{r}").FormulaA1 = $"SUM({cot}6:{cot}{cuoiNhom})";
        tn.Range(r, 1, r, 7).Style.Font.SetBold();
        tn.Range(6, 6, r, 7).Style.NumberFormat.Format = MauBaoCaoExcel.Tien;
        tn.KeKhung(5, r, 7);
        tn.DoRongCot(22, 12, 12, 12, 12, 21, 21);
        return wb;
    }
}
