## Mô tả
<!-- PR này làm gì, thuộc module nào. Liên kết Issue: Closes #… -->

## Ảnh chụp màn hình (nếu có giao diện)

## Cách kiểm thử
<!-- Các bước để người xem tự kiểm tra -->

## Checklist
- [ ] Build không lỗi, không thêm cảnh báo mới
- [ ] `dotnet test` đạt hết
- [ ] Không có nghiệp vụ trong `*.xaml.cs`
- [ ] Đã gộp `main` mới nhất vào nhánh
- [ ] Không commit `appsettings.Local.json`, mật khẩu, `bin/`, `obj/`
- [ ] Đổi cấu trúc CSDL thì đã có migration và cập nhật `database/01_CreateDatabase.sql`
