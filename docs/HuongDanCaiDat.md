# Hướng dẫn cài đặt PC Advisor (bản phát hành)

## 1. Yêu cầu máy
- Windows 10/11 64-bit. **Không cần cài .NET** (gói đã kèm sẵn runtime).
- SQL Server từ bản 2016 trở lên (LocalDB, Express, Developer… đều được). **Máy chưa có thì không cần chuẩn bị gì**: gói từ V2.3 kèm sẵn SQL Server LocalDB, phần mềm hỏi rồi tự cài. SSMS chỉ là công cụ xem dữ liệu, không thay được SQL Server.

## 2. Cài đặt
1. Giải nén `PCAdvisor_x.y.z_win-x64.zip` vào một thư mục cố định, ví dụ `C:\PCAdvisor`. Không chạy thẳng trong file zip.
2. Chạy `PCManagement.exe`. Phần mềm tự làm hết phần cơ sở dữ liệu:
   - Tìm SQL Server trên máy: LocalDB trước, không có thì tới bản mặc định, `SQLEXPRESS`, rồi các bản khác.
   - SQL Server đang tắt thì bật lên (Windows hỏi quyền, bấm **Yes**); đang khởi động thì chờ. Ngay sau khi bật máy có thể phải chờ vài phút.
   - Máy chưa có SQL Server thì hỏi có cài LocalDB kèm trong gói không. Bấm **Cài đặt**, rồi bấm **Yes** khi Windows hỏi quyền (một hoặc hai lần). Chỉ cài lần đầu, không cần mạng.
   - Lần đầu thì tạo cơ sở dữ liệu `PCComponentDB` và nạp dữ liệu mẫu, mất khoảng 10–30 giây.
3. Đăng nhập bằng **admin / admin123**, sau đó **đổi mật khẩu ngay**: bấm biểu tượng người dùng ở góc dưới bên trái.

Muốn chỉ định một SQL Server cụ thể: đổi tên `appsettings.Local.example.json` thành `appsettings.Local.json` rồi sửa `Server=` (ví dụ `Server=.\\SQLEXPRESS`; trong file JSON phải gõ hai dấu `\\`).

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
- Màn **Kết nối dữ liệu** tự hiện kèm lý do. Báo "Máy này chưa có SQL Server" thì mở lại phần mềm và bấm **Cài đặt** khi được hỏi. Gói không có thư mục `CaiDat` thì tự cài SQL Server Express hoặc LocalDB.
- Cài LocalDB không thành công: chạy tay `CaiDat\VC_redist.x64.exe`, rồi `CaiDat\SqlLocalDB.msi`, sau đó mở lại phần mềm.
- Có file `appsettings.Local.json` thì kiểm tra `Server=` trong đó.
- Kiểm tra dịch vụ SQL Server (`services.msc` → *SQL Server (…)*).
- Xem chi tiết lỗi trong `%AppData%\PCManagement\logs`.
