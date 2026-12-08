namespace PCManagement.Domain.Entities.Catalog;

public class Socket
{
    public string MaSocket { get; set; } = "";
    public string TenSocket { get; set; } = "";

    public ICollection<TanNhietSocket> TanNhietSockets { get; set; } = new List<TanNhietSocket>();
}
