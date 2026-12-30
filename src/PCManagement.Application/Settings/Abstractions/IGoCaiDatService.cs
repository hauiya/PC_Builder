using PCManagement.Application.Settings.Dtos;

namespace PCManagement.Application.Settings.Abstractions;

/// <summary>
/// Gỡ phần mềm khỏi máy này. Máy nhân viên chỉ dọn máy mình; máy chủ thì xóa thêm CSDL của cửa hàng.
/// SQL Server được giữ lại vì phần mềm khác có thể đang dùng.
/// </summary>
public interface IGoCaiDatService
{
    /// <summary>Những gì sẽ bị xóa, để người dùng xem trước. Không xóa gì.</summary>
    Task<PhamViGoCaiDat> XemTruocAsync(CancellationToken ct = default);

    /// <summary>
    /// Bước 1: sao lưu (nếu có chọn chỗ cất), xóa CSDL trên máy chủ, rồi thư mục dữ liệu riêng của máy này.
    /// Không xóa được CSDL thì ném BusinessException và chưa xóa gì khác.
    /// </summary>
    /// <param name="thuMucSaoLuu">Nơi cất bản sao lưu làm trước khi xóa. null là không sao lưu.</param>
    Task<KetQuaGoCaiDat> XoaDuLieuAsync(string? thuMucSaoLuu, CancellationToken ct = default);

    /// <summary>Bước 2: xóa file của phần mềm. Đang chạy từ mã nguồn thì không xóa gì, vì không biết file nào là của gói cài đặt.</summary>
    /// <returns>File không xóa được, ví dụ bị phần mềm diệt virus chặn. Không kể file đang chạy, vì bước 3 xóa được.</returns>
    IReadOnlyList<string> XoaPhanMem();

    /// <summary>Bước 3, gọi ngay trước khi đóng phần mềm: chạy ngầm để xóa nốt file đang chạy sau khi phần mềm đóng.</summary>
    void DonNotSauKhiDong();
}
