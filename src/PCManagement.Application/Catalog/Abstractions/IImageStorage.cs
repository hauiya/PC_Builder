namespace PCManagement.Application.Catalog.Abstractions;

/// <summary>Lưu ảnh linh kiện vào thư mục ảnh của ứng dụng và CSDL dùng chung. Cài đặt ở Infrastructure/Storage.</summary>
public interface IImageStorage
{
    string ThuMucAnh { get; }

    /// <summary>Sao chép file ảnh người dùng chọn vào thư mục ảnh; trả về tên file để lưu CSDL.</summary>
    Task<string> LuuAnhAsync(string duongDanNguon, CancellationToken ct = default);

    /// <summary>Đường dẫn đầy đủ để hiển thị; null nếu không có ảnh hoặc file đã bị xóa.</summary>
    string? LayDuongDanDayDu(string? tenFile);

    /// <summary>true = nội dung ảnh còn được lưu trong CSDL để các máy khác dùng chung.</summary>
    bool LuuTrongCSDL => false;
}
