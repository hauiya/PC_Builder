using PCManagement.Application.Compatibility.Models;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Compatibility.Rules;

/// <summary>R6 – Mainboard, VGA, tản nhiệt khí phải vừa kích thước case. Không vừa → lỗi đỏ.</summary>
public class R6_KichThuocCaseRule : QuyTacCoSo
{
    public override string MaQuyTac => "R6";
    public override string TenQuyTac => "Kích thước case";

    // Thuật toán đề xuất dùng lại ba điều kiện này
    public static bool Vua(Mainboard main, CaseMayTinh cs) => main.FormFactor <= cs.FormFactorToiDa;
    public static bool Vua(VGA vga, CaseMayTinh cs) => cs.VGAToiDaMM <= 0 || vga.ChieuDaiMM <= cs.VGAToiDaMM;
    public static bool Vua(TanNhiet tan, CaseMayTinh cs) => tan.Loai != LoaiTanNhiet.Khi || cs.TanNhietToiDaMM <= 0 || tan.ChieuCaoMM <= cs.TanNhietToiDaMM;

    public override IEnumerable<KetQuaKiemTra> KiemTra(CauHinh ch, BoiCanhKiemTra bc)
    {
        if (ch.Case is not { } cs) yield break;

        if (ch.Mainboard is { } main && !Vua(main, cs))
            yield return Loi($"Mainboard {main.FormFactor} không vừa case (case nhận tối đa {cs.FormFactorToiDa}).", MaNhomLinhKien.Mainboard, MaNhomLinhKien.Case);

        if (ch.VGA is { } vga && !Vua(vga, cs))
            yield return Loi($"VGA dài {vga.ChieuDaiMM}mm, case chỉ chứa VGA tối đa {cs.VGAToiDaMM}mm.", MaNhomLinhKien.VGA, MaNhomLinhKien.Case);

        if (ch.TanNhiet is { } tan && !Vua(tan, cs))
            yield return Loi($"Tản nhiệt cao {tan.ChieuCaoMM}mm, case chỉ cho phép tối đa {cs.TanNhietToiDaMM}mm.", MaNhomLinhKien.TanNhiet, MaNhomLinhKien.Case);
    }
}
