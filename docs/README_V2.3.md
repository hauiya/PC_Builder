# PC Advisor V2.3.1

Phần mềm quản lý linh kiện, tư vấn cấu hình và lập báo giá PC. Đồ án nhóm 3 – Lập trình Windows.

V2.3 là V2.2 (giao diện chỉnh lại, mã nguồn gọn hơn) và **kèm sẵn SQL Server LocalDB**, nên chạy được cả trên máy chưa cài SQL Server.

V2.3.1 sửa hai chỗ của V2.3.0:

- Màn **Kết nối dữ liệu** tự điền tên SQL Server có trên máy. Trước đây ô này luôn ghi `.\SQLEXPRESS`, kể cả khi máy dùng bản khác.
- Mở phần mềm đúng lúc SQL Server vừa khởi động xong, thỉnh thoảng bị báo nhầm là không có quyền mở cơ sở dữ liệu. V2.1 đến V2.3.0 đều có lỗi này; gặp thì đóng phần mềm rồi mở lại.

## Chạy phần mềm

1. Giải nén cả thư mục ra một chỗ cố định, ví dụ `C:\PCAdvisor`. Không chạy thẳng trong file zip.
2. Mở `PCManagement.exe`. Phần mềm tự tìm SQL Server trên máy, tạo cơ sở dữ liệu rồi kết nối. Lần đầu có thể mất khoảng một phút.
3. Máy chưa có SQL Server thì phần mềm hỏi có cài LocalDB không. Bấm **Cài đặt**, rồi bấm **Yes** khi Windows hỏi quyền. Chỉ phải làm một lần, không cần mạng.
4. Đăng nhập `admin` / `admin123`, rồi đổi mật khẩu.

Máy cần Windows 10/11 64-bit. Không cần cài .NET. Máy đã có SQL Server từ bản 2016 trở lên (Express, Developer, Standard…) thì phần mềm dùng luôn bản đó.

## So với V1

V1 là bản `v1.1`. Ảnh dưới đây chụp cùng dữ liệu, cùng kích thước cửa sổ. Giao diện V2.3 giống V2.2.

### Giao diện

**Tư vấn cấu hình**

![Tư vấn cấu hình: V1 và V2.2](anh-so-sanh/tu-van.png)

**Cùng màn đó khi cửa sổ nhỏ (1024 × 640)**

![Tư vấn cấu hình ở cửa sổ nhỏ: V1 và V2.2](anh-so-sanh/cua-so-nho.png)

**Danh mục linh kiện**

![Danh mục linh kiện: V1 và V2.2](anh-so-sanh/danh-muc.png)

**Báo giá**

![Sửa báo giá: V1 và V2.2](anh-so-sanh/bao-gia.png)

**Ghép cấu hình thủ công**

![Ghép thủ công: V1 và V2.2](anh-so-sanh/ghep-thu-cong.png)

| Màn hình | V1 | V2.3 |
|---|---|---|
| Tư vấn cấu hình | Hai phương án lệch hàng nhau, phải cuộn mới thấy hết linh kiện | Hai phương án thẳng hàng, thấy đủ 8 nhóm linh kiện, giá nằm cùng hàng với tên |
| Cửa sổ nhỏ | Nút **Đề xuất 2 phương án** bị cắt mất | Ô nhập co lại, nút luôn hiện đủ |
| Danh mục, dạng thẻ | Chừa khoảng trống bên phải, linh kiện chưa có ảnh | Thẻ lấp đầy hàng, có ảnh |
| Danh mục, dạng bảng | Không có ảnh, nút sửa nằm khuất bên phải nên phải cuộn ngang | Có ảnh; giá, tồn kho và nút sửa đứng ngay sau tên |
| Ghép thủ công | Nhãn đứng cạnh ô chọn nên ô chọn hẹp | Nhãn nằm trên ô chọn, ô chọn rộng hơn nhiều |
| Báo giá | Số tiền canh trái | Số tiền canh phải, dễ dò cột |
| Tổng quan | Nút "Bắt đầu nhanh" so le, ghi nhầm "3 cấu hình" | Nút thẳng hàng, ghi đúng 2 cấu hình |
| Ô chọn, ô ngày | Kiểu xám mặc định của Windows, ô ngày ghi "Select a date" | Cùng một kiểu bo góc, ghi "Chọn ngày" |
| Biểu tượng phần mềm | Logo .NET mặc định | Biểu tượng riêng |

### Kết nối và dữ liệu

| | V1 | V2.3 |
|---|---|---|
| Máy chưa có SQL Server | Báo lỗi, phải tự tìm và cài SQL Server | Hỏi một câu rồi tự cài LocalDB kèm trong gói |
| Máy đã có SQL Server | Phải là LocalDB, nếu không thì tự sửa file cấu hình | Tự tìm, bật hoặc chờ nếu chưa sẵn sàng |
| Số máy dùng chung | Một máy | Nhiều máy cùng Wi-Fi |
| SQL Server cho máy quản lý | Không có chức năng này | Tự điền bản có trên máy, không bắt buộc Express |
| Hai người cùng sửa một báo giá | Người lưu sau ghi đè người lưu trước | Người lưu sau được báo, bản đã lưu trước không mất |
| Ảnh linh kiện | Nằm trên máy đã thêm ảnh | Nằm trong cơ sở dữ liệu, máy nào cũng thấy |
| File chạy | Chỉ phát hành mã nguồn | Một file `PCManagement.exe` |

### Mã nguồn

| | V1 | V2.3 |
|---|---|---|
| Mã màu viết cứng trong các màn hình | 66 chỗ | 0, tất cả lấy từ `Colors.xaml` |
| Cỡ chữ đặt tay trong các màn hình | 90 chỗ, 17 cỡ khác nhau | 11 chỗ, chỉ còn cỡ chữ nền của cửa sổ và cỡ biểu tượng |
| Hộp thông báo lỗi / thành công / cảnh báo | 20 khối chép lại | Một control `HopThongBao` |
| Nút có biểu tượng | 22 khối chép lại | Một thuộc tính `Nut.BieuTuong` |
| Ghi chú vai trò, giai đoạn trong code | 17 chỗ | 0 |
| Test tự động | 184 | 251 |

### Lỗi của V1 đã sửa

- Nhập dữ liệu, bước Xác nhận: tên file luôn để trống.
- Cửa sổ nhỏ: mất nút Đề xuất 2 phương án.
- Ô ngày hiện "Select a date" dù đã cài chữ tiếng Việt.

## Chọn bản nào

| Bản | Hợp với |
|---|---|
| V2.1 | Muốn giữ giao diện quen của V1 |
| V2.2 | Máy đã có SQL Server, muốn gói nhẹ hơn |
| V2.3 | Đem sang máy khác, không biết máy đó có SQL Server chưa |

Ba bản dùng chung cấu trúc cơ sở dữ liệu nên đổi qua đổi lại trên cùng một máy được, dữ liệu không ảnh hưởng.

Đang dùng V1 thì sao lưu trong V1 trước (**Cài đặt → Sao lưu ngay…**), rồi mở V2.3. Cơ sở dữ liệu cũ được nâng cấp tại chỗ, dữ liệu giữ nguyên. Nếu V1 có file `appsettings.Local.json` thì chép file đó vào cạnh `PCManagement.exe` trước khi mở.

## Giới hạn đã biết

- Phần tự cài LocalDB đã thử với màn hỏi thật và máy giả lập, chưa thử trên một máy thật chưa có SQL Server.
- Cài LocalDB cần quyền quản trị Windows. Máy trường không cho quyền này thì không cài được.
- LocalDB chỉ dùng cho một máy. Muốn nhiều máy dùng chung thì máy quản lý cần một bản SQL Server khác, ví dụ Express hoặc Developer, xem `HuongDanKetNoiWifi.md`.
- Việc tự bật SQL Server đang tắt hẳn mới kiểm tra bằng test tự động, chưa thử trên máy thật.
- Nối hai máy thật qua Wi-Fi chưa được thử.
- File exe chưa ký số nên Windows hoặc phần mềm diệt virus có thể giữ lại để kiểm tra ở lần mở đầu. Windows báo "Windows protected your PC" thì bấm *More info → Run anyway*.

Thư mục `CaiDat` chứa bộ cài nguyên bản của Microsoft (LocalDB và Visual C++ Runtime mà LocalDB cần) cùng điều khoản sử dụng LocalDB. Cách cài đặt chi tiết nằm ở `HuongDanCaiDat.md`, cách nối nhiều máy ở `HuongDanKetNoiWifi.md`.
