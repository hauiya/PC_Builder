using PCManagement.Domain.Entities.Import;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Domain.Enums;

namespace PCManagement.Domain.Entities.Catalog;

public class LichSuGia
{
    public int MaLS { get; set; }
    public string MaLK { get; set; } = "";
    public decimal GiaCu { get; set; }
    public decimal GiaMoi { get; set; }
    public LoaiGia LoaiGia { get; set; }
    public DateTime NgayThayDoi { get; set; } = DateTime.Now;
    public NguonThayDoiGia Nguon { get; set; }
    public string? MaLan { get; set; }
    public string MaND { get; set; } = "";

    public LinhKien? LinhKien { get; set; }
    public LanNhapFile? LanNhapFile { get; set; }
    public NguoiDung? NguoiDung { get; set; }
}
