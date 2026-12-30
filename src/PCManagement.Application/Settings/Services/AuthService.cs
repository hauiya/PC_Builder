using System.Text.RegularExpressions;
using PCManagement.Application.Common;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Application.Settings.Dtos;
using PCManagement.Domain.Entities.HeThong;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Settings.Services;

/// <summary>
/// Đăng nhập, mật khẩu và quản lý tài khoản.
/// Thao tác quản lý luôn hỏi lại CSDL về quyền, vì quyền có thể vừa bị đổi ở máy khác.
/// </summary>
public partial class AuthService(IRepository<NguoiDung> repo, IPhienDangNhap phien) : IAuthService
{
    public const string MatKhauMacDinh = "admin123";

    // ================= Phiên đăng nhập =================
    public async Task<bool> DangNhapAsync(string tenDangNhap, string matKhau, CancellationToken ct = default)
    {
        var nd = await TimTheoTenAsync(tenDangNhap, ct).ConfigureAwait(false);
        if (nd is null || !nd.DangHoatDong || !MatKhau.KhopMatKhau(matKhau ?? "", nd.Salt, nd.MatKhauHash, out var kieuCu))
        {
            await Task.Delay(400, ct).ConfigureAwait(false);   // làm chậm đoán mật khẩu
            return false;
        }

        if (kieuCu || nd.YeuCauMatKhauLuc is not null)
        {
            await repo.SuaAsync([nd.MaND], n =>
            {
                if (kieuCu) DatMatKhau(n, matKhau!);   // nâng cấp băm kiểu cũ (SHA-256) lên PBKDF2
                n.YeuCauMatKhauLuc = null;             // đã nhớ ra mật khẩu, không cần cấp lại nữa
            }, ct).ConfigureAwait(false);
        }
        phien.DatNguoiDung(nd.MaND, nd.TenDangNhap, nd.HoTen, nd.VaiTro);
        return true;
    }

    public void DangXuat() => phien.Xoa();

    public async Task<TinhTrangPhien> KiemTraPhienAsync(CancellationToken ct = default)
    {
        if (!phien.DaDangNhap) return new(null, 0);
        var (maND, vaiTro) = (phien.MaND, phien.VaiTro);
        var nd = await repo.GetByIdAsync([maND], ct).ConfigureAwait(false);
        if (nd is null) return new("Tài khoản này không còn trong hệ thống.", 0);
        if (!nd.DangHoatDong) return new($"Tài khoản {nd.TenDangNhap} vừa bị khóa nên đã được đăng xuất. Hãy liên hệ Chủ cửa hàng.", 0);
        if (nd.VaiTro != vaiTro) return new($"Quyền của tài khoản {nd.TenDangNhap} vừa đổi thành {nd.VaiTro.Ten()}. Hãy đăng nhập lại.", 0);

        var soYeuCau = vaiTro switch
        {
            VaiTro.ChuCuaHang => await repo.CountAsync(n => n.YeuCauMatKhauLuc != null && n.DangHoatDong, ct).ConfigureAwait(false),
            VaiTro.QuanLy => await repo.CountAsync(n => n.YeuCauMatKhauLuc != null && n.DangHoatDong && n.VaiTro == VaiTro.NhanVien, ct).ConfigureAwait(false),
            _ => 0,
        };
        return new(null, soYeuCau);
    }

    // ================= Mật khẩu =================
    public async Task DoiMatKhauAsync(string matKhauCu, string matKhauMoi, CancellationToken ct = default)
    {
        if (!phien.DaDangNhap) throw new BusinessException("Chưa đăng nhập.");
        var nd = await LayAsync(phien.MaND, ct).ConfigureAwait(false);
        if (!MatKhau.KhopMatKhau(matKhauCu ?? "", nd.Salt, nd.MatKhauHash, out _))
            throw new ValidationException("Mật khẩu hiện tại không đúng.");
        KiemTraMatKhauMoi(matKhauMoi);
        if (matKhauMoi == matKhauCu) throw new ValidationException("Mật khẩu mới phải khác mật khẩu hiện tại.");
        await repo.SuaAsync([nd.MaND], n => DatMatKhau(n, matKhauMoi), ct).ConfigureAwait(false);
    }

    public async Task<bool> DangDungMatKhauMacDinhAsync(CancellationToken ct = default)
    {
        if (!phien.DaDangNhap) return false;
        var nd = await repo.GetByIdAsync([phien.MaND], ct).ConfigureAwait(false);
        return nd is not null && MatKhau.KhopMatKhau(MatKhauMacDinh, nd.Salt, nd.MatKhauHash, out _);
    }

    public async Task YeuCauCapLaiMatKhauAsync(string tenDangNhap, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(tenDangNhap)) throw new ValidationException("Nhập tên đăng nhập trước, rồi bấm Quên mật khẩu.");
        var nd = await TimTheoTenAsync(tenDangNhap, ct).ConfigureAwait(false);
        // Im lặng bỏ qua, nếu không người lạ dò được tên đăng nhập nào có thật. Mật khẩu của Chủ cửa hàng thì không ai cấp lại được.
        if (nd is null || !nd.DangHoatDong || nd.VaiTro == VaiTro.ChuCuaHang) return;
        await repo.SuaAsync([nd.MaND], n => n.YeuCauMatKhauLuc = DateTime.Now, ct).ConfigureAwait(false);
    }

    public async Task DatLaiMatKhauAsync(string maND, string matKhauMoi, CancellationToken ct = default)
    {
        var toi = await YeuCauQuanLyAsync(ct).ConfigureAwait(false);
        KiemTraMatKhauMoi(matKhauMoi);
        var nd = await LayAsync(maND, ct).ConfigureAwait(false);
        if (nd.MaND == toi.MaND) throw new ValidationException("Đổi mật khẩu của chính mình thì dùng phần Đổi mật khẩu.");
        if (!DuocCapMatKhau(toi, nd)) throw new BusinessException("Quản lý chỉ cấp lại được mật khẩu cho Nhân viên. Tài khoản này phải do Chủ cửa hàng cấp.");
        await repo.SuaAsync([maND], n => DatMatKhau(n, matKhauMoi), ct).ConfigureAwait(false);
    }

    private static bool DuocCapMatKhau(NguoiDung toi, NguoiDung nd)
        => nd.MaND != toi.MaND && (toi.VaiTro == VaiTro.ChuCuaHang || (toi.VaiTro == VaiTro.QuanLy && nd.VaiTro == VaiTro.NhanVien));

    // ================= Chủ cửa hàng (chỉ một người) =================
    public Task<bool> CoChuCuaHangAsync(CancellationToken ct = default) => repo.ExistsAsync(n => n.VaiTro == VaiTro.ChuCuaHang, ct);

    public async Task<string> TaoChuCuaHangAsync(string tenDangNhap, string hoTen, string matKhau, CancellationToken ct = default)
    {
        await YeuCauQuanLyAsync(ct).ConfigureAwait(false);
        if (await CoChuCuaHangAsync(ct).ConfigureAwait(false)) throw new BusinessException("Cửa hàng đã có Chủ cửa hàng. Quyền này chỉ dành cho một người.");
        return await TaoTaiKhoanAsync(tenDangNhap, hoTen, matKhau, VaiTro.ChuCuaHang, ct).ConfigureAwait(false);
    }

    public Task YeuCauDuocKhoiPhucAsync(CancellationToken ct = default)
        => YeuCauChuNeuDaCoAsync("Chỉ Chủ cửa hàng được khôi phục dữ liệu, vì khôi phục thay luôn cả danh sách tài khoản.", ct);

    public Task YeuCauDuocXoaCuaHangAsync(CancellationToken ct = default)
        => YeuCauChuNeuDaCoAsync("Chỉ Chủ cửa hàng được gỡ cài đặt trên máy chủ, vì việc này xóa toàn bộ dữ liệu của cửa hàng.", ct);

    /// <summary>Việc của Chủ cửa hàng; cửa hàng chưa có chủ thì Quản lý được làm thay.</summary>
    private async Task YeuCauChuNeuDaCoAsync(string loi, CancellationToken ct)
    {
        var toi = await YeuCauQuanLyAsync(ct).ConfigureAwait(false);
        if (toi.VaiTro != VaiTro.ChuCuaHang && await CoChuCuaHangAsync(ct).ConfigureAwait(false)) throw new BusinessException(loi);
    }

    // ================= Quản lý tài khoản =================
    public async Task<IReadOnlyList<NguoiDungDto>> LayDanhSachAsync(CancellationToken ct = default)
    {
        var toi = await YeuCauQuanLyAsync(ct).ConfigureAwait(false);
        return (await repo.GetAllAsync(ct).ConfigureAwait(false))
            .OrderBy(n => n.MaND)
            .Select(n => new NguoiDungDto(n.MaND, n.TenDangNhap, n.HoTen, n.VaiTro, n.DangHoatDong, n.YeuCauMatKhauLuc, n.MaND == toi.MaND, DuocCapMatKhau(toi, n)))
            .ToList();
    }

    public async Task<string> ThemNguoiDungAsync(string tenDangNhap, string hoTen, string matKhau, VaiTro vaiTro, CancellationToken ct = default)
    {
        var toi = await YeuCauQuanLyAsync(ct).ConfigureAwait(false);
        KhongTraoQuyenChu(vaiTro);
        if (toi.VaiTro != VaiTro.ChuCuaHang && vaiTro != VaiTro.NhanVien)
            throw new BusinessException("Quản lý chỉ thêm được tài khoản Nhân viên. Tài khoản Quản lý phải do Chủ cửa hàng thêm.");
        return await TaoTaiKhoanAsync(tenDangNhap, hoTen, matKhau, vaiTro, ct).ConfigureAwait(false);
    }

    public async Task SuaNguoiDungAsync(string maND, string hoTen, VaiTro vaiTro, CancellationToken ct = default)
    {
        var toi = await YeuCauChuCuaHangAsync(ct).ConfigureAwait(false);
        KiemTraHoTen(hoTen);
        if (maND == toi.MaND) vaiTro = VaiTro.ChuCuaHang;   // Chủ cửa hàng tự sửa tên thì vẫn giữ quyền
        else KhongTraoQuyenChu(vaiTro);
        _ = await repo.SuaAsync([maND], n => (n.HoTen, n.VaiTro) = (hoTen.Trim(), vaiTro), ct).ConfigureAwait(false) ?? throw new NotFoundException("tài khoản", maND);
    }

    public async Task DatTrangThaiAsync(string maND, bool dangHoatDong, CancellationToken ct = default)
    {
        var toi = await YeuCauChuCuaHangAsync(ct).ConfigureAwait(false);
        if (maND == toi.MaND) throw new ValidationException("Không thể tự khóa tài khoản đang đăng nhập.");
        _ = await repo.SuaAsync([maND], n => n.DangHoatDong = dangHoatDong, ct).ConfigureAwait(false) ?? throw new NotFoundException("tài khoản", maND);
    }

    private async Task<string> TaoTaiKhoanAsync(string tenDangNhap, string hoTen, string matKhau, VaiTro vaiTro, CancellationToken ct)
    {
        var ten = ChuanHoaTen(tenDangNhap);
        if (!TenHopLe().IsMatch(ten))
            throw new ValidationException("Tên đăng nhập 3–50 ký tự, chỉ gồm chữ không dấu, số, dấu chấm, gạch dưới.");
        KiemTraHoTen(hoTen);
        KiemTraMatKhauMoi(matKhau);
        var tatCa = await repo.GetAllAsync(ct).ConfigureAwait(false);
        if (tatCa.Any(n => n.TenDangNhap == ten)) throw new ValidationException($"Tên đăng nhập \"{ten}\" đã có.");

        var so = tatCa.Select(n => int.TryParse(n.MaND.Replace("ND", ""), out var x) ? x : 0).DefaultIfEmpty(0).Max() + 1;
        var nd = new NguoiDung { MaND = $"ND{so:000}", TenDangNhap = ten, HoTen = hoTen.Trim(), VaiTro = vaiTro, DangHoatDong = true };
        DatMatKhau(nd, matKhau);
        await repo.AddAsync(nd, ct).ConfigureAwait(false);
        return nd.MaND;
    }

    // ================= Dùng chung =================
    private async Task<NguoiDung> YeuCauQuanLyAsync(CancellationToken ct)
        => await ToiNeuCoQuyenAsync(v => v.TuQuanLyTroLen(), ct).ConfigureAwait(false) ?? throw new BusinessException("Chỉ Quản lý và Chủ cửa hàng dùng được phần này.");

    private async Task<NguoiDung> YeuCauChuCuaHangAsync(CancellationToken ct)
        => await ToiNeuCoQuyenAsync(v => v == VaiTro.ChuCuaHang, ct).ConfigureAwait(false) ?? throw new BusinessException("Chỉ Chủ cửa hàng được sửa hoặc khóa tài khoản.");

    private async Task<NguoiDung?> ToiNeuCoQuyenAsync(Func<VaiTro, bool> duocPhep, CancellationToken ct)
    {
        var nd = phien.DaDangNhap ? await repo.GetByIdAsync([phien.MaND], ct).ConfigureAwait(false) : null;
        return nd is { DangHoatDong: true } && duocPhep(nd.VaiTro) ? nd : null;
    }

    private async Task<NguoiDung> LayAsync(string maND, CancellationToken ct)
        => await repo.GetByIdAsync([maND], ct).ConfigureAwait(false) ?? throw new NotFoundException("tài khoản", maND);

    private async Task<NguoiDung?> TimTheoTenAsync(string tenDangNhap, CancellationToken ct)
    {
        var ten = ChuanHoaTen(tenDangNhap);
        return (await repo.FindAsync(n => n.TenDangNhap == ten, ct).ConfigureAwait(false)).FirstOrDefault();
    }

    private static string ChuanHoaTen(string? ten) => (ten ?? "").Trim().ToLowerInvariant();

    private static void DatMatKhau(NguoiDung nd, string matKhau)
    {
        nd.Salt = MatKhau.TaoSalt();
        nd.MatKhauHash = MatKhau.Bam(matKhau, nd.Salt);
        nd.YeuCauMatKhauLuc = null;
    }

    private static void KhongTraoQuyenChu(VaiTro vaiTro)
    {
        if (vaiTro == VaiTro.ChuCuaHang) throw new ValidationException("Quyền Chủ cửa hàng chỉ dành cho một người. Hãy chọn Quản lý hoặc Nhân viên.");
    }

    private static void KiemTraHoTen(string hoTen)
    {
        if (string.IsNullOrWhiteSpace(hoTen)) throw new ValidationException("Chưa nhập họ tên.");
        if (hoTen.Trim().Length > 100) throw new ValidationException("Họ tên tối đa 100 ký tự.");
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
