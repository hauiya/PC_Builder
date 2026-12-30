/*
  Tạo tài khoản SQL để máy nhân viên nối vào CSDL trên máy chủ.
  Chạy trong SSMS TRÊN MÁY CHỦ, sau khi đã mở phần mềm một lần để có database PCComponentDB. Mở file rồi bấm Execute là xong.

  Tài khoản nhanvien_app, mật khẩu 123456. Phần mềm trên máy nhân viên đã điền sẵn hai thứ này.
  Chạy lại lần nữa cũng được: file sẽ đặt lại mật khẩu và quyền.

  LƯU Ý: 123456 ai cũng đoán được. Người nào vào được Wi-Fi của cửa hàng và biết địa chỉ máy chủ thì đọc, sửa được dữ liệu.
  Dùng thật thì đổi 123456 ở CẢ HAI chỗ dưới đây rồi Execute, sau đó nhập mật khẩu mới ở từng máy nhân viên.
  Đừng lưu mật khẩu thật vào file này rồi đưa lên GitHub.

  Tài khoản chỉ đọc và ghi dữ liệu của PCComponentDB, không tạo/xóa bảng và không vào được database khác.
*/
USE [master];
GO

-- Tắt CHECK_POLICY vì máy bật chính sách mật khẩu mạnh sẽ từ chối mật khẩu 123456
IF SUSER_ID(N'nhanvien_app') IS NULL
    CREATE LOGIN [nhanvien_app] WITH PASSWORD = N'123456', DEFAULT_DATABASE = [PCComponentDB], CHECK_POLICY = OFF;
ELSE
    ALTER LOGIN [nhanvien_app] WITH PASSWORD = N'123456', CHECK_POLICY = OFF;
GO

USE [PCComponentDB];
GO

IF USER_ID(N'nhanvien_app') IS NULL
    CREATE USER [nhanvien_app] FOR LOGIN [nhanvien_app];
ELSE
    ALTER USER [nhanvien_app] WITH LOGIN = [nhanvien_app];
GO

ALTER ROLE [db_datareader] ADD MEMBER [nhanvien_app];
ALTER ROLE [db_datawriter] ADD MEMBER [nhanvien_app];
GO
