namespace PCManagement.Application.Catalog.Messages;

/// <summary>Gửi qua WeakReferenceMessenger khi linh kiện thay đổi (nhập file xong, sửa giá…) để màn hình khác tải lại.</summary>
public record LinhKienDaThayDoiMessage(IReadOnlyList<string> DanhSachMaLK);
