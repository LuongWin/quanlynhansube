using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateGiaoViecFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "HanChot",
                table: "GiaoViec",
                newName: "NgayHanChot");

            migrationBuilder.AddColumn<int>(
                name: "DiemDanhGia",
                table: "GiaoViec",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "NgayBatDau",
                table: "GiaoViec",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "NhanXetPM",
                table: "GiaoViec",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DiemDanhGia",
                table: "GiaoViec");

            migrationBuilder.DropColumn(
                name: "NgayBatDau",
                table: "GiaoViec");

            migrationBuilder.DropColumn(
                name: "NhanXetPM",
                table: "GiaoViec");

            migrationBuilder.RenameColumn(
                name: "NgayHanChot",
                table: "GiaoViec",
                newName: "HanChot");
        }
    }
}
