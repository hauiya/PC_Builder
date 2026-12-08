using PCManagement.Domain.Enums;

namespace PCManagement.Application.Compatibility.Models;

/// <summary>
/// Một dòng kết quả của một quy tắc: đỏ (Loi) hoặc vàng (CanhBao) kèm lý do.
/// NhomLienQuan: mã nhóm linh kiện gây ra kết quả này (để giao diện tô màu đúng dòng).
/// </summary>
public record KetQuaKiemTra(string MaQuyTac, MucDoLoi MucDo, string LyDo, IReadOnlyList<string>? NhomLienQuan = null)
{
    public bool LaLoi() => MucDo == MucDoLoi.Loi;

    public bool LienQuan(string maNhom) => NhomLienQuan?.Contains(maNhom) ?? false;
}
