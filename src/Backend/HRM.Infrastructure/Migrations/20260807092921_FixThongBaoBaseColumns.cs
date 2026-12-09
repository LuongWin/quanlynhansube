using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixThongBaoBaseColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "DaXoa",
                table: "ThongBaoNguoiNhan",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "Id",
                table: "ThongBaoNguoiNhan",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<DateTime>(
                name: "NgayCapNhat",
                table: "ThongBaoNguoiNhan",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "NgayTao",
                table: "ThongBaoNguoiNhan",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<Guid>(
                name: "NguoiTaoId",
                table: "ThongBaoNguoiNhan",
                type: "uniqueidentifier",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DaXoa",
                table: "ThongBaoNguoiNhan");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "ThongBaoNguoiNhan");

            migrationBuilder.DropColumn(
                name: "NgayCapNhat",
                table: "ThongBaoNguoiNhan");

            migrationBuilder.DropColumn(
                name: "NgayTao",
                table: "ThongBaoNguoiNhan");

            migrationBuilder.DropColumn(
                name: "NguoiTaoId",
                table: "ThongBaoNguoiNhan");
        }
    }
}
