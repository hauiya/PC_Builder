# THIẾT KẾ KIẾN TRÚC – PHẦN MỀM QUẢN LÝ VÀ ĐỀ XUẤT LINH KIỆN PC

> Nhóm 3 – Lập trình trên môi trường Windows (CMP170)
> Công nghệ: C# · WPF .NET 8 · MVVM (CommunityToolkit.Mvvm) · SQL Server · EF Core 8 · xUnit · Git/GitHub
> Nguồn phân tích: *Mô tả phần mềm quản lý và đề xuất linh kiện PC.docx*, *Class_ Diagram*, *Usecase_Diagram*, *Demo WPF_Nhóm3*.
> Trạng thái: **BẢN THIẾT KẾ – chờ nhóm xác nhận trước khi tạo project và viết code.**

---

## 0. Giả định và điểm lệch so với tài liệu đề tài

| # | Vấn đề | Giả định / quyết định | Lý do |
|---|---|---|---|
| G1 | Tài liệu đề tài (mục 6) đề xuất **SQLite** | Dùng **SQL Server** theo yêu cầu bắt buộc. Nghiệp vụ không phụ thuộc loại DB (đúng tinh thần mục 6). | Yêu cầu của giảng viên/nhóm. |
| G2 | Sao lưu (mục 6): "sao chép file SQLite" | Đổi thành: ứng dụng xuất toàn bộ bảng ra JSON và nén cùng thư mục ảnh thành một file `.zip` ở thư mục người dùng chọn; khôi phục chạy trong một transaction. *(GĐ7: lúc đầu định dùng `BACKUP DATABASE … .bak`.)* | SQL Server không có file đơn để copy. `BACKUP DATABASE` do tài khoản dịch vụ `NT Service\MSSQLSERVER` ghi file nên gặp lỗi OS 5 (không có quyền) khi ghi vào thư mục người dùng hay USB, và ứng dụng cũng không đọc được thư mục Backup của SQL. File zip thì chuyển được giữa LocalDB, Express và bản đầy đủ. |
| G3 | Mục 4 (wizard 5 bước nhập dữ liệu) bị thiếu nội dung chi tiết | Tự định nghĩa 5 bước: **(1) Chọn file + nhà phân phối → (2) Ánh xạ cột → (3) Ghép trùng → (4) Xem trước thay đổi → (5) Xác nhận ghi + lưu lịch sử giá.** | Khớp với mô tả "đọc, ghép, xem trước rồi mới ghi". |
| G4 | Định dạng `.xls` (Excel cũ) | ClosedXML chỉ đọc `.xlsx`. Thêm gói **ExcelDataReader** để đọc `.xls`; nếu nhóm muốn gọn thì yêu cầu người dùng lưu lại thành `.xlsx`. | Không bỏ chức năng trong đề tài. |
| G5 | Tên lớp | **Giữ đúng tên tiếng Việt không dấu trong Class Diagram** cho Entity/bảng (`LinhKien`, `HoSoNhuCau`, `BaoGia`…); phần kỹ thuật dùng hậu tố tiếng Anh (`LinhKienRepository`, `ILinhKienService`, `LinhKienListViewModel`). | Báo cáo, sơ đồ và code khớp nhau 1-1, giảng viên dễ đối chiếu. |
| G6 | `CauHinh` | Không lưu bảng riêng (theo ghi chú Class Diagram) – là đối tượng trong bộ nhớ. Khi lập báo giá, các dòng linh kiện được "chụp" vào `ChiTietBaoGia`. | Đúng thiết kế nhóm đã làm. |
| G7 | "Chuyển thành đơn đặt hàng" | Dùng `BaoGia.TrangThai` (`Nhap` → `DaGui` → `DaChot`/`Huy`). Không làm module đơn hàng riêng (thuộc phần "phát triển thêm"). | Giữ phạm vi đồ án. |
| G8 | Đăng nhập | Bảng `NguoiDung` có trong Class Diagram → làm **đăng nhập đơn giản** ở giai đoạn 7 (3 vai trò từ V2.4: `ChuCuaHang` chỉ một người, `QuanLy`, `NhanVien`). Quản lý trở lên mới vào được Cài đặt. Từ V3 Quản lý thêm được Nhân viên; thêm Quản lý, sửa và khóa tài khoản chỉ Chủ cửa hàng làm được. | Khớp Use Case (Chủ cửa hàng kế thừa Nhân viên). |
| G9 | Chọn "phần mềm cụ thể" (Photoshop, Blender…) | Thêm bảng `PhanMem` chứa yêu cầu tối thiểu; thuật toán lấy **max(yêu cầu hồ sơ, yêu cầu phần mềm đã chọn)**. | Có trong mục 2.2 nhưng chưa có trong Class Diagram. |
| G10 | Số thành viên | Nhóm hiện có **4 người**. Thiết kế 6 vai trò, kèm cách gộp cho 4/5/6 người. | Đáp ứng yêu cầu 4–6 người. |
| G11 | Phiên bản .NET | **.NET 8** (yêu cầu bắt buộc). Bài demo dùng .NET 10 nhưng mọi người phải chọn .NET 8 khi tạo project. | Tránh lệch `TargetFramework` giữa các máy. |
| G12 | Máy nào được tạo CSDL | Từ V3, lần đầu mở phần mềm phải chọn **máy chủ** hoặc **máy nhân viên**. Chỉ máy chủ bật SQL Server, cài LocalDB, tạo và nâng cấp CSDL. | Trước đó mở ở máy nào thì máy đó bị tạo một CSDL riêng, dù nhân viên chỉ cần nối tới máy chủ. |
| G13 | Dữ liệu mẫu | Từ V3, CSDL mới chỉ có danh mục nền. 95 linh kiện nằm riêng trong `PCManagement.DuLieu.dll`, nạp khi người dùng bấm nút. | Cửa hàng tự nhập dữ liệu của mình; đồ án vẫn có dữ liệu để thử và thuyết trình. |

---

## 1. Phân tích kiến trúc tổng thể

### 1.1. Chọn kiến trúc: Clean Architecture rút gọn (4 tầng) + MVVM

```
Giao diện (WPF/MVVM)  →  Nghiệp vụ (Application)  →  Lõi (Domain)
                                ↑
           Hạ tầng (Infrastructure: EF Core, SQL Server, Excel, PDF, CSV)
```

- **Domain**: Entity, Enum, hằng số. Không tham chiếu bất kỳ thư viện nào (không EF, không WPF).
- **Application**: *toàn bộ nghiệp vụ* – interface repository, interface service, DTO, `CompatibilityEngine` + 9 quy tắc, `RecommendationService`, tính tiền báo giá, logic ghép trùng khi nhập. Chỉ tham chiếu Domain ⇒ **unit test được không cần DB, không cần giao diện** (yêu cầu mục 6 đề tài).
- **Infrastructure**: cài đặt cụ thể – `AppDbContext`, Migration, Repository, đọc Excel/CSV, xuất PDF/Excel, sao lưu SQL Server.
- **WPF**: View (XAML) + ViewModel. ViewModel chỉ gọi interface của Application. `App.xaml.cs` là nơi *duy nhất* nối Infrastructure vào (Composition Root).

### 1.2. Vì sao thiết kế này hợp với làm nhóm

1. **Chia theo module dọc (feature folder)**: mỗi project đều có folder theo module (`Catalog`, `Compatibility`, `Recommendation`, `Quotation`, `Import`, `Settings`). Mỗi người sở hữu *folder module của mình ở mọi project* ⇒ gần như không đụng file của nhau.
2. **File dùng chung rất ít và có chủ**: `AppDbContext`, Migration, `App.xaml.cs`, `MainWindow.xaml`, `*.csproj` → chỉ Database Lead hoặc Integrator sửa.
3. **Đăng ký DI theo module**: mỗi module tự có file `XxxModule.cs` với hàm `AddXxxModule()`. `App.xaml.cs` gọi sẵn 6 hàm này từ giai đoạn 1 ⇒ về sau không ai phải sửa `App.xaml.cs`.
4. **Cấu hình EF theo từng Entity** (`IEntityTypeConfiguration<T>`) ⇒ `AppDbContext` gần như không phải sửa.
5. **Interface chốt trước** (giai đoạn 1–2): các module chỉ phụ thuộc nhau qua interface trong `Application/*/Abstractions`. Trong khi module bạn chưa xong, dùng **Fake/Stub** để chạy thử.

### 1.3. Luồng nghiệp vụ chính (thao tác tại quầy)

```
Nhập ngân sách + nhu cầu (+ phần mềm)
   → RecommendationService.DeXuatAsync()        ← đọc HoSoNhuCau, PhanBoNganSach, LinhKien
        → với mỗi tổ hợp: CompatibilityEngine.KiemTra()
   → 2 phương án (Khuyến nghị / Nâng cấp đắt hơn 20–30%) hoặc cảnh báo "thiếu X đồng"
   → Nhân viên đổi linh kiện → KiemTra() lại + tính lại tổng tiền
   → QuotationService.TaoTuCauHinhAsync() → BaoGia + ChiTietBaoGia (lưu DB)
   → Xuất PDF (QuestPDF) / Excel (ClosedXML)
```

---

## 2. Sơ đồ kiến trúc các project

```mermaid
flowchart TB
    WPF["PCManagement.WPF<br/>Views · ViewModels · DI Host"]
    APP["PCManagement.Application<br/>Interfaces · Services · Rules · DTO"]
    DOM["PCManagement.Domain<br/>Entities · Enums"]
    INF["PCManagement.Infrastructure<br/>EF Core · Repositories · Excel/CSV/PDF · Backup"]
    DL["PCManagement.DuLieu<br/>95 linh kiện và ảnh (nạp nhanh)"]
    TST["PCManagement.Tests<br/>xUnit"]

    WPF --> APP
    WPF -. "chỉ App.xaml.cs (đăng ký DI)" .-> INF
    APP --> DOM
    INF --> APP
    INF --> DOM
    DL --> APP
    INF -. "mở file .dll lúc chạy" .-> DL
    TST --> APP
    TST --> DOM
    TST --> INF
```

**Quy tắc tham chiếu (Project Reference) – không được làm khác:**

| Project | Được tham chiếu tới | Tuyệt đối KHÔNG tham chiếu |
|---|---|---|
| Domain | (không gì cả) | mọi project khác, EF Core, WPF |
| Application | Domain | Infrastructure, WPF, EF Core |
| Infrastructure | Application, Domain | WPF, DuLieu |
| DuLieu | Application, Domain | Infrastructure, WPF |
| WPF | Application, Infrastructure, Domain | – |
| Tests | Domain, Application, Infrastructure, DuLieu | WPF |

⇒ Không có phụ thuộc vòng. Nếu Visual Studio báo "circular dependency" tức là ai đó đã thêm sai reference.

**NuGet theo project:**

| Project | Gói |
|---|---|
| Domain | – |
| Application | `Microsoft.Extensions.DependencyInjection.Abstractions` 8.x |
| Infrastructure | `Microsoft.EntityFrameworkCore.SqlServer` 8.x, `Microsoft.EntityFrameworkCore.Tools` 8.x, `Microsoft.EntityFrameworkCore.Design` 8.x, `ClosedXML`, `CsvHelper`, `ExcelDataReader` + `ExcelDataReader.DataSet` (cho .xls), `QuestPDF`, `Microsoft.Extensions.Configuration.Json` 8.x |
| WPF | `CommunityToolkit.Mvvm` 8.x, `Microsoft.Extensions.Hosting` 8.x, `Microsoft.EntityFrameworkCore.Design` 8.x |
| Tests | `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, `Moq` (hoặc `NSubstitute`), `FluentAssertions` (tùy chọn), `Microsoft.EntityFrameworkCore.InMemory` 8.x |

> Mọi gói `Microsoft.*` phải cùng **major 8** để tránh xung đột phiên bản. Version cụ thể được chốt trong `Directory.Packages.props` (Central Package Management) – chỉ Integrator sửa file này.

---

## 3. Cây thư mục đầy đủ

```
PCManagement/                                  ← thư mục gốc repo GitHub
├── .github/
│   ├── pull_request_template.md
│   └── workflows/build.yml                    ← CI: build + test mỗi PR (tùy chọn)
├── docs/
│   ├── huong-dan/                             ← cài đặt, dùng nhiều máy
│   ├── thiet-ke/ThietKeKienTruc.md            ← file này, kèm so-do/ (Class, Use Case, Activity)
│   ├── thiet-ke/ThuatToanDeXuat.md            ← thuật toán đề xuất cấu hình từ V3
│   ├── kiem-thu/                              ← kịch bản, du-lieu-mau/ (báo giá NPP mẫu để test nhập)
│   └── phien-ban/                             ← so sánh từng phiên bản với V1
├── database/
│   ├── 01_CreateDatabase.sql                  ← script tham khảo (nguồn chuẩn là Migration)
│   ├── 02_TaoTaiKhoanNhanVien.sql             ← tài khoản SQL cho máy nhân viên
│   └── 03_ChuCuaHangQuenMatKhau.sql
├── .gitignore                                 ← mẫu "VisualStudio" của GitHub
├── .editorconfig                              ← quy tắc format chung
├── Directory.Build.props                      ← TargetFramework, Nullable, LangVersion chung
├── Directory.Packages.props                   ← version NuGet chung
├── README.md
├── PCManagement.sln
│
├── src/
│   ├── PCManagement.Domain/
│   │   ├── Common/
│   │   │   └── HangSo.cs                      ← hằng số (mã nhóm "CPU","VGA"…)
│   │   ├── Enums/
│   │   │   ├── MucCauHinh.cs                  ← ToiThieu, KhuyenNghi, CaoCap
│   │   │   ├── MucDoLoi.cs                    ← Hop, CanhBao, Loi (xanh/vàng/đỏ)
│   │   │   ├── TrangThaiBaoGia.cs
│   │   │   ├── LoaiRAM.cs, FormFactor.cs, GiaoTiepOCung.cs
│   │   │   └── VaiTro.cs
│   │   └── Entities/
│   │       ├── Catalog/                       ← LinhKien + 8 lớp con + danh mục
│   │       │   ├── LinhKien.cs
│   │       │   ├── CPU.cs, Mainboard.cs, RAM.cs, VGA.cs
│   │       │   ├── OCung.cs, PSU.cs, CaseMayTinh.cs, TanNhiet.cs
│   │       │   ├── NhomLinhKien.cs, Hang.cs, Socket.cs
│   │       │   ├── TanNhietSocket.cs          ← bảng nối n-n
│   │       │   ├── ChipsetDoiCPU.cs
│   │       │   └── LichSuGia.cs
│   │       ├── Recommendation/
│   │       │   ├── HoSoNhuCau.cs, PhanBoNganSach.cs, PhanMem.cs
│   │       ├── Quotation/
│   │       │   ├── BaoGia.cs, ChiTietBaoGia.cs, KhachHang.cs
│   │       ├── Import/
│   │       │   ├── NhaPhanPhoi.cs, LanNhapFile.cs
│   │       └── HeThong/                       ← (không đặt tên "System" để tránh trùng namespace .NET)
│   │           ├── NguoiDung.cs, CaiDat.cs
│   │
│   ├── PCManagement.Application/
│   │   ├── Common/
│   │   │   ├── Abstractions/
│   │   │   │   ├── IRepository.cs             ← repository generic
│   │   │   │   ├── INguoiDungHienTai.cs
│   │   │   │   ├── IDialogService.cs          ← hộp thoại (cài ở WPF)
│   │   │   │   └── IFilePickerService.cs
│   │   │   ├── Exceptions/
│   │   │   │   ├── BusinessException.cs
│   │   │   │   ├── NotFoundException.cs
│   │   │   │   └── ValidationException.cs
│   │   │   └── Results/KetQua.cs              ← Result<T> trả về từ service
│   │   ├── Catalog/
│   │   │   ├── Abstractions/ ILinhKienRepository.cs, ILinhKienService.cs, IDanhMucService.cs
│   │   │   ├── Dtos/ LinhKienDto.cs, BoLocLinhKien.cs, LinhKienChiTietDto.cs
│   │   │   ├── Services/ LinhKienService.cs, DanhMucService.cs
│   │   │   └── CatalogModule.cs               ← AddCatalogApplication()
│   │   ├── Compatibility/
│   │   │   ├── Abstractions/ ICompatibilityRule.cs, ICompatibilityEngine.cs
│   │   │   ├── Models/ CauHinh.cs, KetQuaKiemTra.cs, BoiCanhKiemTra.cs
│   │   │   ├── Rules/
│   │   │   │   ├── R1_SocketRule.cs
│   │   │   │   ├── R2_ChipsetBiosRule.cs
│   │   │   │   ├── R3_LoaiRamRule.cs
│   │   │   │   ├── R4_KheVaDungLuongRamRule.cs
│   │   │   │   ├── R5_CongSuatNguonRule.cs
│   │   │   │   ├── R6_KichThuocCaseRule.cs
│   │   │   │   ├── R7_TanNhietSocketRule.cs
│   │   │   │   ├── R8_LuuTruRule.cs
│   │   │   │   └── R9_CanBangRule.cs
│   │   │   ├── CompatibilityEngine.cs
│   │   │   └── CompatibilityModule.cs
│   │   ├── Recommendation/
│   │   │   ├── Abstractions/ IRecommendationService.cs, IHoSoNhuCauService.cs
│   │   │   ├── Dtos/ YeuCauDeXuat.cs, KetQuaDeXuat.cs, SoSanhCauHinhDto.cs
│   │   │   ├── Services/
│   │   │   │   ├── RecommendationService.cs   ← điều phối 3 mức
│   │   │   │   ├── BoChonLinhKien.cs          ← tìm bộ rẻ nhất, bộ mạnh nhất, rồi nâng cấp
│   │   │   │   ├── BoTinhYeuCau.cs            ← gộp yêu cầu hồ sơ + phần mềm
│   │   │   │   └── HoSoNhuCauService.cs
│   │   │   └── RecommendationModule.cs
│   │   ├── Quotation/
│   │   │   ├── Abstractions/ IBaoGiaService.cs, IBaoGiaRepository.cs,
│   │   │   │                 IPdfExporter.cs, IExcelExporter.cs
│   │   │   ├── Dtos/ BaoGiaDto.cs, DongBaoGiaDto.cs, ThongTinCuaHangDto.cs
│   │   │   ├── Services/ BaoGiaService.cs, BoTinhTien.cs
│   │   │   └── QuotationModule.cs
│   │   ├── Import/
│   │   │   ├── Abstractions/ IImportService.cs, IFileReader.cs (đọc thô thành bảng)
│   │   │   ├── Models/ BangDuLieuTho.cs, AnhXaCot.cs, DongXemTruoc.cs, LoaiThayDoi.cs
│   │   │   ├── Services/ ImportService.cs, BoGhepTrung.cs, BoKiemTraDong.cs
│   │   │   └── ImportModule.cs
│   │   └── Settings/
│   │       ├── Abstractions/ ICaiDatService.cs, IBackupService.cs, IAuthService.cs
│   │       ├── Dtos/ CaiDatCuaHangDto.cs, DashboardDto.cs
│   │       ├── Services/ CaiDatService.cs, DashboardService.cs, AuthService.cs
│   │       └── SettingsModule.cs
│   │
│   ├── PCManagement.Infrastructure/
│   │   ├── Persistence/                       ← ★ chỉ Database Lead
│   │   │   ├── AppDbContext.cs
│   │   │   ├── DesignTimeDbContextFactory.cs  ← để chạy Add-Migration
│   │   │   ├── Configurations/                ← 1 file/Entity
│   │   │   │   ├── Catalog/ LinhKienConfiguration.cs, CPUConfiguration.cs, …
│   │   │   │   ├── Recommendation/ …
│   │   │   │   ├── Quotation/ …
│   │   │   │   ├── Import/ …
│   │   │   │   └── HeThong/ …
│   │   │   ├── Migrations/                    ← sinh tự động, KHÔNG sửa tay
│   │   │   ├── Seed/ DataSeeder.cs, BangChipset.cs   ← danh mục nền của CSDL trống
│   │   │   │         TimGoiDuLieu.cs, DuLieuCoSanService.cs   ← nạp nhanh từ PCManagement.DuLieu.dll
│   │   │   └── DatabaseInitializer.cs          ← migrate + seed, chỉ chạy trên máy chủ
│   │   ├── KetNoi/                            ← vai trò của máy, tìm và bật SQL Server
│   │   │   ├── MoDuLieu.cs                    ← các bước khi mở phần mềm: hỏi vai trò rồi mới tạo
│   │   │   ├── CauHinhKetNoi.cs, TuDongKetNoi.cs, LoiKetNoi.cs
│   │   ├── GoCaiDat/ GoCaiDatService.cs, DonMay.cs
│   │   ├── Repositories/
│   │   │   ├── Repository.cs                  ← generic (Database Lead)
│   │   │   ├── Catalog/ LinhKienRepository.cs
│   │   │   ├── Quotation/ BaoGiaRepository.cs
│   │   │   └── …
│   │   ├── Import/ ExcelFileReader.cs, XlsFileReader.cs, CsvFileReader.cs
│   │   ├── Export/ QuestPdfBaoGiaExporter.cs, ClosedXmlBaoGiaExporter.cs
│   │   ├── Backup/ SqlServerBackupService.cs
│   │   ├── Storage/ ImageStorageService.cs    ← lưu ảnh vào %AppData%\PCManagement\Images
│   │   └── DependencyInjection.cs             ← AddInfrastructure(config)
│   │
│   ├── PCManagement.DuLieu/                   ← ra PCManagement.DuLieu.dll, nằm cạnh file exe
│   │   ├── DanhSachLinhKien.cs, GoiDuLieu.cs
│   │   └── Anh/                               ← ảnh linh kiện, nhúng vào .dll
│   │
│   └── PCManagement.WPF/
│       ├── App.xaml / App.xaml.cs             ← ★ Integrator: Host, DI, khởi động
│       ├── appsettings.json                   ← connection string mặc định (LocalDB)
│       ├── appsettings.Local.json             ← máy riêng, bị .gitignore
│       ├── Assets/ Images/, Icons/, Fonts/
│       ├── Resources/                         ← ★ Integrator (UI Lead)
│       │   ├── Colors.xaml, Typography.xaml
│       │   ├── Styles/ ButtonStyles.xaml, DataGridStyles.xaml, CardStyles.xaml
│       │   └── Converters.xaml
│       ├── Converters/                        ← BoolToVisibility, MucDoLoiToBrush, TienTeConverter
│       ├── Controls/                          ← UserControl dùng chung: TheLinhKien, BieuTuongTuongThich
│       ├── Services/                          ← cài đặt dịch vụ thuộc UI
│       │   ├── NavigationService.cs, DialogService.cs, FilePickerService.cs
│       ├── Shell/
│       │   ├── MainWindow.xaml(.cs)           ← sidebar + vùng nội dung
│       │   ├── MainViewModel.cs
│       │   ├── LoginWindow.xaml(.cs), LoginViewModel.cs
│       │   ├── KhoiDongWindow.xaml            ← hỏi máy chủ hay máy nhân viên
│       │   ├── KetNoiWindow.xaml, GoCaiDatWindow.xaml
│       ├── Features/
│       │   ├── Dashboard/ DashboardView.xaml, DashboardViewModel.cs
│       │   ├── Catalog/
│       │   │   ├── Views/ LinhKienListView.xaml, LinhKienEditView.xaml, LinhKienDetailView.xaml
│       │   │   ├── ViewModels/ LinhKienListViewModel.cs, LinhKienEditViewModel.cs, LinhKienDetailViewModel.cs
│       │   │   └── CatalogUiModule.cs
│       │   ├── Advisor/                       ← Tư vấn cấu hình (Recommendation + Compatibility)
│       │   │   ├── Views/ TuVanCauHinhView.xaml, ChonLinhKienDialog.xaml, GhepThuCongView.xaml
│       │   │   ├── ViewModels/ TuVanCauHinhViewModel.cs, CotCauHinhViewModel.cs, GhepThuCongViewModel.cs
│       │   │   └── AdvisorUiModule.cs
│       │   ├── Quotation/
│       │   │   ├── Views/ BaoGiaEditView.xaml, LichSuBaoGiaView.xaml, XemTruocInView.xaml
│       │   │   ├── ViewModels/ BaoGiaEditViewModel.cs, LichSuBaoGiaViewModel.cs
│       │   │   └── QuotationUiModule.cs
│       │   ├── Import/
│       │   │   ├── Views/ ImportWizardView.xaml, Buoc1ChonFile.xaml … Buoc5XacNhan.xaml
│       │   │   ├── ViewModels/ ImportWizardViewModel.cs
│       │   │   └── ImportUiModule.cs
│       │   └── Settings/
│       │       ├── Views/ CaiDatView.xaml, HoSoNhuCauView.xaml, SaoLuuView.xaml
│       │       ├── ViewModels/ CaiDatViewModel.cs, HoSoNhuCauViewModel.cs, SaoLuuViewModel.cs
│       │       └── SettingsUiModule.cs
│       └── PCManagement.WPF.csproj
│
└── tests/
    └── PCManagement.Tests/
        ├── Catalog/ LinhKienServiceTests.cs
        ├── Compatibility/ R1_SocketRuleTests.cs … R9_CanBangRuleTests.cs, CompatibilityEngineTests.cs
        ├── Recommendation/ RecommendationServiceTests.cs, BoChonLinhKienTests.cs
        ├── Quotation/ BoTinhTienTests.cs, BaoGiaServiceTests.cs
        ├── Import/ BoGhepTrungTests.cs, CsvFileReaderTests.cs
        ├── Infrastructure/ LinhKienRepositoryTests.cs (EF InMemory)
        └── TestData/ LinhKienMau.cs (builder tạo dữ liệu giả), files/
```

> Trong Visual Studio, `src` và `tests` là **Solution Folder** (chuột phải Solution → Add → New Solution Folder) *và* là thư mục thật trên ổ đĩa (chọn đúng đường dẫn khi Add New Project).

---

## 4. Giải thích chức năng từng folder

Ký hiệu vai trò (chi tiết ở mục 5): **LEAD** = Tech Lead/Integrator, **DB** = Database Lead, **CAT** = Danh mục, **CMP** = Tương thích, **REC** = Đề xuất, **QUO** = Báo giá, **IMP** = Nhập dữ liệu, **UI** = Giao diện/Cài đặt.

| Folder | Dùng làm gì | File đặt ở đây | Module | Người làm |
|---|---|---|---|---|
| `.github/` | Mẫu PR, CI build/test | `pull_request_template.md`, `build.yml` | Chung | LEAD |
| `docs/` | Tài liệu, sơ đồ, file NPP mẫu | `.md`, `.drawio`, `.png`, `.xlsx` | Chung | Ai cũng được thêm, mỗi người file riêng |
| `database/` | Script SQL tham khảo, seed để nộp báo cáo | `01_CreateDatabase.sql` | Dữ liệu | DB |
| `Domain/Enums` | Kiểu liệt kê dùng chung | `MucCauHinh.cs`… | Chung | DB (chốt ở GĐ1) |
| `Domain/Entities/Catalog` | Lớp `LinhKien` và 8 lớp con, danh mục, lịch sử giá | 1 class/file | Danh mục + Dữ liệu | DB |
| `Domain/Entities/Recommendation` | Hồ sơ nhu cầu, phân bổ ngân sách, phần mềm | `HoSoNhuCau.cs`… | Đề xuất | DB (REC góp ý) |
| `Domain/Entities/Quotation` | Báo giá, chi tiết, khách hàng | `BaoGia.cs`… | Báo giá | DB (QUO góp ý) |
| `Domain/Entities/Import` | Nhà phân phối, lần nhập file | | Nhập dữ liệu | DB (IMP góp ý) |
| `Domain/Entities/HeThong` | Người dùng, cài đặt key-value | | Cài đặt | DB |
| `Application/Common` | Interface hạ tầng chung, Exception, Result | `IRepository.cs`, `BusinessException.cs` | Chung | LEAD + DB |
| `Application/<Module>/Abstractions` | **Hợp đồng (interface) của module** – thứ module khác được phép gọi | `I*Service.cs`, `I*Repository.cs` | Theo module | Chủ module (chốt ở GĐ1, đổi phải qua PR có LEAD duyệt) |
| `Application/<Module>/Dtos` hoặc `Models` | Dữ liệu trao đổi với UI (không đưa Entity EF lên UI) | `*Dto.cs` | Theo module | Chủ module |
| `Application/<Module>/Services` | Code nghiệp vụ thật | `*Service.cs` | Theo module | Chủ module |
| `Application/Compatibility/Rules` | Mỗi quy tắc 1 class implement `ICompatibilityRule` | `R1…R9` | Tương thích | CMP |
| `Application/<Module>/<Module>Module.cs` | Đăng ký DI của module | `AddCatalogApplication()` | Theo module | Chủ module |
| `Infrastructure/Persistence` | DbContext, cấu hình EF, Migration, Seed | | Dữ liệu | **Chỉ DB** |
| `Infrastructure/Repositories/<Module>` | Cài đặt repository bằng EF | `LinhKienRepository.cs` | Theo module | DB viết generic; chủ module viết truy vấn đặc thù |
| `Infrastructure/Import` | Đọc file `.xlsx/.xls/.csv` thành bảng thô | `ExcelFileReader.cs` | Nhập dữ liệu | IMP |
| `Infrastructure/Export` | Xuất PDF/Excel báo giá | `QuestPdfBaoGiaExporter.cs` | Báo giá | QUO |
| `Infrastructure/Backup` | Sao lưu SQL Server + ảnh | `SqlServerBackupService.cs` | Cài đặt | UI |
| `Infrastructure/Storage` | Lưu/đọc file ảnh linh kiện | `ImageStorageService.cs` | Danh mục | CAT |
| `WPF/App.xaml(.cs)` | Khởi tạo Host, DI, migrate DB, mở cửa sổ | | Chung | **Chỉ LEAD** |
| `WPF/Resources` | Màu, font, style dùng chung | `.xaml` ResourceDictionary | Giao diện | **Chỉ UI/LEAD** |
| `WPF/Converters`, `WPF/Controls` | Converter và UserControl dùng chung | | Giao diện | UI (người khác thêm file mới, không sửa file người khác) |
| `WPF/Services` | Điều hướng, hộp thoại, chọn file | `NavigationService.cs` | Giao diện | LEAD |
| `WPF/Shell` | Cửa sổ chính, sidebar, đăng nhập | `MainWindow.xaml` | Giao diện | **Chỉ LEAD/UI** |
| `WPF/Features/<Module>/Views` | Giao diện XAML; `.xaml.cs` chỉ có `InitializeComponent()` | | Theo module | Chủ module |
| `WPF/Features/<Module>/ViewModels` | Trạng thái màn hình + `[RelayCommand]` gọi service | | Theo module | Chủ module |
| `WPF/Features/Advisor` | Màn "Tư vấn cấu hình": 3 cột, đổi linh kiện, icon xanh/vàng/đỏ, ghép thủ công | | Đề xuất + Tương thích | REC (màn chính), CMP (màn ghép thủ công) |
| `tests/PCManagement.Tests/<Module>` | Unit test của module | `*Tests.cs` | Theo module | Chủ module |

---

## 5. Bảng phân công thành viên

### 5.1. Sáu vai trò

#### Vai trò 1 – LEAD: Tech Lead · Integrator · Shell UI
| Mục | Nội dung |
|---|---|
| Module | Khung ứng dụng, Dashboard, Sidebar, Đăng nhập, tích hợp |
| Folder được làm | `/.github`, `Directory.*.props`, `.editorconfig`, `README.md`, `WPF/App.xaml*`, `WPF/Shell`, `WPF/Services`, `WPF/Features/Dashboard`, `Application/Common` (cùng DB) |
| File cần tạo | `PCManagement.sln`, 5 `.csproj`, `App.xaml.cs` (Host + DI), `MainWindow.xaml`, `MainViewModel.cs`, `NavigationService.cs`, `DialogService.cs`, `DashboardView/ViewModel`, `LoginWindow`, `build.yml` |
| Chức năng | Tạo solution & repo; sidebar 5 mục + Dashboard; điều hướng ViewModel-first; đăng ký DI cho 6 module; review & merge mọi PR vào `develop`; release lên `main` |
| Input | Interface các module, View/ViewModel của các module |
| Output | Ứng dụng chạy được, điều hướng đủ màn hình; bản release |
| Phối hợp | Tất cả |
| Nghiệm thu | Clone mới → F5 chạy được ngay; sidebar chuyển đủ màn; build CI xanh; `develop` luôn build được |

#### Vai trò 2 – DB: Database Lead
| Mục | Nội dung |
|---|---|
| Module | Quản lý dữ liệu & CSDL |
| Folder | `Domain/**`, `Infrastructure/Persistence/**`, `Infrastructure/Repositories/Repository.cs`, `database/` |
| File | Toàn bộ Entity, Enum, `AppDbContext.cs`, `*Configuration.cs`, `DesignTimeDbContextFactory.cs`, Migration, `DataSeeder.cs`, `seed-linhkien.json` (≥ 10 linh kiện/nhóm), `01_CreateDatabase.sql` |
| Chức năng | Thiết kế bảng/quan hệ/index; migration; seed dữ liệu mẫu; repository generic (IDbContextFactory); hướng dẫn mọi người cấu hình connection string |
| Input | Class Diagram, yêu cầu thêm cột từ các module (qua Issue) |
| Output | DB `PCComponentDB` tạo được bằng `Update-Database`; dữ liệu mẫu đủ để đề xuất ra 3 cấu hình |
| Phối hợp | Tất cả (là "cửa" duy nhất đổi schema) |
| Nghiệm thu | Máy trắng chạy `Update-Database` thành công; ERD khớp DB; test repository pass; không có 2 migration song song |

#### Vai trò 3 – CAT: Quản lý danh mục linh kiện
| Mục | Nội dung |
|---|---|
| Folder | `Application/Catalog`, `Infrastructure/Repositories/Catalog`, `Infrastructure/Storage`, `WPF/Features/Catalog`, `tests/.../Catalog` |
| File | `ILinhKienService`, `LinhKienService`, `IDanhMucService`, `LinhKienRepository`, `LinhKienListView` (lưới thẻ ↔ bảng), `LinhKienEditView` (form động theo nhóm), `LinhKienDetailView` (thông số + lịch sử giá), `TheLinhKien` UserControl |
| Chức năng | Thêm/sửa/ẩn (không xóa cứng), nhân bản, tìm theo tên/mã, cây nhóm bên trái, bộ lọc theo nhóm (hãng, socket, dung lượng, khoảng giá), đổi chế độ thẻ/bảng, upload ảnh, ghi `LichSuGia` khi sửa giá tay |
| Input | Entity + repository (DB) |
| Output | `ILinhKienService` cho REC, CMP, QUO, IMP dùng (`LayTheoNhomAsync`, `TimKiemAsync`, `CapNhatGiaAsync`…) |
| Phối hợp | DB, IMP (cập nhật giá), REC (lấy danh sách ứng viên) |
| Nghiệm thu | CRUD đủ 9 nhóm; ẩn xong không hiện trong tư vấn; tìm < 1s với 1.000 bản ghi; test service pass |

#### Vai trò 4 – CMP: Kiểm tra tương thích
| Mục | Nội dung |
|---|---|
| Folder | `Application/Compatibility`, `WPF/Features/Advisor/*GhepThuCong*`, `WPF/Controls/BieuTuongTuongThich.xaml`, `tests/.../Compatibility` |
| File | `ICompatibilityRule`, `ICompatibilityEngine`, `CauHinh`, `KetQuaKiemTra`, 9 class `R1…R9`, `CompatibilityEngine`, màn ghép cấu hình thủ công |
| Chức năng | 9 quy tắc (Socket, Chipset/BIOS, Loại RAM, Khe & dung lượng RAM, Công suất & đầu cấp nguồn, Kích thước Case, Tản nhiệt–socket, Lưu trữ, Cân bằng/iGPU); trả về danh sách lỗi đỏ/cảnh báo vàng + lý do |
| Input | `CauHinh` (các linh kiện đã chọn), `HeSoDuPhongNguon` (Cài đặt), bảng `ChipsetDoiCPU` |
| Output | `List<KetQuaKiemTra>` → REC và UI dùng |
| Phối hợp | REC (gọi engine trong thuật toán), DB (cột thông số kỹ thuật) |
| Nghiệm thu | Mỗi quy tắc ≥ 3 test (hợp lệ / lỗi / biên) → tổng ≥ 27 test pass; chọn sai socket/RAM báo đúng lỗi; thêm quy tắc mới chỉ cần thêm 1 class |

#### Vai trò 5 – REC: Đề xuất cấu hình tự động
| Mục | Nội dung |
|---|---|
| Folder | `Application/Recommendation`, `WPF/Features/Advisor` (trừ ghép thủ công), `tests/.../Recommendation` |
| File | `IRecommendationService`, `RecommendationService`, `BoChonLinhKien`, `BoTinhYeuCau`, `IHoSoNhuCauService`, `TuVanCauHinhView/ViewModel`, `CotCauHinhViewModel`, `ChonLinhKienDialog` |
| Chức năng | Nhập ngân sách + nhu cầu + phần mềm; thuật toán mục 3.2; 3 mức (Tối thiểu / Khuyến nghị / Cao cấp +25–40%); hiển thị chênh lệch giá & linh kiện thay đổi; ngân sách thấp → báo số tiền thiếu + cấu hình rẻ nhất; đổi linh kiện → kiểm tra lại & cập nhật tổng tiền; nút "Tạo báo giá" |
| Input | `YeuCauDeXuat { NganSach, MaHoSo, DanhSachMaPhanMem }` |
| Output | `KetQuaDeXuat { 3 x CauHinh, DuNganSach, SoTienThieu }` → chuyển `CauHinh` sang QUO |
| Phối hợp | CMP (engine), CAT (ứng viên), QUO (tạo báo giá), UI (hồ sơ nhu cầu) |
| Nghiệm thu | Với dữ liệu seed: 5 hồ sơ × 3 mức ngân sách đều ra cấu hình **không có lỗi đỏ** và ≤ ngân sách (mức Khuyến nghị); ngân sách thấp báo đúng số tiền thiếu; chạy < 3s |

#### Vai trò 6 – QUO + IMP: Báo giá & Nhập dữ liệu (có thể tách 2 người)
| Mục | Báo giá (QUO) | Nhập dữ liệu (IMP) |
|---|---|---|
| Folder | `Application/Quotation`, `Infrastructure/Export`, `Infrastructure/Repositories/Quotation`, `WPF/Features/Quotation`, `tests/.../Quotation` | `Application/Import`, `Infrastructure/Import`, `WPF/Features/Import`, `tests/.../Import` |
| File | `IBaoGiaService`, `BaoGiaService`, `BoTinhTien`, `IPdfExporter`, `IExcelExporter`, `QuestPdfBaoGiaExporter`, `ClosedXmlBaoGiaExporter`, `BaoGiaEditView`, `LichSuBaoGiaView`, `XemTruocInView` | `IImportService`, `IFileReader`, `ImportService`, `BoGhepTrung`, `BoKiemTraDong`, `ExcelFileReader`, `XlsFileReader`, `CsvFileReader`, `ImportWizardView` + 5 bước |
| Chức năng | Tạo báo giá từ cấu hình; thông tin khách/cửa hàng/ngày/hiệu lực/chiết khấu/VAT/ghi chú; sửa số lượng; tính tiền; xem trước in; xuất PDF/Excel; lịch sử: tìm, mở lại, sửa, nhân bản, đổi trạng thái "Đã chốt" | Chọn file + NPP; ánh xạ cột (lưu mẫu ánh xạ theo NPP); ghép trùng theo PartNumber → Mã → Tên; xem trước (Mới / Đổi giá / Không đổi / Lỗi); xác nhận mới ghi; ghi `LichSuGia` + `LanNhapFile` |
| Input | `CauHinh` từ REC, `KhachHang`, `CaiDat` | File `.xlsx/.xls/.csv` |
| Output | `BaoGia` trong DB, file `.pdf`, `.xlsx` | Linh kiện mới/giá mới trong DB |
| Phối hợp | REC, UI (thông tin cửa hàng, logo) | CAT, DB |
| Nghiệm thu | Tổng tiền đúng (test), PDF có logo & tiếng Việt không lỗi font, Excel mở được; mở lại báo giá cũ đúng dữ liệu | File NPP mẫu 200 dòng nhập < 5s, giao diện không đơ; không ghi gì khi bấm Hủy; trùng mã không tạo bản ghi mới |

#### Vai trò phụ – UI: Cài đặt & giao diện chung (giao cho LEAD hoặc người nhẹ việc nhất)
| Mục | Nội dung |
|---|---|
| Folder | `WPF/Resources`, `WPF/Converters`, `WPF/Features/Settings`, `Application/Settings`, `Infrastructure/Backup` |
| Chức năng | Theme/style chung; Cài đặt: thông tin cửa hàng (logo, địa chỉ in báo giá), hồ sơ nhu cầu + tỷ trọng phân bổ (kiểm tổng = 100%), phần mềm, tỷ lệ mức Cao cấp, hệ số dự phòng nguồn, VAT; Sao lưu/Khôi phục |
| Nghiệm thu | Thêm nhu cầu mới không sửa code mà vẫn đề xuất được; sao lưu tạo 1 file `.zip` (dữ liệu + ảnh), khôi phục được |

### 5.2. Gộp vai trò theo số người

| Số người | Thành viên A | B | C | D | E | F |
|---|---|---|---|---|---|---|
| **4 (nhóm hiện tại)** | LEAD + UI/Cài đặt | DB + CAT | CMP + REC | QUO + IMP | – | – |
| 5 | LEAD + UI | DB + CAT | CMP + REC | QUO | IMP | – |
| 6 | LEAD + UI | DB | CAT | CMP + REC | QUO | IMP |

> Với nhóm 4 người: B làm DB + Danh mục vì Danh mục bám sát cấu trúc bảng nhất; C làm Tương thích + Đề xuất vì thuật toán đề xuất gọi trực tiếp engine tương thích. Nhóm tự điền tên vào cột A–D theo thế mạnh (người chắc Git nhất nên làm A).

### 5.3. Quy tắc "một file – một chủ"

- File có ★ ở mục 3 chỉ chủ sở hữu sửa. Người khác cần thay đổi → mở **GitHub Issue** hoặc nhắn chủ file.
- Cần thêm cột/bảng → tạo Issue gắn nhãn `database`, DB thêm vào Entity + Migration, merge vào `develop`, mọi người kéo về.
- Cần thêm mục DI → thêm vào file `XxxModule.cs` của mình (đã được gọi sẵn trong `App.xaml.cs`).
- Cần thêm màn hình vào sidebar → báo LEAD (chỉ có 5 mục cố định nên hầu như không phát sinh).

---

## 6. Thiết kế database SQL Server

### 6.1. Thông tin chung
- **Tên database:** `PCComponentDB`
- **Collation:** `Vietnamese_CI_AS` (tìm kiếm tiếng Việt không phân biệt hoa thường)
- **Kế thừa** `LinhKien` → 8 lớp con: **Table-Per-Type (TPT)** – bảng `LinhKien` chứa thông tin chung, mỗi bảng con có khóa chính đồng thời là khóa ngoại tới `LinhKien` (quan hệ **1-1**). Màn hình & phụ kiện chỉ nằm ở bảng `LinhKien` (đúng ghi chú Class Diagram).
- Tiền: `DECIMAL(18,0)` (VNĐ không có phần lẻ). Tỷ lệ: `DECIMAL(5,2)`.
- Khóa chính dạng mã `NVARCHAR(20)` theo Class Diagram (`LK0001`, `BG2026120001`…); bảng log dùng `INT IDENTITY`.

### 6.2. Danh sách bảng

| Nhóm | Bảng | Mục đích |
|---|---|---|
| Danh mục | `NhomLinhKien`, `Hang`, `Socket`, `LinhKien`, `CPU`, `Mainboard`, `RAM`, `VGA`, `OCung`, `PSU`, `CaseMayTinh`, `TanNhiet`, `TanNhiet_Socket`, `ChipsetDoiCPU` | Kho linh kiện và thông số phục vụ tương thích |
| Đề xuất | `HoSoNhuCau`, `PhanBoNganSach`, `PhanMem` | Dữ liệu thuật toán đề xuất (chỉnh được, không sửa code) |
| Báo giá | `KhachHang`, `BaoGia`, `ChiTietBaoGia` | Báo giá và lịch sử báo giá |
| Nhập dữ liệu | `NhaPhanPhoi`, `LanNhapFile`, `LichSuGia` | Nhập file NPP, lịch sử thay đổi giá |
| Hệ thống | `NguoiDung`, `CaiDat`, `AnhLuuTru` | Đăng nhập, cấu hình cửa hàng, ảnh dùng chung cho nhiều máy |

### 6.3. Quan hệ

| Quan hệ | Loại |
|---|---|
| `LinhKien` – `CPU`/`Mainboard`/`RAM`/`VGA`/`OCung`/`PSU`/`CaseMayTinh`/`TanNhiet` | 1 – 1 (kế thừa TPT) |
| `NhomLinhKien` – `LinhKien` | 1 – n |
| `Hang` – `LinhKien` | 1 – n |
| `Socket` – `CPU`, `Socket` – `Mainboard` | 1 – n |
| `TanNhiet` – `Socket` (qua `TanNhiet_Socket`) | **n – n** |
| `HoSoNhuCau` – `PhanBoNganSach` – `NhomLinhKien` | `HoSoNhuCau` n – n `NhomLinhKien`, bảng nối có dữ liệu `TyLe` |
| `KhachHang` – `BaoGia` | 1 – n |
| `NguoiDung` – `BaoGia` / `LanNhapFile` / `LichSuGia` | 1 – n |
| `HoSoNhuCau` – `BaoGia` | 1 – n (tùy chọn) |
| `BaoGia` – `LinhKien` (qua `ChiTietBaoGia`) | **n – n** |
| `LinhKien` – `LichSuGia` | 1 – n |
| `NhaPhanPhoi` – `LanNhapFile` | 1 – n |
| `LanNhapFile` – `LichSuGia` | 1 – n (tùy chọn; giá sửa tay thì NULL) |
| `LinhKien.Anh` – `AnhLuuTru.TenFile` | Tham chiếu theo tên file, **không có khóa ngoại** |

### 6.4. ERD

```mermaid
erDiagram
    NhomLinhKien ||--o{ LinhKien : "phân loại"
    Hang ||--o{ LinhKien : "sản xuất"
    LinhKien ||--o| CPU : "là"
    LinhKien ||--o| Mainboard : "là"
    LinhKien ||--o| RAM : "là"
    LinhKien ||--o| VGA : "là"
    LinhKien ||--o| OCung : "là"
    LinhKien ||--o| PSU : "là"
    LinhKien ||--o| CaseMayTinh : "là"
    LinhKien ||--o| TanNhiet : "là"
    Socket ||--o{ CPU : ""
    Socket ||--o{ Mainboard : ""
    TanNhiet ||--o{ TanNhiet_Socket : ""
    Socket ||--o{ TanNhiet_Socket : ""
    HoSoNhuCau ||--o{ PhanBoNganSach : ""
    NhomLinhKien ||--o{ PhanBoNganSach : ""
    KhachHang ||--o{ BaoGia : ""
    NguoiDung ||--o{ BaoGia : "lập"
    HoSoNhuCau |o--o{ BaoGia : "theo"
    BaoGia ||--|{ ChiTietBaoGia : "gồm"
    LinhKien ||--o{ ChiTietBaoGia : ""
    LinhKien ||--o{ LichSuGia : ""
    NguoiDung ||--o{ LichSuGia : ""
    NhaPhanPhoi ||--o{ LanNhapFile : ""
    NguoiDung ||--o{ LanNhapFile : "thực hiện"
    LanNhapFile |o--o{ LichSuGia : ""
    AnhLuuTru |o..o{ LinhKien : "theo tên file, không FK"
```

### 6.5. SQL CREATE TABLE

> Đây là script **tham khảo** để nộp báo cáo và để đối chiếu. Trong code, DB được tạo bằng **EF Core Migration** (mục 6.7) – hai bên phải khớp nhau, DB Lead chịu trách nhiệm.

```sql
CREATE DATABASE PCComponentDB COLLATE Vietnamese_CI_AS;
GO
USE PCComponentDB;
GO

/* ===================== DANH MỤC ===================== */
CREATE TABLE NhomLinhKien (
    MaNhom              NVARCHAR(20)  NOT NULL PRIMARY KEY,   -- CPU, MAIN, RAM, VGA, OCUNG, PSU, CASE, TANNHIET, MANHINH, PHUKIEN
    TenNhom             NVARCHAR(100) NOT NULL,
    CoKiemTraTuongThich BIT           NOT NULL DEFAULT 1,
    ThuTu               INT           NOT NULL DEFAULT 0
);

CREATE TABLE Hang (
    MaHang  NVARCHAR(20)  NOT NULL PRIMARY KEY,
    TenHang NVARCHAR(100) NOT NULL UNIQUE
);

CREATE TABLE Socket (
    MaSocket  NVARCHAR(20) NOT NULL PRIMARY KEY,         -- AM5, LGA1700, …
    TenSocket NVARCHAR(50) NOT NULL
);

CREATE TABLE LinhKien (
    MaLK           NVARCHAR(20)  NOT NULL PRIMARY KEY,
    MaNhom         NVARCHAR(20)  NOT NULL REFERENCES NhomLinhKien(MaNhom),
    MaHang         NVARCHAR(20)  NOT NULL REFERENCES Hang(MaHang),
    PartNumber     NVARCHAR(50)  NULL,
    TenLK          NVARCHAR(200) NOT NULL,
    Anh            NVARCHAR(260) NULL,                   -- đường dẫn tương đối trong thư mục Images
    GiaBan         DECIMAL(18,0) NOT NULL CHECK (GiaBan >= 0),
    GiaNhap        DECIMAL(18,0) NOT NULL CHECK (GiaNhap >= 0),
    BaoHanhThang   INT           NOT NULL DEFAULT 36,
    SoLuongTon     INT           NOT NULL DEFAULT 0,
    ThongSoKhac    NVARCHAR(MAX) NULL,                   -- mô tả thêm (màn hình, phụ kiện…)
    DaAn           BIT           NOT NULL DEFAULT 0,
    NgayCapNhatGia DATETIME2     NOT NULL DEFAULT SYSDATETIME(),
    NgayTao        DATETIME2     NOT NULL DEFAULT SYSDATETIME(),
    PhienBan       INT           NOT NULL DEFAULT 0      -- tăng 1 mỗi lần sửa, phát hiện hai máy cùng sửa
);
CREATE INDEX IX_LinhKien_Nhom_An  ON LinhKien(MaNhom, DaAn) INCLUDE (GiaBan, TenLK);
CREATE INDEX IX_LinhKien_TenLK    ON LinhKien(TenLK);
CREATE INDEX IX_LinhKien_MaHang   ON LinhKien(MaHang);
CREATE UNIQUE INDEX UX_LinhKien_PartNumber ON LinhKien(PartNumber) WHERE PartNumber IS NOT NULL;

CREATE TABLE CPU (
    MaLK         NVARCHAR(20) NOT NULL PRIMARY KEY REFERENCES LinhKien(MaLK) ON DELETE CASCADE,
    MaSocket     NVARCHAR(20) NOT NULL REFERENCES Socket(MaSocket),
    DoiCPU       NVARCHAR(50) NOT NULL,                  -- "Ryzen 7000", "Core 14th"
    SoNhan       INT NOT NULL,
    SoLuongXuLy  INT NOT NULL,                           -- số luồng
    TDP          INT NOT NULL,                           -- W
    CoIGPU       BIT NOT NULL,
    KemTanNhiet  BIT NOT NULL,
    LoaiRAMHoTro NVARCHAR(20) NOT NULL,                  -- "DDR4", "DDR5", "DDR4,DDR5"
    DiemHieuNang INT NOT NULL CHECK (DiemHieuNang >= 0)
);
CREATE INDEX IX_CPU_Socket ON CPU(MaSocket);
CREATE INDEX IX_CPU_Diem   ON CPU(DiemHieuNang DESC);

CREATE TABLE Mainboard (
    MaLK        NVARCHAR(20) NOT NULL PRIMARY KEY REFERENCES LinhKien(MaLK) ON DELETE CASCADE,
    MaSocket    NVARCHAR(20) NOT NULL REFERENCES Socket(MaSocket),
    Chipset     NVARCHAR(30) NOT NULL,
    FormFactor  NVARCHAR(10) NOT NULL,                   -- ATX, mATX, ITX, EATX
    LoaiRAM     NVARCHAR(10) NOT NULL,                   -- DDR4 / DDR5
    SoKheRAM    INT NOT NULL,
    RAMToiDaGB  INT NOT NULL,
    SoKheM2     INT NOT NULL,
    SoCongSATA  INT NOT NULL
);
CREATE INDEX IX_Mainboard_Socket ON Mainboard(MaSocket);

CREATE TABLE RAM (
    MaLK         NVARCHAR(20) NOT NULL PRIMARY KEY REFERENCES LinhKien(MaLK) ON DELETE CASCADE,
    LoaiRAM      NVARCHAR(10) NOT NULL,
    DungLuongGB  INT NOT NULL,                           -- tổng dung lượng của kit
    SoThanh      INT NOT NULL,                           -- kit 2x8 → 2
    BusMHz       INT NOT NULL
);

CREATE TABLE VGA (
    MaLK          NVARCHAR(20) NOT NULL PRIMARY KEY REFERENCES LinhKien(MaLK) ON DELETE CASCADE,
    VRAMGB        INT NOT NULL,
    ChieuDaiMM    INT NOT NULL,
    TDP           INT NOT NULL,
    SoDauNguonPhu INT NOT NULL,                          -- số đầu 8-pin (hoặc 12VHPWR quy đổi)
    DiemHieuNang  INT NOT NULL
);
CREATE INDEX IX_VGA_Diem ON VGA(DiemHieuNang DESC);

CREATE TABLE OCung (
    MaLK        NVARCHAR(20) NOT NULL PRIMARY KEY REFERENCES LinhKien(MaLK) ON DELETE CASCADE,
    GiaoTiep    NVARCHAR(10) NOT NULL,                   -- M2 / SATA
    LoaiOCung   NVARCHAR(10) NOT NULL,                   -- SSD / HDD
    DungLuongGB INT NOT NULL
);

CREATE TABLE PSU (
    MaLK             NVARCHAR(20) NOT NULL PRIMARY KEY REFERENCES LinhKien(MaLK) ON DELETE CASCADE,
    CongSuatW        INT NOT NULL,
    SoDauPCIe        INT NOT NULL,
    ChuanHieuSuat    NVARCHAR(20) NULL                   -- 80+ Bronze…
);

CREATE TABLE CaseMayTinh (
    MaLK            NVARCHAR(20) NOT NULL PRIMARY KEY REFERENCES LinhKien(MaLK) ON DELETE CASCADE,
    FormFactorToiDa NVARCHAR(10) NOT NULL,
    VGAToiDaMM      INT NOT NULL,
    TanNhietToiDaMM INT NOT NULL
);

CREATE TABLE TanNhiet (
    MaLK       NVARCHAR(20) NOT NULL PRIMARY KEY REFERENCES LinhKien(MaLK) ON DELETE CASCADE,
    Loai       NVARCHAR(10) NOT NULL,                    -- KHI / NUOC
    ChieuCaoMM INT NOT NULL,                             -- tản nước: 0
    TDPToiDa   INT NOT NULL
);

CREATE TABLE TanNhiet_Socket (                           -- n-n
    MaLK     NVARCHAR(20) NOT NULL REFERENCES TanNhiet(MaLK) ON DELETE CASCADE,
    MaSocket NVARCHAR(20) NOT NULL REFERENCES Socket(MaSocket),
    PRIMARY KEY (MaLK, MaSocket)
);

CREATE TABLE ChipsetDoiCPU (                             -- quy tắc R2
    Chipset        NVARCHAR(30) NOT NULL,
    DoiCPU         NVARCHAR(50) NOT NULL,
    CanCapNhatBIOS BIT NOT NULL DEFAULT 0,               -- 1 → cảnh báo vàng
    PRIMARY KEY (Chipset, DoiCPU)
);

/* ===================== HỆ THỐNG ===================== */
CREATE TABLE NguoiDung (
    MaND         NVARCHAR(20)  NOT NULL PRIMARY KEY,
    TenDangNhap  NVARCHAR(50)  NOT NULL UNIQUE,
    MatKhauHash  CHAR(64)      NOT NULL,                 -- SHA-256 hex
    Salt         CHAR(32)      NOT NULL,
    HoTen        NVARCHAR(100) NOT NULL,
    VaiTro       NVARCHAR(20)  NOT NULL,                 -- ChuCuaHang (một người) / QuanLy / NhanVien
    DangHoatDong BIT           NOT NULL DEFAULT 1
);

CREATE TABLE CaiDat (                                    -- key-value
    Khoa   NVARCHAR(50)  NOT NULL PRIMARY KEY,           -- TenCuaHang, DiaChi, SoDienThoai, Logo,
    GiaTri NVARCHAR(500) NOT NULL                        -- TyLeCaoCap, HeSoDuPhongNguon, ThueVAT, HieuLucBaoGiaNgay
);

CREATE TABLE AnhLuuTru (                                 -- ảnh dùng chung cho nhiều máy
    TenFile NVARCHAR(260)  NOT NULL PRIMARY KEY,
    NoiDung VARBINARY(MAX) NOT NULL
);

/* ===================== ĐỀ XUẤT ===================== */
CREATE TABLE HoSoNhuCau (
    MaHoSo          NVARCHAR(20)  NOT NULL PRIMARY KEY,
    TenHoSo         NVARCHAR(100) NOT NULL,              -- Văn phòng, Game AAA, Game FPS, Dựng phim…
    MoTa            NVARCHAR(500) NULL,
    CanVGARoi       BIT NOT NULL,
    RAMToiThieuGB   INT NOT NULL,
    SSDToiThieuGB   INT NOT NULL,
    DiemCPUToiThieu INT NOT NULL,
    DiemVGAToiThieu INT NOT NULL,
    DangDung        BIT NOT NULL DEFAULT 1
);

CREATE TABLE PhanBoNganSach (                            -- HoSoNhuCau n-n NhomLinhKien
    MaHoSo NVARCHAR(20) NOT NULL REFERENCES HoSoNhuCau(MaHoSo) ON DELETE CASCADE,
    MaNhom NVARCHAR(20) NOT NULL REFERENCES NhomLinhKien(MaNhom),
    TyLe   DECIMAL(5,2) NOT NULL CHECK (TyLe BETWEEN 0 AND 100),
    MucDoUuTien INT NOT NULL DEFAULT 0,                  -- dùng khi hạ/nâng nhóm (cao = quan trọng)
    PRIMARY KEY (MaHoSo, MaNhom)
);

CREATE TABLE PhanMem (                                   -- Photoshop, AutoCAD, Premiere, Blender…
    MaPM            NVARCHAR(20)  NOT NULL PRIMARY KEY,
    TenPM           NVARCHAR(100) NOT NULL,
    CanVGARoi       BIT NOT NULL,
    RAMToiThieuGB   INT NOT NULL,
    DiemCPUToiThieu INT NOT NULL,
    DiemVGAToiThieu INT NOT NULL,
    VRAMToiThieuGB  INT NOT NULL DEFAULT 0
);

/* ===================== BÁO GIÁ ===================== */
CREATE TABLE KhachHang (
    MaKH        NVARCHAR(20)  NOT NULL PRIMARY KEY,
    HoTen       NVARCHAR(100) NOT NULL,
    SoDienThoai VARCHAR(15)   NULL,
    Email       VARCHAR(100)  NULL,
    DiaChi      NVARCHAR(300) NULL
);
CREATE INDEX IX_KhachHang_SDT ON KhachHang(SoDienThoai);

CREATE TABLE BaoGia (
    MaBG       NVARCHAR(20)  NOT NULL PRIMARY KEY,
    SoBaoGia   CHAR(15)      NOT NULL UNIQUE,            -- BG-20261208-001
    MaKH       NVARCHAR(20)  NOT NULL REFERENCES KhachHang(MaKH),
    MaND       NVARCHAR(20)  NOT NULL REFERENCES NguoiDung(MaND),
    MaHoSo     NVARCHAR(20)  NULL REFERENCES HoSoNhuCau(MaHoSo),
    MucCauHinh NVARCHAR(20)  NULL,                       -- ToiThieu / KhuyenNghi / CaoCap / ThuCong
    NgayBaoGia DATETIME2     NOT NULL DEFAULT SYSDATETIME(),
    HieuLucDen DATETIME2     NOT NULL,
    ChietKhau  DECIMAL(18,0) NOT NULL DEFAULT 0,
    ThueVAT    DECIMAL(5,2)  NOT NULL DEFAULT 0,
    TongTien   DECIMAL(18,0) NOT NULL,                   -- lưu lại để tra cứu nhanh
    TrangThai  NVARCHAR(20)  NOT NULL DEFAULT N'Nhap',   -- Nhap / DaGui / DaChot / Huy
    GhiChu     NVARCHAR(500) NULL,
    BaoHanhDen DATE          NULL,
    PhienBan   INT           NOT NULL DEFAULT 0          -- như LinhKien.PhienBan
);
CREATE INDEX IX_BaoGia_Ngay ON BaoGia(NgayBaoGia DESC);
CREATE INDEX IX_BaoGia_KH   ON BaoGia(MaKH);

CREATE TABLE ChiTietBaoGia (                             -- BaoGia n-n LinhKien
    MaBG         NVARCHAR(20)  NOT NULL REFERENCES BaoGia(MaBG) ON DELETE CASCADE,
    MaLK         NVARCHAR(20)  NOT NULL REFERENCES LinhKien(MaLK),
    TenLKLuuLai  NVARCHAR(200) NOT NULL,                 -- chụp lại tên/giá tại thời điểm báo giá
    DonGia       DECIMAL(18,0) NOT NULL,
    SoLuong      INT           NOT NULL CHECK (SoLuong > 0),
    BaoHanhThang INT           NOT NULL,
    PRIMARY KEY (MaBG, MaLK)
);
CREATE INDEX IX_CTBG_LK ON ChiTietBaoGia(MaLK);

/* ===================== NHẬP DỮ LIỆU & LỊCH SỬ GIÁ ===================== */
CREATE TABLE NhaPhanPhoi (
    MaNPP       NVARCHAR(20)  NOT NULL PRIMARY KEY,
    TenNPP      NVARCHAR(100) NOT NULL,
    MauAnhXaCot NVARCHAR(MAX) NULL                       -- JSON: {"TenLK":"Tên hàng","GiaNhap":"Đơn giá",…}
);

CREATE TABLE LanNhapFile (
    MaLan       NVARCHAR(20)  NOT NULL PRIMARY KEY,
    MaNPP       NVARCHAR(20)  NOT NULL REFERENCES NhaPhanPhoi(MaNPP),
    MaND        NVARCHAR(20)  NOT NULL REFERENCES NguoiDung(MaND),
    TenFile     NVARCHAR(260) NOT NULL,
    ThoiGian    DATETIME2     NOT NULL DEFAULT SYSDATETIME(),
    SoDongMoi   INT NOT NULL,
    SoDongDoiGia INT NOT NULL,
    SoDongLoi   INT NOT NULL
);

CREATE TABLE LichSuGia (
    MaLS        INT IDENTITY(1,1) PRIMARY KEY,
    MaLK        NVARCHAR(20)  NOT NULL REFERENCES LinhKien(MaLK) ON DELETE CASCADE,
    GiaCu       DECIMAL(18,0) NOT NULL,
    GiaMoi      DECIMAL(18,0) NOT NULL,
    LoaiGia     NVARCHAR(10)  NOT NULL,                  -- Ban / Nhap
    NgayThayDoi DATETIME2     NOT NULL DEFAULT SYSDATETIME(),
    Nguon       NVARCHAR(10)  NOT NULL,                  -- Tay / File
    MaLan       NVARCHAR(20)  NULL REFERENCES LanNhapFile(MaLan),
    MaND        NVARCHAR(20)  NOT NULL REFERENCES NguoiDung(MaND)
);
CREATE INDEX IX_LichSuGia_LK_Ngay ON LichSuGia(MaLK, NgayThayDoi DESC);
```

**Bảng phục vụ thuật toán đề xuất:** `HoSoNhuCau`, `PhanBoNganSach`, `PhanMem`, cột `DiemHieuNang` (CPU/VGA), `ChipsetDoiCPU`, `CaiDat` (`TyLeCaoCap`, `HeSoDuPhongNguon`).
**Bảng phục vụ lịch sử:** `BaoGia` + `ChiTietBaoGia` (lịch sử báo giá, giá được chụp lại); `LichSuGia` + `LanNhapFile` (lịch sử giá linh kiện).

### 6.6. Cấu hình Connection String

`src/PCManagement.WPF/appsettings.json` (commit lên Git – dùng LocalDB, máy nào có Visual Studio cũng có):
```json
{
  "ConnectionStrings": {
    "Default": "Server=(localdb)\\MSSQLLocalDB;Database=PCComponentDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
  },
  "App": { "ImageFolder": "%AppData%\\PCManagement\\Images" }
}
```
Ai dùng SQL Server Express/Developer thì tạo **`appsettings.Local.json`** (đã nằm trong `.gitignore`, không commit):
```json
{ "ConnectionStrings": { "Default": "Server=localhost\\SQLEXPRESS;Database=PCComponentDB;Trusted_Connection=True;TrustServerCertificate=True" } }
```
Trong Properties của 2 file: **Copy to Output Directory = Copy if newer**. `App.xaml.cs` nạp `appsettings.json` rồi `appsettings.Local.json` (optional) – file sau ghi đè file trước.

> Mở SSMS, kết nối tới `(localdb)\MSSQLLocalDB` hoặc `localhost\SQLEXPRESS` để xem bảng sau khi migrate.

### 6.7. Chạy Migration (chỉ DB Lead tạo migration)

1. Visual Studio → **Tools → NuGet Package Manager → Package Manager Console**.
2. Ô *Default project* chọn **PCManagement.Infrastructure**. Chuột phải `PCManagement.WPF` → **Set as Startup Project**.
3. Tạo migration:
   ```powershell
   Add-Migration InitialCreate -Project PCManagement.Infrastructure -StartupProject PCManagement.WPF -OutputDir Persistence/Migrations
   ```
4. Cập nhật DB:
   ```powershell
   Update-Database -Project PCManagement.Infrastructure -StartupProject PCManagement.WPF
   ```
5. Khi đổi schema: sửa Entity/Configuration → `Add-Migration <TenThayDoi>` (ví dụ `ThemBangPhanMem`) → `Update-Database` → commit cả thư mục `Migrations`.
6. Thành viên khác sau khi `git pull` chỉ chạy **`Update-Database`** (hoặc để ứng dụng tự gọi `Database.MigrateAsync()` khi khởi động, chỉ trên máy chọn vai trò **Máy chủ**).
7. Sinh script SQL cho báo cáo: `Script-Migration -Project PCManagement.Infrastructure -StartupProject PCManagement.WPF -Output database/01_CreateDatabase.sql`.

> **Luật vàng:** chỉ 1 người tạo migration. Nếu hai người cùng `Add-Migration` trên 2 nhánh, file `AppDbContextModelSnapshot.cs` sẽ conflict rất khó gỡ.

---

## 7. Quy trình GitHub

### 7.1. Cấu trúc nhánh

```
main ──────●───────────────────────●──────────   (bản ổn định, nộp/demo; chỉ merge từ develop)
            \                     /
develop ─────●───●───●───●───●───●───────────    (nhánh tích hợp; mọi feature merge vào đây)
              \  /    \  /    \  /
feature/database  feature/component-management  feature/compatibility
feature/recommendation  feature/quotation  feature/import-data  feature/ui
```

- Nhánh dài hạn: `main`, `develop`.
- Nhánh tính năng: `feature/<module>` như đề bài; nếu việc nhỏ hơn, tách nhánh con ngắn ngày: `feature/<module>-<viec>` (ví dụ `feature/compatibility-r5-nguon`). **Mỗi nhánh nên sống ≤ 1 tuần** rồi merge, tránh lệch xa `develop`.
- Sửa lỗi: `fix/<module>-<mo-ta>` (ví dụ `fix/quotation-sai-tong-tien`). Lỗi gấp trên main: `hotfix/<mo-ta>`.
- Tên nhánh: chữ thường, không dấu, nối bằng `-`.

### 7.2. Từng bước

**Bước 1 – Tạo repository (LEAD)**
1. github.com → **New repository** → tên `PCManagement`, *Private*, chọn **.gitignore: VisualStudio**, thêm README.
2. **Settings → Collaborators** → mời 3 thành viên (quyền *Write*).
3. **Settings → Branches → Add branch protection rule** cho `main` và `develop`: ✔ Require a pull request before merging, ✔ Require approvals (1), ✔ Require status checks (nếu có CI). Không ai được push thẳng.

**Bước 2 – Đưa Solution lên GitHub (LEAD)**
```powershell
git clone https://github.com/<ten-to-chuc-hoac-user>/PCManagement.git
cd PCManagement
# tạo solution trong thư mục này bằng Visual Studio (mục 10), rồi:
git add .
git commit -m "chore: khoi tao solution PCManagement 5 project"
git push origin main
git switch -c develop
git push -u origin develop
```
Cách khác trong Visual Studio: **Git → Create Git Repository → GitHub → Push**.

**Bước 3 – Clone về máy từng thành viên**
- Visual Studio: **Clone a repository** → dán URL → Clone. Hoặc:
```powershell
git clone https://github.com/<ten-to-chuc-hoac-user>/PCManagement.git
```

**Bước 4 – Tạo nhánh riêng (luôn tách từ develop mới nhất)**
```powershell
git switch develop
git pull origin develop
git switch -c feature/compatibility
```
Visual Studio: thanh trạng thái góc dưới phải → nhánh → **New Branch** → *Based on* `origin/develop`.

**Bước 5 – Commit đúng quy tắc**: commit nhỏ, mỗi commit một ý, build được. Xem 7.3.
```powershell
git add src/PCManagement.Application/Compatibility
git commit -m "feat(compatibility): them quy tac R1 kiem tra socket CPU-Mainboard"
```
Visual Studio: cửa sổ **Git Changes** → chọn file (Stage) → gõ message → **Commit Staged**. *Không* bấm "Commit All" mù quáng – xem kỹ danh sách file, tránh commit `bin/`, `obj/`, `appsettings.Local.json`.

**Bước 6 – Push**
```powershell
git push -u origin feature/compatibility
```

**Bước 7 – Tạo Pull Request**: GitHub → **Compare & pull request** → *base: `develop`* ← *compare: `feature/compatibility`* → điền mẫu PR (mô tả, ảnh chụp màn hình, cách test, checklist) → gán Reviewer = LEAD (+ 1 người module liên quan).

**Bước 8 – Review & Merge (LEAD)**
- Kiểm tra: build pass, test pass, không sửa file ngoài phạm vi, không code nghiệp vụ trong `.xaml.cs`, đặt tên đúng quy ước.
- Comment yêu cầu sửa → tác giả sửa, push tiếp cùng nhánh (PR tự cập nhật).
- Merge bằng **Squash and merge** (lịch sử `develop` gọn: 1 PR = 1 commit). Xóa nhánh sau merge nếu đã xong việc.
- Cuối mỗi giai đoạn: LEAD tạo PR `develop → main`, gắn tag `v0.1`, `v0.2`…

**Bước 9 – Xử lý Merge Conflict**
```powershell
git switch feature/compatibility
git fetch origin
git merge origin/develop          # conflict xuất hiện ở đây
```
- Visual Studio sẽ liệt kê file conflict trong **Git Changes** → double-click → **Merge Editor** 3 khung (Incoming / Current / Result) → tick phần giữ lại → **Accept Merge**.
- Với `.csproj`/`.sln`: giữ *cả hai* dòng `ProjectReference`/`PackageReference`.
- Với file Migration/Snapshot: **không tự sửa**, báo DB Lead.
- Build + chạy test lại → `git commit` → `git push`.

**Bước 10 – Đồng bộ code mới nhất từ develop (làm mỗi sáng / trước khi tạo PR)**
```powershell
git switch feature/compatibility
git fetch origin
git merge origin/develop
dotnet build
dotnet test
```
(Nhóm sinh viên nên dùng **merge**, không dùng `rebase`, để tránh phải `push --force`.)

### 7.3. Quy tắc commit message (Conventional Commits)

```
<loai>(<module>): <mo ta ngan, tieng Viet khong dau hoac co dau, <= 72 ky tu>
```

| Loại | Dùng khi |
|---|---|
| `feat` | thêm chức năng |
| `fix` | sửa lỗi |
| `refactor` | sửa cấu trúc code, không đổi hành vi |
| `test` | thêm/sửa test |
| `docs` | tài liệu |
| `style` | format, XAML style |
| `chore` | cấu hình, NuGet, csproj |
| `db` | entity, migration, seed |

Module: `database`, `catalog`, `compatibility`, `recommendation`, `quotation`, `import`, `ui`, `settings`, `core`.
Ví dụ:
- `feat(catalog): loc linh kien theo socket va khoang gia`
- `db(database): them bang PhanMem va migration ThemBangPhanMem`
- `fix(quotation): tong tien chua tru chiet khau`
- `test(compatibility): them 3 test cho R6 kich thuoc case`

### 7.4. Mẫu `.github/pull_request_template.md`
```markdown
## Mô tả
<!-- PR này làm gì, thuộc module nào -->
## Ảnh chụp màn hình (nếu có UI)
## Cách kiểm thử
## Checklist
- [ ] Build không lỗi, không warning mới
- [ ] Unit test pass (`dotnet test`)
- [ ] Chỉ sửa file trong folder của module mình
- [ ] Không có code nghiệp vụ trong *.xaml.cs
- [ ] Đã merge develop mới nhất
- [ ] Không commit appsettings.Local.json, bin/, obj/
```

---

## 8. Quy tắc code chung

### 8.1. Đặt tên
| Đối tượng | Quy tắc | Ví dụ |
|---|---|---|
| Namespace | theo đường dẫn folder | `PCManagement.Application.Compatibility.Rules` |
| Class, Method, Property | PascalCase | `LinhKienService`, `TinhTongTien()` |
| Interface | `I` + PascalCase | `ILinhKienService` |
| Field private | `_camelCase` | `_linhKienRepository` |
| Biến cục bộ, tham số | camelCase | `nganSach` |
| Hằng số | PascalCase | `HeSoDuPhongMacDinh` |
| Method async | hậu tố `Async` | `LayTheoNhomAsync` |
| Entity | đúng tên Class Diagram, số ít | `LinhKien`, `BaoGia` |
| DTO | `<Ten>Dto` | `LinhKienDto` |
| Quy tắc tương thích | `R<so>_<Ten>Rule` | `R5_CongSuatNguonRule` |
| Test | `<Lop>Tests`, method `TenHam_DieuKien_KetQua` | `KiemTra_SocketKhacNhau_TraVeLoi` |
| Folder | PascalCase, số nhiều cho nhóm loại (`Services`, `Views`), tên module tiếng Anh | `Features/Catalog/Views` |

### 8.2. View & ViewModel
- Cặp tên: `XxxView.xaml` ↔ `XxxViewModel.cs`; cửa sổ riêng: `XxxWindow.xaml` ↔ `XxxViewModel.cs`; hộp thoại: `XxxDialog.xaml`.
- **ViewModel-first navigation**: `MainViewModel.CurrentViewModel` đổi → file `Features/<Module>/<Module>Templates.xaml` của từng module tự hiển thị View tương ứng (mỗi module một file, không ai sửa chung):
  ```xml
  <DataTemplate DataType="{x:Type vm:LinhKienListViewModel}"><v:LinhKienListView/></DataTemplate>
  ```
- ViewModel kế thừa `ObservableObject` (hoặc `BaseViewModel : ObservableObject` có `IsBusy`, `ErrorMessage`), dùng `[ObservableProperty]`, `[RelayCommand]`; class phải là `partial`.
- `*.xaml.cs` chỉ chứa `InitializeComponent()` (cho phép thêm code *thuần giao diện* như focus, cuộn – không gọi service, không truy cập DB).
- ViewModel **không** tham chiếu `System.Windows` control, `MessageBox`, `OpenFileDialog` → dùng `IDialogService`, `IFilePickerService`.
- ViewModel nhận/hiển thị **DTO**, không binding trực tiếp Entity EF.

### 8.3. Service
- Mỗi service có interface trong `Abstractions/`, cài đặt trong `Services/`.
- Service không biết WPF tồn tại. Không `MessageBox` trong service.
- Một method làm một việc; validate đầu vào ở đầu method, ném `ValidationException` với thông báo tiếng Việt cho người dùng.
- Đọc dữ liệu chỉ để hiển thị: `AsNoTracking()` trong repository.
- Ghi nhiều bảng một lúc (ví dụ nhập file: `LinhKien` + `LichSuGia` + `LanNhapFile`) → viết 1 method trong repository riêng của module, dùng 1 DbContext và gọi `SaveChangesAsync()` một lần (một transaction).

### 8.4. Dependency Injection
- Dùng `Microsoft.Extensions.Hosting` (`Host.CreateDefaultBuilder`) trong `App.xaml.cs`; bỏ `StartupUri` trong `App.xaml`, mở `MainWindow` bằng `GetRequiredService<MainWindow>()`.
- Vòng đời:
  - `AppDbContext`: **Transient** qua `AddDbContextFactory` / `IDbContextFactory` (WPF sống lâu, tránh DbContext dùng chung gây lỗi theo dõi entity và lỗi đa luồng). Repository tạo context từ factory cho mỗi thao tác.
  - Repository, Service nghiệp vụ: **Transient**.
  - `ICompatibilityRule` (9 class): đăng ký **Singleton** (không có trạng thái), engine nhận `IEnumerable<ICompatibilityRule>`.
  - `NavigationService`, `DialogService`, `MainViewModel`, `MainWindow`: **Singleton**.
  - ViewModel của màn hình: **Transient**.
- Chỉ inject qua constructor. Cấm `new LinhKienService()` trong ViewModel; cấm `App.Current.Services` rải rác (Service Locator) ngoài `NavigationService`.
- Mỗi module tự đăng ký trong `XxxModule.cs`:
  ```csharp
  public static IServiceCollection AddCompatibilityModule(this IServiceCollection s)
  {
      s.AddSingleton<ICompatibilityRule, R1_SocketRule>();
      // … R2–R9
      s.AddTransient<ICompatibilityEngine, CompatibilityEngine>();
      return s;
  }
  ```

### 8.5. Xử lý Exception
- Tầng Application ném exception có nghĩa: `ValidationException` (dữ liệu nhập sai), `NotFoundException`, `BusinessException` (vi phạm nghiệp vụ). Thông điệp tiếng Việt, đọc được bởi nhân viên.
- Tầng Infrastructure bắt `DbUpdateException`, `IOException`… và bọc lại thành `BusinessException` với thông điệp dễ hiểu ("File đang được mở bởi Excel, hãy đóng file rồi thử lại").
- ViewModel bắt exception trong command, hiển thị qua `IDialogService`/thanh thông báo – **không để văng ứng dụng**.
- `App.xaml.cs` đăng ký `DispatcherUnhandledException`, `TaskScheduler.UnobservedTaskException` → ghi log file (`%AppData%\PCManagement\logs`) + thông báo chung.
- Không `catch { }` rỗng. Không dùng exception để điều khiển luồng thông thường (ví dụ "ngân sách thấp" là **kết quả** `KetQuaDeXuat.DuNganSach = false`, không phải exception).

### 8.6. async/await
- Mọi thao tác DB, đọc/ghi file, xuất PDF/Excel đều `async` và trả `Task`/`Task<T>`.
- Command dùng `[RelayCommand]` trên method `async Task` → Toolkit tự sinh `AsyncRelayCommand` (có `IsRunning` để disable nút, hiện vòng xoay).
- Không dùng `.Result`, `.Wait()` (gây đơ/deadlock UI). Không `async void` trừ event handler.
- Tác vụ CPU nặng (thuật toán đề xuất thử nhiều tổ hợp, đọc file lớn) bọc `await Task.Run(...)` để UI không đơ.
- Thao tác lâu nhận `CancellationToken` (nhập file, đề xuất) và báo tiến độ qua `IProgress<int>`.
- Trong Application/Infrastructure dùng `ConfigureAwait(false)`; trong ViewModel **không** dùng (cần quay về UI thread).

### 8.7. Giao tiếp giữa các module
- Module A chỉ gọi module B qua **interface trong `Application/B/Abstractions`** – không gọi class cài đặt, không truy cập thẳng bảng của module khác.
- Truyền dữ liệu giữa màn hình: qua tham số điều hướng `NavigationService.NavigateTo<BaoGiaEditViewModel>(cauHinh)` (ViewModel đích implement `INavigationAware.OnNavigatedTo(object param)`).
- Thông báo "dữ liệu đã đổi" giữa màn hình (ví dụ nhập file xong → danh mục tải lại): dùng `WeakReferenceMessenger` của CommunityToolkit với message riêng, ví dụ `LinhKienDaThayDoiMessage`, đặt trong `Application/<Module>/Messages`.
- Hợp đồng chốt ở GĐ1 (mục 9). Đổi chữ ký interface đã chốt = PR riêng, LEAD + người dùng interface đó phải duyệt.

**Các interface chốt từ đầu (bản phác – chưa phải code cuối):**
```csharp
// Catalog
public interface ILinhKienService {
    Task<IReadOnlyList<LinhKienDto>> TimKiemAsync(BoLocLinhKien boLoc, CancellationToken ct = default);
    Task<LinhKienChiTietDto?> LayChiTietAsync(string maLK, CancellationToken ct = default);
    Task<IReadOnlyList<LinhKien>> LayUngVienAsync(string maNhom, decimal giaToiDa, CancellationToken ct = default); // cho REC
    Task<string> ThemAsync(LinhKienChiTietDto dto, CancellationToken ct = default);
    Task SuaAsync(LinhKienChiTietDto dto, CancellationToken ct = default);
    Task AnAsync(string maLK, CancellationToken ct = default);
    Task<string> NhanBanAsync(string maLK, CancellationToken ct = default);
}
// Compatibility
public interface ICompatibilityRule {
    string MaQuyTac { get; }                        // "R1"…"R9"
    IEnumerable<KetQuaKiemTra> KiemTra(CauHinh cauHinh, BoiCanhKiemTra boiCanh);
}
public interface ICompatibilityEngine {
    IReadOnlyList<KetQuaKiemTra> KiemTra(CauHinh cauHinh);
    MucDoLoi TrangThaiTongHop(IReadOnlyList<KetQuaKiemTra> ketQua);   // Hop / CanhBao / Loi
}
// Recommendation
public interface IRecommendationService {
    Task<KetQuaDeXuat> DeXuatAsync(YeuCauDeXuat yeuCau, CancellationToken ct = default);
    Task<IReadOnlyList<LinhKienDto>> LayDanhSachThayTheAsync(CauHinh cauHinh, string maNhom, CancellationToken ct = default);
}
// Quotation
public interface IBaoGiaService {
    Task<BaoGiaDto> TaoTuCauHinhAsync(CauHinh cauHinh, string? maHoSo, MucCauHinh? muc, CancellationToken ct = default);
    Task<string> LuuAsync(BaoGiaDto baoGia, CancellationToken ct = default);
    Task<IReadOnlyList<BaoGiaDto>> TimKiemAsync(string? khach, string? soDienThoai, DateTime? ngay, CancellationToken ct = default);
    Task DoiTrangThaiAsync(string maBG, TrangThaiBaoGia moi, CancellationToken ct = default);
    Task<BaoGiaDto> NhanBanAsync(string maBG, CancellationToken ct = default);
    Task XuatPdfAsync(string maBG, string duongDan, CancellationToken ct = default);
    Task XuatExcelAsync(string maBG, string duongDan, CancellationToken ct = default);
}
// Import
public interface IImportService {
    Task<BangDuLieuTho> DocFileAsync(string duongDan, CancellationToken ct = default);          // bước 1
    AnhXaCot GoiYAnhXa(BangDuLieuTho bang, string maNPP);                                       // bước 2
    Task<IReadOnlyList<DongXemTruoc>> XemTruocAsync(BangDuLieuTho bang, AnhXaCot anhXa, string maNPP,
                                                    IProgress<int>? tienDo = null, CancellationToken ct = default); // bước 3–4
    Task<KetQuaNhap> GhiVaoCsdlAsync(IReadOnlyList<DongXemTruoc> dongDaChon, string maNPP, string tenFile,
                                     CancellationToken ct = default);                           // bước 5
}
```

### 8.8. Quy tắc Git
1. Không push thẳng `main`/`develop`.
2. Mỗi sáng `git merge origin/develop` vào nhánh mình.
3. PR nhỏ (< 400 dòng thay đổi nếu có thể), mở PR sớm dạng **Draft** để người khác thấy hướng đi.
4. Không commit: `bin/`, `obj/`, `.vs/`, `appsettings.Local.json`, file sao lưu (`.zip`/`.bak`), `publish/`, ảnh test dung lượng lớn.
5. Không sửa file của người khác khi chưa báo; không tự tạo Migration (trừ DB Lead).
6. Không merge PR của chính mình (trừ khi LEAD vắng và có người khác đã approve).
7. Mỗi PR liên kết 1 Issue (`Closes #12`) – dùng tab **Projects** của GitHub làm bảng Kanban (Todo / Doing / Review / Done).

---

## 9. Lộ trình thực hiện

> Ước lượng cho nhóm 4 người, mỗi người ~8–10 giờ/tuần. Điều chỉnh theo lịch học.

### Giai đoạn 1 – Khởi tạo (tuần 1)
| | |
|---|---|
| Công việc | Tạo repo, solution 5 project, reference, NuGet, `Directory.*.props`, `.editorconfig`; Host + DI trong `App.xaml.cs`; `MainWindow` + sidebar 5 mục + Dashboard rỗng; mỗi module có View/ViewModel **placeholder**; LocalDB + connection string; **họp chốt Entity & Interface (mục 8.7)**; DB tạo Entity khung + `InitialCreate` |
| Người phụ trách | LEAD (khung, Git), DB (Entity, migration đầu), tất cả (họp chốt interface) |
| File | `PCManagement.sln`, `*.csproj`, `App.xaml.cs`, `Shell/*`, `*Module.cs` rỗng, `Domain/Entities/**`, `Application/*/Abstractions/*`, `AppDbContext.cs` |
| Kết quả | Mọi người clone, F5 chạy được cửa sổ có sidebar, chuyển qua 5 màn hình trống; DB tạo được |
| Nghiệm thu | 4/4 máy chạy được; 4/4 người đã tạo nhánh, commit và mở 1 PR thử thành công; file interface đã merge vào `develop` |

### Giai đoạn 2 – Database & Danh mục linh kiện (tuần 2–3)
| | |
|---|---|
| Công việc | Hoàn thiện Configuration, index, seed (≥ 10 linh kiện/nhóm, 5 hồ sơ nhu cầu, bảng `ChipsetDoiCPU`); repository; màn Danh mục: cây nhóm, lưới thẻ ↔ bảng, bộ lọc theo nhóm, tìm kiếm, thêm/sửa/ẩn/nhân bản, ảnh, chi tiết + lịch sử giá. **Song song**: CMP viết R1–R9 với dữ liệu giả; QUO/IMP dựng giao diện tĩnh |
| Người | DB + CAT (B), song song C và D |
| File | `Infrastructure/Persistence/**`, `Repositories/**`, `Application/Catalog/**`, `WPF/Features/Catalog/**` |
| Kết quả | Quản lý được kho linh kiện |
| Nghiệm thu | CRUD 9 nhóm; ẩn linh kiện; lọc theo socket/giá đúng; `Update-Database` trên máy trắng OK; test repository pass |

### Giai đoạn 3 – Nhập dữ liệu Excel/CSV (tuần 3–4)
| | |
|---|---|
| Công việc | Reader `.xlsx`/`.xls`/`.csv`; wizard 5 bước; ánh xạ cột + lưu mẫu theo NPP; ghép trùng (PartNumber → Mã → Tên chuẩn hóa); xem trước (Mới/Đổi giá/Không đổi/Lỗi, có checkbox chọn dòng); ghi trong 1 transaction; ghi `LichSuGia`, `LanNhapFile`; chạy async + thanh tiến độ |
| Người | IMP (D) |
| File | `Application/Import/**`, `Infrastructure/Import/**`, `WPF/Features/Import/**`, `docs/kiem-thu/du-lieu-mau/*` |
| Kết quả | Nạp được file báo giá thật/mô phỏng của một NPP |
| Nghiệm thu | File 200 dòng: UI không đơ, Hủy ở bước 4 → DB không đổi; giá đổi → có dòng `LichSuGia`; test `BoGhepTrung` pass |

### Giai đoạn 4 – Kiểm tra tương thích (tuần 3–5, bắt đầu song song từ GĐ2)
| | |
|---|---|
| Công việc | 9 quy tắc R1–R9; `CompatibilityEngine`; màn **ghép cấu hình thủ công** (chọn từng nhóm → báo đỏ/vàng/xanh, tooltip lý do); control `BieuTuongTuongThich` |
| Người | CMP (C) |
| File | `Application/Compatibility/**`, `WPF/Features/Advisor/*GhepThuCong*`, `tests/.../Compatibility/**` |
| Kết quả | Chọn sai socket/RAM/nguồn/case → báo đúng |
| Nghiệm thu | ≥ 27 unit test pass; độ phủ test thư mục `Rules` ≥ 80%; thêm R10 thử chỉ cần 1 file + 1 dòng đăng ký |

**Chi tiết 9 quy tắc:**
| Mã | Quy tắc | Điều kiện | Mức |
|---|---|---|---|
| R1 | Socket | `CPU.MaSocket ≠ Mainboard.MaSocket` | Lỗi |
| R2 | Chipset/BIOS | không có cặp (`Chipset`,`DoiCPU`) → Lỗi; có nhưng `CanCapNhatBIOS` → Cảnh báo | Lỗi / Cảnh báo |
| R3 | Loại RAM | `RAM.LoaiRAM ≠ Mainboard.LoaiRAM` hoặc CPU không hỗ trợ | Lỗi |
| R4 | Khe & dung lượng RAM | tổng thanh > `SoKheRAM` hoặc tổng GB > `RAMToiDaGB` | Lỗi |
| R5 | Nguồn | `PSU.CongSuatW < (CPU.TDP + VGA.TDP + 100) × HeSoDuPhong` (mặc định 1,3) → Lỗi; `PSU.SoDauPCIe < VGA.SoDauNguonPhu` → Lỗi | Lỗi |
| R6 | Case | `VGA.ChieuDaiMM > VGAToiDaMM`, `TanNhiet.ChieuCaoMM > TanNhietToiDaMM`, `FormFactor` main lớn hơn case | Lỗi |
| R7 | Tản nhiệt | socket CPU không thuộc `TanNhiet_Socket`; CPU không kèm tản mà cấu hình không có tản | Cảnh báo |
| R8 | Lưu trữ | số ổ M.2 > `SoKheM2`, số ổ SATA > `SoCongSATA` | Cảnh báo |
| R9 | Cân bằng | `DiemCPU / DiemVGA` < ngưỡng (nghẽn cổ chai); CPU không iGPU mà không có VGA; hồ sơ `CanVGARoi` mà không có VGA | Cảnh báo |

> Đề tài ghi R1–R3 có cột "Cảnh báo: Không" – hiểu là **không phải cảnh báo mà là lỗi (đỏ)**. Đây là giả định, nhóm xác nhận lại.

### Giai đoạn 5 – Thuật toán đề xuất (tuần 5–7)

> Bảng dưới là thiết kế ban đầu (chọn tham, thử top-K). Thuật toán đang dùng từ V3 tìm đúng bộ rẻ nhất và mạnh nhất, xem [ThuatToanDeXuat.md](ThuatToanDeXuat.md).

| | |
|---|---|
| Công việc | Màn Cài đặt → Hồ sơ nhu cầu & Phần mềm (UI làm, để REC có dữ liệu chỉnh); `BoTinhYeuCau`; thuật toán: (1) chia ngân sách theo `PhanBoNganSach`; (2) chọn CPU, VGA điểm cao nhất trong hạn mức; (3) chọn Main/RAM/PSU/Case/Tản/Ổ tương thích, rẻ nhất đạt yêu cầu; (4) vượt ngân sách → hạ nhóm có `MucDoUuTien` thấp; dư → nâng nhóm ưu tiên cao; (5) thử top-K CPU × top-K VGA (K=3–5), giữ tổ hợp điểm cao nhất, không lỗi đỏ, ≤ ngân sách mức đó; 3 mức: Tối thiểu (rẻ nhất đạt yêu cầu tối thiểu), Khuyến nghị (≤ ngân sách), Cao cấp (ngân sách × (1 + `TyLeCaoCap`)); ngân sách thấp → `SoTienThieu = GiaToiThieu − NganSach`. Màn Tư vấn: 3 cột, tổng tiền, chênh lệch, đổi linh kiện, icon tương thích |
| Người | REC (C), UI (A) cho hồ sơ nhu cầu |
| File | `Application/Recommendation/**`, `WPF/Features/Advisor/**`, `WPF/Features/Settings/HoSoNhuCau*` |
| Kết quả | Nhập ngân sách ra được 3 cấu hình hợp lệ |
| Nghiệm thu | 5 hồ sơ × 3 mức ngân sách (thấp/vừa/cao) → không cấu hình nào lỗi đỏ; ngân sách thấp hiện khung cảnh báo đúng số tiền; đổi linh kiện cập nhật tổng tiền < 0,5s; thêm hồ sơ mới trong Cài đặt dùng được ngay |

### Giai đoạn 6 – Báo giá, xuất PDF/Excel (tuần 6–8)
| | |
|---|---|
| Công việc | Tạo báo giá từ cấu hình (hoặc tạo trống rồi thêm linh kiện); form khách hàng (tìm theo SĐT); sửa số lượng; chiết khấu, VAT, hiệu lực; xem trước in; QuestPDF (logo, font Unicode, bảng có ảnh); ClosedXML; lịch sử: tìm, mở, sửa, nhân bản, chuyển "Đã chốt"; Cài đặt thông tin cửa hàng |
| Người | QUO (D), UI (A) cho thông tin cửa hàng |
| File | `Application/Quotation/**`, `Infrastructure/Export/**`, `WPF/Features/Quotation/**` |
| Kết quả | Từ cấu hình → PDF gửi khách |
| Nghiệm thu | Tổng tiền = Σ(SL × ĐG) − CK + VAT (test); PDF tiếng Việt không lỗi font; Excel mở bằng Excel/LibreOffice; mở lại báo giá cũ giữ đúng giá lúc lập dù giá linh kiện đã đổi |

### Giai đoạn 7 – Tích hợp, kiểm thử, hoàn thiện (tuần 9–10)
| | |
|---|---|
| Công việc | Dashboard (số linh kiện, báo giá tuần này, linh kiện đổi giá gần đây, hết hàng); đăng nhập; sao lưu/khôi phục; thống nhất style; test toàn luồng tại quầy; sửa lỗi; bảng test case (theo mẫu bài demo); viết báo cáo; đóng gói (`dotnet publish` self-contained hoặc ClickOnce) |
| Người | LEAD điều phối, tất cả sửa lỗi module mình |
| Kết quả | Bản dùng thử hoàn chỉnh trên `main`, tag `v1.0` |
| Nghiệm thu | Chạy luồng "ngân sách → 3 phương án → đổi linh kiện → báo giá → PDF" không lỗi trên máy chưa cài VS (chỉ cần SQL Server Express/LocalDB); ≥ 40 test pass; không còn bug mức nghiêm trọng trong Issues |

### Mốc phụ thuộc (để làm song song)
```
GĐ1 ─► GĐ2 (DB+CAT) ─┬─► GĐ3 (IMP)
                    ├─► GĐ4 (CMP, chạy được bằng dữ liệu giả từ tuần 2)
                    │        └─► GĐ5 (REC) ─► GĐ6 (QUO cần CauHinh; trước đó dùng CauHinh giả)
                    └──────────────────────────────► GĐ7
```

---

## 10. Checklist khởi tạo dự án (làm trên Visual Studio)

### 10.1. Cài đặt (mỗi thành viên)
- [ ] Visual Studio 2022/2026 Community, workload **.NET desktop development** + **Data storage and processing** (có LocalDB).
- [ ] .NET 8 SDK (`dotnet --list-sdks` có dòng `8.0.x`).
- [ ] SQL Server Management Studio (SSMS). Tùy chọn: SQL Server 2022 Express/Developer.
- [ ] Git for Windows; đăng nhập GitHub trong VS (**File → Account Settings**).
- [ ] Cấu hình Git:
  ```powershell
  git config --global user.name "Ho Ten"
  ```
  ```powershell
  git config --global user.email "email-github@example.com"
  ```
  ```powershell
  git config --global core.autocrlf true
  ```

### 10.2. Tạo Solution (chỉ LEAD)
- [ ] Tạo repo GitHub `PCManagement` (.gitignore VisualStudio) → clone về `C:\Projects\PCManagement` (tránh đường dẫn có dấu tiếng Việt và OneDrive).
- [ ] VS → **Create a new project** → **Blank Solution** → tên `PCManagement`, vị trí = thư mục repo (bỏ tick "Place solution and project in same directory").
- [ ] Chuột phải Solution → **Add → New Solution Folder**: `src`, `tests`.
- [ ] Add → New Project (Location: `...\PCManagement\src`), **chọn .NET 8.0** ở mọi project:
  - [ ] `PCManagement.Domain` – **Class Library**
  - [ ] `PCManagement.Application` – **Class Library**
  - [ ] `PCManagement.Infrastructure` – **Class Library**
  - [ ] `PCManagement.WPF` – **WPF Application** (không chọn bản ".NET Framework")
  - [ ] `PCManagement.Tests` – **xUnit Test Project** (Location `...\tests`)
- [ ] Xóa `Class1.cs` mặc định.
- [ ] Project Reference (chuột phải project → **Add → Project Reference**) đúng bảng mục 2.
- [ ] Tạo `Directory.Build.props` ở thư mục gốc:
  ```xml
  <Project>
    <PropertyGroup>
      <Nullable>enable</Nullable>
      <ImplicitUsings>enable</ImplicitUsings>
      <LangVersion>12.0</LangVersion>
      <TreatWarningsAsErrors>false</TreatWarningsAsErrors>
    </PropertyGroup>
  </Project>
  ```
  (TargetFramework giữ trong từng csproj vì WPF cần `net8.0-windows`, còn lại `net8.0`.)
- [ ] Cài NuGet (chuột phải Solution → **Manage NuGet Packages for Solution**) đúng bảng mục 2, tất cả bản **8.x** cho gói Microsoft.
- [ ] Tạo cây folder trống như mục 3 (folder rỗng không lên Git → đặt file `.gitkeep`).
- [ ] `App.xaml`: xóa `StartupUri`; `App.xaml.cs`: dựng Host, đọc `appsettings*.json`, gọi `AddInfrastructure()` + 6 hàm `AddXxxModule()`, `MigrateAsync()`, mở `MainWindow`.
- [ ] `MainWindow` với sidebar: Danh mục · Tư vấn cấu hình · Báo giá · Nhập dữ liệu · Cài đặt (+ Dashboard là trang chủ).
- [ ] `QuestPDF.Settings.License = LicenseType.Community;` trong khởi động.
- [ ] Build (Ctrl+Shift+B) không lỗi; F5 chạy được; Test Explorer chạy được 1 test mẫu.
- [ ] Commit `chore: khoi tao solution` → push `main` → tạo `develop` → bật Branch protection.
- [ ] Tạo 7 nhánh `feature/*` từ `develop` (hoặc để từng người tự tạo).
- [ ] Tạo Issues cho từng việc GĐ1–GĐ2, gán người, bật GitHub Projects (Kanban).

### 10.3. Mỗi thành viên sau khi LEAD xong
- [ ] Clone repo, mở `PCManagement.sln`.
- [ ] (Nếu không dùng LocalDB) tạo `appsettings.Local.json`.
- [ ] Package Manager Console → `Update-Database` → mở SSMS thấy `PCComponentDB` đủ bảng.
- [ ] F5 chạy được.
- [ ] `git switch -c feature/<module>` từ `develop`, sửa 1 dòng README phần tên mình, commit, push, mở PR thử → LEAD merge.

---

### Việc cần nhóm xác nhận trước khi bắt đầu code
1. Đồng ý giữ tên **tiếng Việt không dấu theo Class Diagram** cho Entity/bảng (G5)?
2. Phân vai cho 4 người như bảng 5.2 – điền tên thành viên vào A/B/C/D.
3. Dùng **LocalDB** làm mặc định hay mọi người cài SQL Server Express?
4. R1–R3 là **lỗi đỏ** (hiểu "Cảnh báo: Không" = không phải cảnh báo)?
5. Có làm **đăng nhập** (G8) không, hay chỉ 1 người dùng mặc định?
6. Có hỗ trợ **.xls** bằng ExcelDataReader (G4) hay chỉ `.xlsx` + `.csv`?

Sau khi nhóm xác nhận, bước tiếp theo là **Giai đoạn 1**: tạo 5 project, reference, NuGet, `App.xaml.cs` (Host + DI), `MainWindow` + sidebar, Entity khung và migration đầu tiên.
