using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MotChuCuaHang : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "YeuCauMatKhauLuc",
                table: "NguoiDung",
                type: "datetime2",
                nullable: true);

            // Trước bản 2.4 có thể có nhiều "Chủ cửa hàng". Từ bản này chỉ một người giữ quyền đó, nên các tài khoản cũ thành Quản lý
            // và phần mềm nhắc tạo tài khoản Chủ cửa hàng.
            migrationBuilder.Sql("UPDATE [NguoiDung] SET [VaiTro] = N'QuanLy' WHERE [VaiTro] = N'ChuCuaHang';");
            migrationBuilder.Sql("UPDATE [NguoiDung] SET [HoTen] = N'Quản lý' WHERE [TenDangNhap] = N'admin' AND [HoTen] = N'Chủ cửa hàng';");

            migrationBuilder.CreateIndex(
                name: "UX_NguoiDung_MotChuCuaHang",
                table: "NguoiDung",
                column: "VaiTro",
                unique: true,
                filter: "[VaiTro] = N'ChuCuaHang'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_NguoiDung_MotChuCuaHang",
                table: "NguoiDung");

            migrationBuilder.Sql("UPDATE [NguoiDung] SET [VaiTro] = N'ChuCuaHang' WHERE [VaiTro] = N'QuanLy';");

            migrationBuilder.DropColumn(
                name: "YeuCauMatKhauLuc",
                table: "NguoiDung");
        }
    }
}
