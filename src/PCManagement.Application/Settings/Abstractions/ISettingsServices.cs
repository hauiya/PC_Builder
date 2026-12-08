using PCManagement.Application.Quotation.Dtos;
using PCManagement.Application.Settings.Dtos;

namespace PCManagement.Application.Settings.Abstractions;

public interface ICaiDatService
{
    Task<CaiDatCuaHangDto> LayAsync(CancellationToken ct = default);
    Task LuuAsync(CaiDatCuaHangDto dto, CancellationToken ct = default);
    /// <summary>Tên, địa chỉ, SĐT, đường dẫn logo để in trên báo giá.</summary>
    Task<ThongTinCuaHangDto> LayThongTinInAsync(CancellationToken ct = default);
}

public interface IDashboardService
{
    Task<DashboardDto> LayTongQuanAsync(CancellationToken ct = default);
}

/// <summary>Sao lưu: BACKUP DATABASE ra .bak + copy thư mục ảnh. Cài đặt ở Infrastructure/Backup.</summary>
public interface IBackupService
{
    Task<string> SaoLuuAsync(string thuMucDich, CancellationToken ct = default);
    Task KhoiPhucAsync(string duongDanBak, CancellationToken ct = default);
}

public interface IAuthService
{
    Task<bool> DangNhapAsync(string tenDangNhap, string matKhau, CancellationToken ct = default);
    void DangXuat();
}
