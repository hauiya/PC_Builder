using PCManagement.Application.Compatibility.Abstractions;
using PCManagement.Application.Compatibility.Models;
using PCManagement.Application.Recommendation.Dtos;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Recommendation.Services;

/// <summary>
/// Thuật toán chọn cấu hình (mục 3.2 tài liệu đề tài). Không truy cập CSDL – nhận sẵn danh sách ứng viên,
/// nên viết unit test được trực tiếp.
/// <list type="number">
/// <item>Thử các cặp linh kiện chủ đạo CPU + VGA đạt điểm tối thiểu.</item>
/// <item>Với mỗi cặp, chọn phần còn lại RẺ NHẤT mà vẫn tương thích (mainboard → RAM → SSD → tản → case → nguồn).</item>
/// <item>Chấm điểm = điểm CPU × tỷ trọng CPU + điểm VGA × tỷ trọng VGA (nghẽn cổ chai bị trừ 10%), giữ cặp điểm cao nhất ≤ ngân sách.</item>
/// <item>Còn dư tiền thì nâng dần các nhóm còn lại theo mức ưu tiên, trong hạn mức phân bổ của nhóm.</item>
/// <item>Vẫn còn dư thì "lấp đầy": nâng tiếp mọi nhóm (kể cả CPU/VGA) theo ưu tiên để tổng tiền sát ngân sách nhất
/// (mỗi lượt một nhóm chỉ được dùng tối đa một nửa tiền dư để không dồn hết vào một linh kiện).</item>
/// </list>
/// </summary>
public sealed class BoChonLinhKien
{
    /// <summary>Giới hạn số ứng viên CPU / VGA mỗi loại khi ghép cặp (đủ nhanh với kho vài trăm món).</summary>
    public const int SoUngVienToiDa = 25;

    private static readonly string[] NhomNangCap =
        [MaNhomLinhKien.RAM, MaNhomLinhKien.OCung, MaNhomLinhKien.Mainboard, MaNhomLinhKien.PSU, MaNhomLinhKien.Case, MaNhomLinhKien.TanNhiet];

    private readonly IReadOnlyDictionary<string, IReadOnlyList<LinhKien>> _ungVien;
    private readonly YeuCauCauHinh _yc;
    private readonly ICompatibilityEngine _engine;
    private readonly BoiCanhKiemTra _bc;
    private readonly Dictionary<(string, string?), CauHinh?> _cacheNen = new();

    public BoChonLinhKien(IReadOnlyDictionary<string, IReadOnlyList<LinhKien>> ungVien, YeuCauCauHinh yeuCau,
        ICompatibilityEngine engine, BoiCanhKiemTra boiCanh)
    {
        // Ứng viên mỗi nhóm sắp theo giá tăng dần
        _ungVien = ungVien.ToDictionary(x => x.Key, x => (IReadOnlyList<LinhKien>)x.Value.OrderBy(l => l.GiaBan).ToList());
        _yc = yeuCau;
        _engine = engine;
        _bc = boiCanh;
    }

    private IReadOnlyList<T> Lay<T>(string maNhom) where T : LinhKien
        => _ungVien.TryGetValue(maNhom, out var ds) ? ds.OfType<T>().ToList() : [];

    private decimal TyLe(string maNhom) => _yc.TyLe.GetValueOrDefault(maNhom);

    // ======================= Cặp CPU + VGA =======================

    private IEnumerable<(CPU Cpu, VGA? Vga)> CacCap()
    {
        var cpus = Lay<CPU>(MaNhomLinhKien.CPU)
            .Where(c => c.DiemHieuNang >= _yc.DiemCPUToiThieu)
            .OrderByDescending(c => c.DiemHieuNang).Take(SoUngVienToiDa)
            .Concat(Lay<CPU>(MaNhomLinhKien.CPU).Where(c => c.DiemHieuNang >= _yc.DiemCPUToiThieu).Take(5))   // + vài CPU rẻ nhất
            .Distinct().ToList();

        var vgaDat = Lay<VGA>(MaNhomLinhKien.VGA)
            .Where(v => v.DiemHieuNang >= _yc.DiemVGAToiThieu && v.VRAMGB >= _yc.VRAMToiThieuGB).ToList();
        var vgas = vgaDat.OrderByDescending(v => v.DiemHieuNang).Take(SoUngVienToiDa).Concat(vgaDat.Take(5)).Distinct().ToList();

        foreach (var cpu in cpus)
        {
            // Không bắt buộc VGA: CPU có iGPU có thể chạy không VGA
            if (!_yc.CanVGA && cpu.CoIGPU) yield return (cpu, null);
            foreach (var vga in _yc.CanVGA ? vgas : vgas.Take(3)) yield return (cpu, vga);
        }
    }

    private int Diem(CauHinh ch)
    {
        var wCpu = Math.Max(TyLe(MaNhomLinhKien.CPU), 1);
        var wVga = TyLe(MaNhomLinhKien.VGA);
        var diem = (ch.CPU?.DiemHieuNang ?? 0) * wCpu + (ch.VGA?.DiemHieuNang ?? 0) * wVga;
        if (_engine.KiemTra(ch, _bc).Any(k => k.MaQuyTac == "R9")) diem *= 0.9m;   // nghẽn cổ chai
        return (int)Math.Round(diem / 100m);
    }

    // ======================= Phần còn lại rẻ nhất =======================

    /// <summary>Thêm linh kiện của nhóm vào cấu hình có hợp lệ không: không lỗi đỏ, không cảnh báo dính tới nhóm đó (trừ R9).</summary>
    private bool HopLe(CauHinh ch, string nhomVuaThem)
        => !_engine.KiemTra(ch, _bc).Any(k =>
            k.LaLoi() || (k.LienQuan(nhomVuaThem) && k.MaQuyTac != "R9" && !(k.MaQuyTac == "R7" && ch.TanNhiet is null)));

    private CauHinh? DungNen(CPU cpu, VGA? vga)
    {
        var khoa = (cpu.MaLK, vga?.MaLK);
        if (_cacheNen.TryGetValue(khoa, out var daCo)) return daCo?.SaoChep();

        var ch = new CauHinh { CPU = cpu, VGA = vga };
        var ok = ChonDau<Mainboard>(ch, MaNhomLinhKien.Mainboard, (c, m) => c.Mainboard = m)
                 && ChonRam(ch)
                 && ChonDau<OCung>(ch, MaNhomLinhKien.OCung, (c, o) => c.OCungs = [o],
                     o => o.LoaiOCung == LoaiOCung.SSD && o.DungLuongGB >= _yc.SSDToiThieuGB)
                 && (cpu.KemTanNhiet || ChonDau<TanNhiet>(ch, MaNhomLinhKien.TanNhiet, (c, t) => c.TanNhiet = t))
                 && ChonDau<CaseMayTinh>(ch, MaNhomLinhKien.Case, (c, k) => c.Case = k)
                 && ChonDau<PSU>(ch, MaNhomLinhKien.PSU, (c, p) => c.PSU = p);

        var ketQua = ok && !_engine.KiemTra(ch, _bc).Any(k => k.LaLoi()) ? ch : null;
        _cacheNen[khoa] = ketQua;
        return ketQua?.SaoChep();
    }

    /// <summary>Chọn linh kiện rẻ nhất của nhóm thỏa điều kiện và tương thích với phần đã chọn.</summary>
    private bool ChonDau<T>(CauHinh ch, string maNhom, Action<CauHinh, T> dat, Func<T, bool>? dieuKien = null) where T : LinhKien
    {
        foreach (var lk in Lay<T>(maNhom).Where(l => dieuKien?.Invoke(l) ?? true))
        {
            dat(ch, lk);
            if (HopLe(ch, maNhom)) return true;
        }
        return false;
    }

    private bool ChonRam(CauHinh ch)
    {
        foreach (var ram in Lay<RAM>(MaNhomLinhKien.RAM))
        {
            // 1 kit đủ dung lượng, hoặc 2 kit giống nhau
            foreach (var soKit in new[] { 1, 2 })
            {
                if (ram.DungLuongGB * soKit < _yc.RAMToiThieuGB) continue;
                ch.RAMs = Enumerable.Repeat(ram, soKit).ToList();
                if (HopLe(ch, MaNhomLinhKien.RAM)) return true;
            }
        }
        ch.RAMs = [];
        return false;
    }

    // ======================= Nâng cấp khi dư tiền =======================

    private void NangCap(CauHinh ch, decimal nganSach)
    {
        foreach (var nhom in NhomNangCap.OrderByDescending(n => _yc.UuTien.GetValueOrDefault(n)))
        {
            var hanMuc = nganSach * TyLe(nhom) / 100m;
            var hienTai = GiaNhom(ch, nhom);
            var ungVien = (_ungVien.TryGetValue(nhom, out var ds) ? ds : [])
                .Where(l => l.GiaBan > hienTai / Math.Max(1, SoLuongNhom(ch, nhom)) && l.GiaBan * SoLuongNhom(ch, nhom) <= Math.Max(hanMuc, hienTai))
                .OrderByDescending(l => l.GiaBan);

            foreach (var lk in ungVien)
            {
                var thu = ch.SaoChep();
                DatNhom(thu, nhom, lk);
                if (thu.TinhTongTien() <= nganSach && HopLe(thu, nhom) && DatYeuCau(thu))
                {
                    DatNhom(ch, nhom, lk);
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Lấp đầy ngân sách: sau khi nâng theo hạn mức, nếu còn dư thì nâng tiếp các nhóm theo mức ưu tiên
    /// (CPU, VGA cũng được nâng) để tổng tiền sát ngân sách. Không bao giờ vượt ngân sách,
    /// không làm giảm điểm hiệu năng, luôn tương thích và đạt yêu cầu tối thiểu.
    /// </summary>
    private void LapDay(CauHinh ch, decimal nganSach)
    {
        var cacNhom = NhomNangCap.Append(MaNhomLinhKien.CPU).Append(MaNhomLinhKien.VGA)
            .OrderByDescending(n => _yc.UuTien.GetValueOrDefault(n))
            .ThenBy(n => n is MaNhomLinhKien.CPU or MaNhomLinhKien.VGA ? 0 : 1)
            .ToList();

        const int SoVong = 6;
        for (var vong = 0; vong < SoVong; vong++)
        {
            var coDoi = false;
            foreach (var nhom in cacNhom)
            {
                var du = nganSach - ch.TinhTongTien();
                if (du <= 0) return;
                if (nhom == MaNhomLinhKien.VGA && ch.VGA is null) continue;          // máy dùng iGPU: không tự thêm VGA
                if (nhom == MaNhomLinhKien.TanNhiet && ch.TanNhiet is null) continue; // CPU kèm tản

                // Các vòng đầu: một nhóm chỉ lấy tối đa nửa số tiền dư; vòng cuối: được dùng hết
                var duocDung = vong < SoVong - 1 ? du / 2 : du;
                var soLuong = SoLuongNhom(ch, nhom);
                var hienTai = GiaNhom(ch, nhom);
                var diemHienTai = Diem(ch);

                var ungVien = (_ungVien.TryGetValue(nhom, out var ds) ? ds : [])
                    .Where(l => l.GiaBan * soLuong > hienTai && l.GiaBan * soLuong <= hienTai + duocDung)
                    .OrderByDescending(l => l.GiaBan);

                foreach (var lk in ungVien)
                {
                    var thu = ch.SaoChep();
                    DatNhom(thu, nhom, lk);
                    if (thu.CPU is { KemTanNhiet: false } && thu.TanNhiet is null) continue;
                    if (thu.TinhTongTien() > nganSach || !HopLe(thu, nhom) || !DatYeuCau(thu)) continue;
                    if (thu.CPU!.DiemHieuNang < _yc.DiemCPUToiThieu) continue;
                    if (Diem(thu) < diemHienTai) continue;
                    DatNhom(ch, nhom, lk);
                    coDoi = true;
                    break;
                }
            }
            if (!coDoi && vong >= 1) return;
        }
    }

    /// <summary>Hai cấu hình có đúng cùng các linh kiện (cùng số lượng) không.</summary>
    public static bool GiongNhau(CauHinh a, CauHinh b)
        => a.TatCaLinhKien().Select(l => l.MaLK).OrderBy(m => m)
            .SequenceEqual(b.TatCaLinhKien().Select(l => l.MaLK).OrderBy(m => m));

    private static int SoLuongNhom(CauHinh ch, string nhom) => nhom switch
    {
        MaNhomLinhKien.RAM => Math.Max(1, ch.RAMs.Count),
        MaNhomLinhKien.OCung => Math.Max(1, ch.OCungs.Count),
        _ => 1,
    };

    private static decimal GiaNhom(CauHinh ch, string nhom) => nhom switch
    {
        MaNhomLinhKien.CPU => ch.CPU?.GiaBan ?? 0,
        MaNhomLinhKien.VGA => ch.VGA?.GiaBan ?? 0,
        MaNhomLinhKien.RAM => ch.RAMs.Sum(r => r.GiaBan),
        MaNhomLinhKien.OCung => ch.OCungs.Sum(o => o.GiaBan),
        MaNhomLinhKien.Mainboard => ch.Mainboard?.GiaBan ?? 0,
        MaNhomLinhKien.PSU => ch.PSU?.GiaBan ?? 0,
        MaNhomLinhKien.Case => ch.Case?.GiaBan ?? 0,
        MaNhomLinhKien.TanNhiet => ch.TanNhiet?.GiaBan ?? 0,
        _ => 0,
    };

    /// <summary>Đặt linh kiện vào đúng ô của cấu hình (RAM/ổ cứng giữ nguyên số lượng).</summary>
    public static void DatNhom(CauHinh ch, string nhom, LinhKien lk)
    {
        switch (lk)
        {
            case CPU c: ch.CPU = c; break;
            case Mainboard m: ch.Mainboard = m; break;
            case RAM r: ch.RAMs = Enumerable.Repeat(r, Math.Max(1, ch.RAMs.Count)).ToList(); break;
            case VGA v: ch.VGA = v; break;
            case OCung o: ch.OCungs = Enumerable.Repeat(o, Math.Max(1, ch.OCungs.Count)).ToList(); break;
            case PSU p: ch.PSU = p; break;
            case CaseMayTinh k: ch.Case = k; break;
            case TanNhiet t: ch.TanNhiet = t; break;
            default: ch.Khac.Add(lk); break;
        }
    }

    private bool DatYeuCau(CauHinh ch)
        => ch.RAMs.Sum(r => r.DungLuongGB) >= _yc.RAMToiThieuGB
           && ch.OCungs.Where(o => o.LoaiOCung == LoaiOCung.SSD).Sum(o => o.DungLuongGB) >= _yc.SSDToiThieuGB;

    // ======================= Kết quả =======================

    /// <summary>Đóng gói cấu hình thành phương án: gán mức, ngân sách, kiểm tra tương thích và chấm điểm.</summary>
    public PhuongAn TaoPhuongAn(CauHinh ch, MucCauHinh muc, decimal nganSach)
    {
        ch.Muc = muc;
        ch.NganSach = nganSach;
        return new PhuongAn { Muc = muc, CauHinh = ch, KetQuaKiemTra = _engine.KiemTra(ch, _bc), TongDiem = Diem(ch) };
    }

    /// <summary>Cấu hình RẺ NHẤT đáp ứng đủ yêu cầu tối thiểu (dùng để biết ngân sách có đủ không). null nếu kho không đủ linh kiện.</summary>
    public PhuongAn? TimReNhat()
    {
        CauHinh? tot = null;
        foreach (var (cpu, vga) in CacCap())
        {
            var ch = DungNen(cpu, vga);
            if (ch is not null && (tot is null || ch.TinhTongTien() < tot.TinhTongTien())) tot = ch;
        }
        return tot is null ? null : TaoPhuongAn(tot, MucCauHinh.ToiThieu, tot.TinhTongTien());
    }

    /// <summary>Cấu hình điểm cao nhất trong ngân sách, rồi nâng cấp phần còn lại bằng tiền dư cho sát ngân sách.</summary>
    public PhuongAn? TimTotNhat(decimal nganSach, MucCauHinh muc)
    {
        CauHinh? tot = null;
        var diemTot = -1;
        foreach (var (cpu, vga) in CacCap())
        {
            if (cpu.GiaBan + (vga?.GiaBan ?? 0) > nganSach) continue;
            var ch = DungNen(cpu, vga);
            if (ch is null || ch.TinhTongTien() > nganSach) continue;

            var diem = Diem(ch);
            if (diem > diemTot || (diem == diemTot && ch.TinhTongTien() < tot!.TinhTongTien()))
            {
                tot = ch;
                diemTot = diem;
            }
        }
        if (tot is null) return null;

        NangCap(tot, nganSach);
        LapDay(tot, nganSach);
        return TaoPhuongAn(tot, muc, nganSach);
    }
}
