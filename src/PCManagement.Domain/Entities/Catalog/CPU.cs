namespace PCManagement.Domain.Entities.Catalog;

public class CPU : LinhKien
{
    /// <summary>null = chưa có thông số (linh kiện mới nhập từ file NPP, đang ẩn chờ bổ sung).</summary>
    public string? MaSocket { get; set; }
    public string DoiCPU { get; set; } = "";
    public int SoNhan { get; set; }
    public int SoLuongXuLy { get; set; }
    public int TDP { get; set; }
    public bool CoIGPU { get; set; }
    public bool KemTanNhiet { get; set; }
    /// <summary>Ví dụ "DDR5" hoặc "DDR4,DDR5".</summary>
    public string LoaiRAMHoTro { get; set; } = "";
    public int DiemHieuNang { get; set; }

    public Socket? Socket { get; set; }
}
