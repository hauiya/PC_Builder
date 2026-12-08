namespace PCManagement.Domain.Entities.HeThong;

/// <summary>Cài đặt dạng khóa–giá trị. Danh sách khóa ở <see cref="Common.KhoaCaiDat"/>.</summary>
public class CaiDat
{
    public string Khoa { get; set; } = "";
    public string GiaTri { get; set; } = "";
}
