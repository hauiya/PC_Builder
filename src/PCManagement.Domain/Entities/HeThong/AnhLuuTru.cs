namespace PCManagement.Domain.Entities.HeThong;

/// <summary>
/// Nội dung file ảnh (ảnh linh kiện, logo) lưu trong CSDL để mọi máy cùng nối vào CSDL đều thấy.
/// Thư mục ảnh trên từng máy chỉ là bản chép lại cho nhanh.
/// </summary>
public class AnhLuuTru
{
    /// <summary>Trùng với LinhKien.Anh hoặc giá trị cài đặt Logo.</summary>
    public string TenFile { get; set; } = "";
    public byte[] NoiDung { get; set; } = [];
}
