# Lịch sử thay đổi

Theo cách trình bày của [Keep a Changelog](https://keepachangelog.com/vi/1.1.0/). Số phiên bản: chính.phụ.sửa-lỗi.

## [3.0.0] – 2026-12-30

### Thêm
- Lần đầu mở phần mềm **hỏi máy này là máy chủ hay máy nhân viên**. Trước khi chọn, phần mềm không bật SQL Server, không cài LocalDB, không tạo cơ sở dữ liệu.
- **Nạp nhanh** 95 linh kiện kèm ảnh, giá và lịch sử giá từ file `PCManagement.DuLieu.dll` khi danh mục còn trống. Xóa đi được ở Cài đặt.
- **Gỡ cài đặt**: xóa phần mềm, dữ liệu riêng trên máy và (trên máy chủ) cơ sở dữ liệu; mời sao lưu trước, chỉ xóa đúng file của phần mềm.
- Quản lý (`admin`) thêm được tài khoản **Nhân viên**.
- Ô Hãng gõ được tên mới; ô Đời CPU và Chipset có danh sách gợi ý.
- Màn Tư vấn nói rõ kho còn thiếu nhóm nào và cần đạt mức nào. Tổng quan nhắc nhập thông tin cửa hàng và linh kiện đầu tiên.

### Thay đổi
- **Cơ sở dữ liệu mới trống**, chỉ còn danh mục nền. Cơ sở dữ liệu đang dùng không bị đổi gì.
- **Thuật toán đề xuất** tìm đúng bộ rẻ nhất và mạnh nhất, nhanh hơn 5–11 lần, không bỏ bớt ứng viên khi kho lớn.
- Xem trước bảng giá nhanh hơn 4–10 lần. Danh mục và Tư vấn đọc ít bảng hơn.
- Tài khoản SQL cho máy nhân viên có sẵn mật khẩu `123456`, phần mềm điền giúp.
- Gọi thống nhất là "máy chủ" và "máy nhân viên" thay cho "máy quản lý".
- Mã nguồn khóa ở C# 12, để build bằng .NET SDK 8 hay bản mới hơn đều ra kết quả như nhau.

### Sửa lỗi
- Tư vấn báo kho không đủ linh kiện dù vẫn ghép được, khi mainboard rẻ nhất không hợp với RAM đang có.
- Tư vấn có thể chọn CPU không có iGPU cho máy không có VGA, hoặc VGA thiếu VRAM so với phần mềm khách dùng.
- Linh kiện nhập bảo hành 0 tháng bị lưu thành 36 tháng.
- Màn Ghép thủ công không thấy linh kiện vừa thêm hoặc vừa sửa giá cho tới khi mở lại phần mềm.
- Bộ lọc Hãng ở màn Danh mục không có hãng vừa thêm.

## [2.7.0] – 2026-12-23

### Thêm
- **Bảng so sánh hai phương án** ở màn Tư vấn cấu hình: xuất PDF gồm linh kiện, giá, chênh lệch, thông số chính và kết quả kiểm tra tương thích.

## [2.6.0] – 2026-12-23

### Thêm
- **Báo cáo tồn kho** ở màn Danh mục: xuất PDF hoặc Excel đúng các linh kiện đang lọc, tô màu hàng sắp hết và đã hết.

### Thay đổi
- Khung Bộ lọc của màn Danh mục cuộn được khi cửa sổ thấp.

## [2.5.0] – 2026-12-23

### Thêm
- **Báo cáo doanh số theo tháng** ở màn Tổng quan: chọn một trong 12 tháng gần nhất, xuất PDF hoặc Excel.
- Khung dùng chung cho báo cáo PDF và Excel (`MauBaoCaoPdf`, `MauBaoCaoExcel`).

## [2.4.0] – 2026-12-23

### Thêm
- Vai trò **Chủ cửa hàng** là quyền cao nhất và chỉ có một người; cơ sở dữ liệu tự chặn người thứ hai. Tài khoản `admin` và các chủ cửa hàng cũ trở thành **Quản lý**.
- Nút **Quên mật khẩu** ở màn đăng nhập: báo cho Quản lý, nút Tài khoản hiện số người đang chờ.
- Sửa họ tên và vai trò của tài khoản.
- Ô mật khẩu có nút hiện / ẩn và sao chép; dùng được Ctrl+C, Ctrl+X, Ctrl+V.
- Script `03_ChuCuaHangQuenMatKhau.sql`.

### Thay đổi
- Chỉ Chủ cửa hàng được thêm, sửa, khóa tài khoản. Quản lý chỉ cấp lại mật khẩu cho Nhân viên.
- Khi đã có Chủ cửa hàng, chỉ người này được khôi phục dữ liệu, vì khôi phục thay cả danh sách tài khoản.
- Cơ sở dữ liệu được nâng cấp; các bản trước 2.4 không dùng được với cơ sở dữ liệu đã nâng cấp.

### Sửa lỗi
- Tài khoản bị khóa hoặc bị đổi quyền được đăng xuất ngay, kể cả khi đang mở hộp thoại ở máy khác. Trước đây người đó vẫn dùng tiếp tới khi tự đăng xuất.

## [2.3.1] – 2026-12-23

### Sửa lỗi
- Màn Kết nối dữ liệu tự điền tên SQL Server có trên máy thay vì luôn ghi `.\SQLEXPRESS`.
- Mở phần mềm đúng lúc SQL Server vừa khởi động xong không còn bị báo nhầm là thiếu quyền.

## [2.3.0] – 2026-12-23

### Thêm
- Gói phát hành kèm SQL Server LocalDB; máy chưa có SQL Server thì phần mềm hỏi rồi tự cài.

## [2.2.0] – 2026-12-23

### Thay đổi
- Chỉnh lại giao diện toàn bộ màn hình; gom màu, cỡ chữ và control dùng chung về một chỗ.
- Biểu tượng phần mềm riêng.

### Sửa lỗi
- Tên file bị trống ở bước Xác nhận khi nhập dữ liệu.

## [2.1.0] – 2026-12-23

### Thêm
- Tự tìm và bật SQL Server trên máy, chờ sẵn sàng, tạo cơ sở dữ liệu rồi kết nối.
- Đóng gói thành một file `PCManagement.exe`.

## [2.0.0] – 2026-12-23

### Thêm
- Nhiều máy cùng Wi-Fi dùng chung một cơ sở dữ liệu; ảnh linh kiện lưu trong cơ sở dữ liệu.
- Báo khi hai người cùng sửa một báo giá.

## [1.1.0] – 2026-12-09

### Sửa lỗi
- Bổ sung file sao lưu bị `.gitignore` chặn khiến repo tải về không build được.

## [1.0.0] – 2026-12-09

### Thêm
- Bản đầu tiên: danh mục linh kiện, nhập báo giá nhà phân phối, 9 quy tắc tương thích, tư vấn 2 phương án, báo giá PDF / Excel, tài khoản, sao lưu.

[3.0.0]: https://github.com/hauiya/PC_Builder/releases/tag/v3.0.0
[2.0.0]: https://github.com/hauiya/PC_Builder/releases/tag/V2
[1.1.0]: https://github.com/hauiya/PC_Builder/releases/tag/v1.1
[1.0.0]: https://github.com/hauiya/PC_Builder/releases/tag/v1.0.0
