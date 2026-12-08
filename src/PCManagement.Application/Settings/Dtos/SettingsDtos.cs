namespace PCManagement.Application.Settings.Dtos;

public class CaiDatCuaHangDto
{
    public string TenCuaHang { get; set; } = "";
    public string DiaChi { get; set; } = "";
    public string SoDienThoai { get; set; } = "";
    public string? Logo { get; set; }
    public decimal TyLeCaoCap { get; set; } = 30;
    public decimal HeSoDuPhongNguon { get; set; } = 1.3m;
    public decimal ThueVAT { get; set; } = 10;
    public int HieuLucBaoGiaNgay { get; set; } = 7;
}

public class DashboardDto
{
    public int SoLinhKien { get; init; }
    public int SoLinhKienHetHang { get; init; }
    public int SoBaoGiaTuanNay { get; init; }
    public int SoHoSoNhuCau { get; init; }
    public int SoLanDoiGia7Ngay { get; init; }
}
