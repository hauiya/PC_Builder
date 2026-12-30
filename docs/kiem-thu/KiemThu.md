# Kiểm thử – PC Advisor

Phiên bản: **3.0.0** (30/12/2026).

| Loại | Kết quả |
|---|---|
| Test tự động | 357/357 đạt |
| Kịch bản giao diện của các bản trước (UI-01 – UI-15) | Đã chạy trên SQL Server thật ở các bản tới 2.7, chưa chạy lại với V3 |
| Kịch bản mới của V3 (V3-01 – V3-12) | **Chưa chạy trên máy thật**, mới có test tự động cho từng phần |

## 1. Test tự động (xUnit) – 357 test, chạy bằng `dotnet test`

Test chạy trên EF Core InMemory (`TestData/InMemoryDb.cs`), **không cần SQL Server**. Mọi file và thư mục tạm đều nằm trong `%TEMP%`, không ghi vào `%AppData%` thật.

| Module | File test | Số test | Nội dung chính |
|---|---|---:|---|
| Catalog | `LinhKienServiceTests` | 13 | Thêm, sửa, ẩn, nhân bản; mã tự sinh; giá âm hoặc trùng mã → lỗi; lưu lịch sử giá khi đổi giá |
| Catalog | `NhapTuCSDLTrongTests` | 11 | Nhập từ cơ sở dữ liệu trống: gõ tên hãng mới, khác hoa thường hay dấu cách thì không tạo trùng; gợi ý Đời CPU và Chipset |
| Catalog | `ThongSoMapperTests` | 9 | Ánh xạ thông số của 8 nhóm linh kiện |
| Catalog | `BaoCaoTonKhoTests` | 4 | Tổng hợp tồn kho theo nhóm, mốc sắp hết và đã hết |
| Compatibility | `QuyTacTests` | 37 | R1–R9: socket, chipset ↔ CPU, RAM DDR, khe RAM, công suất nguồn, chiều dài VGA, kích thước mainboard, tản nhiệt, M.2 |
| Compatibility | `CompatibilityEngineTests`, `CauHinhThatTests` | 6 | Gộp kết quả, mức độ; cấu hình thật từ 95 linh kiện có sẵn |
| Import | `ChuanHoaTests`, `FileReaderTests`, `ImportServiceTests` | 39 | xlsx, xls, CSV UTF-8 và Windows-1258; chuẩn hóa NFC, đối chiếu với cách cũ trên 3.000 chuỗi; ghép trùng; xem trước; lịch sử giá theo lần nhập |
| Recommendation | `BoChonLinhKienTests` | 15 | Giá rẻ nhất và điểm cao nhất **khớp vét cạn** trên 120 kho ngẫu nhiên; CPU không iGPU, VRAM tối thiểu, dùng hết ngân sách, kho thiếu gì |
| Recommendation | `RecommendationServiceTests`, `HoSoNhuCauTests`, `SoSanhCauHinhTests` | 30 | Khuyến nghị tương thích, ≤ và sát ngân sách; Nâng cấp +20–30%; ngân sách thấp → báo số tiền thiếu; đổi linh kiện; bảng so sánh |
| Quotation | `BaoGiaServiceTests`, `BaoGiaTinhTienTests` | 27 | Chụp lại giá lúc lập; VAT, giảm giá; vòng đời trạng thái; nhân bản; xuất PDF và Excel |
| Settings | `AuthServiceTests` | 24 | Đăng nhập đúng / sai; hash cũ tự nâng lên PBKDF2; đổi mật khẩu; quyền của ba vai trò; Quản lý chỉ thêm được Nhân viên; một Chủ cửa hàng |
| Settings | `DuLieuCoSanTests` | 13 | Nạp nhanh vào danh mục trống (đủ ảnh và lịch sử giá), không nạp khi đã có linh kiện; xóa đi, giữ lại món đã sửa hoặc đã báo giá; tự sao lưu trước; file `.dll` hỏng hoặc thiếu |
| Settings | `SaoLuuServiceTests` | 9 | Sao lưu → xóa dữ liệu → khôi phục ra đúng như cũ; file sai định dạng → lỗi, dữ liệu giữ nguyên; đọc được file sao lưu của bản 1.0 |
| Settings | `BaoCaoDoanhSoTests` | 5 | Đơn đã chốt trong tháng, gộp theo ngày và nhân viên |
| Infrastructure | `MoDuLieuTests` | 10 | Chưa chọn vai trò thì chưa bật, chưa cài, chưa tạo gì; chỉ máy chủ tạo cơ sở dữ liệu; máy nhân viên không tạo |
| Infrastructure | `TuDongKetNoiTests`, `KetNoiTests` | 53 | Tìm, bật và chờ SQL Server; chuỗi kết nối; mật khẩu được mã hóa; tài khoản `nhanvien_app` trong phần mềm khớp với script SQL |
| Infrastructure | `GoCaiDatTests` | 22 | Chỉ xóa file trong danh sách; giữ file lạ; kể tên file bị chặn không xóa được; không xóa cơ sở dữ liệu của máy khác; không cho sao lưu vào thư mục sắp xóa |
| Infrastructure | `DataSeederTests`, `DuLieuMauTests`, `MoHinhCSDLTests` | 21 | Cơ sở dữ liệu mới chỉ có danh mục nền; chạy lại không nhân đôi; thông số của 95 linh kiện có sẵn hợp lệ; bảo hành 0 tháng lưu đúng là 0 |
| Infrastructure | `DungChungNhieuMayTests` | 9 | Hai máy cùng sửa → báo xung đột; ảnh dùng chung |

Test chạy trong bộ nhớ nên **không kiểm được** phần chỉ SQL Server thật mới có: tạo và xóa cơ sở dữ liệu, quyền của tài khoản SQL, khóa và chỉ mục duy nhất.

## 2. Kịch bản mới của V3 – chưa chạy trên máy thật

Nên thử trên máy không có dữ liệu quan trọng, hoặc sao lưu trước. Thử xong thì đổi cột cuối thành ✅ kèm ngày.

| # | Kịch bản | Kết quả mong đợi | Phần đã có test tự động | Máy thật |
|---|---|---|---|---|
| V3-01 | Máy chưa từng dùng phần mềm: mở exe rồi bấm **Thoát** ở câu hỏi vai trò | Không có database mới, SQL Server đang tắt vẫn tắt, không có `ketnoi.json` | `MoDuLieuTests` | ⬜ |
| V3-02 | Mở lại, chọn **Máy chủ**, đăng nhập `admin` / `admin123` | Có `PCComponentDB`; Danh mục trống; Tổng quan nhắc đổi mật khẩu, tạo Chủ cửa hàng, nhập tên cửa hàng, thêm linh kiện | `MoDuLieuTests`, `DataSeederTests` | ⬜ |
| V3-03 | Máy khác: chọn **Máy nhân viên**, gõ địa chỉ máy chủ, **Lưu và mở lại** | Vào được màn Đăng nhập; máy đó không có `PCComponentDB`, không bị cài gì | `MoDuLieuTests`, `KetNoiTests` | ⬜ |
| V3-04 | Danh mục trống → **Nạp nhanh 95 linh kiện có sẵn** → Tư vấn Gaming 25 triệu | 95 linh kiện có ảnh, nút Nạp nhanh biến mất, ra 2 phương án | `DuLieuCoSanTests` | ⬜ |
| V3-05 | Sửa giá một món, lập báo giá cho một món khác → **Cài đặt → Xóa linh kiện có sẵn…** | Còn lại đúng các món đã sửa hoặc đã báo giá; có file tự sao lưu | `DuLieuCoSanTests` | ⬜ |
| V3-06 | Từ danh mục trống, nhập tay mỗi nhóm một món, có hãng gõ mới → Tư vấn | Thiếu nhóm nào thì phần mềm nêu tên nhóm đó; đủ thì ra cấu hình | `NhapTuCSDLTrongTests`, `BoChonLinhKienTests` | ⬜ |
| V3-07 | Đăng nhập `admin` → thêm nhân viên → đăng nhập bằng tài khoản đó | Thêm được; `admin` không có lựa chọn vai trò Quản lý; nhân viên không thấy Cài đặt | `AuthServiceTests` | ⬜ |
| V3-08 | Execute `02_TaoTaiKhoanNhanVien.sql` không sửa gì → **Thử kết nối** ở máy nhân viên | Báo thành công với mật khẩu điền sẵn; tài khoản này không tạo hay xóa được bảng | `KetNoiTests` (đọc nội dung script) | ⬜ |
| V3-09 | Máy nhân viên: **Kết nối… → Gỡ cài đặt…** | Mất thư mục phần mềm và `%AppData%\PCManagement`; máy chủ vẫn dùng bình thường | `GoCaiDatTests` | ⬜ |
| V3-10 | Máy chủ: **Cài đặt → Gỡ cài đặt…**, có sao lưu → cài lại → **Khôi phục…** | Mất `PCComponentDB` và tài khoản `nhanvien_app`; khôi phục ra đúng dữ liệu cũ | `GoCaiDatTests`, `SaoLuuServiceTests` | ⬜ |
| V3-11 | Giải nén gói chung thư mục với vài file khác rồi gỡ | File khác còn nguyên, chỉ file của phần mềm bị xóa | `GoCaiDatTests`, và đã chạy phần xóa file trên thư mục tạm | ⬜ |
| V3-12 | Máy đang dùng V2.7 (*Chỉ dùng trên máy này*) mở V3, chọn **Máy chủ** | Chỉ hỏi một lần; linh kiện, báo giá, tài khoản cũ còn đủ | `MoDuLieuTests` | ⬜ |

## 3. Kịch bản giao diện của các bản trước

Chạy tay trên SQL Server thật (database `PCComponentDB`, có 95 linh kiện mẫu) ở các bản tới 2.7. Với V3, muốn có dữ liệu như vậy thì bấm **Nạp nhanh** trước.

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
| UI-09 | Tư vấn: Gaming 25 triệu / 8 triệu (GĐ5) | Các phương án hợp lệ / cảnh báo thiếu tiền | ✅ |
| UI-10 | Báo giá: tạo từ cấu hình → xuất PDF và Excel (GĐ6) | File mở được; tổng tiền khớp; Excel dùng công thức | ✅ |
| UI-11 | Cài đặt → Sao lưu ngay → Khôi phục | Có file zip; khôi phục xong app tự khởi động lại, dữ liệu như lúc sao lưu | ✅ (đã kiểm bằng `SaoLuuServiceTests` và thử tay) |
| UI-12 | Mất kết nối SQL Server khi mở app | Báo lỗi rõ ràng, ghi log vào `%AppData%\PCManagement\logs` | ✅ |
| UI-13 | Hai máy cùng một CSDL: Chủ cửa hàng khóa tài khoản đang dùng ở máy kia, lúc máy kia đang mở hộp thoại | Máy kia tự đóng hộp thoại, về màn Đăng nhập trong khoảng 2 giây kèm lý do; không đăng nhập lại được | ✅ |
| UI-14 | Đăng nhập → gõ tên → Quên mật khẩu? → Quản lý cấp mật khẩu mới → sao chép | Biểu tượng Tài khoản hiện số người chờ; đăng nhập được bằng mật khẩu mới | ✅ |
| UI-15 | Cửa hàng chưa có Chủ cửa hàng: đăng nhập `admin`, tạo Chủ cửa hàng, thử tạo người thứ hai | Chỉ tạo được một. Từ V3, Quản lý thấy phần thêm Nhân viên nhưng không thấy nút sửa, khóa | ✅ (tới 2.7) |

## 4. Đo thuật toán

Cách đo và số liệu đầy đủ: [ThuatToanDeXuat.md](../thiet-ke/ThuatToanDeXuat.md), mục 4.

## 5. Kiểm tra trước khi phát hành 3.0.0
- [x] `dotnet build`: 0 lỗi, 0 cảnh báo
- [x] `dotnet test`: 357/357 đạt (30/12/2026)
- [x] Bản chạy thử `demo/PCAdvisor.Demo` build được
- [x] `scripts\DongGoi.ps1` tạo `publish\PCAdvisor_3.0.0_win-x64.zip`; trong gói có `PCManagement.DuLieu.dll`, `go-cai-dat.txt` và bộ cài LocalDB
- [ ] Chạy `PCManagement.exe` trong gói và làm các kịch bản ở mục 2 trên máy thật
