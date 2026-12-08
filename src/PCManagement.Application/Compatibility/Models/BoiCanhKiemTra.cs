using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.Recommendation;

namespace PCManagement.Application.Compatibility.Models;

/// <summary>Dữ liệu tham chiếu cho các quy tắc (nạp 1 lần, dùng cho nhiều lần kiểm tra).</summary>
public class BoiCanhKiemTra
{
    public decimal HeSoDuPhongNguon { get; init; } = 1.3m;
    public IReadOnlyList<ChipsetDoiCPU> ChipsetDoiCPUs { get; init; } = Array.Empty<ChipsetDoiCPU>();
    /// <summary>Socket mà từng tản nhiệt hỗ trợ: MaLK tản → danh sách MaSocket.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> SocketTanNhiet { get; init; }
        = new Dictionary<string, IReadOnlyList<string>>();
    /// <summary>Hồ sơ nhu cầu đang tư vấn (R9 cần biết có bắt buộc VGA rời không). Null khi ghép tay.</summary>
    public HoSoNhuCau? HoSoNhuCau { get; init; }
}
