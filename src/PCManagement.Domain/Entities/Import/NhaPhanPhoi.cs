namespace PCManagement.Domain.Entities.Import;

public class NhaPhanPhoi
{
    public string MaNPP { get; set; } = "";
    public string TenNPP { get; set; } = "";
    /// <summary>JSON ánh xạ cột: {"TenLK":"Tên hàng","GiaNhap":"Đơn giá",...}</summary>
    public string? MauAnhXaCot { get; set; }

    public ICollection<LanNhapFile> LanNhapFiles { get; set; } = new List<LanNhapFile>();
}
