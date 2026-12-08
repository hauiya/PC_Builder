using PCManagement.Domain.Entities.Catalog;

namespace PCManagement.Domain.Entities.Recommendation;

public class PhanBoNganSach
{
    public string MaHoSo { get; set; } = "";
    public string MaNhom { get; set; } = "";
    /// <summary>Phần trăm ngân sách (0–100).</summary>
    public decimal TyLe { get; set; }
    /// <summary>Cao = quan trọng: nâng trước khi dư tiền, hạ sau cùng khi thiếu tiền.</summary>
    public int MucDoUuTien { get; set; }

    public HoSoNhuCau? HoSoNhuCau { get; set; }
    public NhomLinhKien? NhomLinhKien { get; set; }

    public decimal TinhHanMuc(decimal nganSach) => Math.Round(nganSach * TyLe / 100m, 0);
}
