/*
  Tạo tài khoản SQL để máy nhân viên nối vào CSDL trên máy quản lý.
  Chạy trong SSMS TRÊN MÁY QUẢN LÝ, sau khi đã mở phần mềm một lần để có database PCComponentDB.

  1. Đổi DOI_MAT_KHAU_NAY thành mật khẩu riêng (từ 8 ký tự, có chữ hoa, chữ thường và số).
     Đừng lưu mật khẩu thật vào file này rồi đưa lên GitHub.
  2. Bấm Execute. Chạy lại lần nữa cũng được: file sẽ đặt lại mật khẩu và quyền.

  Tài khoản chỉ đọc và ghi dữ liệu của PCComponentDB, không tạo/xóa bảng và không vào được database khác.
*/
USE [master];
GO

IF SUSER_ID(N'nhanvien_app') IS NULL
    CREATE LOGIN [nhanvien_app] WITH PASSWORD = N'DOI_MAT_KHAU_NAY', DEFAULT_DATABASE = [PCComponentDB], CHECK_EXPIRATION = OFF;
ELSE
    ALTER LOGIN [nhanvien_app] WITH PASSWORD = N'DOI_MAT_KHAU_NAY';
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
