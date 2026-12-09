using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ThemQuanLyTrucTiep : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "QuanLyTrucTiepId",
                table: "NhanVien",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ChucVuQuanLyId",
                table: "ChucVu",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_NhanVien_QuanLyTrucTiepId",
                table: "NhanVien",
                column: "QuanLyTrucTiepId");

            migrationBuilder.CreateIndex(
                name: "IX_ChucVu_ChucVuQuanLyId",
                table: "ChucVu",
                column: "ChucVuQuanLyId");

            migrationBuilder.AddForeignKey(
                name: "FK_ChucVu_ChucVu_ChucVuQuanLyId",
                table: "ChucVu",
                column: "ChucVuQuanLyId",
                principalTable: "ChucVu",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_NhanVien_NhanVien_QuanLyTrucTiepId",
                table: "NhanVien",
                column: "QuanLyTrucTiepId",
                principalTable: "NhanVien",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChucVu_ChucVu_ChucVuQuanLyId",
                table: "ChucVu");

            migrationBuilder.DropForeignKey(
                name: "FK_NhanVien_NhanVien_QuanLyTrucTiepId",
                table: "NhanVien");

            migrationBuilder.DropIndex(
                name: "IX_NhanVien_QuanLyTrucTiepId",
                table: "NhanVien");

            migrationBuilder.DropIndex(
                name: "IX_ChucVu_ChucVuQuanLyId",
                table: "ChucVu");

            migrationBuilder.DropColumn(
                name: "QuanLyTrucTiepId",
                table: "NhanVien");

            migrationBuilder.DropColumn(
                name: "ChucVuQuanLyId",
                table: "ChucVu");
        }
    }
}
