using System.Globalization;
using PCManagement.Application.Common.Exceptions;

namespace PCManagement.WPF.Common;

/// <summary>Đọc số / tiền người dùng gõ vào ô nhập ("15.990.000", "15990000 ₫"…).</summary>
public static class NhapLieu
{
    private static readonly CultureInfo Vi = new("vi-VN");

    public static decimal DocTien(string? text, string tenTruong)
    {
        var so = new string((text ?? "").Where(char.IsDigit).ToArray());
        if (so.Length == 0) throw new ValidationException($"Chưa nhập {tenTruong}.");
        if (so.Length > 15) throw new ValidationException($"{tenTruong} quá lớn.");
        return decimal.Parse(so, CultureInfo.InvariantCulture);
    }

    public static decimal? DocTienTuyChon(string? text)
    {
        var so = new string((text ?? "").Where(char.IsDigit).ToArray());
        return so.Length is > 0 and <= 15 ? decimal.Parse(so, CultureInfo.InvariantCulture) : null;
    }

    public static int DocSoNguyen(string? text, string tenTruong)
    {
        if (!int.TryParse((text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var so) || so < 0)
            throw new ValidationException($"{tenTruong} phải là số nguyên không âm.");
        return so;
    }

    public static string DinhDangTien(decimal giaTri) => giaTri.ToString("#,##0", Vi);
}
