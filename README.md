# PCManagement – Phần mềm quản lý & đề xuất linh kiện PC

Đồ án nhóm 3 – Lập trình trên môi trường Windows (CMP170).
C# · WPF .NET 8 · MVVM (CommunityToolkit.Mvvm) · SQL Server · EF Core 8 · xUnit.

Thiết kế đầy đủ (kiến trúc, database, phân công, quy tắc code, lộ trình): [docs/Thiet-ke-kien-truc.md](docs/Thiet-ke-kien-truc.md)

## ⬇️ Tải bản chạy thử (không cần SQL Server, không cần cài .NET)

**[PCAdvisor_Demo_1.0.0_win-x64.zip](https://github.com/hauiya/HeThongQuanLy_LinhKienPC/releases/download/v1.0.0-demo/PCAdvisor_Demo_1.0.0_win-x64.zip)** (khoảng 77 MB) · [trang Release](https://github.com/hauiya/HeThongQuanLy_LinhKienPC/releases/latest)

Giải nén, mở `PCAdvisor_Demo.exe`, đăng nhập `admin` / `admin123`. Dữ liệu lưu ở file XML trong thư mục `DuLieu` cạnh exe. Nếu Windows báo "Windows protected your PC", bấm *More info → Run anyway*.
Muốn tự đóng gói lại bản này: `.\scripts\DongGoiDemo.ps1` (mã nguồn ở `demo/PCAdvisor.Demo`).

## Trạng thái

| Giai đoạn | Nội dung | Trạng thái |
|---|---|---|
| GĐ1 | Solution 5 project, DI, sidebar, Entity, interface, migration đầu tiên | ✅ Xong |
| GĐ2 | Database + Danh mục linh kiện (95 linh kiện mẫu, thêm/sửa/ẩn/nhân bản, lọc, lịch sử giá) | ✅ Xong |
| GĐ3 | Nhập Excel/CSV: wizard 5 bước, ghép trùng, xem trước, lịch sử giá theo lần nhập (file mẫu: `docs/sample-data`) | ✅ Xong |
| GĐ4 | Kiểm tra tương thích R1–R9, màn ghép cấu hình thủ công (Tư vấn cấu hình → Ghép thủ công) | ✅ Xong |
| GĐ5 | Đề xuất 2 phương án Khuyến nghị / Nâng cấp (Tư vấn cấu hình), đổi linh kiện, cảnh báo ngân sách thấp; Cài đặt → hồ sơ nhu cầu & phần mềm | ✅ Xong |
| GĐ6 | Báo giá: tạo từ cấu hình, lịch sử, trạng thái, nhân bản, xuất PDF/Excel; Cài đặt thông tin cửa hàng | ✅ Xong |
| GĐ7 | Đăng nhập (PBKDF2, chủ / nhân viên), quản lý tài khoản, Dashboard, sao lưu / khôi phục (.zip), đóng gói bản phát hành | ✅ Xong |

## Cấu trúc solution

```
PCManagement.sln
├── src/
│   ├── PCManagement.Domain          Entity, Enum (không phụ thuộc gì)
│   ├── PCManagement.Application     Interface + nghiệp vụ (chỉ phụ thuộc Domain)
│   ├── PCManagement.Infrastructure  EF Core, SQL Server, Repository, Excel/CSV/PDF
│   └── PCManagement.WPF             View (XAML) + ViewModel, khởi động ứng dụng
└── tests/
    └── PCManagement.Tests           xUnit
```

Mỗi project chia folder theo module: `Catalog`, `Compatibility`, `Recommendation` (giao diện: `Advisor`), `Quotation`, `Import`, `Settings`.
**Mỗi thành viên chỉ làm trong folder module của mình.**

## Chạy dự án lần đầu (mỗi thành viên)

1. Cài **Visual Studio 2022/2026** với workload **.NET desktop development** (+ *Data storage and processing* nếu muốn có LocalDB), **.NET 8 SDK**, **SSMS**, **Git**.
2. Clone repo, mở `PCManagement.sln`.
3. **Chuỗi kết nối:**
   - Thường không cần làm gì: app dùng LocalDB nếu máy có, không thì tự tìm SQL Server đã cài, bật lên và chờ tới khi dùng được (`TuDongKetNoi`).
   - Muốn chỉ định server → copy `src/PCManagement.WPF/appsettings.Local.example.json` thành `appsettings.Local.json` (cùng thư mục) rồi sửa `Server=` cho đúng: `localhost` (bản mặc định) hoặc `localhost\\SQLEXPRESS` (bản Express; trong file JSON phải gõ hai dấu `\\`). File này **không được commit**.
4. Chuột phải `PCManagement.WPF` → **Set as Startup Project** → **F5**.
   Ứng dụng tự tạo database `PCComponentDB` (chạy migration) và nạp dữ liệu nền (nhóm linh kiện, hãng, socket, hồ sơ nhu cầu, cài đặt) khi khởi động.
5. Mở SSMS, kết nối tới server ở bước 3 để xem các bảng.
6. Chạy test: **Test → Test Explorer → Run All** (hoặc `dotnet test`).

Tài khoản mặc định được seed sẵn: `admin` / `admin123` (Chủ cửa hàng). Sau khi đăng nhập, bấm biểu tượng người dùng ở góc dưới sidebar để đổi mật khẩu và thêm nhân viên. Nhân viên dùng được mọi màn trừ **Cài đặt**.

## Nhiều máy cùng dùng một dữ liệu (cùng Wi-Fi)

Máy quản lý chạy SQL Server Express, máy nhân viên nối thẳng vào đó qua màn **Kết nối…** ở cửa sổ Đăng nhập. Các bước cài đặt: [docs/HuongDanKetNoiWifi.md](docs/HuongDanKetNoiWifi.md). Lựa chọn kết nối lưu ở `%AppData%\PCManagement\ketnoi.json` trên từng máy (mật khẩu mã hóa bằng DPAPI), không nằm trong thư mục mã nguồn.

## Sao lưu dữ liệu

**Cài đặt → Sao lưu ngay…** tạo file `PCManagement_SaoLuu_<ngày-giờ>.zip`, gồm toàn bộ bảng (dạng JSON) và thư mục ảnh. **Khôi phục…** thay toàn bộ dữ liệu bằng nội dung file zip. Trước khi khôi phục, dữ liệu hiện tại được tự sao lưu vào `%AppData%\PCManagement\SaoLuuTuDong`.
Ứng dụng không dùng `BACKUP DATABASE … .bak`, vì tài khoản dịch vụ SQL Server thường không có quyền ghi vào thư mục người dùng (lỗi OS 5). File zip cũng chuyển được giữa LocalDB, Express và SQL Server bản đầy đủ.

## Đóng gói bản phát hành

```powershell
.\scripts\DongGoi.ps1
```
Script chạy toàn bộ test rồi publish một file `PCManagement.exe` (win-x64, máy cửa hàng không cần cài .NET) ra `publish\PCAdvisor_<phiên bản>_win-x64.zip`. Hướng dẫn cài cho cửa hàng nằm ở [docs/HuongDanCaiDat.md](docs/HuongDanCaiDat.md); bảng test case ở [docs/KiemThu.md](docs/KiemThu.md).

## Migration (CHỈ Database Lead)

Package Manager Console (Default project = `PCManagement.Infrastructure`, Startup project = `PCManagement.WPF`):

```powershell
Add-Migration TenThayDoi -OutputDir Persistence/Migrations
```
```powershell
Update-Database
```

Hoặc dòng lệnh (đã có `dotnet-ef` trong `.config/dotnet-tools.json`, chạy `dotnet tool restore` một lần):

```powershell
dotnet ef migrations add TenThayDoi --project src/PCManagement.Infrastructure --startup-project src/PCManagement.WPF --output-dir Persistence/Migrations
```
```powershell
dotnet ef database update --project src/PCManagement.Infrastructure --startup-project src/PCManagement.WPF
```

Sinh lại script SQL cho báo cáo: `dotnet ef migrations script --idempotent ... -o database/01_CreateDatabase.sql`.

Thành viên khác cần thêm cột/bảng → tạo **Issue** nhãn `database`, **không** tự `Add-Migration`.

## Thêm một màn hình mới vào module của bạn

1. Tạo `XxxView.xaml` trong `Features/<Module>/Views` và `XxxViewModel.cs` trong `Features/<Module>/ViewModels` (kế thừa `BaseViewModel`).
2. Khai báo `<DataTemplate DataType="{x:Type vm:XxxViewModel}"><v:XxxView/></DataTemplate>` trong `Features/<Module>/<Module>Templates.xaml`.
3. Đăng ký `services.AddTransient<XxxViewModel>();` trong `Features/<Module>/<Module>UiModule.cs`.
4. Mở màn hình: inject `INavigationService` và gọi `await _navigation.NavigateToAsync<XxxViewModel>(thamSo);`.

Service nghiệp vụ: interface trong `Application/<Module>/Abstractions`, cài đặt trong `Application/<Module>/Services`, đăng ký trong `Application/<Module>/<Module>Module.cs`.

> ⚠ Trong namespace `PCManagement.*`, chữ `Application` trỏ tới project `PCManagement.Application`. Khi cần lớp WPF hãy viết đầy đủ `System.Windows.Application.Current`.

## File chung – ai được sửa

| File | Chủ |
|---|---|
| `Directory.Build.props`, `Directory.Packages.props` (version NuGet), `*.csproj`, `PCManagement.sln` | LEAD |
| `WPF/App.xaml(.cs)`, `WPF/Shell/*`, `WPF/Services/*`, `Application/DependencyInjection.cs` | LEAD |
| `WPF/Resources/*` (màu, style) | LEAD / UI |
| `Domain/**`, `Infrastructure/Persistence/**` (DbContext, Configuration, Migration, Seed) | Database Lead |
| `Infrastructure/DependencyInjection.cs` | LEAD + DB (mỗi người chỉ sửa khối module của mình) |

## Quy trình Git

```
main      ← bản ổn định (chỉ merge từ develop, cuối mỗi giai đoạn)
develop   ← nhánh tích hợp (mọi PR vào đây)
feature/database, feature/component-management, feature/compatibility,
feature/recommendation, feature/quotation, feature/import-data, feature/ui
```

Mỗi ngày trước khi làm:

```powershell
git switch feature/<module>
```
```powershell
git fetch origin
```
```powershell
git merge origin/develop
```

Commit theo mẫu `<loai>(<module>): <mo ta>` – ví dụ `feat(catalog): loc linh kien theo socket`.
Loại: `feat`, `fix`, `refactor`, `test`, `docs`, `style`, `chore`, `db`.

Push và mở Pull Request vào `develop`, điền checklist trong mẫu PR, chờ LEAD review rồi **Squash and merge**.
