/*
  Dùng khi Chủ cửa hàng quên mật khẩu. Quản lý không cấp lại được mật khẩu của Chủ cửa hàng,
  nên việc này phải làm trực tiếp trên CSDL. Chạy trong SSMS TRÊN MÁY QUẢN LÝ.

  1. Bấm Execute: tài khoản Chủ cửa hàng hiện tại trở thành Quản lý, dữ liệu không đổi.
  2. Đăng nhập phần mềm bằng một tài khoản Quản lý (ví dụ admin), mở màn Tài khoản và tạo lại Chủ cửa hàng.
  3. Dùng Chủ cửa hàng mới để cấp lại mật khẩu cho tài khoản cũ, hoặc khóa nó.
*/
USE [PCComponentDB];
GO

UPDATE [NguoiDung] SET [VaiTro] = N'QuanLy' WHERE [VaiTro] = N'ChuCuaHang';
GO
