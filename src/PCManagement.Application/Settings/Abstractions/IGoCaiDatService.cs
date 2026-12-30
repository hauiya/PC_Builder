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

    /// <summary>Bước 2, gọi ngay trước khi đóng phần mềm: xóa file của phần mềm, phần đang chạy thì dọn nốt sau khi đóng.</summary>
    /// <returns>false nếu đang chạy từ mã nguồn, không biết file nào là của gói cài đặt nên không xóa.</returns>
    bool XoaPhanMem();
}
