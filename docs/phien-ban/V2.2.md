# PC Advisor V2.2

Phần mềm quản lý linh kiện, tư vấn cấu hình và lập báo giá PC. Đồ án nhóm 3 – Lập trình Windows.

V2.2 có mọi thứ của V2.1 (mở là chạy, nhiều máy dùng chung dữ liệu), cộng với **giao diện chỉnh lại** và **mã nguồn gọn hơn**.

## Chạy phần mềm

1. Giải nén cả thư mục ra một chỗ cố định, ví dụ `C:\PCAdvisor`. Không chạy thẳng trong file zip.
2. Mở `PCManagement.exe`. Phần mềm tự tìm SQL Server trên máy, tạo cơ sở dữ liệu rồi kết nối. Lần đầu có thể mất khoảng một phút.
3. Đăng nhập `admin` / `admin123`, rồi đổi mật khẩu.

Máy cần Windows 10/11 64-bit và SQL Server từ bản 2016 trở lên (LocalDB, Express hay Developer đều được). Không cần cài .NET.

## So với V1

V1 là bản `v1.1`. Ảnh dưới đây chụp cùng dữ liệu, cùng kích thước cửa sổ.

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

| Màn hình | V1 | V2.2 |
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

| | V1 | V2.2 |
|---|---|---|
| Mở phần mềm | Máy phải có LocalDB, hoặc tự sửa file cấu hình | Tự tìm SQL Server có trên máy, bật hoặc chờ nếu chưa sẵn sàng |
| Số máy dùng chung | Một máy | Nhiều máy cùng Wi-Fi |
| Hai người cùng sửa một báo giá | Người lưu sau ghi đè người lưu trước | Người lưu sau được báo, bản đã lưu trước không mất |
| Ảnh linh kiện | Nằm trên máy đã thêm ảnh | Nằm trong cơ sở dữ liệu, máy nào cũng thấy |
| File chạy | Chỉ phát hành mã nguồn | Một file `PCManagement.exe` |

### Mã nguồn

| | V1 | V2.2 |
|---|---|---|
| Mã màu viết cứng trong các màn hình | 66 chỗ | 0, tất cả lấy từ `Colors.xaml` |
| Cỡ chữ đặt tay trong các màn hình | 90 chỗ, 17 cỡ khác nhau | 11 chỗ, chỉ còn cỡ chữ nền của cửa sổ và cỡ biểu tượng |
| Hộp thông báo lỗi / thành công / cảnh báo | 20 khối chép lại | Một control `HopThongBao` |
| Nút có biểu tượng | 22 khối chép lại | Một thuộc tính `Nut.BieuTuong` |
| Ghi chú vai trò, giai đoạn trong code | 17 chỗ | 0 |
| Test tự động | 184 | 231 |

### Lỗi của V1 đã sửa

- Nhập dữ liệu, bước Xác nhận: tên file luôn để trống.
- Cửa sổ nhỏ: mất nút Đề xuất 2 phương án.
- Ô ngày hiện "Select a date" dù đã cài chữ tiếng Việt.

## Dùng V2.1 hay V2.2

Hai bản dùng chung cấu trúc cơ sở dữ liệu nên đổi qua đổi lại được, dữ liệu không ảnh hưởng. V2.1 dành cho ai muốn giữ giao diện quen của V1.

Đang dùng V1 thì sao lưu trong V1 trước (**Cài đặt → Sao lưu ngay…**), rồi mở V2.2. Cơ sở dữ liệu cũ được nâng cấp tại chỗ, dữ liệu giữ nguyên. Nếu V1 có file `appsettings.Local.json` thì chép file đó vào cạnh `PCManagement.exe` trước khi mở.

## Giới hạn đã biết

- Máy chưa có SQL Server nào thì phải cài SQL Server Express hoặc LocalDB trước. Phần mềm báo rõ chứ không tự cài.
- Việc tự bật SQL Server đang tắt hẳn mới kiểm tra bằng test tự động, chưa thử trên máy thật.
- Nối hai máy thật qua Wi-Fi chưa được thử.
- File exe chưa ký số nên Windows hoặc phần mềm diệt virus có thể giữ lại để kiểm tra ở lần mở đầu. Windows báo "Windows protected your PC" thì bấm *More info → Run anyway*.

Cách cài đặt chi tiết nằm ở `HuongDanCaiDat.md`, cách nối nhiều máy ở `HuongDanKetNoiWifi.md`.
