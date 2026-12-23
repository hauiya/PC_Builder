using PCManagement.Application.Catalog.Abstractions;
using PCManagement.Application.Common.Abstractions;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Compatibility.Models;
using PCManagement.Application.Quotation.Abstractions;
using PCManagement.Application.Quotation.Dtos;
using PCManagement.Application.Settings.Abstractions;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.Quotation;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Quotation.Services;

/// <summary>Nghiệp vụ báo giá (QUO). Tên và đơn giá được "chụp" lại lúc lập, không đổi theo giá kho về sau.</summary>
public class BaoGiaService(
    IBaoGiaRepository repo,
    ILinhKienService linhKienService,
    ICaiDatService caiDat,
    IImageStorage anh,
    INguoiDungHienTai nguoiDung,
    IPdfExporter pdf,
    IExcelExporter excel) : IBaoGiaService
{
    public async Task<BaoGiaDto> TaoTrongAsync(CancellationToken ct = default)
    {
        var cd = await caiDat.LayAsync(ct).ConfigureAwait(false);
        return new BaoGiaDto
        {
            NgayBaoGia = DateTime.Now,
            HieuLucDen = DateTime.Today.AddDays(cd.HieuLucBaoGiaNgay),
            ThueVAT = cd.ThueVAT,
            NguoiLap = nguoiDung.HoTen,
        };
    }

    public async Task<BaoGiaDto> TaoTuCauHinhAsync(CauHinh cauHinh, string? maHoSo, MucCauHinh? muc, CancellationToken ct = default)
    {
        var bg = await TaoTrongAsync(ct).ConfigureAwait(false);
        bg.MaHoSo = string.IsNullOrWhiteSpace(maHoSo) ? null : maHoSo;
        bg.MucCauHinh = muc;
        // Linh kiện trùng (2 kit RAM giống nhau…) gộp thành 1 dòng có số lượng
        foreach (var nhom in cauHinh.TatCaLinhKien().GroupBy(l => l.MaLK))
            bg.Dong.Add(TaoDong(nhom.First(), nhom.Count()));
        if (bg.Dong.Count == 0) throw new ValidationException("Cấu hình chưa có linh kiện nào.");
        return bg;
    }

    private DongBaoGiaDto TaoDong(LinhKien lk, int soLuong) => new()
    {
        MaLK = lk.MaLK, TenLK = lk.TenLK, Anh = anh.LayDuongDanDayDu(lk.Anh), SoLuong = soLuong,
        DonGia = lk.GiaBan, BaoHanhThang = lk.BaoHanhThang,
    };

    public async Task<DongBaoGiaDto> TaoDongAsync(string maLK, int soLuong = 1, CancellationToken ct = default)
    {
        var lk = await linhKienService.LayChiTietAsync(maLK, ct).ConfigureAwait(false)
                 ?? throw new NotFoundException("linh kiện", maLK);
        return new DongBaoGiaDto
        {
            MaLK = lk.MaLK, TenLK = lk.TenLK, Anh = lk.AnhHienThi, SoLuong = soLuong, DonGia = lk.GiaBan, BaoHanhThang = lk.BaoHanhThang,
        };
    }

    public async Task<string> LuuAsync(BaoGiaDto dto, CancellationToken ct = default)
    {
        KiemTra(dto);
        if (!string.IsNullOrEmpty(dto.MaBG))
        {
            var cu = await repo.LayAsync(dto.MaBG, ct).ConfigureAwait(false) ?? throw new NotFoundException("báo giá", dto.MaBG);
            if (cu.TrangThai is TrangThaiBaoGia.DaChot or TrangThaiBaoGia.Huy)
                throw new ValidationException("Báo giá đã chốt hoặc đã hủy thì không sửa được – hãy nhân bản để lập báo giá mới.");
        }

        var kh = new KhachHang
        {
            MaKH = dto.MaKH ?? "", HoTen = dto.TenKhachHang.Trim(),
            SoDienThoai = string.IsNullOrWhiteSpace(dto.SoDienThoai) ? null : dto.SoDienThoai.Trim(),
            Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim(),
            DiaChi = string.IsNullOrWhiteSpace(dto.DiaChi) ? null : dto.DiaChi.Trim(),
        };
        var bg = new BaoGia
        {
            MaBG = dto.MaBG, SoBaoGia = dto.SoBaoGia, MaND = nguoiDung.MaND, MaHoSo = dto.MaHoSo, MucCauHinh = dto.MucCauHinh,
            NgayBaoGia = dto.NgayBaoGia, HieuLucDen = dto.HieuLucDen.Date, BaoHanhDen = dto.BaoHanhDen?.Date, ChietKhau = dto.ChietKhau, ThueVAT = dto.ThueVAT,
            TrangThai = dto.TrangThai, PhienBan = dto.PhienBan, GhiChu = string.IsNullOrWhiteSpace(dto.GhiChu) ? null : dto.GhiChu.Trim(),
            ChiTietBaoGias = dto.Dong.GroupBy(d => d.MaLK).Select(g => new ChiTietBaoGia
            {
                MaLK = g.Key, TenLKLuuLai = g.First().TenLK, DonGia = g.First().DonGia,
                SoLuong = g.Sum(d => d.SoLuong), BaoHanhThang = g.First().BaoHanhThang,
            }).ToList(),
        };
        bg.TongTien = bg.TinhTongTien();
        return await repo.LuuAsync(bg, kh, ct).ConfigureAwait(false);
    }

    private static void KiemTra(BaoGiaDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.TenKhachHang)) throw new ValidationException("Chưa nhập tên khách hàng.");
        if (dto.TenKhachHang.Trim().Length > 100) throw new ValidationException("Tên khách hàng tối đa 100 ký tự.");
        if (!string.IsNullOrWhiteSpace(dto.SoDienThoai) && !KiemTraLienHe.SoDienThoaiHopLe(dto.SoDienThoai))
            throw new ValidationException(KiemTraLienHe.LoiSoDienThoai);
        if (!string.IsNullOrWhiteSpace(dto.Email) && !KiemTraLienHe.EmailHopLe(dto.Email))
            throw new ValidationException(KiemTraLienHe.LoiEmail);
        if (dto.Dong.Count == 0) throw new ValidationException("Báo giá chưa có linh kiện nào.");
        if (dto.Dong.Any(d => d.SoLuong <= 0)) throw new ValidationException("Số lượng mỗi dòng phải lớn hơn 0.");
        if (dto.Dong.Any(d => d.DonGia < 0)) throw new ValidationException("Đơn giá không được âm.");
        if (dto.ChietKhau < 0) throw new ValidationException("Chiết khấu không được âm.");
        if (dto.ChietKhau > dto.TamTinh) throw new ValidationException("Chiết khấu lớn hơn tổng tiền hàng.");
        if (dto.ThueVAT is < 0 or > 100) throw new ValidationException("VAT phải từ 0 đến 100%.");
        if (dto.HieuLucDen.Date < dto.NgayBaoGia.Date) throw new ValidationException("Ngày hiệu lực phải sau ngày báo giá.");
        if (dto.BaoHanhDen is { } bh && bh.Date < dto.NgayBaoGia.Date) throw new ValidationException("Ngày \"Bảo hành đến\" phải từ ngày báo giá trở đi.");
    }

    public async Task<BaoGiaDto?> LayAsync(string maBG, CancellationToken ct = default)
    {
        var bg = await repo.LayAsync(maBG, ct).ConfigureAwait(false);
        return bg is null ? null : SangDto(bg);
    }

    private BaoGiaDto SangDto(BaoGia bg) => new()
    {
        MaBG = bg.MaBG, SoBaoGia = bg.SoBaoGia.Trim(), MaKH = bg.MaKH, TenKhachHang = bg.KhachHang?.HoTen ?? "",
        SoDienThoai = bg.KhachHang?.SoDienThoai, Email = bg.KhachHang?.Email, DiaChi = bg.KhachHang?.DiaChi,
        MaHoSo = bg.MaHoSo, MucCauHinh = bg.MucCauHinh, NgayBaoGia = bg.NgayBaoGia, HieuLucDen = bg.HieuLucDen, BaoHanhDen = bg.BaoHanhDen,
        ChietKhau = bg.ChietKhau, ThueVAT = bg.ThueVAT, TrangThai = bg.TrangThai, GhiChu = bg.GhiChu, NguoiLap = bg.NguoiDung?.HoTen, PhienBan = bg.PhienBan,
        // CSDL trả chi tiết theo khóa (mã linh kiện) → sắp lại theo thứ tự nhóm cho dễ đọc
        Dong = bg.ChiTietBaoGias.OrderBy(c => ThuTuNhom(c.LinhKien?.MaNhom)).ThenBy(c => c.TenLKLuuLai).Select(c => new DongBaoGiaDto
        {
            MaLK = c.MaLK, TenLK = c.TenLKLuuLai, Anh = anh.LayDuongDanDayDu(c.LinhKien?.Anh), SoLuong = c.SoLuong,
            DonGia = c.DonGia, BaoHanhThang = c.BaoHanhThang,
        }).ToList(),
    };

    private static readonly string[] ThuTuCacNhom =
    [
        MaNhomLinhKien.CPU, MaNhomLinhKien.Mainboard, MaNhomLinhKien.RAM, MaNhomLinhKien.VGA, MaNhomLinhKien.OCung,
        MaNhomLinhKien.PSU, MaNhomLinhKien.Case, MaNhomLinhKien.TanNhiet, MaNhomLinhKien.ManHinh, MaNhomLinhKien.PhuKien,
    ];

    private static int ThuTuNhom(string? maNhom)
    {
        var i = Array.IndexOf(ThuTuCacNhom, maNhom);
        return i < 0 ? ThuTuCacNhom.Length : i;
    }

    public async Task<IReadOnlyList<BaoGiaDto>> TimKiemAsync(string? khach, string? soDienThoai, DateTime? ngay, CancellationToken ct = default)
        => (await repo.TimKiemAsync(khach, soDienThoai, ngay, 500, ct).ConfigureAwait(false)).Select(SangDto).ToList();

    public async Task DoiTrangThaiAsync(string maBG, TrangThaiBaoGia moi, CancellationToken ct = default)
    {
        var bg = await repo.LayAsync(maBG, ct).ConfigureAwait(false) ?? throw new NotFoundException("báo giá", maBG);
        var hopLe = (bg.TrangThai, moi) switch
        {
            (TrangThaiBaoGia.Nhap, TrangThaiBaoGia.DaGui or TrangThaiBaoGia.DaChot or TrangThaiBaoGia.Huy) => true,
            (TrangThaiBaoGia.DaGui, TrangThaiBaoGia.Nhap or TrangThaiBaoGia.DaChot or TrangThaiBaoGia.Huy) => true,
            _ => false,
        };
        if (!hopLe)
            throw new ValidationException(
                $"Không chuyển được từ \"{TrangThaiBaoGiaText.Ten(bg.TrangThai)}\" sang \"{TrangThaiBaoGiaText.Ten(moi)}\".");
        await repo.DoiTrangThaiAsync(maBG, moi, ct).ConfigureAwait(false);
    }

    public async Task<BaoGiaDto> NhanBanAsync(string maBG, CancellationToken ct = default)
    {
        var goc = await LayAsync(maBG, ct).ConfigureAwait(false) ?? throw new NotFoundException("báo giá", maBG);
        var moi = await TaoTrongAsync(ct).ConfigureAwait(false);
        moi.MaKH = goc.MaKH;
        moi.TenKhachHang = goc.TenKhachHang;
        moi.SoDienThoai = goc.SoDienThoai;
        moi.Email = goc.Email;
        moi.DiaChi = goc.DiaChi;
        moi.MaHoSo = goc.MaHoSo;
        moi.MucCauHinh = goc.MucCauHinh;
        moi.ChietKhau = goc.ChietKhau;
        moi.GhiChu = goc.GhiChu;
        foreach (var d in goc.Dong)
        {
            // Báo giá mới → lấy giá bán hiện tại; linh kiện đã bị xóa thì giữ giá cũ
            var lk = await linhKienService.LayChiTietAsync(d.MaLK, ct).ConfigureAwait(false);
            moi.Dong.Add(lk is null ? d : new DongBaoGiaDto
            {
                MaLK = d.MaLK, TenLK = lk.TenLK, Anh = lk.AnhHienThi, SoLuong = d.SoLuong, DonGia = lk.GiaBan, BaoHanhThang = lk.BaoHanhThang,
            });
        }
        moi.ChietKhau = Math.Min(moi.ChietKhau, moi.TamTinh);
        return moi;
    }

    public async Task<KhachHangDto?> TimKhachHangAsync(string soDienThoai, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(soDienThoai)) return null;
        var kh = await repo.TimKhachHangAsync(soDienThoai.Trim(), ct).ConfigureAwait(false);
        return kh is null ? null : new KhachHangDto(kh.MaKH, kh.HoTen, kh.SoDienThoai, kh.Email, kh.DiaChi);
    }

    public async Task XuatPdfAsync(string maBG, string duongDan, CancellationToken ct = default)
    {
        var bg = await LayAsync(maBG, ct).ConfigureAwait(false) ?? throw new NotFoundException("báo giá", maBG);
        await pdf.XuatBaoGiaAsync(bg, await caiDat.LayThongTinInAsync(ct).ConfigureAwait(false), duongDan, ct).ConfigureAwait(false);
    }

    public async Task XuatExcelAsync(string maBG, string duongDan, CancellationToken ct = default)
    {
        var bg = await LayAsync(maBG, ct).ConfigureAwait(false) ?? throw new NotFoundException("báo giá", maBG);
        await excel.XuatBaoGiaAsync(bg, await caiDat.LayThongTinInAsync(ct).ConfigureAwait(false), duongDan, ct).ConfigureAwait(false);
    }
}
