<div align="center">

# PC Advisor

**Phần mềm quản lý linh kiện, tư vấn cấu hình và lập báo giá PC cho cửa hàng**

[![build-and-test](https://github.com/hauiya/PC_Builder/actions/workflows/build.yml/badge.svg)](https://github.com/hauiya/PC_Builder/actions/workflows/build.yml)
![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4)
![WPF](https://img.shields.io/badge/WPF-MVVM-0C54C2)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2016%2B-CC2927)
![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4)

[Bắt đầu nhanh](#bắt-đầu-nhanh) · [Tài liệu](docs/README.md) · [Lịch sử thay đổi](CHANGELOG.md) · [Đóng góp](CONTRIBUTING.md)

</div>

![Tư vấn cấu hình](docs/hinh-anh/tu-van.png)

Đồ án môn Lập trình Windows – Nhóm 3. Phiên bản hiện tại: **2.7.0**.

## Tính năng

| | |
|---|---|
| **Tư vấn cấu hình** | Nhập ngân sách và nhu cầu, phần mềm đề xuất 2 phương án và kiểm tra 9 quy tắc tương thích (socket, RAM, nguồn, kích thước…) |
| **Danh mục linh kiện** | 8 nhóm linh kiện có thông số riêng, ảnh, tồn kho và lịch sử giá |
| **Nhập bảng giá** | Đọc Excel / CSV của nhà phân phối, ghép trùng, xem trước rồi mới ghi |
| **Báo giá** | Chiết khấu, VAT, trạng thái đơn, xuất PDF và Excel |
| **Báo cáo doanh số** | Doanh số từng tháng theo ngày, theo nhân viên, so với tháng trước; xuất PDF và Excel |
| **Báo cáo tồn kho** | Số lượng và giá trị tồn theo nhóm, tô màu hàng sắp hết và đã hết; xuất PDF và Excel theo bộ lọc |
| **So sánh cấu hình** | Bảng PDF đặt hai phương án cạnh nhau: linh kiện, giá, chênh lệch, tương thích |
| **Nhiều máy cùng lúc** | Các máy cùng Wi-Fi dùng chung dữ liệu; báo khi hai người sửa cùng một đơn |
| **Tự lo cơ sở dữ liệu** | Tự tìm và bật SQL Server, tạo cơ sở dữ liệu, kết nối. Máy chưa có thì hỏi rồi cài LocalDB kèm trong gói |
| **Sao lưu, khôi phục** | Toàn bộ dữ liệu và ảnh trong một file `.zip` |

<details>
<summary><b>Xem thêm hình ảnh</b></summary>

| Danh mục linh kiện | Báo giá |
|---|---|
| ![Danh mục](docs/hinh-anh/danh-muc.png) | ![Báo giá](docs/hinh-anh/bao-gia.png) |
| **Tổng quan** | **Quản lý tài khoản** |
| ![Tổng quan](docs/hinh-anh/tong-quan.png) | ![Tài khoản](docs/hinh-anh/tai-khoan.png) |

</details>

## Bắt đầu nhanh

Cần [.NET SDK 8](https://dotnet.microsoft.com/download/dotnet/8.0) và SQL Server từ bản 2016 (LocalDB, Express, Developer… đều được).

```powershell
git clone https://github.com/hauiya/PC_Builder.git
cd PC_Builder
dotnet run --project src\PCManagement.WPF
```

Phần mềm tự tạo cơ sở dữ liệu kèm 95 linh kiện mẫu. Đăng nhập lần đầu bằng `admin` / `admin123`, đổi mật khẩu, rồi tạo tài khoản Chủ cửa hàng theo lời nhắc ở màn Tổng quan.

Đóng gói thành một file exe chạy được trên máy không cài .NET:

```powershell
.\scripts\DongGoi.ps1
```

Cài trên máy cửa hàng: [Hướng dẫn cài đặt](docs/huong-dan/HuongDanCaiDat.md). Nối nhiều máy: [Hướng dẫn dùng qua Wi-Fi](docs/huong-dan/HuongDanKetNoiWifi.md).

## Tài khoản và quyền

| | Chủ cửa hàng | Quản lý | Nhân viên |
|---|:---:|:---:|:---:|
| Số người | Một | Nhiều | Nhiều |
| Danh mục, tư vấn, báo giá, nhập dữ liệu | ✔ | ✔ | ✔ |
| Cài đặt, sao lưu | ✔ | ✔ | |
| Cấp lại mật khẩu | Mọi người | Nhân viên | |
| Thêm, sửa, khóa tài khoản | ✔ | | |
| Khôi phục dữ liệu | ✔ | Khi chưa có Chủ cửa hàng | |

Khóa hoặc đổi quyền một tài khoản thì người đang dùng bị đăng xuất ngay, kể cả ở máy khác. Mật khẩu được băm bằng PBKDF2.

## Cấu trúc dự án

```text
PC_Builder
├── src
│   ├── PCManagement.Domain           Thực thể, enum, hằng số
│   ├── PCManagement.Application      Nghiệp vụ, DTO, interface
│   ├── PCManagement.Infrastructure   EF Core, SQL Server, nhập / xuất file, sao lưu
│   └── PCManagement.WPF              Giao diện, ViewModel, khởi động
├── tests/PCManagement.Tests          Test tự động (xUnit)
├── demo/PCAdvisor.Demo               Bản chạy thử, lưu XML, không cần SQL Server
├── database                          Script SQL
├── docs                              Hướng dẫn, thiết kế, kiểm thử, phiên bản
└── scripts                           Đóng gói bản phát hành
```

```mermaid
flowchart LR
    WPF["WPF (View, ViewModel)"] --> App["Application (nghiệp vụ)"]
    WPF --> Infra["Infrastructure (SQL Server, file)"]
    Infra --> App
    App --> Domain["Domain (thực thể)"]
```

Mỗi module (Catalog, Compatibility, Recommendation, Quotation, Import, Settings) dùng cùng tên thư mục ở các tầng. Chi tiết: [Thiết kế kiến trúc](docs/thiet-ke/ThietKeKienTruc.md).

## Kiểm thử

```powershell
dotnet test PCManagement.sln
```

275 test, không cần SQL Server. Kịch bản kiểm thử giao diện: [KiemThu.md](docs/kiem-thu/KiemThu.md).
