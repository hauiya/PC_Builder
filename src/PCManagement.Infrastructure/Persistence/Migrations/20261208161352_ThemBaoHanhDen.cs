using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PCManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ThemBaoHanhDen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "BaoHanhDen",
                table: "BaoGia",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BaoHanhDen",
                table: "BaoGia");
        }
    }
}
