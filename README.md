# PC Advisor V2

> Phần mềm quản lý và đề xuất linh kiện PC dành cho cửa hàng nhỏ và vừa.
> Phiên bản hiện tại: **2.2.0** · C# / WPF / .NET 8 · SQL Server / EF Core 8 · MVVM

PC Advisor V2 là ứng dụng Windows Desktop giúp nhân viên cửa hàng quản lý danh mục linh kiện, nhập bảng giá nhà phân phối, kiểm tra tương thích cấu hình, đề xuất phương án theo ngân sách, lập báo giá và lưu trữ dữ liệu tập trung.

V2 tập trung vào hai nhu cầu thực tế:

- Chạy được cả **một máy** (LocalDB hoặc SQL Server trên máy) lẫn **nhiều máy cùng Wi-Fi**.
- Đóng gói thành một file `PCManagement.exe`, máy cửa hàng không cần cài .NET.

---

## Mục lục

- [Tính năng chính](#tính-năng-chính)
- [Luồng sử dụng](#luồng-sử-dụng)
- [Yêu cầu hệ thống](#yêu-cầu-hệ-thống)
- [Chạy dự án từ mã nguồn](#chạy-dự-án-từ-mã-nguồn)
- [Cấu hình cơ sở dữ liệu](#cấu-hình-cơ-sở-dữ-liệu)
- [Dùng chung dữ liệu nhiều máy](#dùng-chung-dữ-liệu-nhiều-máy)
- [Tài khoản và phân quyền](#tài-khoản-và-phân-quyền)
- [Sao lưu và khôi phục](#sao-lưu-và-khôi-phục)
- [Đóng gói bản phát hành](#đóng-gói-bản-phát-hành)
- [Kiến trúc và cấu trúc solution](#kiến-trúc-và-cấu-trúc-solution)
- [Kiểm thử](#kiểm-thử)
- [Migration database](#migration-database)
- [Quy tắc phát triển](#quy-tắc-phát-triển)
- [Tài liệu liên quan](#tài-liệu-liên-quan)

---

## Tính năng chính

### Tổng quan

- Dashboard thống kê linh kiện, tồn kho, biến động giá, báo giá gần đây và các cảnh báo cần xử lý.
- Đăng nhập theo vai trò; nhân viên không thấy mục Cài đặt.
- Giao diện tiếng Việt, dùng WPF MVVM và navigation nội bộ.

### Danh mục linh kiện

- Quản lý 8 nhóm linh kiện: CPU, Mainboard, RAM, VGA, Ổ cứng, Nguồn, Case và Tản nhiệt.
- Thêm, sửa, nhân bản, ẩn/hiện linh kiện.
- Tìm kiếm và lọc theo nhóm, hãng, socket, trạng thái.
- Lưu lịch sử giá khi giá bán thay đổi.
- Quản lý thông số kỹ thuật riêng cho từng nhóm.
- Ảnh linh kiện được lưu trong cơ sở dữ liệu để các máy cùng dùng dữ liệu thấy được cùng ảnh.

### Nhập dữ liệu nhà phân phối

- Wizard 5 bước: chọn file → ánh xạ cột → ghép trùng → xem trước → xác nhận ghi.
- Đọc `.xlsx`, `.xls` và `.csv`.
- Gợi ý ánh xạ cột, chọn nhóm mặc định và tỷ lệ lãi.
- Ghép linh kiện theo mã, tên hoặc các cách khớp đã cấu hình.
- Xem trước các dòng mới, đổi giá, không đổi hoặc lỗi.
- Chỉ ghi vào CSDL sau khi người dùng chọn dòng và xác nhận.
- Lưu lịch sử giá theo từng lần nhập.

### Tư vấn cấu hình

- Nhập ngân sách và chọn hồ sơ nhu cầu / phần mềm.
- Đề xuất hai phương án:
  - **Khuyến nghị**: cấu hình trong ngân sách, tận dụng sát ngân sách.
  - **Nâng cấp**: cấu hình đáp ứng tốt hơn, thường đắt hơn khoảng 20–30%.
- Cảnh báo số tiền còn thiếu khi ngân sách không đủ.
- Thay linh kiện trực tiếp trong phương án rồi kiểm tra tương thích lại ngay.
- Hiển thị kết quả 9 quy tắc tương thích R1–R9:
  - socket CPU / Mainboard;
  - chipset và BIOS;
  - loại RAM;
  - khe và dung lượng RAM;
  - công suất nguồn;
  - kích thước Case;
  - socket tản nhiệt;
  - lưu trữ;
  - cân bằng cấu hình.
- Có màn ghép thủ công để tự chọn linh kiện và xem lỗi/tương thích theo từng dòng.

### Báo giá

- Tạo báo giá từ cấu hình tư vấn hoặc tạo báo giá trống.
- Thêm/xóa linh kiện, sửa số lượng, chiết khấu và VAT.
- Tự điền thông tin khách cũ khi nhập số điện thoại.
- Kiểm tra số điện thoại và email trước khi lưu/xuất.
- Chụp giá linh kiện tại thời điểm lập báo giá.
- Quản lý trạng thái: `Nhập` → `Đã gửi` → `Đã chốt` hoặc `Hủy`.
- Nhân bản báo giá, xem lịch sử và lọc theo trạng thái.
- Xuất PDF hoặc Excel.
- Khi nhiều máy cùng dùng CSDL, báo giá được tải lại định kỳ và có kiểm tra xung đột khi hai người sửa cùng một đơn.

### Cài đặt và vận hành

- Cấu hình thông tin cửa hàng, logo, VAT, thời hạn báo giá.
- Cấu hình tỷ lệ nâng cấp và hệ số dự phòng nguồn.
- Quản lý hồ sơ nhu cầu và phần mềm.
- Quản lý tài khoản nhân viên.
- Sao lưu toàn bộ dữ liệu và ảnh ra file `.zip`.
- Khôi phục dữ liệu từ file sao lưu.
- Chuyển đổi giữa chạy một máy, máy quản lý hoặc máy nhân viên.
- Ghi log lỗi vào `%AppData%\PCManagement\logs`.

---

## Luồng sử dụng

### 1. Quản lý danh mục

1. Đăng nhập.
2. Mở **Danh mục**.
3. Chọn nhóm linh kiện, tìm/lọc hoặc thêm mới.
4. Nhập thông số kỹ thuật, giá bán, tồn kho và ảnh.
5. Lưu; nếu đổi giá, lịch sử giá được ghi tự động.

### 2. Cập nhật bảng giá nhà phân phối

1. Mở **Nhập dữ liệu**.
2. Chọn nhà phân phối và file `.xlsx`, `.xls` hoặc `.csv`.
3. Ánh xạ các cột cần thiết.
4. Chạy ghép trùng và xem kết quả.
5. Chọn dòng cần ghi, kiểm tra lại ở bước Xem trước.
6. Bấm xác nhận để ghi vào CSDL và cập nhật lịch sử giá.

### 3. Tư vấn và tạo báo giá

1. Mở **Tư vấn cấu hình**.
2. Chọn hồ sơ nhu cầu và nhập ngân sách.
3. Bấm đề xuất để nhận phương án Khuyến nghị / Nâng cấp.
4. Đổi linh kiện nếu cần; hệ thống kiểm tra tương thích và tính lại tổng tiền.
5. Bấm tạo báo giá từ phương án.
6. Nhập thông tin khách hàng, điều chỉnh chiết khấu/VAT rồi lưu.
7. Chuyển trạng thái hoặc xuất PDF/Excel.

### 4. Dùng nhiều máy

1. Máy quản lý cài SQL Server Express và bật TCP/IP.
2. Máy quản lý chọn cấu hình **Máy này là máy quản lý**.
3. Máy nhân viên chọn **Máy này là máy nhân viên** và nhập địa chỉ máy quản lý.
4. Đăng nhập bằng tài khoản phần mềm riêng trên từng máy.
5. Tất cả máy cùng đọc/ghi một CSDL `PCComponentDB`.

---

## Yêu cầu hệ thống

### Chạy bản phát hành

- Windows 10/11 64-bit.
- Không cần cài .NET vì gói phát hành là self-contained.
- Cần SQL Server:
  - LocalDB hoặc SQL Server trên máy; hoặc
  - SQL Server Express trên máy quản lý khi dùng nhiều máy.

### Chạy từ mã nguồn

- Windows 10/11 64-bit.
- Visual Studio 2022/2026 với workload **.NET desktop development**.
- .NET SDK theo `global.json` (`8.0.416`, cho phép roll-forward major).
- SQL Server LocalDB hoặc SQL Server/SQL Server Express.
- Git.
- SSMS khuyến nghị để kiểm tra CSDL.

---

## Chạy dự án từ mã nguồn

### 1. Clone và mở solution

```powershell
git clone https://github.com/hauiya/PC_Builder.git
cd PC_Builder
```

Mở `PCManagement.sln` bằng Visual Studio.

### 2. Chọn project khởi động

Chuột phải `PCManagement.WPF` → **Set as Startup Project**.

### 3. Cấu hình database

Thông thường không cần sửa file cấu hình:

- Nếu máy có LocalDB, ứng dụng dùng `(localdb)\MSSQLLocalDB`.
- Nếu không có LocalDB, ứng dụng tự tìm SQL Server đã cài, bật dịch vụ nếu cần và chờ tới khi kết nối được.
- Nếu muốn chỉ định server, copy:

```text
src\PCManagement.WPF\appsettings.Local.example.json
```

thành:

```text
src\PCManagement.WPF\appsettings.Local.json
```

Sau đó sửa `Server=` cho đúng, ví dụ:

```json
{
  "ConnectionStrings": {
    "Default": "Server=localhost;Database=PCComponentDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
  }
}
```

Với SQL Server Express:

```json
"Server=.\\SQLEXPRESS;Database=PCComponentDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
```

> `appsettings.Local.json` nằm trong `.gitignore`; không commit thông tin kết nối riêng của máy.

### 4. Chạy

Nhấn **F5** hoặc chạy:

```powershell
dotnet run --project src\PCManagement.WPF\PCManagement.WPF.csproj
```

Ứng dụng tự:

1. chuẩn bị kết nối SQL Server;
2. chạy migration còn thiếu;
3. nạp dữ liệu nền;
4. nạp ảnh mẫu;
5. mở màn đăng nhập.

### 5. Đăng nhập lần đầu

```text
Tên đăng nhập: admin
Mật khẩu: admin123
```

Sau khi đăng nhập, đổi mật khẩu mặc định ngay.

---

## Cấu hình cơ sở dữ liệu

### Chạy một máy

Chế độ mặc định là `MotMay`:

- Dùng LocalDB nếu có.
- Nếu không có LocalDB, tự tìm SQL Server trên máy.
- Giữ nhớ server đã dùng để không lặng lẽ chuyển sang CSDL trống khi máy sau này có thêm LocalDB hoặc SQL Server khác.

### Chọn server thủ công

Sửa `appsettings.Local.json` hoặc dùng màn **Kết nối dữ liệu** ở cửa sổ đăng nhập.

Các chế độ kết nối:

| Chế độ | Khi dùng |
|---|---|
| `MotMay` | LocalDB hoặc SQL Server trên máy này |
| `MayQuanLy` | Máy này là server CSDL cho các máy nhân viên |
| `MayNhanVien` | Máy này nối tới SQL Server của máy quản lý |

Lựa chọn kết nối được lưu ở:

```text
%AppData%\PCManagement\ketnoi.json
```

Mật khẩu SQL trên máy nhân viên được mã hóa bằng DPAPI của Windows.

---

## Dùng chung dữ liệu nhiều máy

V2 hỗ trợ một CSDL tập trung trên máy quản lý.

### Máy quản lý

1. Cài SQL Server Express và SSMS.
2. Bật TCP/IP, cổng `1433`.
3. Cho phép SQL Server Authentication.
4. Mở firewall cho mạng Private và subnet nội bộ.
5. Mở phần mềm, bấm **Kết nối…** ở màn đăng nhập.
6. Chọn **Máy này là máy quản lý**.
7. Nhập tên server, ví dụ `.\SQLEXPRESS`.
8. Lưu và mở lại.

### Máy nhân viên

1. Cài cùng phiên bản PC Advisor.
2. Không cần cài SQL Server.
3. Bấm **Kết nối…** ở màn đăng nhập.
4. Chọn **Máy này là máy nhân viên**.
5. Nhập IP/tên máy quản lý, cổng `1433`, tài khoản SQL và mật khẩu.
6. Bấm **Thử kết nối**, sau đó **Lưu và mở lại**.

Chi tiết từng bước, firewall và tài khoản SQL nằm ở:

- [docs/HuongDanKetNoiWifi.md](docs/HuongDanKetNoiWifi.md)
- [database/02_TaoTaiKhoanNhanVien.sql](database/02_TaoTaiKhoanNhanVien.sql)

### Quy tắc khi nhiều người cùng dùng

- Tất cả máy cùng đọc/ghi CSDL `PCComponentDB`.
- Mỗi máy dùng tài khoản phần mềm riêng để biết người lập báo giá.
- Hai người sửa cùng một báo giá: người lưu sau được cảnh báo xung đột, không ghi đè im lặng.
- Ảnh được lưu trong CSDL và được đồng bộ khi máy nhân viên mở ứng dụng.
- Trước khi khôi phục dữ liệu, nên đóng phần mềm trên các máy nhân viên.

---

## Tài khoản và phân quyền

Tài khoản mặc định:

```text
Tên đăng nhập: admin
Mật khẩu: admin123
```

| Vai trò | Quyền |
|---|---|
| Chủ cửa hàng | Dùng mọi màn hình, quản lý tài khoản, cài đặt, sao lưu và khôi phục |
| Nhân viên | Dùng Tổng quan, Danh mục, Tư vấn, Báo giá và Nhập dữ liệu; không thấy Cài đặt |

Mật khẩu được lưu bằng PBKDF2. Mật khẩu cũ dạng SHA256 được nâng cấp tự động khi đăng nhập.

---

## Sao lưu và khôi phục

Mở **Cài đặt → Sao lưu ngay…** để tạo file:

```text
PCManagement_SaoLuu_<ngày-giờ>.zip
```

File sao lưu gồm:

- toàn bộ dữ liệu các bảng;
- ảnh linh kiện và logo;
- metadata để kiểm tra tính hợp lệ.

Khôi phục:

1. Mở **Cài đặt → Khôi phục…**.
2. Chọn file `.zip`.
3. Xác nhận thay toàn bộ dữ liệu hiện tại.
4. Ứng dụng tự sao lưu dữ liệu hiện tại trước khi khôi phục.
5. Ứng dụng khởi động lại để nạp dữ liệu mới.

Thư mục sao lưu tự động:

```text
%AppData%\PCManagement\SaoLuuTuDong
```

File zip có thể chuyển giữa LocalDB, SQL Server Express và SQL Server bản đầy đủ.

---

## Đóng gói bản phát hành

Chạy từ thư mục gốc repo:

```powershell
.\scripts\DongGoi.ps1
```

Script sẽ:

1. chạy toàn bộ test;
2. publish project WPF cho `win-x64`;
3. tạo bản self-contained;
4. publish single-file `PCManagement.exe`;
5. bỏ cấu hình riêng của máy dev;
6. kèm file cấu hình mẫu và hướng dẫn;
7. nén thành:

```text
publish\PCAdvisor_<phiên bản>_win-x64.zip
```

Chỉ tạo thư mục, không nén:

```powershell
.\scripts\DongGoi.ps1 -KhongNen
```

Hướng dẫn cài bản phát hành:

- [docs/HuongDanCaiDat.md](docs/HuongDanCaiDat.md)
- [docs/HuongDanKetNoiWifi.md](docs/HuongDanKetNoiWifi.md)

---

## Kiến trúc và cấu trúc solution

V2 dùng Clean Architecture rút gọn + MVVM:

```text
WPF / ViewModel
      ↓
Application / Nghiệp vụ
      ↓
Domain / Entity và Enum

Infrastructure → Application + Domain
```

### Project

```text
PCManagement.sln
├── src
│   ├── PCManagement.Domain          Entity, Enum, hằng số
│   ├── PCManagement.Application     Service, DTO, interface, quy tắc tương thích
│   ├── PCManagement.Infrastructure  EF Core, SQL Server, import, export, backup
│   └── PCManagement.WPF             WPF View, ViewModel, DI Host
└── tests
    └── PCManagement.Tests           xUnit, EF InMemory
```

### Quy tắc tham chiếu

| Project | Được tham chiếu tới |
|---|---|
| Domain | Không project nào khác |
| Application | Domain |
| Infrastructure | Application, Domain |
| WPF | Application, Infrastructure, Domain |
| Tests | Domain, Application, Infrastructure |

### Module

Mỗi module được chia theo feature folder:

```text
Catalog        Danh mục linh kiện
Compatibility  Quy tắc tương thích R1–R9
Recommendation Tư vấn và đề xuất cấu hình
Quotation      Báo giá
Import         Nhập Excel/CSV
Settings       Cài đặt, tài khoản, dashboard, sao lưu
```

WPF dùng `Features/<Module>`; Application dùng `Application/<Module>`; Infrastructure dùng repository, persistence và export/import theo module.

---

## Kiểm thử

Chạy toàn bộ test:

```powershell
dotnet test PCManagement.sln
```

Chạy test Release:

```powershell
dotnet test PCManagement.sln -c Release
```

Các test dùng EF Core InMemory và thư mục tạm, không cần SQL Server thật.

Nhóm test hiện có:

| Nhóm | Nội dung |
|---|---|
| Catalog | thêm/sửa/ẩn/nhân bản, lịch sử giá, ánh xạ thông số |
| Compatibility | R1–R9 và cấu hình thực tế |
| Import | `.xlsx`, `.xls`, CSV, chuẩn hóa, ghép trùng, xem trước |
| Recommendation | đề xuất, ngân sách, thay linh kiện, cảnh báo thiếu tiền |
| Quotation | tính tiền, VAT, trạng thái, nhân bản, PDF/Excel |
| Settings | đăng nhập, PBKDF2, phân quyền, sao lưu–khôi phục |
| Infrastructure | kết nối SQL, nhiều máy, ảnh, seed, migration |

Tài liệu kịch bản thủ công:

- [docs/KiemThu.md](docs/KiemThu.md)

---

## Migration database

Chỉ Database Lead nên tạo migration.

### Package Manager Console

Default project = `PCManagement.Infrastructure`, startup project = `PCManagement.WPF`:

```powershell
Add-Migration TenThayDoi -OutputDir Persistence/Migrations
Update-Database
```

### .NET CLI

```powershell
dotnet tool restore
dotnet ef migrations add TenThayDoi `
  --project src\PCManagement.Infrastructure `
  --startup-project src\PCManagement.WPF `
  --output-dir Persistence/Migrations
```

```powershell
dotnet ef database update `
  --project src\PCManagement.Infrastructure `
  --startup-project src\PCManagement.WPF
```

Sinh script SQL idempotent:

```powershell
dotnet ef migrations script --idempotent `
  --project src\PCManagement.Infrastructure `
  --startup-project src\PCManagement.WPF `
  -o database\01_CreateDatabase.sql
```

Thành viên khác cần thay đổi database phải tạo Issue nhãn `database`; không tự tạo migration.

---

## Quy tắc phát triển

### Thêm màn hình mới

1. Tạo `XxxView.xaml` trong `Features/<Module>/Views`.
2. Tạo `XxxViewModel.cs` trong `Features/<Module>/ViewModels`.
3. Khai báo `DataTemplate` trong `<Module>Templates.xaml`.
4. Đăng ký ViewModel trong `<Module>UiModule.cs`.
5. Điều hướng bằng `INavigationService`.

### Thêm nghiệp vụ

1. Đặt interface trong `Application/<Module>/Abstractions`.
2. Đặt service trong `Application/<Module>/Services`.
3. Đăng ký service trong `Application/<Module>/<Module>Module.cs`.
4. ViewModel chỉ phụ thuộc interface của Application.

### File dùng chung

| File / folder | Chủ sửa |
|---|---|
| `Directory.Build.props`, `Directory.Packages.props`, `*.csproj`, solution | Lead |
| `App.xaml`, `App.xaml.cs`, `Shell/*`, `Services/*` | Lead |
| `Domain/**` | Database Lead / Lead |
| `Infrastructure/Persistence/**` | Database Lead |
| `Infrastructure/DependencyInjection.cs` | Lead + Database Lead |
| `Resources/*` | UI Lead |

### Git

Nhánh:

```text
main      bản ổn định
develop   nhánh tích hợp
feature/* phát triển theo module
```

Commit theo mẫu:

```text
<loại>(<module>): <mô tả>
```

Ví dụ:

```text
feat(catalog): lọc linh kiện theo socket
fix(quotation): sửa tính VAT
docs(readme): cập nhật tài liệu V2
```

---

## Tài liệu liên quan

- [docs/HuongDanCaiDat.md](docs/HuongDanCaiDat.md) — cài bản phát hành.
- [docs/HuongDanKetNoiWifi.md](docs/HuongDanKetNoiWifi.md) — dùng chung dữ liệu nhiều máy.
- [docs/KiemThu.md](docs/KiemThu.md) — test và kịch bản UI.
- [docs/Thiet-ke-kien-truc.md](docs/Thiet-ke-kien-truc.md) — kiến trúc chi tiết.
- [database/02_TaoTaiKhoanNhanVien.sql](database/02_TaoTaiKhoanNhanVien.sql) — tài khoản SQL cho máy nhân viên.

---

## Ghi chú

- Dữ liệu ứng dụng nằm trong database `PCComponentDB`.
- Ảnh linh kiện và logo được lưu trong CSDL; máy này cũng giữ bản cache trong `%AppData%\PCManagement\Images`.
- Không dùng `BACKUP DATABASE ... .bak` vì tài khoản dịch vụ SQL Server thường không có quyền ghi vào thư mục người dùng/USB.
- Bản sao lưu `.zip` được dùng để chuyển dữ liệu giữa các loại SQL Server.
