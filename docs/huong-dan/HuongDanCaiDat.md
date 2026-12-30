# Hướng dẫn cài đặt PC Advisor (bản phát hành)

## 1. Yêu cầu máy
- Windows 10/11 64-bit. **Không cần cài .NET** (gói đã kèm sẵn runtime).
- **Máy chủ** cần SQL Server từ bản 2016 trở lên (LocalDB, Express, Developer… đều được). Chưa có thì không cần chuẩn bị gì: gói kèm sẵn SQL Server LocalDB, phần mềm hỏi rồi tự cài. SSMS chỉ là công cụ xem dữ liệu, không thay được SQL Server.
- **Máy nhân viên** không cần SQL Server.

## 2. Cài đặt
1. Giải nén `PCAdvisor_x.y.z_win-x64.zip` vào một thư mục riêng, ví dụ `C:\PCAdvisor`. Không chạy thẳng trong file zip.
2. Mở `PCManagement.exe`. Windows báo *"Windows protected your PC"* thì bấm **More info → Run anyway**.
3. Phần mềm hỏi **Máy này là máy nào?** Trước khi bạn chọn, phần mềm chưa bật, chưa cài và chưa tạo gì trên máy. Câu này chỉ hỏi một lần.

| Chọn | Khi nào | Phần mềm làm gì |
|---|---|---|
| **Máy chủ** | Máy giữ dữ liệu của cửa hàng, hoặc cửa hàng chỉ có một máy | Tìm SQL Server trên máy rồi tạo cơ sở dữ liệu trống `PCComponentDB` |
| **Máy nhân viên** | Máy dùng dữ liệu của máy chủ qua Wi-Fi | Chỉ hỏi địa chỉ máy chủ. Không bật, không cài, không tạo gì |

Chọn nhầm thì ở màn Đăng nhập bấm **Kết nối…** để đổi.

### Trên máy chủ
Phần mềm tự làm phần cơ sở dữ liệu:
- Tìm SQL Server trên máy: LocalDB trước, không có thì tới bản mặc định, `SQLEXPRESS`, rồi các bản khác.
- SQL Server đang tắt thì bật lên (Windows hỏi quyền, bấm **Yes**); đang khởi động thì chờ. Ngay sau khi bật máy có thể phải chờ vài phút.
- Máy chưa có SQL Server thì hỏi có cài LocalDB kèm trong gói không. Bấm **Cài đặt**, rồi bấm **Yes** khi Windows hỏi quyền (một hoặc hai lần). Chỉ cài lần đầu, không cần mạng.
- Tạo cơ sở dữ liệu, mất khoảng 30 giây ở lần đầu.

Muốn chỉ định một SQL Server cụ thể: đổi tên `appsettings.Local.example.json` thành `appsettings.Local.json` rồi sửa `Server=` (ví dụ `Server=.\\SQLEXPRESS`; trong file JSON phải gõ hai dấu `\\`).

### Trên máy nhân viên
Gõ địa chỉ máy chủ rồi bấm **Lưu và mở lại**. Tài khoản SQL đã điền sẵn. Máy chủ phải chuẩn bị trước theo [HuongDanKetNoiWifi.md](HuongDanKetNoiWifi.md).

## 3. Nhập dữ liệu lần đầu
Đăng nhập máy chủ bằng **admin / admin123**. Mục **Cần chú ý** ở màn Tổng quan nhắc từng việc, bấm vào là tới đúng màn: đổi mật khẩu, tạo Chủ cửa hàng (mục 6), nhập tên và địa chỉ cửa hàng để in báo giá, thêm linh kiện đầu tiên.

Danh mục lúc đầu trống. Có bốn cách đưa linh kiện vào:

| Cách | Khi nào dùng |
|---|---|
| **Danh mục → Thêm linh kiện** | Nhập từng món. Hãng chưa có thì gõ tên mới, phần mềm tự thêm |
| **Nhập dữ liệu** | Có bảng giá Excel / CSV của nhà phân phối. Linh kiện mới bị ẩn cho tới khi bổ sung thông số kỹ thuật |
| **Danh mục → Nạp nhanh 95 linh kiện có sẵn** | Muốn có dữ liệu ngay. Nút chỉ hiện khi danh mục còn trống |
| **Cài đặt → Khôi phục…** | Chuyển dữ liệu từ máy cũ sang |

**Nạp nhanh** đọc file `PCManagement.DuLieu.dll` nằm cạnh phần mềm. File có 95 linh kiện kèm thông số, ảnh, giá tham khảo và 2 nhà phân phối; không có khách hàng, báo giá hay tài khoản. Không cần nữa thì vào **Cài đặt → Xóa linh kiện có sẵn…**: phần mềm tự sao lưu trước, và giữ lại món bạn đã sửa hoặc đã đưa vào báo giá.

Khi nhập tay, **Đời CPU** và **Chipset** nên chọn trong danh sách gợi ý. Phần mềm so đúng chữ này để biết mainboard chạy được CPU nào.

## 4. Dữ liệu nằm ở đâu
| Nội dung | Vị trí |
|---|---|
| Cơ sở dữ liệu | SQL Server trên máy chủ, database `PCComponentDB` |
| Ảnh linh kiện | Bảng `AnhLuuTru` trong CSDL, mỗi máy giữ một bản chép ở `%AppData%\PCManagement\Images` |
| Lựa chọn kết nối của máy này (mật khẩu đã mã hóa) | `%AppData%\PCManagement\ketnoi.json` |
| Bản tự sao lưu trước mỗi lần khôi phục hoặc xóa linh kiện có sẵn | `%AppData%\PCManagement\SaoLuuTuDong` |
| Nhật ký lỗi | `%AppData%\PCManagement\logs` |

## 5. Sao lưu và chuyển sang máy khác
- **Cài đặt → Sao lưu ngay…** tạo một file `PCManagement_SaoLuu_<ngày-giờ>.zip`. File này chứa toàn bộ dữ liệu và ảnh. Nên sao lưu hằng tuần vào USB hoặc ổ đĩa khác.
- Sang máy mới: cài như mục 2, chọn **Máy chủ**, đăng nhập `admin`, rồi vào **Cài đặt → Khôi phục…** và chọn file zip. Phần mềm tự khởi động lại.

## 6. Tài khoản

| Vai trò | Làm được gì |
|---|---|
| **Chủ cửa hàng** (chỉ một người) | Mọi chức năng. Là người duy nhất thêm Quản lý, sửa hoặc khóa tài khoản, khôi phục dữ liệu và gỡ cài đặt trên máy chủ |
| **Quản lý** (tài khoản `admin` có sẵn) | Mọi màn hình, kể cả **Cài đặt**. Thêm tài khoản Nhân viên và cấp lại mật khẩu cho họ |
| **Nhân viên** | Mọi màn hình trừ **Cài đặt** |

Khi cửa hàng chưa có Chủ cửa hàng thì Quản lý được khôi phục dữ liệu và gỡ cài đặt.

- **Thêm nhân viên:** đăng nhập `admin` hoặc Chủ cửa hàng, bấm biểu tượng người dùng ở góc dưới bên trái, điền tên đăng nhập, họ tên, mật khẩu rồi bấm **Thêm tài khoản**. Chủ cửa hàng chọn thêm được vai trò Quản lý.
- **Tạo Chủ cửa hàng:** đăng nhập `admin`, mở cùng màn đó, điền phần **Tạo tài khoản Chủ cửa hàng**. Phần này chỉ hiện khi cửa hàng chưa có chủ.
- **Quên mật khẩu:** ở màn Đăng nhập, gõ tên đăng nhập rồi bấm **Quên mật khẩu?**. Quản lý thấy số trên biểu tượng người dùng, mở màn Tài khoản, bấm **Cấp mật khẩu mới**, sao chép rồi đưa cho người đó. Mật khẩu của Quản lý thì do Chủ cửa hàng cấp.
- **Chủ cửa hàng quên mật khẩu:** trên máy chủ, mở `03_ChuCuaHangQuenMatKhau.sql` bằng SSMS và làm theo hướng dẫn ở đầu file.
- **Khóa tài khoản hoặc đổi vai trò:** người đang dùng tài khoản đó bị đăng xuất sau vài giây, kể cả ở máy khác.

## 7. Nâng cấp từ bản cũ
Giải nén bản mới ra thư mục khác rồi mở. Dữ liệu nằm trong SQL Server nên không mất.

- **Từ V2.4 – V2.7:** cơ sở dữ liệu giữ nguyên. Máy đang để *Chỉ dùng trên máy này* được hỏi vai trò một lần; chọn **Máy chủ** thì dùng tiếp dữ liệu cũ.
- **Từ V2.3 trở về trước:** sao lưu trước. Cơ sở dữ liệu được nâng cấp nên mọi máy phải cùng dùng bản mới, bản cũ không đăng nhập được nữa. Các tài khoản Chủ cửa hàng cũ trở thành Quản lý, hãy tạo lại một Chủ cửa hàng.
- 95 linh kiện mẫu do bản 2.x tự nạp vẫn còn. Muốn bỏ thì vào **Cài đặt → Xóa linh kiện có sẵn…**
- Đừng mở bản 2.x trên máy chủ khi danh mục còn trống: bản 2.x sẽ tự nạp lại linh kiện mẫu.

## 8. Gỡ cài đặt

> Trên máy chủ, gỡ cài đặt **xóa luôn cơ sở dữ liệu của cửa hàng**. Hãy giữ dấu chọn **Sao lưu dữ liệu ra nơi khác trước khi xóa** và chọn ổ USB hoặc thư mục khác.

- **Máy chủ:** đăng nhập Chủ cửa hàng (chưa có thì `admin`) → **Cài đặt → Gỡ cài đặt…** → xem danh sách sẽ xóa → gõ `XOA` → **Gỡ cài đặt**.
- **Máy nhân viên:** màn Đăng nhập → **Kết nối… → Gỡ cài đặt…** Dữ liệu trên máy chủ không bị ảnh hưởng.

| Bị xóa | Được giữ |
|---|---|
| File của phần mềm, theo danh sách trong `go-cai-dat.txt` | File khác để chung thư mục |
| `%AppData%\PCManagement`: kết nối, ảnh, nhật ký, bản tự sao lưu | Bản sao lưu bạn lưu ở nơi khác |
| Lối tắt tới phần mềm trên Desktop, menu Start, thanh tác vụ | SQL Server hoặc LocalDB, vì phần mềm khác có thể đang dùng |
| Luật tường lửa `PCManagement SQL 1433` (Windows hỏi quyền) | File zip đã tải về |
| Máy chủ: cơ sở dữ liệu `PCComponentDB` và tài khoản SQL `nhanvien_app` | |

Phần nào không xóa được, ví dụ bị phần mềm diệt virus chặn, thì phần mềm ghi rõ tên để bạn tự xóa. Không dùng tới SQL Server hay LocalDB nữa thì gỡ ở **Settings → Apps** của Windows.

Phần mềm không mở lên được nữa: xóa thư mục phần mềm và `%AppData%\PCManagement`; trên máy chủ, mở SSMS và xóa database `PCComponentDB`.

## 9. Gặp lỗi "Không kết nối được cơ sở dữ liệu"
- Màn **Kết nối dữ liệu** tự hiện kèm lý do. Báo "Máy này chưa có SQL Server" thì mở lại phần mềm và bấm **Cài đặt** khi được hỏi. Gói không có thư mục `CaiDat` thì tự cài SQL Server Express hoặc LocalDB.
- Máy này là máy nhân viên: chọn **Máy nhân viên, dùng dữ liệu của máy chủ** rồi xem mục C của [HuongDanKetNoiWifi.md](HuongDanKetNoiWifi.md).
- Cài LocalDB không thành công: chạy tay `CaiDat\VC_redist.x64.exe`, rồi `CaiDat\SqlLocalDB.msi`, sau đó mở lại phần mềm.
- Có file `appsettings.Local.json` thì kiểm tra `Server=` trong đó.
- Kiểm tra dịch vụ SQL Server (`services.msc` → *SQL Server (…)*).
- Xem chi tiết lỗi trong `%AppData%\PCManagement\logs`.
