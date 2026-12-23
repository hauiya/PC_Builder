# Kiểm thử – PC Advisor

## 1. Unit test (xUnit) – 210 test, chạy bằng `dotnet test`

Test chạy trên EF Core InMemory (`TestData/InMemoryDb.cs`), **không cần SQL Server**. Mọi file và thư mục tạm đều nằm trong `%TEMP%`, không ghi vào `%AppData%` thật.

| Module | File test | Số test | Nội dung chính |
|---|---|---:|---|
| Catalog | `LinhKienServiceTests` | 13 | Thêm, sửa, ẩn, nhân bản; mã tự sinh; giá âm hoặc trùng mã → lỗi; lưu lịch sử giá khi đổi giá |
| Catalog | `ThongSoMapperTests` | 9 | Ánh xạ thông số của 8 nhóm linh kiện |
| Compatibility | `QuyTacTests` | 37 | R1–R9: socket, chipset↔CPU, RAM DDR, khe RAM, công suất PSU, chiều dài VGA, form factor, tản nhiệt, M.2 |
| Compatibility | `CompatibilityEngineTests`, `CauHinhThatTests` | 6 | Gộp kết quả, mức độ; cấu hình thật trong dữ liệu mẫu |
| Import | `ChuanHoaTests`, `FileReaderTests`, `ImportServiceTests` | 38 | xlsx, xls, CSV UTF-8 và Windows-1258; chuẩn hóa NFC; ghép trùng; xem trước; lịch sử giá theo lần nhập |
| Recommendation | `RecommendationServiceTests`, `HoSoNhuCauTests` | 23 | Khuyến nghị tương thích, ≤ và sát ngân sách; Nâng cấp khác rõ, +20–30%; ngân sách thấp → báo số tiền thiếu; đổi linh kiện |
| Quotation | `BaoGiaServiceTests`, `BaoGiaTinhTienTests` | 27 | Chụp lại giá lúc lập; VAT, giảm giá; vòng đời trạng thái; nhân bản; xuất PDF và Excel |
| Settings | `AuthServiceTests` | 11 | Đăng nhập đúng/sai; hash cũ (SHA256) tự nâng lên PBKDF2; đổi mật khẩu; quyền chủ / nhân viên; không khóa chủ cuối cùng |
| Settings | `SaoLuuServiceTests` | 9 | Sao lưu → xóa dữ liệu → khôi phục ra đúng như cũ (kể cả TPT và ảnh); file sai định dạng, không có tài khoản hoặc đường dẫn ảnh lạ → lỗi, dữ liệu giữ nguyên; đọc được file sao lưu của bản 1.0 |
| Infrastructure | `KetNoiTests`, `DungChungNhieuMayTests` | 18 | Chuỗi kết nối máy quản lý / nhân viên, mật khẩu được mã hóa; hai máy cùng sửa → báo xung đột; ảnh dùng chung |
| Infrastructure | `AnhMauSeederTests` | 2 | 95 linh kiện mẫu đều có ảnh; không gắn lại ảnh đã xóa |
| Infrastructure | `DataSeederTests`, `DuLieuMauTests` | 17 | Seed chạy lại nhiều lần không nhân đôi dữ liệu; 95 linh kiện mẫu hợp lệ; Dashboard đếm đúng |

## 2. Kiểm thử giao diện (thủ công, có hỗ trợ UI Automation)

Thực hiện trên SQL Server thật (database `PCComponentDB`), với cả bản Debug và bản publish `PCAdvisor_1.0.0_win-x64`.

| # | Kịch bản | Kết quả mong đợi | Kết quả |
|---|---|---|---|
| UI-01 | Đăng nhập sai mật khẩu | Báo "Sai tên đăng nhập hoặc mật khẩu…", ô mật khẩu được xóa | ✅ |
| UI-02 | Đăng nhập `admin` / `admin123` | Vào Tổng quan; mục "Cần chú ý" nhắc đổi mật khẩu mặc định và nhắc chưa sao lưu | ✅ |
| UI-03 | Dashboard | 95 linh kiện, 2 hết hàng (kèm tên), lượt đổi giá trong 7 ngày, báo giá gần đây, lối tắt | ✅ |
| UI-04 | Tài khoản → thêm nhân viên `nvthu` | Báo "Đã thêm tài khoản nvthu (ND002)", bảng hiện thêm một dòng; sidebar không sáng mục nào | ✅ |
| UI-05 | Đăng xuất → đăng nhập `nvthu` | Sidebar không có "Cài đặt"; lời chào hiện tên nhân viên | ✅ |
| UI-06 | Danh mục: thêm, sửa, ẩn, lọc linh kiện (GĐ2) | Lưu được; giá đổi thì lịch sử giá thêm một dòng | ✅ |
| UI-07 | Nhập dữ liệu: `docs/kiem-thu/du-lieu-mau/BaoGia_NPP_A_12-2026.xlsx` (GĐ3) | Wizard 5 bước; dòng trùng được ghép; xem trước trước khi lưu | ✅ |
| UI-08 | Ghép thủ công: CPU AM5 + Mainboard LGA1700 (GĐ4) | Đỏ R1, tô đúng các dòng liên quan | ✅ |
| UI-09 | Tư vấn: Gaming 25 triệu / 8 triệu (GĐ5) | 3 cấu hình hợp lệ / cảnh báo thiếu tiền | ✅ |
| UI-10 | Báo giá: tạo từ cấu hình → xuất PDF và Excel (GĐ6) | File mở được; tổng tiền khớp; Excel dùng công thức | ✅ |
| UI-11 | Cài đặt → Sao lưu ngay → Khôi phục | Có file zip; khôi phục xong app tự khởi động lại, dữ liệu như lúc sao lưu | ✅ (đã kiểm bằng `SaoLuuServiceTests` và thử tay) |
| UI-12 | Mất kết nối SQL Server khi mở app | Báo lỗi rõ ràng, ghi log vào `%AppData%\PCManagement\logs` | ✅ |
| UI-13 | Hai máy cùng một CSDL: Chủ cửa hàng khóa tài khoản đang dùng ở máy kia, lúc máy kia đang mở hộp thoại | Máy kia tự đóng hộp thoại, về màn Đăng nhập trong khoảng 2 giây kèm lý do; không đăng nhập lại được | ✅ |
| UI-14 | Đăng nhập → gõ tên → Quên mật khẩu? → Quản lý cấp mật khẩu mới → sao chép | Biểu tượng Tài khoản hiện số người chờ; đăng nhập được bằng mật khẩu mới | ✅ |
| UI-15 | Cửa hàng chưa có Chủ cửa hàng: đăng nhập `admin`, tạo Chủ cửa hàng, thử tạo người thứ hai | Chỉ tạo được một; Quản lý không thấy nút thêm, sửa, khóa | ✅ |

## 3. Kiểm tra trước khi phát hành
- [x] `dotnet build`: 0 lỗi, 0 cảnh báo
- [x] `dotnet test`: 210/210 pass (chạy lại 23/12/2026)
- [x] `scripts\DongGoi.ps1` tạo `publish\PCAdvisor_1.0.0_win-x64.zip`, bản self-contained khoảng 90 MB
- [x] Chạy được `PCManagement.exe` đã publish, giao diện tiếng Việt, xuất được PDF
