using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Data.SqlClient;
using PCManagement.Application.Common.Exceptions;

namespace PCManagement.Infrastructure.KetNoi;

public enum KieuKetNoi
{
    /// <summary>Máy chủ dùng một mình. Theo appsettings(.Local).json, mặc định LocalDB; máy không có LocalDB thì <see cref="TuDongKetNoi"/> tìm SQL Server đã cài.</summary>
    MotMay,
    /// <summary>Máy chủ cho máy khác nối vào: CSDL nằm trên SQL Server của máy này.</summary>
    MayQuanLy,
    /// <summary>Dùng CSDL trên máy chủ qua mạng, không tạo gì trên máy này.</summary>
    MayNhanVien,
}

/// <summary>Lựa chọn ở màn "Kết nối dữ liệu". Đổi thành chuỗi kết nối bằng <see cref="TaoChuoiKetNoi"/>.</summary>
public record CauHinhKetNoi
{
    public const int CongMacDinh = 1433;
    public const string TenCSDLMacDinh = "PCComponentDB";
    /// <summary>Tài khoản SQL mà database/02_TaoTaiKhoanNhanVien.sql tạo trên máy chủ. Hai bên phải khớp nhau, có test canh việc này.</summary>
    public const string TaiKhoanMacDinh = "nhanvien_app";
    public const string MatKhauMacDinh = "123456";

    public KieuKetNoi Kieu { get; init; } = KieuKetNoi.MotMay;
    /// <summary>Người dùng đã tự chọn <see cref="Kieu"/>. Bản 2.x không ghi mục này: máy nào mở phần mềm cũng bị coi là máy chủ.</summary>
    public bool DaChon { get; init; }
    /// <summary>Đã biết máy này là máy chủ hay máy nhân viên. Chưa biết thì phải hỏi trước, chưa được tạo gì.</summary>
    [JsonIgnore]
    public bool DaChonVaiTro => DaChon || Kieu != KieuKetNoi.MotMay;
    /// <summary>Một máy: SQL Server mà phần mềm đã tự tìm thấy và đang chứa dữ liệu. null khi dùng LocalDB hoặc server ghi trong appsettings.</summary>
    public string? ServerMotMay { get; init; }
    /// <summary>Máy chủ cho máy khác nối vào: tên SQL Server trên máy này, ví dụ localhost hoặc .\SQLEXPRESS. Rỗng khi chưa chọn lần nào.</summary>
    public string TenServer { get; init; } = "";
    /// <summary>Máy nhân viên: IP hoặc tên máy chủ.</summary>
    public string DiaChi { get; init; } = "";
    public int Cong { get; init; } = CongMacDinh;
    public string TenCSDL { get; init; } = TenCSDLMacDinh;
    public string TaiKhoan { get; init; } = "";
    public string MatKhau { get; init; } = "";

    /// <summary>Chưa nhập tài khoản SQL thì điền sẵn tài khoản mặc định, máy nhân viên chỉ còn phải gõ địa chỉ máy chủ.</summary>
    public CauHinhKetNoi DienTaiKhoanMacDinh() => this with
    {
        TaiKhoan = TaiKhoan.Length > 0 ? TaiKhoan : TaiKhoanMacDinh,
        MatKhau = MatKhau.Length > 0 || TaiKhoan is not ("" or TaiKhoanMacDinh) ? MatKhau : MatKhauMacDinh,
    };

    /// <summary>null khi dùng chuỗi kết nối trong appsettings.</summary>
    public string? TaoChuoiKetNoi()
    {
        if (Kieu == KieuKetNoi.MotMay) return null;
        KiemTra();
        // Dùng builder để ký tự đặc biệt trong mật khẩu không làm hỏng chuỗi kết nối
        var b = new SqlConnectionStringBuilder
        {
            InitialCatalog = TenCSDL.Trim(),
            TrustServerCertificate = true,   // SQL Server Express dùng chứng chỉ tự ký; đường truyền vẫn được mã hóa
            MultipleActiveResultSets = true,
            ConnectTimeout = 8,
        };
        if (Kieu == KieuKetNoi.MayQuanLy)
        {
            b.DataSource = TenServer.Trim();
            b.IntegratedSecurity = true;
        }
        else
        {
            b.DataSource = $"tcp:{DiaChi.Trim()},{Cong}";
            b.UserID = TaiKhoan.Trim();
            b.Password = MatKhau;
        }
        return b.ConnectionString;
    }

    private void KiemTra()
    {
        if (string.IsNullOrWhiteSpace(TenCSDL)) throw new ValidationException("Chưa nhập tên cơ sở dữ liệu.");
        if (Kieu == KieuKetNoi.MayQuanLy)
        {
            if (string.IsNullOrWhiteSpace(TenServer)) throw new ValidationException("Chưa nhập tên SQL Server.");
            if (TenServer.Contains("(localdb)", StringComparison.OrdinalIgnoreCase))
                throw new ValidationException("LocalDB không cho máy khác nối vào. Hãy nhập tên một bản SQL Server khác trên máy này, ví dụ localhost hoặc .\\SQLEXPRESS.");
            return;
        }
        if (string.IsNullOrWhiteSpace(DiaChi)) throw new ValidationException("Chưa nhập địa chỉ máy chủ (ví dụ 192.168.1.10).");
        if (DiaChi.Trim().IndexOfAny([' ', ',', ';', '\\', '/', ':']) >= 0)
            throw new ValidationException("Địa chỉ máy chủ chỉ gồm IP hoặc tên máy, không kèm cổng hay dấu \\.");
        if (Cong is < 1 or > 65535) throw new ValidationException("Cổng phải từ 1 đến 65535.");
        if (string.IsNullOrWhiteSpace(TaiKhoan)) throw new ValidationException("Chưa nhập tài khoản SQL.");
        if (string.IsNullOrEmpty(MatKhau)) throw new ValidationException("Chưa nhập mật khẩu SQL.");
    }
}

/// <summary>Mã hóa mật khẩu SQL trước khi ghi file. Bản WPF dùng DPAPI của Windows.</summary>
public interface IBaoVeMatKhau
{
    string MaHoa(string matKhau);
    /// <summary>null nếu không giải mã được (file chép từ máy hoặc tài khoản Windows khác).</summary>
    string? GiaiMa(string daMaHoa);
}

/// <summary>
/// Đọc / ghi lựa chọn kết nối của RIÊNG máy này. File nằm ngoài thư mục mã nguồn
/// (%AppData%\PCManagement\ketnoi.json) nên không bị đưa lên GitHub, và mật khẩu đã được mã hóa.
/// </summary>
public class KhoCauHinhKetNoi(string duongDan, IBaoVeMatKhau baoVe)
{
    /// <summary>Khóa cấu hình cho biết máy này đang dùng kiểu kết nối nào.</summary>
    public const string KhoaKieu = "KetNoi:Kieu";
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static string DuongDanMacDinh => Path.Combine(ThuMucMayNay.Goc, "ketnoi.json");

    public CauHinhKetNoi Doc()
    {
        try
        {
            if (!File.Exists(duongDan)) return new CauHinhKetNoi();
            var c = JsonSerializer.Deserialize<CauHinhKetNoi>(File.ReadAllText(duongDan)) ?? new CauHinhKetNoi();
            // Bản 2.3.0 trở về trước luôn ghi sẵn tên này vào file, kể cả khi người dùng chưa chọn
            if (c.Kieu != KieuKetNoi.MayQuanLy && c.TenServer == @".\SQLEXPRESS") c = c with { TenServer = "" };
            return c with { MatKhau = c.MatKhau.Length == 0 ? "" : baoVe.GiaiMa(c.MatKhau) ?? "" };
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return new CauHinhKetNoi();
        }
    }

    public void Ghi(CauHinhKetNoi c)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(duongDan)!);
        var luu = c with { MatKhau = c.MatKhau.Length == 0 ? "" : baoVe.MaHoa(c.MatKhau) };
        File.WriteAllText(duongDan, JsonSerializer.Serialize(luu, Json));
    }

    /// <summary>Các khóa ghi đè lên appsettings khi khởi động.</summary>
    public IReadOnlyDictionary<string, string?> TaoGhiDe()
    {
        var c = Doc();
        var kq = new Dictionary<string, string?> { [KhoaKieu] = c.Kieu.ToString() };
        try
        {
            if (c.TaoChuoiKetNoi() is { } cs) kq["ConnectionStrings:Default"] = cs;
        }
        catch (ValidationException)
        {
            // Thiếu thông tin (ví dụ không giải mã được mật khẩu): KHÔNG lặng lẽ quay về CSDL trên máy này,
            // nếu không nhân viên sẽ nhập đơn vào nhầm chỗ. Chuỗi này nối thất bại → màn Kết nối hiện ra.
            kq["ConnectionStrings:Default"] = "Server=tcp:127.0.0.1,1;Connect Timeout=1;User ID=chua-cau-hinh;Password=x;TrustServerCertificate=True";
        }
        return kq;
    }
}
