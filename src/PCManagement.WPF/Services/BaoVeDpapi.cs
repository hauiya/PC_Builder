using System.Security.Cryptography;
using System.Text;
using PCManagement.Infrastructure.KetNoi;

namespace PCManagement.WPF.Services;

/// <summary>Mã hóa bằng DPAPI: chỉ tài khoản Windows đang dùng trên đúng máy này giải mã được.</summary>
public class BaoVeDpapi : IBaoVeMatKhau
{
    public string MaHoa(string matKhau)
        => Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(matKhau), null, DataProtectionScope.CurrentUser));

    public string? GiaiMa(string daMaHoa)
    {
        try
        {
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(daMaHoa), null, DataProtectionScope.CurrentUser));
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            return null;
        }
    }
}
