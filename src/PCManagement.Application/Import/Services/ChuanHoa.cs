using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace PCManagement.Application.Import.Services;

/// <summary>Chuẩn hóa chữ và số đọc từ file NPP (file mỗi nơi một kiểu).</summary>
public static partial class ChuanHoa
{
    /// <summary>"Intel Core  i5-12400F" → "intel core i5 12400f"; "Giá đại lý" → "gia dai ly".</summary>
    public static string Chu(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        // Một lượt duyệt, không dùng biểu thức chính quy: nhập một bảng giá phải gọi hàm này hàng chục nghìn lần
        var kq = new StringBuilder(s.Length);
        var canCach = false;
        foreach (var c in s.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            var chu = c is 'đ' or 'Đ' ? 'd' : char.ToLowerInvariant(c);
            if (chu is not ((>= 'a' and <= 'z') or (>= '0' and <= '9')))
            {
                canCach = kq.Length > 0;
                continue;
            }
            if (canCach) kq.Append(' ');
            canCach = false;
            kq.Append(chu);
        }
        return kq.ToString();
    }

    /// <summary>Đọc giá VNĐ: "15.990.000", "15,990,000", "15990000 đ", "1.599E7". Trả null nếu không hợp lệ hoặc ≤ 0.</summary>
    public static decimal? Gia(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        var t = s.Trim().ToLowerInvariant()
            .Replace("vnđ", "").Replace("vnd", "").Replace("₫", "").Replace("đ", "").Replace(" ", "").Replace(" ", "");

        decimal giaTri;
        if (NhomNghin().IsMatch(t))
        {
            giaTri = decimal.Parse(t.Replace(".", "").Replace(",", ""), CultureInfo.InvariantCulture);
        }
        else if (!decimal.TryParse(t, NumberStyles.Number | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out giaTri))
        {
            return null;
        }

        giaTri = Math.Round(giaTri, 0);
        return giaTri > 0 && giaTri < 100_000_000_000m ? giaTri : null;
    }

    /// <summary>"36", "36 tháng", "3 năm", "36T" → số tháng.</summary>
    public static int? BaoHanh(string? s)
    {
        var t = Chu(s);
        var so = SoDauTien().Match(t);
        if (!so.Success) return null;
        var n = int.Parse(so.Value, CultureInfo.InvariantCulture);
        return t.Contains("nam") || t.Contains("year") ? n * 12 : n;
    }

    /// <summary>Mã hãng từ tên: "G.Skill" → "GSKILL" (tối đa 20 ký tự).</summary>
    public static string MaHang(string tenHang)
    {
        var ma = new string(Chu(tenHang).ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());
        return ma.Length > 20 ? ma[..20] : ma;
    }

    /// <summary>Làm tròn lên 10.000đ.</summary>
    public static decimal LamTronGia(decimal gia) => Math.Ceiling(gia / 10_000m) * 10_000m;

    [GeneratedRegex(@"^\d{1,3}([.,]\d{3})+$")]
    private static partial Regex NhomNghin();

    [GeneratedRegex(@"\d+")]
    private static partial Regex SoDauTien();
}
