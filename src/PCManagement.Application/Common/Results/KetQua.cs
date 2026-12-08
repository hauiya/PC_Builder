namespace PCManagement.Application.Common.Results;

/// <summary>Kết quả trả về từ service khi "thất bại" là chuyện bình thường (không cần ném exception).</summary>
public class KetQua
{
    public bool ThanhCong { get; init; }
    public string? ThongBao { get; init; }

    public static KetQua Ok(string? thongBao = null) => new() { ThanhCong = true, ThongBao = thongBao };
    public static KetQua Loi(string thongBao) => new() { ThanhCong = false, ThongBao = thongBao };
}

public class KetQua<T> : KetQua
{
    public T? DuLieu { get; init; }

    public static KetQua<T> Ok(T duLieu, string? thongBao = null) => new() { ThanhCong = true, DuLieu = duLieu, ThongBao = thongBao };
    public static new KetQua<T> Loi(string thongBao) => new() { ThanhCong = false, ThongBao = thongBao };
}
