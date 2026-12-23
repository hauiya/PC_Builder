# Dùng chung dữ liệu trên nhiều máy cùng Wi-Fi

Dữ liệu nằm ở **một** chỗ là SQL Server trên máy quản lý. Nhân viên bấm Lưu thì đơn ghi thẳng vào đó, nên không có bước đồng bộ riêng. Màn **Báo giá** trên máy quản lý tự đọc lại mỗi 10 giây.

Máy quản lý phải đang bật và cùng mạng thì máy nhân viên mới dùng được.

## A. Máy quản lý (làm một lần)

### 1. Giữ lại dữ liệu đang có
Bỏ qua bước này nếu chưa có dữ liệu cần giữ, hoặc dữ liệu đang nằm sẵn trong SQL Server sẽ dùng chung. Nếu đang dùng LocalDB: vào **Cài đặt → Sao lưu ngay…** và lưu file zip ra Desktop.

### 2. Cài SQL Server, nếu máy chưa có
Mở phần mềm, ở màn Đăng nhập bấm **Kết nối…** rồi chọn **Máy này là máy quản lý**. Phần mềm tự điền tên SQL Server tìm thấy trên máy:

| Phần mềm điền | Tên trong Configuration Manager |
|---|---|
| `localhost` | `MSSQLSERVER` (bản cài theo tên mặc định, thường là Developer hoặc Standard) |
| `.\SQLEXPRESS` | `SQLEXPRESS` (phần sau dấu `\`) |
| để trống | Máy chưa có SQL Server dùng được cho việc này |

- **Đã có tên:** sang bước 3, không cần cài thêm Express. Bản nào từ 2016 trở lên cũng dùng được.
- **Để trống:** tải **SQL Server Express** (miễn phí) từ trang của Microsoft, khi cài chọn **Basic**.

Nên có thêm **SSMS** vì bước 4 và 7 dùng tới nó. SSMS chỉ là công cụ xem và quản lý dữ liệu, không thay được SQL Server. LocalDB cũng không dùng được ở đây vì không nhận kết nối từ máy khác.

### 3. Bật TCP/IP, cổng 1433
1. Mở **SQL Server Configuration Manager** → *SQL Server Network Configuration* → *Protocols for …* (đúng tên ở bảng trên).
2. Chuột phải **TCP/IP** → **Enable**.
3. Nhấp đúp **TCP/IP** → thẻ **IP Addresses** → kéo xuống **IPAll**: xóa trống *TCP Dynamic Ports*, nhập **1433** vào *TCP Port* → OK.

Đã là **Enabled** và **1433** sẵn thì bỏ qua. Máy có nhiều SQL Server thì chỉ bản dùng cho phần mềm được giữ cổng 1433.

### 4. Cho phép đăng nhập bằng tài khoản SQL
Trong SSMS, nối vào tên SQL Server ở bước 2 bằng Windows Authentication → chuột phải tên server → **Properties → Security** → chọn **SQL Server and Windows Authentication mode** → OK.

Sau đó khởi động lại dịch vụ: Configuration Manager → *SQL Server Services* → chuột phải **SQL Server (…)** đúng tên đó → **Restart**. Bước 3 và 4 chỉ có tác dụng sau khi khởi động lại.

### 5. Mở tường lửa cho mạng trong nhà
Đặt Wi-Fi đang dùng là mạng **Private** (Settings → Network & internet → Wi-Fi → thuộc tính của mạng). Mở PowerShell bằng **Run as administrator** rồi chạy:

```powershell
New-NetFirewallRule -DisplayName "PCManagement SQL 1433" -Direction Inbound -Protocol TCP -LocalPort 1433 -Action Allow -Profile Private -RemoteAddress LocalSubnet
```

Lệnh này chỉ cho máy trong cùng mạng nối vào. **Không** mở cổng 1433 trên router ra Internet.

### 6. Chọn máy quản lý trong phần mềm
1. Mở phần mềm, ở màn Đăng nhập bấm **Kết nối…**
2. Chọn **Máy này là máy quản lý**. Tên SQL Server đã được điền sẵn, chỉ sửa khi máy có nhiều bản và muốn dùng bản khác. Bấm **Lưu và mở lại**. Phần mềm tự tạo database `PCComponentDB` nếu chưa có.
3. Ghi lại **địa chỉ máy này** hiện trên màn đó, ví dụ `192.168.1.10`.
4. Nếu có file sao lưu ở bước 1: đăng nhập `admin` / `admin123` → **Cài đặt → Khôi phục…** → chọn file zip.

### 7. Tạo tài khoản SQL cho máy nhân viên
Mở `database/02_TaoTaiKhoanNhanVien.sql` trong SSMS, đổi `DOI_MAT_KHAU_NAY` (ở **cả hai** chỗ trong lệnh) thành mật khẩu riêng, bấm **Execute**. Đừng lưu mật khẩu thật vào file rồi đưa lên GitHub.

### 8. Tạo tài khoản phần mềm cho từng nhân viên
Đăng nhập bằng tài khoản **Chủ cửa hàng**, bấm biểu tượng người dùng ở góc dưới bên trái → **Thêm tài khoản**. Chưa có Chủ cửa hàng thì đăng nhập `admin`, phần mềm sẽ cho tạo ngay ở màn đó. Mỗi người một tài khoản thì cột **Người lập** ở màn Báo giá mới cho biết ai tạo đơn. Đổi luôn mật khẩu `admin`.

## B. Máy nhân viên

1. Cài **cùng phiên bản** phần mềm với máy quản lý. Không cần cài SQL Server.
2. Mở phần mềm. Nếu máy chưa có SQL Server thì màn **Kết nối dữ liệu** tự hiện, nếu không thì bấm **Kết nối…** ở màn Đăng nhập.
3. Chọn **Máy này là máy nhân viên**, nhập địa chỉ máy quản lý, cổng `1433`, tài khoản `nhanvien_app` và mật khẩu ở bước A7.
4. Bấm **Thử kết nối**, thấy báo thành công thì bấm **Lưu và mở lại**.
5. Đăng nhập bằng tài khoản phần mềm của mình.

## C. Khi không nối được

| Thông báo | Cách xử lý |
|---|---|
| Không nối được tới SQL Server | Trên máy nhân viên mở PowerShell, chạy `Test-NetConnection 192.168.1.10 -Port 1433`. `TcpTestSucceeded : False` là do mạng: xem lại địa chỉ, bước A3, A5, và dịch vụ SQL Server có đang chạy không |
| Sai tài khoản hoặc mật khẩu SQL | Xem lại bước A4 (đã Restart chưa) và chạy lại bước A7 |
| Chưa mở được cơ sở dữ liệu | Mở phần mềm trên máy quản lý một lần (A6), rồi chạy lại A7 |
| Phiên bản cũ / cũ hơn máy quản lý | Cài cùng phiên bản trên mọi máy, mở máy quản lý trước |

- **Hôm sau không nối được nữa:** router có thể đã cấp IP mới cho máy quản lý. Xem lại địa chỉ ở màn Kết nối, hoặc đặt IP cố định cho máy quản lý trong trang cài đặt router. Cũng có thể nhập tên máy thay cho IP.
- **Wi-Fi trường học, quán cà phê** thường chặn các máy thấy nhau. Khi thuyết trình, phát Wi-Fi từ điện thoại hoặc dùng router riêng.

## D. Khi nhiều người cùng làm

- Hai người lưu đơn mới cùng lúc: mỗi đơn có số riêng.
- Hai người cùng mở **một** đơn rồi cùng sửa: người lưu sau được báo đơn vừa được sửa ở máy khác, và bản của người lưu trước không bị ghi đè.
- Ảnh linh kiện thêm ở máy nào cũng hiện ở các máy khác, vì ảnh được lưu trong CSDL.
- Trước khi **Khôi phục** dữ liệu, bảo các máy nhân viên đóng phần mềm.
