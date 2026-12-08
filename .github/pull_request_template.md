## Mô tả
<!-- PR này làm gì, thuộc module nào. Liên kết Issue: Closes #… -->

## Ảnh chụp màn hình (nếu có giao diện)

## Cách kiểm thử
<!-- Các bước để reviewer tự kiểm tra -->

## Checklist
- [ ] Build không lỗi, không thêm warning mới
- [ ] `dotnet test` pass
- [ ] Chỉ sửa file trong folder của module mình (file ★ đã hỏi chủ file)
- [ ] Không có code nghiệp vụ trong `*.xaml.cs`
- [ ] Đã merge `develop` mới nhất vào nhánh
- [ ] Không commit `appsettings.Local.json`, `bin/`, `obj/`
- [ ] Không tự tạo Migration (chỉ Database Lead)
