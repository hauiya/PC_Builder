using PCManagement.Domain.Enums;

namespace PCManagement.Domain.Entities.Catalog;

public class TanNhiet : LinhKien
{
    public LoaiTanNhiet Loai { get; set; }
    /// <summary>Chiều cao tản khí (mm). Tản nước = 0.</summary>
    public int ChieuCaoMM { get; set; }
    public int TDPToiDa { get; set; }

    public ICollection<TanNhietSocket> TanNhietSockets { get; set; } = new List<TanNhietSocket>();
}
