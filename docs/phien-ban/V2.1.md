# PC Advisor V2.1

Phần mềm quản lý linh kiện, tư vấn cấu hình và lập báo giá PC. Đồ án nhóm 3 – Lập trình Windows.

V2.1 giữ nguyên giao diện của V1 và thêm hai việc lớn: **mở là chạy**, vì phần mềm tự lo cơ sở dữ liệu, và **nhiều máy dùng chung một dữ liệu**.

## Chạy phần mềm

1. Giải nén cả thư mục ra một chỗ cố định, ví dụ `C:\PCAdvisor`. Không chạy thẳng trong file zip.
2. Mở `PCManagement.exe`. Phần mềm tự tìm SQL Server trên máy, tạo cơ sở dữ liệu rồi kết nối. Lần đầu có thể mất khoảng một phút.
3. Đăng nhập `admin` / `admin123`, rồi đổi mật khẩu.

Máy cần Windows 10/11 64-bit và SQL Server từ bản 2016 trở lên (LocalDB, Express hay Developer đều được). Không cần cài .NET.

## So với V1

V1 là bản `v1.1`.

| | V1 | V2.1 |
|---|---|---|
| Mở phần mềm | Máy phải có LocalDB. Dùng SQL Server khác thì tự sửa `appsettings.Local.json` | Tự tìm SQL Server có trên máy, không phải sửa file nào |
| SQL Server đang tắt hoặc chưa khởi động xong | Báo lỗi, sau đó vẫn hiện màn đăng nhập nhưng không vào được | Bật lên (Windows hỏi quyền) hoặc chờ tới khi sẵn sàng, có cửa sổ cho biết đang làm gì |
| Không nối được | Hộp báo lỗi kèm thông báo tiếng Anh của SQL Server | Nói lý do bằng tiếng Việt và mở màn **Kết nối dữ liệu** để chọn lại |
| File chạy | Chỉ phát hành mã nguồn; tự đóng gói thì ra một thư mục nhiều file | Một file `PCManagement.exe` |
| Số máy dùng chung | Một máy | Nhiều máy cùng Wi-Fi: máy quản lý giữ dữ liệu, máy nhân viên nối vào |
| Hai người cùng sửa một báo giá | Người lưu sau ghi đè người lưu trước | Người lưu sau được báo, bản đã lưu trước không mất |
| Danh sách báo giá | Chỉ tải khi mở màn hoặc đổi bộ lọc | Tự cập nhật mỗi 10 giây, có thêm cột **Người lập** |
| Ảnh linh kiện | Nằm trên máy đã thêm ảnh; 95 linh kiện mẫu chưa có ảnh | Nằm trong cơ sở dữ liệu nên máy nào cũng thấy; linh kiện mẫu có sẵn ảnh |
| Cơ sở dữ liệu | 3 migration | 4 migration: thêm bảng `AnhLuuTru` và cột `PhienBan` |
| Test tự động | 184 | 231 |

Những phần giống V1: 9 quy tắc tương thích, đề xuất 2 phương án, nhập bảng giá Excel/CSV qua 5 bước, xuất báo giá PDF/Excel, sao lưu và khôi phục, phân quyền chủ cửa hàng / nhân viên.

## Đang dùng V1 thì chuyển sang thế nào

1. Trong V1, vào **Cài đặt → Sao lưu ngay…** để có một bản dự phòng.
2. Nếu V1 của bạn có file `appsettings.Local.json` thì chép file đó vào cạnh `PCManagement.exe`.
3. Mở V2.1. Cơ sở dữ liệu cũ được nâng cấp tại chỗ, dữ liệu giữ nguyên.

## Giới hạn đã biết

- Máy chưa có SQL Server nào thì phải cài SQL Server Express hoặc LocalDB trước. Phần mềm báo rõ chứ không tự cài.
- Việc tự bật SQL Server đang tắt hẳn mới kiểm tra bằng test tự động, chưa thử trên máy thật.
- Nối hai máy thật qua Wi-Fi chưa được thử.
- File exe chưa ký số nên Windows hoặc phần mềm diệt virus có thể giữ lại để kiểm tra ở lần mở đầu. Windows báo "Windows protected your PC" thì bấm *More info → Run anyway*.
- Mục Properties của file exe ghi phiên bản 2.0.0; đây vẫn là V2.1.

## Trong gói có gì

| File | Dùng để |
|---|---|
| `PCManagement.exe` | Chạy phần mềm |
| `HuongDanCaiDat.md` | Hướng dẫn cài đặt, sao lưu, xử lý lỗi |
| `HuongDanKetNoiWifi.md`, `02_TaoTaiKhoanNhanVien.sql` | Cho nhiều máy dùng chung dữ liệu |
| `appsettings.Local.example.json` | Mẫu để chỉ định một SQL Server cụ thể |
| `LatoFont` | Font chữ của báo giá PDF, đừng xóa |
