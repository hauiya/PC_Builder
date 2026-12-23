namespace PCManagement.Application.Common.Exceptions;

/// <summary>Vi phạm nghiệp vụ. Message là tiếng Việt, hiển thị thẳng cho nhân viên.</summary>
public class BusinessException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>Dữ liệu nhập không hợp lệ.</summary>
public class ValidationException(string message) : BusinessException(message);

/// <summary>Không tìm thấy bản ghi.</summary>
public class NotFoundException(string doiTuong, object khoa)
    : BusinessException($"Không tìm thấy {doiTuong} có mã '{khoa}'.");

/// <summary>Bản ghi đã bị máy khác sửa sau khi người dùng mở nó.</summary>
public class XungDotException(string doiTuong, Exception? inner = null)
    : BusinessException($"{doiTuong} vừa được sửa ở máy khác nên chưa lưu thay đổi của bạn. Hãy mở lại để xem bản mới nhất rồi sửa tiếp.", inner);
