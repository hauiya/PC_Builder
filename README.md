<div align="center">

# PC Advisor

**Phần mềm quản lý linh kiện, tư vấn cấu hình và lập báo giá PC cho cửa hàng**

[![build-and-test](https://github.com/hauiya/PC_Builder/actions/workflows/build.yml/badge.svg)](https://github.com/hauiya/PC_Builder/actions/workflows/build.yml)
![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4)
![WPF](https://img.shields.io/badge/WPF-MVVM-0C54C2)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2016%2B-CC2927)
![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4)

[Có gì mới](#có-gì-mới-ở-v3) · [Cài đặt](#cài-đặt) · [Nhập dữ liệu](#nhập-dữ-liệu-từ-csdl-trống) · [Nhiều máy](#dùng-nhiều-máy) · [Thuật toán](#thuật-toán-đề-xuất-cấu-hình) · [Gỡ cài đặt](#gỡ-cài-đặt) · [Mã nguồn](#dành-cho-người-phát-triển)

</div>

![Tư vấn cấu hình](docs/hinh-anh/tu-van.png)

Đồ án môn Lập trình Windows – Nhóm 3. Phiên bản hiện tại: **3.0.0**.

## Có gì mới ở V3

| | Trước V3 | V3 |
|---|---|---|
| Cơ sở dữ liệu mới | Có sẵn 95 linh kiện mẫu | **Trống**, cửa hàng tự nhập |
| Lần đầu mở | Tự bật SQL Server và tạo cơ sở dữ liệu ngay, kể cả trên máy nhân viên | **Hỏi trước**: máy chủ mới tạo, máy nhân viên không cài và không tạo gì |
| Muốn có dữ liệu ngay | Không tắt được dữ liệu mẫu | Bấm một nút để nạp 95 linh kiện từ file `PCManagement.DuLieu.dll` |
| Tài khoản `admin` | Không thêm được tài khoản nào | Thêm được **Nhân viên** |
| Tài khoản SQL cho máy nhân viên | Tự đặt mật khẩu trong script | Có sẵn `nhanvien_app` / `123456`, phần mềm điền giúp |
| Đề xuất cấu hình | Kho ít hàng thì có lúc báo thiếu dù vẫn ghép được | Luôn tìm đúng bộ rẻ nhất và mạnh nhất, nhanh hơn 5–11 lần |
| Gỡ phần mềm | Tự xóa tay từng chỗ | Nút **Gỡ cài đặt**, có mời sao lưu trước |

Danh sách đầy đủ: [CHANGELOG.md](CHANGELOG.md). So sánh với V1: [docs/phien-ban/V3.0.md](docs/phien-ban/V3.0.md).

## Tính năng

| | |
|---|---|
| **Tư vấn cấu hình** | Nhập ngân sách và nhu cầu, phần mềm đề xuất 2 phương án và kiểm tra 9 quy tắc tương thích (socket, RAM, nguồn, kích thước…). Xuất bảng so sánh PDF |
| **Danh mục linh kiện** | 8 nhóm linh kiện có thông số riêng, thêm màn hình và phụ kiện; ảnh, tồn kho, lịch sử giá |
| **Nhập bảng giá** | Đọc Excel / CSV của nhà phân phối, ghép trùng, xem trước rồi mới ghi |
| **Báo giá** | Chiết khấu, VAT, trạng thái đơn, xuất PDF và Excel |
| **Báo cáo** | Doanh số theo tháng, tồn kho theo bộ lọc; xuất PDF và Excel |
| **Nhiều máy cùng lúc** | Các máy cùng Wi-Fi dùng chung dữ liệu; báo khi hai người sửa cùng một đơn |
| **Sao lưu, khôi phục** | Toàn bộ dữ liệu và ảnh trong một file `.zip` |

<details>
<summary><b>Xem thêm hình ảnh</b></summary>

| Danh mục linh kiện | Báo giá |
|---|---|
| ![Danh mục](docs/hinh-anh/danh-muc.png) | ![Báo giá](docs/hinh-anh/bao-gia.png) |
| **Tổng quan** | **Quản lý tài khoản** |
| ![Tổng quan](docs/hinh-anh/tong-quan.png) | ![Tài khoản](docs/hinh-anh/tai-khoan.png) |

</details>

## Cài đặt

Cần Windows 10/11 64-bit. Không cần cài .NET.

1. Tải `PCAdvisor_3.0.0_win-x64.zip` ở trang [Releases](https://github.com/hauiya/PC_Builder/releases), giải nén vào một thư mục riêng, ví dụ `C:\PCAdvisor`. Không chạy thẳng trong file zip.
2. Mở `PCManagement.exe`. Windows báo *"Windows protected your PC"* thì bấm **More info → Run anyway** (file chưa ký số).
3. Trả lời câu hỏi **Máy này là máy nào?**

<img src="docs/hinh-anh/lan-dau-mo.png" alt="Hỏi máy chủ hay máy nhân viên" width="380" align="right">

**Máy chủ** giữ dữ liệu của cửa hàng. Cửa hàng chỉ có một máy thì cũng chọn mục này. Phần mềm tìm SQL Server trên máy (từ bản 2016), bật lên nếu đang tắt, rồi tạo cơ sở dữ liệu trống `PCComponentDB`. Máy chưa có SQL Server thì phần mềm hỏi rồi cài LocalDB kèm trong gói.

**Máy nhân viên** dùng dữ liệu của máy chủ qua mạng. Phần mềm không bật, không cài, không tạo gì; chỉ hỏi địa chỉ máy chủ.

Trước khi bạn chọn, phần mềm chưa làm gì trên máy. Chọn nhầm thì đổi lại ở nút **Kết nối…** trên màn Đăng nhập.

4. Trên máy chủ, đăng nhập `admin` / `admin123`, rồi làm theo mục **Cần chú ý** ở màn Tổng quan: đổi mật khẩu, tạo Chủ cửa hàng, nhập tên và địa chỉ cửa hàng.

<br clear="right">

Chi tiết và cách xử lý khi gặp lỗi: [HuongDanCaiDat.md](docs/huong-dan/HuongDanCaiDat.md).

## Nhập dữ liệu từ CSDL trống

![Danh mục trống](docs/hinh-anh/danh-muc-trong.png)

| Cách | Khi nào dùng |
|---|---|
| **Thêm linh kiện** ở màn Danh mục | Nhập từng món. Hãng chưa có thì gõ tên mới, phần mềm tự thêm |
| **Nhập dữ liệu** từ Excel / CSV | Có bảng giá của nhà phân phối. Linh kiện mới bị ẩn cho tới khi bổ sung thông số kỹ thuật |
| **Nạp nhanh 95 linh kiện có sẵn** | Muốn xem thử, hoặc có sẵn danh mục rồi sửa giá. Lấy từ `PCManagement.DuLieu.dll` cạnh phần mềm |
| **Cài đặt → Khôi phục…** | Chuyển dữ liệu từ máy cũ sang |

Lưu ý khi nhập tay:

- **Đời CPU** và **Chipset** nên chọn trong danh sách gợi ý (`Core 14th`, `Ryzen 9000`, `B760`…). Phần mềm so đúng chữ này để biết mainboard chạy được CPU nào.
- **Điểm hiệu năng** của CPU và VGA quyết định phần mềm chọn cấu hình nào. Lấy điểm từ cùng một nguồn cho mọi linh kiện thì so sánh mới đúng.
- Màn Tư vấn cần ít nhất một món còn hàng ở mỗi nhóm: CPU, mainboard, RAM, SSD, nguồn, case; thêm VGA hoặc tản nhiệt nếu nhu cầu và CPU cần. Thiếu nhóm nào phần mềm nói rõ nhóm đó và mức cần đạt.

**Về file nạp nhanh:** gói gồm 95 linh kiện kèm thông số, ảnh, giá, lịch sử giá và 2 nhà phân phối. Không có khách hàng, báo giá hay tài khoản. Giá và số lượng tồn là số tham khảo. Chỉ nạp được khi danh mục còn trống; không cần nữa thì xóa ở **Cài đặt → Linh kiện có sẵn**, món nào bạn đã sửa hoặc đã báo giá thì được giữ lại. Xóa file `.dll` này đi thì phần mềm vẫn chạy bình thường.

CSDL mới không trống hoàn toàn: vẫn có sẵn những thứ phần mềm cần để chạy là 10 nhóm linh kiện, 4 socket, 23 tên hãng, bảng chipset ↔ đời CPU, 7 hồ sơ nhu cầu, 4 phần mềm và tài khoản `admin`.

## Dùng nhiều máy

Dữ liệu nằm ở một chỗ là SQL Server trên máy chủ. Trên máy chủ làm một lần:

1. Có một bản SQL Server khác LocalDB (Express miễn phí), bật TCP/IP cổng 1433 và *SQL Server and Windows Authentication mode*, mở tường lửa.
2. Mở `02_TaoTaiKhoanNhanVien.sql` trong SSMS rồi bấm **Execute**. File tạo tài khoản SQL `nhanvien_app`, mật khẩu `123456`.
3. Ở nút **Kết nối…** chọn **Máy chủ, cho máy nhân viên cùng Wi-Fi nối vào**, ghi lại địa chỉ hiện trên màn đó.

Trên máy nhân viên: chọn **Máy nhân viên**, gõ địa chỉ máy chủ, bấm **Lưu và mở lại**. Tài khoản SQL đã điền sẵn.

> [!WARNING]
> Mật khẩu `123456` tiện khi làm đồ án và thuyết trình, nhưng ai vào được Wi-Fi của cửa hàng cũng đọc và sửa được dữ liệu. Dùng thật thì đổi mật khẩu trong script ở cả hai chỗ rồi nhập lại ở từng máy nhân viên.

Từng bước: [HuongDanKetNoiWifi.md](docs/huong-dan/HuongDanKetNoiWifi.md).

## Tài khoản và quyền

| | Chủ cửa hàng | Quản lý (`admin`) | Nhân viên |
|---|:---:|:---:|:---:|
| Số người | Một | Nhiều | Nhiều |
| Danh mục, tư vấn, báo giá, nhập dữ liệu | ✔ | ✔ | ✔ |
| Cài đặt, sao lưu | ✔ | ✔ | |
| Thêm tài khoản Nhân viên, cấp lại mật khẩu cho họ | ✔ | ✔ | |
| Thêm Quản lý; sửa, khóa mọi tài khoản | ✔ | | |
| Khôi phục dữ liệu, gỡ cài đặt trên máy chủ | ✔ | Khi chưa có Chủ cửa hàng | |

Khóa hoặc đổi quyền một tài khoản thì người đang dùng bị đăng xuất ngay, kể cả ở máy khác. Mật khẩu được băm bằng PBKDF2.

## Thuật toán đề xuất cấu hình

Với mỗi cặp CPU + VGA đạt yêu cầu, phần mềm cần biết giá thấp nhất của cả bộ. Bản cũ chọn tham từng món (mainboard rẻ nhất, rồi RAM hợp với nó, rồi SSD…), nên có thể chọn mainboard DDR4 rẻ nhất trong khi kho chỉ còn RAM DDR5, rồi kết luận nhầm là kho thiếu hàng.

V3 tách phần còn lại của cấu hình thành ba mảnh gần như không phụ thuộc nhau:

```text
giá cả bộ = CPU + VGA + min theo kích thước mainboard ( nền + vỏ ) + nguồn

nền   = mainboard + RAM + SSD   phụ thuộc loại CPU
vỏ    = case + tản nhiệt        phụ thuộc CPU, chiều dài VGA; ràng buộc với nền chỉ ở kích thước mainboard
nguồn                           phụ thuộc công suất CPU + VGA
```

Mỗi mảnh tính một lần rồi dùng lại cho mọi cặp, nên vừa đúng tuyệt đối vừa nhanh, và không phải bỏ bớt ứng viên khi kho lớn. Sau đó phần tiền dư được dùng để nâng cấp dần theo mức ưu tiên của nhu cầu.

| Đo trên | V2.7 | V3 |
|---|---:|---:|
| 501 kho nhỏ ngẫu nhiên: tìm đúng cấu hình rẻ nhất (đối chiếu với vét cạn) | 68,1% | **100%** |
| Báo "kho không đủ linh kiện" dù vẫn ghép được | 9,6% | **0%** |
| Thời gian một lần đề xuất, kho 96 linh kiện | 7,9 ms | **0,9 ms** |
| Kho 400 linh kiện | 50,7 ms | **4,6 ms** |
| Kho 1.600 linh kiện | 128 ms | **23,8 ms** |
| Xem trước bảng giá 5.000 dòng | 88–236 ms | **23 ms** |
| Số bảng phải nối khi mở Danh mục / khi nạp một nhóm ứng viên | 11 / 10 | **3 / 2** |

Trên 95 linh kiện có sẵn, thử 7 nhu cầu × 13 mức ngân sách: điểm hiệu năng của phương án Khuyến nghị cao hơn V2.7 ở 5 trường hợp, bằng ở 58, không trường hợp nào thấp hơn. Giải thích đầy đủ, cách đo và các lỗi đã sửa: [ThuatToanDeXuat.md](docs/thiet-ke/ThuatToanDeXuat.md).

## Gỡ cài đặt

<img src="docs/hinh-anh/go-cai-dat.png" alt="Cửa sổ gỡ cài đặt" width="420" align="right">

- **Máy chủ:** đăng nhập Chủ cửa hàng → **Cài đặt → Gỡ cài đặt…**. Phần mềm mời sao lưu ra nơi khác, rồi yêu cầu gõ `XOA`.
- **Máy nhân viên:** màn Đăng nhập → **Kết nối… → Gỡ cài đặt…**. Dữ liệu trên máy chủ không bị ảnh hưởng.

Bị xóa: file của phần mềm, `%AppData%\PCManagement`, lối tắt trỏ tới phần mềm, luật tường lửa `PCManagement SQL 1433`; trên máy chủ thêm cơ sở dữ liệu `PCComponentDB` và tài khoản SQL `nhanvien_app`.

Được giữ: SQL Server hoặc LocalDB (phần mềm khác có thể đang dùng), bản sao lưu bạn tự lưu ở nơi khác, và mọi file khác để chung thư mục với phần mềm.

<br clear="right">

## Nâng cấp từ bản cũ

- **Từ V2.4 – V2.7:** cấu trúc cơ sở dữ liệu không đổi, dữ liệu và tài khoản giữ nguyên. Máy đang để *Chỉ dùng trên máy này* được hỏi vai trò một lần; chọn **Máy chủ** thì dùng tiếp đúng cơ sở dữ liệu cũ.
- 95 linh kiện mẫu do bản cũ tự nạp vẫn còn trong danh mục. Muốn bỏ thì vào **Cài đặt → Xóa linh kiện có sẵn…**
- Nên cập nhật mọi máy cùng lúc. Đừng mở bản 2.x trên máy chủ khi danh mục còn trống, vì bản 2.x sẽ tự nạp lại 95 linh kiện mẫu.
- **Từ V2.3 trở về trước, hoặc V1:** sao lưu ở **Cài đặt → Sao lưu ngay…** trước khi nâng cấp.

## Dành cho người phát triển

Cần [.NET SDK 8](https://dotnet.microsoft.com/download/dotnet/8.0) và SQL Server từ bản 2016 (LocalDB, Express, Developer… đều được).

```powershell
git clone https://github.com/hauiya/PC_Builder.git
cd PC_Builder
dotnet run --project src\PCManagement.WPF
```

| Việc | Lệnh |
|---|---|
| Chạy test (357 test, không cần SQL Server) | `dotnet test PCManagement.sln` |
| Đóng gói `publish\PCAdvisor_<phiên bản>_win-x64.zip` | `.\scripts\DongGoi.ps1` |
| Bản chạy thử lưu XML, không cần SQL Server | `dotnet run --project demo\PCAdvisor.Demo` |

```text
PC_Builder
├── src
│   ├── PCManagement.Domain           Thực thể, enum, hằng số
│   ├── PCManagement.Application      Nghiệp vụ, DTO, interface
│   ├── PCManagement.Infrastructure   EF Core, SQL Server, nhập / xuất file, sao lưu, gỡ cài đặt
│   ├── PCManagement.WPF              Giao diện, ViewModel, khởi động
│   └── PCManagement.DuLieu           95 linh kiện và ảnh, ra file .dll nạp nhanh
├── tests/PCManagement.Tests          Test tự động (xUnit)
├── demo/PCAdvisor.Demo               Bản chạy thử, lưu XML
├── database                          Script SQL
├── docs                              Hướng dẫn, thiết kế, kiểm thử, phiên bản
└── scripts                           Đóng gói bản phát hành
```

```mermaid
flowchart LR
    WPF["WPF (View, ViewModel)"] --> App["Application (nghiệp vụ)"]
    WPF --> Infra["Infrastructure (SQL Server, file)"]
    WPF -. "mở lúc chạy" .-> Goi["PCManagement.DuLieu.dll"]
    Goi --> App
    Infra --> App
    App --> Domain["Domain (thực thể)"]
```

Mỗi module (Catalog, Compatibility, Recommendation, Quotation, Import, Settings) dùng cùng tên thư mục ở các tầng.

Tài liệu: [Thiết kế kiến trúc](docs/thiet-ke/ThietKeKienTruc.md) · [Thuật toán](docs/thiet-ke/ThuatToanDeXuat.md) · [Kiểm thử](docs/kiem-thu/KiemThu.md) · [Đóng góp mã nguồn](CONTRIBUTING.md) · [Lịch sử thay đổi](CHANGELOG.md)
