using PCManagement.Application.Settings.Dtos;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.Import;

namespace PCManagement.Application.Settings.Abstractions;

/// <summary>
/// Dữ liệu đóng sẵn trong file PCManagement.DuLieu.dll đặt cạnh phần mềm, để đưa cả danh mục vào CSDL trống trong một lần bấm.
/// Không có file này thì phần mềm vẫn chạy bình thường, chỉ không mời nạp nhanh.
/// </summary>
public interface IGoiDuLieu
{
    /// <summary>Linh kiện kèm thông số, giá, tồn kho. Anh là tên file, nội dung lấy bằng <see cref="MoAnh"/>.</summary>
    IReadOnlyList<LinhKien> TaoLinhKien();
    /// <summary>MaND để trống, phần mềm điền người bấm nạp.</summary>
    IReadOnlyList<LichSuGia> TaoLichSuGia();
    IReadOnlyList<NhaPhanPhoi> TaoNhaPhanPhoi();
    Stream? MoAnh(string tenFile);
}

/// <summary>Nạp nhanh dữ liệu có sẵn vào danh mục trống, và dọn nó đi khi không cần nữa (kể cả linh kiện mẫu bản 2.x tự nạp).</summary>
public interface IDuLieuCoSanService
{
    /// <summary>Số linh kiện nạp nhanh được. 0 nếu không có file dữ liệu, hoặc danh mục đã có linh kiện.</summary>
    Task<int> SoNapDuocAsync(CancellationToken ct = default);
    /// <summary>Đưa toàn bộ linh kiện, ảnh, lịch sử giá và nhà phân phối vào CSDL. Chỉ khi danh mục còn trống; tài khoản và cài đặt giữ nguyên.</summary>
    Task<KetQuaNapNhanh> NapAsync(CancellationToken ct = default);

    /// <summary>Đếm linh kiện có sẵn còn nguyên như lúc nạp: chưa sửa và chưa có trong báo giá nào.</summary>
    Task<LinhKienCoSan> DemAsync(CancellationToken ct = default);
    /// <summary>Tự sao lưu, rồi xóa linh kiện có sẵn còn nguyên và nhà phân phối mẫu chưa dùng. Thứ cửa hàng đã dùng thì giữ lại.</summary>
    Task<KetQuaXoaCoSan> XoaAsync(CancellationToken ct = default);
}
