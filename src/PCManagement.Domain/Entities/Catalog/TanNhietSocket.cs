namespace PCManagement.Domain.Entities.Catalog;

/// <summary>Bảng nối n-n: tản nhiệt hỗ trợ những socket nào.</summary>
public class TanNhietSocket
{
    public string MaLK { get; set; } = "";
    public string MaSocket { get; set; } = "";

    public TanNhiet? TanNhiet { get; set; }
    public Socket? Socket { get; set; }
}
