using PCManagement.Application.Import.Models;

namespace PCManagement.Infrastructure.Import;

/// <summary>
/// Dựng <see cref="BangDuLieuTho"/> từ các dòng đọc được. File NPP thường có vài dòng tiêu đề / logo ở đầu,
/// nên dòng tiêu đề bảng = dòng có nhiều ô chữ nhất trong 20 dòng đầu.
/// </summary>
internal static class BangTho
{
    public static BangDuLieuTho Tao(string tenFile, IReadOnlyList<(int SoDong, IReadOnlyList<string?> O)> cacDong)
    {
        var khongRong = cacDong.Where(d => d.O.Any(o => !string.IsNullOrWhiteSpace(o))).ToList();
        if (khongRong.Count == 0) return new BangDuLieuTho { TenFile = tenFile };

        var viTriTieuDe = 0;
        var nhieuNhat = -1;
        for (var i = 0; i < Math.Min(20, khongRong.Count); i++)
        {
            // Đếm ô có chữ (không phải số) – tiêu đề là chữ, dòng dữ liệu có nhiều số
            var soO = khongRong[i].O.Count(o => !string.IsNullOrWhiteSpace(o) && !double.TryParse(o, out _));
            if (soO > nhieuNhat) { nhieuNhat = soO; viTriTieuDe = i; }
        }

        var oTieuDe = khongRong[viTriTieuDe].O;
        var soCot = oTieuDe.Count;
        while (soCot > 0 && string.IsNullOrWhiteSpace(oTieuDe[soCot - 1])) soCot--;

        var tieuDe = new List<string>(soCot);
        for (var c = 0; c < soCot; c++)
        {
            var ten = string.IsNullOrWhiteSpace(oTieuDe[c]) ? $"Cột {c + 1}" : Nfc(oTieuDe[c]!).Replace('\n', ' ').Replace("\r", "");
            var goc = ten;
            for (var k = 2; tieuDe.Contains(ten); k++) ten = $"{goc} ({k})";
            tieuDe.Add(ten);
        }

        var dong = new List<IReadOnlyList<string?>>();
        var soDongGoc = new List<int>();
        foreach (var (soDong, o) in khongRong.Skip(viTriTieuDe + 1))
        {
            var hang = new string?[soCot];
            for (var c = 0; c < soCot; c++) hang[c] = c < o.Count && !string.IsNullOrWhiteSpace(o[c]) ? Nfc(o[c]!) : null;
            if (hang.All(x => x is null)) continue;
            dong.Add(hang);
            soDongGoc.Add(soDong);
        }

        return new BangDuLieuTho
        {
            TenFile = tenFile, DongTieuDe = khongRong[viTriTieuDe].SoDong, TieuDeCot = tieuDe, Dong = dong, SoDongGoc = soDongGoc,
        };
    }

    /// <summary>
    /// Đưa chữ về dạng dựng sẵn (NFC). CSV Windows-1258 lưu "Ổ" thành "Ô" + dấu hỏi rời; nếu không chuẩn hóa,
    /// tên lưu vào CSDL sẽ khác tên gõ tay dù nhìn giống hệt nhau.
    /// </summary>
    private static string Nfc(string s) => s.Trim().Normalize(System.Text.NormalizationForm.FormC);
}
