# Đóng góp mã nguồn

## Chuẩn bị

1. Cài .NET SDK 8, Visual Studio 2022 trở lên (workload *.NET desktop development*) và một bản SQL Server từ 2016 (LocalDB, Express hay Developer đều được).
2. Mở `PCManagement.sln`, đặt `PCManagement.WPF` làm project khởi động rồi bấm **F5**. Lần đầu, phần mềm hỏi máy này là máy nào: chọn **Máy chủ** để tạo cơ sở dữ liệu trống. Muốn có dữ liệu ngay thì vào **Danh mục → Nạp nhanh 95 linh kiện có sẵn**.
3. Muốn dùng SQL Server khác: đổi tên `src/PCManagement.WPF/appsettings.Local.example.json` thành `appsettings.Local.json` và sửa `Server=`. File này không đưa lên Git.
4. Muốn thử máy chủ và máy nhân viên trên cùng một máy tính: đặt biến môi trường `PCADVISOR_THUMUC` trỏ tới một thư mục khác rồi mở phần mềm lần nữa. Lần mở đó có lựa chọn kết nối, nhật ký và bản tự sao lưu riêng.

```powershell
$env:PCADVISOR_THUMUC = "$env:TEMP\pca-nhanvien"; dotnet run --project src\PCManagement.WPF
```

## Nhánh và commit

| Nhánh | Dùng cho |
|---|---|
| `main` | Bản ổn định |
| `feature/<tên>` | Phát triển, gộp vào `main` qua Pull Request |

Commit viết theo mẫu `<loại>(<module>): <mô tả>`, loại là `feat`, `fix`, `refactor`, `docs`, `test` hoặc `chore`:

```text
feat(catalog): lọc linh kiện theo socket
fix(quotation): sửa cách tính VAT
```

Trước khi mở Pull Request: build không có cảnh báo mới và `dotnet test PCManagement.sln` đạt hết.

## Thêm màn hình

1. `XxxView.xaml` trong `src/PCManagement.WPF/Features/<Module>/Views`.
2. `XxxViewModel.cs` trong `Features/<Module>/ViewModels`.
3. Khai báo `DataTemplate` trong `<Module>Templates.xaml` và đăng ký ViewModel trong `<Module>UiModule.cs`.
4. Điều hướng bằng `INavigationService`.

Không đặt nghiệp vụ trong `*.xaml.cs`. Màu, cỡ chữ lấy từ `Resources/`, không viết cứng.

## Thêm nghiệp vụ

1. Interface trong `src/PCManagement.Application/<Module>/Abstractions`, service trong `<Module>/Services`.
2. Đăng ký trong `<Module>/<Module>Module.cs`. ViewModel chỉ dùng interface của Application.
3. Viết test trong `tests/PCManagement.Tests/<Module>`.

## Đổi thuật toán hoặc quy tắc tương thích

Đọc [docs/thiet-ke/ThuatToanDeXuat.md](docs/thiet-ke/ThuatToanDeXuat.md) trước, nhất là mục 7: quy tắc dùng thêm thông số nào thì khóa của bảng nhớ trong `BoChonLinhKien` phải có thông số đó. Test đối chiếu với vét cạn sẽ báo nếu quên.

## Đổi dữ liệu nền hoặc dữ liệu nạp nhanh

| Loại | Nằm ở | Khi nào có trong máy người dùng |
|---|---|---|
| Dữ liệu nền: nhóm, hãng, socket, chipset, hồ sơ nhu cầu | `src/PCManagement.Infrastructure/Persistence/Seed` | Luôn có, tạo cùng cơ sở dữ liệu |
| 95 linh kiện, ảnh, nhà phân phối | `src/PCManagement.DuLieu`, build ra `PCManagement.DuLieu.dll` | Khi người dùng bấm **Nạp nhanh** |

Không đưa linh kiện, giá hay khách hàng vào dữ liệu nền: cơ sở dữ liệu mới phải trống. Repo này công khai nên không đưa dữ liệu thật của cửa hàng vào mã nguồn.

## Đổi cấu trúc cơ sở dữ liệu

Chỉ người phụ trách cơ sở dữ liệu tạo migration; người khác mở Issue nhãn `database`.

```powershell
dotnet tool restore
dotnet ef migrations add TenThayDoi --project src\PCManagement.Infrastructure --startup-project src\PCManagement.WPF --output-dir Persistence/Migrations
dotnet ef migrations script --idempotent --project src\PCManagement.Infrastructure --startup-project src\PCManagement.WPF -o database\01_CreateDatabase.sql
```

## Phát hành

1. Tăng `<Version>` trong `src/PCManagement.WPF/PCManagement.WPF.csproj`, thêm mục mới vào `CHANGELOG.md` và `docs/phien-ban/V<x.y>.md`.
2. Chạy `.\scripts\DongGoi.ps1`: test, build một file exe rồi nén thành `publish\PCAdvisor_<phiên bản>_win-x64.zip`. Muốn kèm LocalDB thì xem phần đầu script. Script cũng ghi `go-cai-dat.txt`, danh sách file mà chức năng gỡ cài đặt được phép xóa.
