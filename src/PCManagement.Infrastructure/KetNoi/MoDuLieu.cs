using PCManagement.Infrastructure.Persistence;

namespace PCManagement.Infrastructure.KetNoi;

/// <summary>Cửa sổ chờ lúc mở phần mềm: hỏi người dùng và báo đang làm tới đâu.</summary>
public interface ICuaSoCho : IProgress<string>
{
    /// <summary>true: máy này là máy chủ. false: máy nhân viên. null: người dùng thoát.</summary>
    Task<bool?> HoiLaMayChuAsync();
    Task<bool> HoiCaiLocalDbAsync(string lyDo);
    /// <summary>Từ bước này không cho thoát giữa chừng, vì CSDL đang được tạo hoặc nâng cấp.</summary>
    void KhongChoThoat(string trangThai);
    /// <summary>Bị hủy khi người dùng bấm Thoát trong lúc chờ SQL Server.</summary>
    CancellationToken Huy { get; }
}

public enum KetQuaMoDuLieu
{
    SanSang,
    Thoat,
    /// <summary>Người dùng chọn máy nhân viên nhưng chưa nhập địa chỉ máy chủ.</summary>
    CanDiaChiMayChu,
}

/// <summary>
/// Các bước chuẩn bị dữ liệu khi mở phần mềm. Máy chưa chọn vai trò thì hỏi trước, chưa bật, chưa cài, chưa tạo gì.
/// Chỉ máy chủ mới tìm SQL Server và tạo CSDL; máy nhân viên chỉ mở CSDL có sẵn trên máy chủ.
/// </summary>
public class MoDuLieu(KhoCauHinhKetNoi kho, TuDongKetNoi sqlServer, IDatabaseInitializer csdl)
{
    public async Task<KetQuaMoDuLieu> ChayAsync(ICuaSoCho cho)
    {
        var cauHinh = kho.Doc();
        if (!cauHinh.DaChonVaiTro)
        {
            var laMayChu = await cho.HoiLaMayChuAsync().ConfigureAwait(false);
            if (laMayChu is null) return KetQuaMoDuLieu.Thoat;
            if (laMayChu is false) return KetQuaMoDuLieu.CanDiaChiMayChu;
            kho.Ghi(cauHinh with { DaChon = true });
        }

        await sqlServer.ChuanBiAsync(cho, cho.HoiCaiLocalDbAsync, cho.Huy).ConfigureAwait(false);
        cho.KhongChoThoat("Đang mở cơ sở dữ liệu. Lần đầu có thể mất khoảng 30 giây…");
        await csdl.KhoiTaoAsync().ConfigureAwait(false);
        return KetQuaMoDuLieu.SanSang;
    }
}
