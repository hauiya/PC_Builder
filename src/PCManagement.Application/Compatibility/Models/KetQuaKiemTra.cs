using PCManagement.Domain.Enums;

namespace PCManagement.Application.Compatibility.Models;

/// <summary>Một dòng kết quả của một quy tắc: đỏ (Loi) hoặc vàng (CanhBao) kèm lý do.</summary>
public record KetQuaKiemTra(string MaQuyTac, MucDoLoi MucDo, string LyDo)
{
    public bool LaLoi() => MucDo == MucDoLoi.Loi;
}
