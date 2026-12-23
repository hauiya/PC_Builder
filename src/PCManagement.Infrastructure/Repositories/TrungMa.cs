namespace PCManagement.Infrastructure.Repositories;

/// <summary>Quy tắc thử lại khi hai máy cùng sinh ra một mã (mã = số lớn nhất + 1).</summary>
internal static class TrungMa
{
    public const int SoLanThu = 10;

    /// <summary>Chờ một khoảng ngẫu nhiên ngắn để các máy không va nhau ở lần thử sau.</summary>
    public static Task ChoAsync(CancellationToken ct) => Task.Delay(Random.Shared.Next(20, 150), ct);
}
