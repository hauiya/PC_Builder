using PCManagement.Application.Settings.Abstractions;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Entities.Import;
using PCManagement.Domain.Enums;

namespace PCManagement.DuLieu;

public sealed class GoiDuLieu : IGoiDuLieu
{
    public IReadOnlyList<LinhKien> TaoLinhKien()
    {
        var ds = DanhSachLinhKien.TaoDanhSach();
        foreach (var lk in ds) lk.Anh = $"mau_{lk.MaLK}.jpg";
        return ds;
    }

    public IReadOnlyList<LichSuGia> TaoLichSuGia() =>
    [
        DoiGia("CPU002", 3_290_000, 3_090_000, 45), DoiGia("CPU002", 3_090_000, 2_890_000, 12),
        DoiGia("VGA004", 8_690_000, 8_290_000, 30), DoiGia("VGA004", 8_290_000, 7_990_000, 3),
        DoiGia("RAM006", 2_490_000, 2_990_000, 20), DoiGia("RAM006", 2_990_000, 2_790_000, 5),
    ];

    public IReadOnlyList<NhaPhanPhoi> TaoNhaPhanPhoi() =>
    [
        new() { MaNPP = "NPP001", TenNPP = "Nhà phân phối A (mẫu)" },
        new() { MaNPP = "NPP002", TenNPP = "Nhà phân phối B (mẫu)" },
    ];

    /// <summary>"mau_CPU001.jpg" → ảnh nhúng "Anh.CPU001.jpg".</summary>
    public Stream? MoAnh(string tenFile)
        => typeof(GoiDuLieu).Assembly.GetManifestResourceStream("Anh." + tenFile["mau_".Length..]);

    private static LichSuGia DoiGia(string maLK, decimal cu, decimal moi, int ngayTruoc) => new()
    {
        MaLK = maLK, LoaiGia = LoaiGia.Ban, GiaCu = cu, GiaMoi = moi, Nguon = NguonThayDoiGia.Tay, NgayThayDoi = DateTime.Now.AddDays(-ngayTruoc),
    };
}
