using System.Globalization;
using PCManagement.Application.Compatibility.Abstractions;
using PCManagement.Application.Compatibility.Models;
using PCManagement.Application.Compatibility.Rules;
using PCManagement.Application.Recommendation.Dtos;
using PCManagement.Domain.Common;
using PCManagement.Domain.Entities.Catalog;
using PCManagement.Domain.Enums;

namespace PCManagement.Application.Recommendation.Services;

/// <summary>
/// Thuật toán chọn cấu hình (mục 3.2 tài liệu đề tài). Không truy cập CSDL – nhận sẵn danh sách ứng viên,
/// nên viết unit test được trực tiếp.
/// <list type="number">
/// <item>Xét mọi cặp linh kiện chủ đạo CPU + VGA đạt điểm tối thiểu.</item>
/// <item>Với mỗi cặp, tìm phần còn lại RẺ NHẤT mà vẫn tương thích. Phần này tách được thành ba mảnh gần như độc lập:
/// nền (mainboard + RAM + SSD), vỏ (case + tản) và nguồn. Nền và vỏ chỉ ràng buộc nhau ở kích thước mainboard, nên
/// giá nhỏ nhất = min theo kích thước (nền + vỏ) + nguồn. Mỗi mảnh tính một lần cho một loại CPU rồi dùng lại cho mọi cặp.</item>
/// <item>Chấm điểm = điểm CPU × tỷ trọng CPU + điểm VGA × tỷ trọng VGA (nghẽn cổ chai bị trừ 10%), giữ cặp điểm cao nhất
/// mà cả bộ ≤ ngân sách. Xét từ cặp mạnh nhất xuống, cặp nào chưa trừ điểm đã thua cặp đang giữ thì bỏ qua.</item>
/// <item>Còn dư tiền thì nâng dần các nhóm còn lại theo mức ưu tiên, trong hạn mức phân bổ của nhóm.</item>
/// <item>Vẫn còn dư thì "lấp đầy": nâng tiếp mọi nhóm (kể cả CPU/VGA) theo ưu tiên để tổng tiền sát ngân sách nhất.
/// Mỗi lượt một nhóm chỉ được dùng tối đa nửa số tiền dư để không dồn hết vào một linh kiện; khi không nâng thêm được
/// theo cách đó nữa mới cho dùng hết phần dư.</item>
/// </list>
/// </summary>
public sealed class BoChonLinhKien
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
    private static readonly string[] NhomNangCap =
        [MaNhomLinhKien.RAM, MaNhomLinhKien.OCung, MaNhomLinhKien.Mainboard, MaNhomLinhKien.PSU, MaNhomLinhKien.Case, MaNhomLinhKien.TanNhiet];

    /// <summary>Mainboard + RAM + SSD rẻ nhất của một kích thước mainboard.</summary>
    private sealed record Nen(Mainboard Main, List<RAM> Rams, OCung OCung, decimal Gia);
    /// <summary>Một case kèm tản rẻ nhất vừa nó. Tan null khi CPU đã kèm tản.</summary>
    private sealed record Vo(CaseMayTinh Case, TanNhiet? Tan, decimal Gia);
    private sealed record Than(Nen Nen, Vo Vo)
    {
        public decimal Gia { get; } = Nen.Gia + Vo.Gia;
    }

    /// <summary>Các mảnh đã tính sẵn cho một loại CPU (các CPU cùng socket, đời, RAM, TDP và cùng kèm tản hay không).</summary>
    /// <param name="Vos">Từ rẻ tới đắt.</param>
    /// <param name="TheoDaiVga">Nền + vỏ rẻ nhất theo chiều dài VGA, tính khi cần. null: không có bộ nào vừa.</param>
    private sealed record PhanConLai(List<Nen> Nens, List<Vo> Vos, Dictionary<int, Than?> TheoDaiVga);

    private readonly IReadOnlyDictionary<string, IReadOnlyList<LinhKien>> _ungVien;
    private readonly YeuCauCauHinh _yc;
    private readonly ICompatibilityEngine _engine;
    private readonly BoiCanhKiemTra _bc;
    private readonly decimal _tyTrongCpu;
    private readonly decimal _tyTrongVga;

    /// <summary>CPU đạt điểm tối thiểu, mạnh nhất đứng trước.</summary>
    private readonly List<(CPU Cpu, PhanConLai ConLai)> _cpus;
    /// <summary>VGA đạt yêu cầu, mạnh nhất đứng trước.</summary>
    private readonly List<VGA?> _vgas;
    /// <summary>Như <see cref="_vgas"/>, cuối danh sách thêm null: dùng iGPU, không mua VGA.</summary>
    private readonly List<VGA?> _vgasHoacIGPU;
    /// <summary>Các cách mua RAM đủ dung lượng (một kit, hoặc hai kit giống nhau), tổng tiền rẻ nhất đứng trước.</summary>
    private readonly List<List<RAM>> _boRams;
    private readonly List<OCung> _ssds;

    private readonly Dictionary<(string, LoaiRAM, int, int), List<RAM>?> _ramReNhat = [];
    private readonly Dictionary<(int, int), OCung?> _ssdReNhat = [];
    private readonly Dictionary<(int, int), PSU?> _nguonReNhat = [];
    private readonly Dictionary<string, List<(decimal Gia, IReadOnlyList<LinhKien> Mon)>> _luaChon = [];

    public BoChonLinhKien(IReadOnlyDictionary<string, IReadOnlyList<LinhKien>> ungVien, YeuCauCauHinh yeuCau,
        ICompatibilityEngine engine, BoiCanhKiemTra boiCanh)
    {
        // Ứng viên mỗi nhóm sắp theo giá tăng dần, nên "món đầu tiên hợp" cũng là món rẻ nhất
        _ungVien = ungVien.ToDictionary(x => x.Key, x => (IReadOnlyList<LinhKien>)x.Value.OrderBy(l => l.GiaBan).ToList());
        _yc = yeuCau;
        _engine = engine;
        _bc = boiCanh;
        _tyTrongCpu = Math.Max(TyLe(MaNhomLinhKien.CPU), 1);
        _tyTrongVga = TyLe(MaNhomLinhKien.VGA);

        _vgas = [.. Lay<VGA>(MaNhomLinhKien.VGA).Where(DatYeuCau).OrderByDescending(v => v.DiemHieuNang)];
        _vgasHoacIGPU = [.. _vgas, null];
        _ssds = Lay<OCung>(MaNhomLinhKien.OCung).Where(o => o.LoaiOCung == LoaiOCung.SSD && o.DungLuongGB >= _yc.SSDToiThieuGB).ToList();
        _boRams = Lay<RAM>(MaNhomLinhKien.RAM)
            .SelectMany(r => new[] { 1, 2 }.Where(soKit => r.DungLuongGB * soKit >= _yc.RAMToiThieuGB).Select(soKit => Enumerable.Repeat(r, soKit).ToList()))
            .OrderBy(kit => kit.Sum(r => r.GiaBan)).ToList();

        var theoLoai = new Dictionary<(string?, string, string, int, bool), PhanConLai>();
        _cpus = Lay<CPU>(MaNhomLinhKien.CPU).Where(c => c.DiemHieuNang >= _yc.DiemCPUToiThieu).OrderByDescending(c => c.DiemHieuNang)
            .Select(c =>
            {
                // Khóa gồm đủ mọi thông số CPU mà quy tắc R1, R2, R3, R7 dùng tới
                var loai = (c.MaSocket, c.DoiCPU, c.LoaiRAMHoTro, c.TDP, c.KemTanNhiet);
                if (!theoLoai.TryGetValue(loai, out var conLai)) theoLoai[loai] = conLai = new(CacNen(c), CacVo(c), []);
                return (c, conLai);
            }).ToList();
    }

    private IEnumerable<T> Lay<T>(string maNhom) where T : LinhKien
        => _ungVien.TryGetValue(maNhom, out var ds) ? ds.OfType<T>() : [];

    private decimal TyLe(string maNhom) => _yc.TyLe.GetValueOrDefault(maNhom);

    // ======================= Phần còn lại rẻ nhất =======================

    /// <summary>Thêm linh kiện của nhóm vào cấu hình có hợp lệ không: không lỗi đỏ, không cảnh báo dính tới nhóm đó (trừ R9).</summary>
    private bool HopLe(CauHinh ch, string nhomVuaThem)
        => !_engine.Duyet(ch, _bc).Any(k =>
            k.LaLoi() || (k.LienQuan(nhomVuaThem) && k.MaQuyTac != "R9" && !(k.MaQuyTac == "R7" && ch.TanNhiet is null)));

    /// <summary>Mỗi kích thước mainboard chỉ cần giữ bộ mainboard + RAM + SSD rẻ nhất.</summary>
    private List<Nen> CacNen(CPU cpu)
    {
        var reNhat = new Dictionary<FormFactor, Nen>();
        foreach (var main in Lay<Mainboard>(MaNhomLinhKien.Mainboard))
        {
            if (!HopLe(new CauHinh { CPU = cpu, Mainboard = main }, MaNhomLinhKien.Mainboard)) continue;
            if (RamReNhat(cpu, main) is not { } rams || SsdReNhat(main) is not { } ssd) continue;
            var gia = main.GiaBan + rams.Sum(r => r.GiaBan) + ssd.GiaBan;
            if (!reNhat.TryGetValue(main.FormFactor, out var cu) || gia < cu.Gia) reNhat[main.FormFactor] = new Nen(main, rams, ssd, gia);
        }
        return [.. reNhat.Values];
    }

    private List<RAM>? RamReNhat(CPU cpu, Mainboard main)
    {
        var khoa = (cpu.LoaiRAMHoTro, main.LoaiRAM, main.SoKheRAM, main.RAMToiDaGB);
        if (!_ramReNhat.TryGetValue(khoa, out var rams))
            _ramReNhat[khoa] = rams = _boRams.Find(r => HopLe(new CauHinh { CPU = cpu, Mainboard = main, RAMs = r }, MaNhomLinhKien.RAM));
        return rams;
    }

    private OCung? SsdReNhat(Mainboard main)
    {
        var khoa = (main.SoKheM2, main.SoCongSATA);
        if (!_ssdReNhat.TryGetValue(khoa, out var ssd))
            _ssdReNhat[khoa] = ssd = _ssds.Find(o => HopLe(new CauHinh { Mainboard = main, OCungs = [o] }, MaNhomLinhKien.OCung));
        return ssd;
    }

    private List<Vo> CacVo(CPU cpu)
    {
        var tans = cpu.KemTanNhiet ? [] : Lay<TanNhiet>(MaNhomLinhKien.TanNhiet)
            .Where(t => HopLe(new CauHinh { CPU = cpu, TanNhiet = t }, MaNhomLinhKien.TanNhiet)).ToList();
        var vos = new List<Vo>();
        foreach (var cs in Lay<CaseMayTinh>(MaNhomLinhKien.Case))
        {
            var tan = tans.Find(t => R6_KichThuocCaseRule.Vua(t, cs));
            if (tan is not null || cpu.KemTanNhiet) vos.Add(new Vo(cs, tan, cs.GiaBan + (tan?.GiaBan ?? 0)));
        }
        return [.. vos.OrderBy(v => v.Gia)];
    }

    private static Than? ThanReNhat(PhanConLai conLai, VGA? vga)
    {
        var dai = vga?.ChieuDaiMM ?? 0;
        if (conLai.TheoDaiVga.TryGetValue(dai, out var than)) return than;
        foreach (var nen in conLai.Nens)
        {
            var vo = conLai.Vos.Find(v => R6_KichThuocCaseRule.Vua(nen.Main, v.Case) && (vga is null || R6_KichThuocCaseRule.Vua(vga, v.Case)));
            if (vo is not null && (than is null || nen.Gia + vo.Gia < than.Gia)) than = new Than(nen, vo);
        }
        return conLai.TheoDaiVga[dai] = than;
    }

    private PSU? NguonReNhat(CPU cpu, VGA? vga)
    {
        var khoa = (R5_CongSuatNguonRule.CongSuatCan(cpu, vga, _bc.HeSoDuPhongNguon), vga?.SoDauNguonPhu ?? 0);
        if (!_nguonReNhat.TryGetValue(khoa, out var psu))
            _nguonReNhat[khoa] = psu = Lay<PSU>(MaNhomLinhKien.PSU).FirstOrDefault(p => HopLe(new CauHinh { CPU = cpu, VGA = vga, PSU = p }, MaNhomLinhKien.PSU));
        return psu;
    }

    /// <summary>Giá nhỏ nhất của cả bộ có cặp CPU + VGA này. null nếu kho không ghép được bộ nào.</summary>
    private decimal? GiaReNhat(CPU cpu, PhanConLai conLai, VGA? vga)
        => ThanReNhat(conLai, vga) is { } than && NguonReNhat(cpu, vga) is { } psu
            ? cpu.GiaBan + (vga?.GiaBan ?? 0) + than.Gia + psu.GiaBan
            : null;

    private CauHinh DungBoReNhat(CPU cpu, PhanConLai conLai, VGA? vga)
    {
        var (nen, vo) = ThanReNhat(conLai, vga)!;
        return new CauHinh
        {
            CPU = cpu, VGA = vga, Mainboard = nen.Main, RAMs = [.. nen.Rams], OCungs = [nen.OCung],
            Case = vo.Case, TanNhiet = vo.Tan, PSU = NguonReNhat(cpu, vga),
        };
    }

    // ======================= Chấm điểm và yêu cầu =======================

    /// <summary>Chưa trừ nghẽn cổ chai.</summary>
    private decimal DiemTho(CPU? cpu, VGA? vga) => (cpu?.DiemHieuNang ?? 0) * _tyTrongCpu + (vga?.DiemHieuNang ?? 0) * _tyTrongVga;

    private int Diem(CPU? cpu, VGA? vga)
    {
        var diem = DiemTho(cpu, vga);
        if (_engine.Duyet(new CauHinh { CPU = cpu, VGA = vga }, _bc).Any(k => k.MaQuyTac == "R9")) diem *= 0.9m;   // nghẽn cổ chai
        return LamTron(diem);
    }

    private static int LamTron(decimal diem) => (int)Math.Round(diem / 100m);

    private bool DatYeuCau(VGA vga) => vga.DiemHieuNang >= _yc.DiemVGAToiThieu && vga.VRAMGB >= _yc.VRAMToiThieuGB;

    /// <summary>Đạt mức tối thiểu của nhu cầu, có tản nhiệt và xuất được hình (có VGA, hoặc CPU có iGPU khi nhu cầu không cần VGA rời).</summary>
    private bool DatYeuCau(CauHinh ch)
        => ch.CPU is { } cpu && cpu.DiemHieuNang >= _yc.DiemCPUToiThieu && (cpu.KemTanNhiet || ch.TanNhiet is not null)
           && (ch.VGA is { } vga ? DatYeuCau(vga) : !_yc.CanVGA && cpu.CoIGPU)
           && ch.RAMs.Sum(r => r.DungLuongGB) >= _yc.RAMToiThieuGB
           && ch.OCungs.Where(o => o.LoaiOCung == LoaiOCung.SSD).Sum(o => o.DungLuongGB) >= _yc.SSDToiThieuGB;

    // ======================= Nâng cấp khi dư tiền =======================

    private void NangCap(CauHinh ch, decimal nganSach)
    {
        foreach (var nhom in NhomNangCap.OrderByDescending(n => _yc.UuTien.GetValueOrDefault(n)))
            Nang(ch, nhom, nganSach * TyLe(nhom) / 100m, nganSach);
    }

    /// <summary>
    /// Lấp đầy ngân sách: sau khi nâng theo hạn mức, nếu còn dư thì nâng tiếp các nhóm theo mức ưu tiên
    /// (CPU, VGA cũng được nâng) để tổng tiền sát ngân sách. Không bao giờ vượt ngân sách,
    /// không làm giảm điểm hiệu năng, luôn tương thích và đạt yêu cầu tối thiểu.
    /// </summary>
    private void LapDay(CauHinh ch, decimal nganSach)
    {
        var cacNhom = NhomNangCap.Append(MaNhomLinhKien.CPU).Append(MaNhomLinhKien.VGA)
            .Where(n => n != MaNhomLinhKien.VGA || ch.VGA is not null)            // máy dùng iGPU: không tự thêm VGA
            .Where(n => n != MaNhomLinhKien.TanNhiet || ch.TanNhiet is not null)  // CPU kèm tản
            .OrderByDescending(n => _yc.UuTien.GetValueOrDefault(n))
            .ThenBy(n => n is MaNhomLinhKien.CPU or MaNhomLinhKien.VGA ? 0 : 1)
            .ToList();

        // Chia đôi phần dư cho tới khi không nâng thêm được, rồi mới cho một nhóm dùng hết. Mỗi lần nâng đều đắt lên nên vòng lặp phải dừng.
        foreach (var chia in new[] { 2, 1 })
        {
            bool coDoi;
            do
            {
                coDoi = false;
                foreach (var nhom in cacNhom)
                    coDoi |= Nang(ch, nhom, GiaNhom(ch, nhom) + (nganSach - ch.TinhTongTien()) / chia, nganSach);
            } while (coDoi);
        }
    }

    /// <summary>
    /// Thay linh kiện của nhóm bằng món đắt nhất mà cả nhóm ≤ <paramref name="tranNhom"/>, cả bộ ≤ ngân sách,
    /// vẫn tương thích, đạt yêu cầu và không giảm điểm. Trả về false nếu không có món nào như vậy.
    /// </summary>
    private bool Nang(CauHinh ch, string nhom, decimal tranNhom, decimal nganSach)
    {
        var hienTai = GiaNhom(ch, nhom);
        var tran = Math.Min(tranNhom, hienTai + nganSach - ch.TinhTongTien());
        var diem = Diem(ch.CPU, ch.VGA);
        var luaChon = LuaChon(nhom);
        for (var i = luaChon.Count - 1; i >= 0; i--)
        {
            var (gia, mon) = luaChon[i];
            if (gia > tran) continue;
            if (gia <= hienTai) return false;   // từ đây trở đi chỉ còn món rẻ hơn
            var thu = ch.SaoChep();
            Dat(thu, mon);
            if (!DatYeuCau(thu) || Diem(thu.CPU, thu.VGA) < diem || !HopLe(thu, nhom)) continue;
            Dat(ch, mon);
            return true;
        }
        return false;

        void Dat(CauHinh c, IReadOnlyList<LinhKien> mon)
        {
            if (nhom == MaNhomLinhKien.RAM) c.RAMs = [.. mon.Cast<RAM>()];
            else DatNhom(c, nhom, mon[0]);
        }
    }

    /// <summary>Các lựa chọn của nhóm, rẻ nhất đứng trước. RAM tính theo bộ (một hoặc hai kit), nhóm khác tính theo món.</summary>
    private List<(decimal Gia, IReadOnlyList<LinhKien> Mon)> LuaChon(string nhom)
    {
        if (!_luaChon.TryGetValue(nhom, out var ds))
            _luaChon[nhom] = ds = nhom == MaNhomLinhKien.RAM
                ? _boRams.ConvertAll(kit => (kit.Sum(r => r.GiaBan), (IReadOnlyList<LinhKien>)kit))
                : [.. Lay<LinhKien>(nhom).Select(l => (l.GiaBan, (IReadOnlyList<LinhKien>)[l]))];
        return ds;
    }

    /// <summary>Hai cấu hình có đúng cùng các linh kiện (cùng số lượng) không.</summary>
    public static bool GiongNhau(CauHinh a, CauHinh b)
        => a.TatCaLinhKien().Select(l => l.MaLK).OrderBy(m => m)
            .SequenceEqual(b.TatCaLinhKien().Select(l => l.MaLK).OrderBy(m => m));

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

    // ======================= Kết quả =======================

    /// <summary>Đóng gói cấu hình thành phương án: gán mức, ngân sách, kiểm tra tương thích và chấm điểm.</summary>
    public PhuongAn TaoPhuongAn(CauHinh ch, MucCauHinh muc, decimal nganSach)
    {
        ch.Muc = muc;
        ch.NganSach = nganSach;
        return new PhuongAn { Muc = muc, CauHinh = ch, KetQuaKiemTra = _engine.KiemTra(ch, _bc), TongDiem = Diem(ch.CPU, ch.VGA) };
    }

    /// <summary>Không cần VGA rời và CPU có iGPU thì được phép không mua VGA.</summary>
    private List<VGA?> VgaCho(CPU cpu) => !_yc.CanVGA && cpu.CoIGPU ? _vgasHoacIGPU : _vgas;

    /// <summary>Cấu hình RẺ NHẤT đáp ứng đủ yêu cầu tối thiểu (dùng để biết ngân sách có đủ không). null nếu kho không đủ linh kiện.</summary>
    public PhuongAn? TimReNhat()
    {
        (CPU Cpu, PhanConLai ConLai, VGA? Vga)? tot = null;
        var giaTot = decimal.MaxValue;
        foreach (var (cpu, conLai) in _cpus)
        foreach (var vga in VgaCho(cpu))
        {
            if (GiaReNhat(cpu, conLai, vga) is not { } gia || gia >= giaTot) continue;
            tot = (cpu, conLai, vga);
            giaTot = gia;
        }
        return tot is not { } t ? null : TaoPhuongAn(DungBoReNhat(t.Cpu, t.ConLai, t.Vga), MucCauHinh.ToiThieu, giaTot);
    }

    /// <summary>Cấu hình điểm cao nhất trong ngân sách, rồi nâng cấp phần còn lại bằng tiền dư cho sát ngân sách.</summary>
    public PhuongAn? TimTotNhat(decimal nganSach, MucCauHinh muc)
    {
        (CPU Cpu, PhanConLai ConLai, VGA? Vga)? tot = null;
        var giaTot = 0m;
        var diemTot = -1;
        foreach (var (cpu, conLai) in _cpus)
        foreach (var vga in VgaCho(cpu))
        {
            if (LamTron(DiemTho(cpu, vga)) < diemTot) break;   // các VGA sau còn yếu hơn
            if (GiaReNhat(cpu, conLai, vga) is not { } gia || gia > nganSach) continue;
            var diem = Diem(cpu, vga);
            if (diem < diemTot || (diem == diemTot && gia >= giaTot)) continue;
            tot = (cpu, conLai, vga);
            (diemTot, giaTot) = (diem, gia);
        }
        if (tot is not { } t) return null;

        var ch = DungBoReNhat(t.Cpu, t.ConLai, t.Vga);
        NangCap(ch, nganSach);
        LapDay(ch, nganSach);
        return TaoPhuongAn(ch, muc, nganSach);
    }

    /// <summary>
    /// Những nhóm mà kho chưa có món nào đạt yêu cầu, kèm mức cần đạt. Rỗng mà vẫn không ra cấu hình nào thì nhóm nào cũng có hàng,
    /// chỉ là các món không lắp được với nhau.
    /// </summary>
    public IReadOnlyList<string> ConThieu()
    {
        var thieu = new List<string>();
        void Xet(bool co, string ten, int muc = 0, string donVi = "")
        {
            if (!co) thieu.Add(muc > 0 ? $"{ten} từ {muc.ToString("N0", Vi)} {donVi}" : ten);
        }
        var cpus = _cpus.Select(c => c.Cpu).ToList();

        Xet(cpus.Count > 0, "CPU", _yc.DiemCPUToiThieu, "điểm");
        Xet(Lay<Mainboard>(MaNhomLinhKien.Mainboard).Any(), "mainboard");
        Xet(_boRams.Count > 0, "RAM", _yc.RAMToiThieuGB, "GB");
        Xet(_vgas.Count > 0 || (!_yc.CanVGA && (cpus.Count == 0 || cpus.Any(c => c.CoIGPU))), "VGA", _yc.DiemVGAToiThieu, "điểm");
        Xet(_ssds.Count > 0, "ổ SSD", _yc.SSDToiThieuGB, "GB");
        Xet(Lay<PSU>(MaNhomLinhKien.PSU).Any(), "nguồn");
        Xet(Lay<CaseMayTinh>(MaNhomLinhKien.Case).Any(), "case");
        Xet(cpus.Count == 0 || cpus.Any(c => c.KemTanNhiet) || Lay<TanNhiet>(MaNhomLinhKien.TanNhiet).Any(), "tản nhiệt");
        return thieu;
    }
}
