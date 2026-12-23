# Hướng dẫn cài đặt PC Advisor (bản phát hành)

## 1. Yêu cầu máy
- Windows 10/11 64-bit. **Không cần cài .NET** (gói đã kèm sẵn runtime).
- SQL Server (bản nào cũng được): **SQL Server Express** hoặc **LocalDB** (đi kèm Visual Studio).

## 2. Cài đặt
1. Giải nén `PCAdvisor_x.y.z_win-x64.zip` vào một thư mục cố định, ví dụ `C:\PCAdvisor`.
2. Chọn chuỗi kết nối:
   - Dùng **LocalDB**: giữ nguyên, không cần làm gì.
   - Dùng **SQL Server / Express**: đổi tên `appsettings.Local.example.json` thành `appsettings.Local.json`, sửa `Server=` cho đúng (ví dụ `Server=.\\SQLEXPRESS`; trong file JSON phải gõ hai dấu `\\`).
3. Chạy `PCManagement.exe`. Lần đầu chạy, ứng dụng tự tạo cơ sở dữ liệu `PCComponentDB` và nạp dữ liệu mẫu, mất khoảng 10–30 giây.
4. Đăng nhập bằng **admin / admin123**, sau đó **đổi mật khẩu ngay**: bấm biểu tượng người dùng ở góc dưới bên trái.

**Nhiều máy cùng dùng một dữ liệu qua Wi-Fi:** làm theo [HuongDanKetNoiWifi.md](HuongDanKetNoiWifi.md).

## 3. Dữ liệu nằm ở đâu
| Nội dung | Vị trí |
|---|---|
| Cơ sở dữ liệu | SQL Server, database `PCComponentDB` |
| Ảnh linh kiện | Bảng `AnhLuuTru` trong CSDL, mỗi máy giữ một bản chép ở `%AppData%\PCManagement\Images` |
| Lựa chọn kết nối của máy này (mật khẩu đã mã hóa) | `%AppData%\PCManagement\ketnoi.json` |
| Bản tự sao lưu trước mỗi lần khôi phục | `%AppData%\PCManagement\SaoLuuTuDong` |
| Nhật ký lỗi | `%AppData%\PCManagement\logs` |

## 4. Sao lưu và chuyển sang máy khác
- **Cài đặt → Sao lưu ngay…** tạo một file `PCManagement_SaoLuu_<ngày-giờ>.zip`. File này chứa toàn bộ dữ liệu và ảnh. Nên sao lưu hằng tuần vào USB hoặc ổ đĩa khác.
- Sang máy mới: cài ứng dụng như mục 2, đăng nhập admin, rồi vào **Cài đặt → Khôi phục…** và chọn file zip. Ứng dụng sẽ tự khởi động lại.

## 5. Tài khoản
- **Chủ cửa hàng** dùng được mọi chức năng và quản lý tài khoản nhân viên (thêm, khóa, đặt lại mật khẩu).
- **Nhân viên** dùng được mọi màn hình trừ **Cài đặt**.

## 6. Gặp lỗi "Không kết nối được cơ sở dữ liệu"
- Kiểm tra dịch vụ SQL Server đang chạy (`services.msc` → *SQL Server (…)*).
- Màn **Kết nối dữ liệu** tự hiện khi không nối được. Nếu chọn "Chỉ dùng trên máy này" thì kiểm tra `Server=` trong `appsettings.Local.json`.
- Xem chi tiết lỗi trong `%AppData%\PCManagement\logs`.
