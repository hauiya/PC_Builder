namespace PCManagement.Infrastructure;

/// <summary>
/// Thư mục riêng của máy này: lựa chọn kết nối, ảnh đã tải về, bản tự sao lưu, nhật ký lỗi. Mặc định %AppData%\PCManagement.
/// Đặt biến môi trường PCADVISOR_THUMUC thì dùng thư mục khác, để thử máy chủ và máy nhân viên trên cùng một máy tính.
/// </summary>
public static class ThuMucMayNay
{
    public static string Goc { get; } = Environment.GetEnvironmentVariable("PCADVISOR_THUMUC") is { Length: > 0 } rieng
        ? rieng
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PCManagement");
}
