using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace PCManagement.Application.Quotation.Services;

/// <summary>Quy tắc SĐT / email khách hàng trên báo giá (dùng chung cho Service và màn hình).</summary>
public static partial class KiemTraLienHe
{
    public const string LoiSoDienThoai = "Số điện thoại phải gồm đúng 10 chữ số.";
    public const string LoiEmail = "Email chưa đúng định dạng";

    /// <summary>Đúng 10 chữ số, không dấu cách / dấu chấm / dấu +.</summary>
    public static bool SoDienThoaiHopLe([NotNullWhen(true)] string? sdt) => sdt is { Length: 10 } && sdt.All(char.IsAsciiDigit);

    /// <summary>Dạng ten@gmail.com (không phân biệt hoa thường).</summary>
    public static bool EmailHopLe([NotNullWhen(true)] string? email) => email is not null && MauEmail().IsMatch(email.Trim());

    [GeneratedRegex(@"^[A-Za-z0-9](?:[A-Za-z0-9._%+-]*[A-Za-z0-9])?@gmail\.com$", RegexOptions.IgnoreCase)]
    private static partial Regex MauEmail();
}
