# Dùng chung dữ liệu trên nhiều máy cùng Wi-Fi

Dữ liệu nằm ở **một** chỗ là SQL Server trên máy chủ. Nhân viên bấm Lưu thì đơn ghi thẳng vào đó, nên không có bước đồng bộ riêng. Màn **Báo giá** trên máy chủ tự đọc lại mỗi 10 giây.

Máy chủ phải đang bật và cùng mạng thì máy nhân viên mới dùng được. Máy nhân viên không có cơ sở dữ liệu riêng.

## A. Máy chủ (làm một lần)

### 1. Giữ lại dữ liệu đang có
Bỏ qua bước này nếu chưa có dữ liệu cần giữ, hoặc dữ liệu đang nằm sẵn trong SQL Server sẽ dùng chung. Nếu đang dùng LocalDB: vào **Cài đặt → Sao lưu ngay…** và lưu file zip ra Desktop.

### 2. Cài SQL Server, nếu máy chưa có
Mở phần mềm, ở màn Đăng nhập bấm **Kết nối…** rồi chọn **Máy chủ, cho máy nhân viên cùng Wi-Fi nối vào**. Phần mềm tự điền tên SQL Server tìm thấy trên máy:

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

Lệnh này chỉ cho máy trong cùng mạng nối vào. **Không** mở cổng 1433 trên router ra Internet. Giữ nguyên tên luật để chức năng **Gỡ cài đặt** xóa được sau này.

### 6. Chọn máy chủ trong phần mềm
1. Mở phần mềm, ở màn Đăng nhập bấm **Kết nối…**
2. Chọn **Máy chủ, cho máy nhân viên cùng Wi-Fi nối vào**. Tên SQL Server đã được điền sẵn, chỉ sửa khi máy có nhiều bản và muốn dùng bản khác. Bấm **Lưu và mở lại**. Phần mềm tạo database trống `PCComponentDB` nếu chưa có.
3. Ghi lại **địa chỉ máy này** hiện trên màn đó, ví dụ `192.168.1.10`.
4. Nếu có file sao lưu ở bước 1: đăng nhập `admin` / `admin123` → **Cài đặt → Khôi phục…** → chọn file zip.

### 7. Tạo tài khoản SQL cho máy nhân viên
Mở `02_TaoTaiKhoanNhanVien.sql` trong SSMS rồi bấm **Execute**. File nằm cạnh phần mềm (trong mã nguồn là thư mục `database`). Không phải sửa gì: file tạo tài khoản SQL `nhanvien_app`, mật khẩu `123456`, và phần mềm trên máy nhân viên đã điền sẵn hai thứ này.

Tài khoản này chỉ đọc và ghi dữ liệu của `PCComponentDB`, không vào được database khác.

> **`123456` ai cũng đoán được.** Người vào được Wi-Fi của cửa hàng thì đọc và sửa được dữ liệu mà không cần mở phần mềm. Dùng để làm đồ án, thuyết trình thì tiện. Dùng thật ở cửa hàng thì đổi `123456` ở **cả hai** chỗ trong file, Execute lại, rồi nhập mật khẩu mới ở từng máy nhân viên. Đừng đưa file có mật khẩu thật lên GitHub.

Tài khoản SQL này khác với tài khoản đăng nhập phần mềm ở bước 8.

### 8. Tạo tài khoản phần mềm cho từng nhân viên
Đăng nhập bằng `admin` hoặc **Chủ cửa hàng**, bấm biểu tượng người dùng ở góc dưới bên trái → điền tên đăng nhập, họ tên, mật khẩu → **Thêm tài khoản**. Mỗi người một tài khoản thì cột **Người lập** ở màn Báo giá mới cho biết ai tạo đơn. Đổi luôn mật khẩu `admin`.

## B. Máy nhân viên

1. Giải nén **cùng phiên bản** phần mềm với máy chủ. Không cần cài SQL Server.
2. Mở phần mềm, ở câu hỏi **Máy này là máy nào?** chọn **Máy nhân viên**. Đã lỡ chọn Máy chủ thì ở màn Đăng nhập bấm **Kết nối…** rồi chọn **Máy nhân viên, dùng dữ liệu của máy chủ**.
3. Nhập địa chỉ máy chủ ở bước A6. Cổng `1433`, tài khoản `nhanvien_app` và mật khẩu `123456` đã điền sẵn; chỉ sửa mật khẩu nếu ở bước A7 bạn đã đổi.
4. Bấm **Thử kết nối**, thấy báo thành công thì bấm **Lưu và mở lại**.
5. Đăng nhập bằng tài khoản phần mềm của mình.

## C. Khi không nối được

| Thông báo | Cách xử lý |
|---|---|
| Không nối được tới SQL Server | Trên máy nhân viên mở PowerShell, chạy `Test-NetConnection 192.168.1.10 -Port 1433`. `TcpTestSucceeded : False` là do mạng: xem lại địa chỉ, bước A3, A5, và dịch vụ SQL Server có đang chạy không |
| Máy chủ không nhận tài khoản hoặc mật khẩu SQL | Xem lại bước A4 (đã Restart chưa) và chạy lại bước A7. Đã đổi mật khẩu ở A7 thì nhập mật khẩu mới |
| Chưa mở được cơ sở dữ liệu | Mở phần mềm trên máy chủ một lần (A6), rồi chạy lại A7 |
| Phiên bản cũ / cũ hơn máy chủ | Dùng cùng phiên bản trên mọi máy, mở máy chủ trước |

- **Hôm sau không nối được nữa:** router có thể đã cấp IP mới cho máy chủ. Xem lại địa chỉ ở màn Kết nối, hoặc đặt IP cố định cho máy chủ trong trang cài đặt router. Cũng có thể nhập tên máy thay cho IP.
- **Wi-Fi trường học, quán cà phê** thường chặn các máy thấy nhau. Khi thuyết trình, phát Wi-Fi từ điện thoại hoặc dùng router riêng.

## D. Khi nhiều người cùng làm

- Hai người lưu đơn mới cùng lúc: mỗi đơn có số riêng.
- Hai người cùng mở **một** đơn rồi cùng sửa: người lưu sau được báo đơn vừa được sửa ở máy khác, và bản của người lưu trước không bị ghi đè.
- Ảnh linh kiện thêm ở máy nào cũng hiện ở các máy khác, vì ảnh được lưu trong CSDL.
- Trước khi **Khôi phục** dữ liệu hoặc **Gỡ cài đặt** trên máy chủ, bảo các máy nhân viên đóng phần mềm.
