using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.HeThong;

namespace PCManagement.Domain.Entities.Import;

public class LanNhapFile
{
    public string MaLan { get; set; } = "";
    public string MaNPP { get; set; } = "";
    public string MaND { get; set; } = "";
    public string TenFile { get; set; } = "";
    public DateTime ThoiGian { get; set; } = DateTime.Now;
    public int SoDongMoi { get; set; }
    public int SoDongDoiGia { get; set; }
    public int SoDongLoi { get; set; }

    public NhaPhanPhoi? NhaPhanPhoi { get; set; }
    public NguoiDung? NguoiDung { get; set; }
    public ICollection<LichSuGia> LichSuGias { get; set; } = new List<LichSuGia>();
}
