using System.Text.RegularExpressions;
using PCManagement.Application.Common;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Application.Settings.Dtos;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Settings.Services;

/// <summary>Đăng nhập, đổi mật khẩu và quản lý tài khoản nhân viên.</summary>
public partial class AuthService(IRepository<NguoiDung> repo, IPhienDangNhap phien) : IAuthService
{
    public const string MatKhauMacDinh = "admin123";

    public async Task<bool> DangNhapAsync(string tenDangNhap, string matKhau, CancellationToken ct = default)
    {
        var ten = (tenDangNhap ?? "").Trim().ToLowerInvariant();
        var nd = (await repo.FindAsync(n => n.TenDangNhap == ten, ct).ConfigureAwait(false)).FirstOrDefault();
        if (nd is null || !nd.DangHoatDong || !MatKhau.KhopMatKhau(matKhau ?? "", nd.Salt, nd.MatKhauHash, out var kieuCu))
        {
            await Task.Delay(400, ct).ConfigureAwait(false);   // làm chậm đoán mật khẩu
            return false;
        }

        if (kieuCu)
        {
            // Nâng cấp băm kiểu cũ (SHA-256 GĐ1) lên PBKDF2 ngay khi đăng nhập đúng
            nd.Salt = MatKhau.TaoSalt();
            nd.MatKhauHash = MatKhau.Bam(matKhau!, nd.Salt);
            await repo.UpdateAsync(nd, ct).ConfigureAwait(false);
        }
        phien.DatNguoiDung(nd.MaND, nd.TenDangNhap, nd.HoTen, nd.VaiTro == VaiTro.ChuCuaHang);
        return true;
    }

    public void DangXuat() => phien.Xoa();

    public async Task DoiMatKhauAsync(string matKhauCu, string matKhauMoi, CancellationToken ct = default)
    {
        var nd = await LayHienTaiAsync(ct).ConfigureAwait(false);
        if (!MatKhau.KhopMatKhau(matKhauCu ?? "", nd.Salt, nd.MatKhauHash, out _))
            throw new ValidationException("Mật khẩu hiện tại không đúng.");
        KiemTraMatKhauMoi(matKhauMoi);
        if (matKhauMoi == matKhauCu) throw new ValidationException("Mật khẩu mới phải khác mật khẩu hiện tại.");
        nd.Salt = MatKhau.TaoSalt();
        nd.MatKhauHash = MatKhau.Bam(matKhauMoi, nd.Salt);
        await repo.UpdateAsync(nd, ct).ConfigureAwait(false);
    }

    public async Task<bool> DangDungMatKhauMacDinhAsync(CancellationToken ct = default)
    {
        if (!phien.DaDangNhap) return false;
        var nd = await repo.GetByIdAsync([phien.MaND], ct).ConfigureAwait(false);
        return nd is not null && MatKhau.KhopMatKhau(MatKhauMacDinh, nd.Salt, nd.MatKhauHash, out _);
    }

    public async Task<IReadOnlyList<NguoiDungDto>> LayDanhSachAsync(CancellationToken ct = default)
    {
        YeuCauChuCuaHang();
        return (await repo.GetAllAsync(ct).ConfigureAwait(false))
            .OrderBy(n => n.MaND)
            .Select(n => new NguoiDungDto(n.MaND, n.TenDangNhap, n.HoTen, n.VaiTro == VaiTro.ChuCuaHang, n.DangHoatDong))
            .ToList();
    }

    public async Task<string> ThemNguoiDungAsync(string tenDangNhap, string hoTen, string matKhau, bool laChuCuaHang, CancellationToken ct = default)
    {
        YeuCauChuCuaHang();
        var ten = (tenDangNhap ?? "").Trim().ToLowerInvariant();
        if (!TenHopLe().IsMatch(ten))
            throw new ValidationException("Tên đăng nhập 3–50 ký tự, chỉ gồm chữ không dấu, số, dấu chấm, gạch dưới.");
        if (string.IsNullOrWhiteSpace(hoTen)) throw new ValidationException("Chưa nhập họ tên.");
        KiemTraMatKhauMoi(matKhau);
        var tatCa = await repo.GetAllAsync(ct).ConfigureAwait(false);
        if (tatCa.Any(n => n.TenDangNhap == ten)) throw new ValidationException($"Tên đăng nhập \"{ten}\" đã có.");

        var so = tatCa.Select(n => int.TryParse(n.MaND.Replace("ND", ""), out var x) ? x : 0).DefaultIfEmpty(0).Max() + 1;
        var salt = MatKhau.TaoSalt();
        var nd = new NguoiDung
        {
            MaND = $"ND{so:000}", TenDangNhap = ten, HoTen = hoTen.Trim(), Salt = salt, MatKhauHash = MatKhau.Bam(matKhau, salt),
            VaiTro = laChuCuaHang ? VaiTro.ChuCuaHang : VaiTro.NhanVien, DangHoatDong = true,
        };
        await repo.AddAsync(nd, ct).ConfigureAwait(false);
        return nd.MaND;
    }

    public async Task DatTrangThaiAsync(string maND, bool dangHoatDong, CancellationToken ct = default)
    {
        YeuCauChuCuaHang();
        if (maND == phien.MaND && !dangHoatDong) throw new ValidationException("Không thể tự khóa tài khoản đang đăng nhập.");
        var nd = await repo.GetByIdAsync([maND], ct).ConfigureAwait(false) ?? throw new NotFoundException("tài khoản", maND);
        if (!dangHoatDong && nd.VaiTro == VaiTro.ChuCuaHang
            && (await repo.CountAsync(n => n.VaiTro == VaiTro.ChuCuaHang && n.DangHoatDong, ct).ConfigureAwait(false)) <= 1)
            throw new ValidationException("Phải còn ít nhất 1 tài khoản Chủ cửa hàng đang hoạt động.");
        nd.DangHoatDong = dangHoatDong;
        await repo.UpdateAsync(nd, ct).ConfigureAwait(false);
    }

    public async Task DatLaiMatKhauAsync(string maND, string matKhauMoi, CancellationToken ct = default)
    {
        YeuCauChuCuaHang();
        KiemTraMatKhauMoi(matKhauMoi);
        var nd = await repo.GetByIdAsync([maND], ct).ConfigureAwait(false) ?? throw new NotFoundException("tài khoản", maND);
        nd.Salt = MatKhau.TaoSalt();
        nd.MatKhauHash = MatKhau.Bam(matKhauMoi, nd.Salt);
        await repo.UpdateAsync(nd, ct).ConfigureAwait(false);
    }

    private async Task<NguoiDung> LayHienTaiAsync(CancellationToken ct)
    {
        if (!phien.DaDangNhap) throw new BusinessException("Chưa đăng nhập.");
        return await repo.GetByIdAsync([phien.MaND], ct).ConfigureAwait(false) ?? throw new NotFoundException("tài khoản", phien.MaND);
    }

    private void YeuCauChuCuaHang()
    {
        if (!phien.DaDangNhap || !phien.LaChuCuaHang) throw new BusinessException("Chỉ Chủ cửa hàng được quản lý tài khoản.");
    }

    private static void KiemTraMatKhauMoi(string matKhau)
    {
        if (string.IsNullOrEmpty(matKhau) || matKhau.Length < MatKhau.DoDaiToiThieu)
            throw new ValidationException($"Mật khẩu phải có ít nhất {MatKhau.DoDaiToiThieu} ký tự.");
        if (matKhau.Length > 100) throw new ValidationException("Mật khẩu tối đa 100 ký tự.");
    }

    [GeneratedRegex(@"^[a-z0-9._]{3,50}$")]
    private static partial Regex TenHopLe();
}
