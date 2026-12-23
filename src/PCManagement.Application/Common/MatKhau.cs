using System.Security.Cryptography;
using System.Text;

namespace PCManagement.Application.Common;

/// <summary>
/// Băm mật khẩu bằng PBKDF2-SHA256 (100.000 vòng) với salt 16 byte ngẫu nhiên.
/// Lưu dạng hex: MatKhauHash CHAR(64) = 32 byte, Salt CHAR(32) = 16 byte.
/// Vẫn kiểm tra được kiểu cũ SHA-256(salt + mật khẩu) của dữ liệu tạo ở những bản đầu để nâng cấp dần.
/// </summary>
public static class MatKhau
{
    public const int DoDaiToiThieu = 6;
    private const int SoVong = 100_000;

    public static string TaoSalt() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

    public static string Bam(string matKhau, string salt)
        => Convert.ToHexString(Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(matKhau), Convert.FromHexString(salt),
            SoVong, HashAlgorithmName.SHA256, 32));

    /// <summary>Kiểu băm cũ – chỉ để kiểm tra, không dùng để lưu mới.</summary>
    public static string BamKieuCu(string matKhau, string salt)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(salt + matKhau)));

    /// <summary>So khớp mật khẩu; <paramref name="laKieuCu"/> = true nếu khớp theo kiểu cũ (nên băm lại).</summary>
    public static bool KhopMatKhau(string matKhau, string salt, string hash, out bool laKieuCu)
    {
        laKieuCu = false;
        if (string.IsNullOrEmpty(salt) || string.IsNullOrEmpty(hash)) return false;
        var mong = Convert.FromHexString(hash.Trim());
        if (CryptographicOperations.FixedTimeEquals(Convert.FromHexString(Bam(matKhau, salt.Trim())), mong)) return true;
        laKieuCu = CryptographicOperations.FixedTimeEquals(Convert.FromHexString(BamKieuCu(matKhau, salt.Trim())), mong);
        return laKieuCu;
    }
}
