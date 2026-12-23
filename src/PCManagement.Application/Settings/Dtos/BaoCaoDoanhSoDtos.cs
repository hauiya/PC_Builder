namespace PCManagement.Application.Settings.Dtos;

/// <summary>Một báo giá khách đã chốt trong tháng.</summary>
public record DonDaChotDto(DateTime Ngay, string SoBaoGia, string KhachHang, string NguoiLap, decimal TongTien);

public record DoanhSoTheoNgayDto(DateTime Ngay, int SoDon, decimal DoanhSo);

/// <summary>Kết quả của một nhân viên trong tháng.</summary>
public record DoanhSoTheoNguoiDto(string HoTen, int SoBaoGia, int SoDaChot, decimal DoanhSo)
{
    public decimal TyLeChot => SoBaoGia == 0 ? 0 : (decimal)SoDaChot / SoBaoGia;
}

/// <summary>Số liệu báo cáo doanh số một tháng. Doanh số là tổng tiền (gồm VAT) của các báo giá khách đã chốt.</summary>
public class BaoCaoDoanhSoDto
{
    /// <summary>Ngày đầu tháng.</summary>
    public DateTime Thang { get; init; }
    public DateTime LapLuc { get; init; } = DateTime.Now;

    public int SoNhap { get; init; }
    public int SoDaGui { get; init; }
    public int SoDaChot { get; init; }
    public int SoHuy { get; init; }
    public int TongSoBaoGia => SoNhap + SoDaGui + SoDaChot + SoHuy;
    public decimal TyLeChot => TongSoBaoGia == 0 ? 0 : (decimal)SoDaChot / TongSoBaoGia;

    public decimal DoanhSo { get; init; }
    public decimal DoanhSoThangTruoc { get; init; }
    public decimal TrungBinhMoiDon => SoDaChot == 0 ? 0 : Math.Round(DoanhSo / SoDaChot, 0);
    /// <summary>Tăng / giảm so với tháng trước (0,25 = tăng 25%). null khi tháng trước không có doanh số.</summary>
    public decimal? TangTruong => DoanhSoThangTruoc == 0 ? null : (DoanhSo - DoanhSoThangTruoc) / DoanhSoThangTruoc;

    public IReadOnlyList<DoanhSoTheoNgayDto> TheoNgay { get; init; } = [];
    public IReadOnlyList<DoanhSoTheoNguoiDto> TheoNguoi { get; init; } = [];
    public IReadOnlyList<DonDaChotDto> DonDaChot { get; init; } = [];
}
