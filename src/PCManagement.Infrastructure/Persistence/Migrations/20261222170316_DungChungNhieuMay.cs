using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DungChungNhieuMay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PhienBan",
                table: "LinhKien",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PhienBan",
                table: "BaoGia",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "AnhLuuTru",
                columns: table => new
                {
                    TenFile = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    NoiDung = table.Column<byte[]>(type: "varbinary(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnhLuuTru", x => x.TenFile);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AnhLuuTru");

            migrationBuilder.DropColumn(
                name: "PhienBan",
                table: "LinhKien");

            migrationBuilder.DropColumn(
                name: "PhienBan",
                table: "BaoGia");
        }
    }
}
