using PCManagement.Application.Compatibility.Models;

namespace PCManagement.Application.Compatibility.Abstractions;

/// <summary>
/// Mỗi quy tắc tương thích là 1 class implement interface này (R1…R9).
/// Thêm quy tắc mới = thêm 1 class + 1 dòng đăng ký trong CompatibilityModule.
/// Trả về rỗng nếu hợp lệ hoặc nếu cấu hình chưa đủ linh kiện để kiểm tra.
/// </summary>
public interface ICompatibilityRule
{
    string MaQuyTac { get; }
    string TenQuyTac { get; }
    IEnumerable<KetQuaKiemTra> KiemTra(CauHinh cauHinh, BoiCanhKiemTra boiCanh);
}
