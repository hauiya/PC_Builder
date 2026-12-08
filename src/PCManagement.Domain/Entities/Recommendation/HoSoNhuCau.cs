namespace PCManagement.Domain.Entities.Recommendation;

/// <summary>Hồ sơ nhu cầu (Văn phòng, Game AAA, Dựng phim…). Lưu trong CSDL để thêm mới không cần sửa code.</summary>
public class HoSoNhuCau
{
    public string MaHoSo { get; set; } = "";
    public string TenHoSo { get; set; } = "";
    public string? MoTa { get; set; }
    public bool CanVGARoi { get; set; }
    public int RAMToiThieuGB { get; set; }
    public int SSDToiThieuGB { get; set; }
    public int DiemCPUToiThieu { get; set; }
    public int DiemVGAToiThieu { get; set; }
    public bool DangDung { get; set; } = true;

    public ICollection<PhanBoNganSach> PhanBoNganSachs { get; set; } = new List<PhanBoNganSach>();

    /// <summary>Tổng tỷ lệ phân bổ phải bằng 100%.</summary>
    public bool KiemTraTongTyLe() => PhanBoNganSachs.Sum(p => p.TyLe) == 100m;
}
