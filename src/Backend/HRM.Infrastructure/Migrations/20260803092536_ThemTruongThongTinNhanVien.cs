using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ThemTruongThongTinNhanVien : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AnhTheNhanVien",
                table: "NhanVien",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CCCD",
                table: "NhanVien",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DanToc",
                table: "NhanVien",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "QueQuan",
                table: "NhanVien",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TrinhDoHocVan",
                table: "NhanVien",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AnhTheNhanVien",
                table: "NhanVien");

            migrationBuilder.DropColumn(
                name: "CCCD",
                table: "NhanVien");

            migrationBuilder.DropColumn(
                name: "DanToc",
                table: "NhanVien");

            migrationBuilder.DropColumn(
                name: "QueQuan",
                table: "NhanVien");

            migrationBuilder.DropColumn(
                name: "TrinhDoHocVan",
                table: "NhanVien");
        }
    }
}
