using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixThongBaoNhanVienRel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ThongBao_NhanVien_NhanVienId",
                table: "ThongBao");

            migrationBuilder.DropIndex(
                name: "IX_ThongBao_NhanVienId",
                table: "ThongBao");

            migrationBuilder.DropColumn(
                name: "NhanVienId",
                table: "ThongBao");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "NhanVienId",
                table: "ThongBao",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ThongBao_NhanVienId",
                table: "ThongBao",
                column: "NhanVienId");

            migrationBuilder.AddForeignKey(
                name: "FK_ThongBao_NhanVien_NhanVienId",
                table: "ThongBao",
                column: "NhanVienId",
                principalTable: "NhanVien",
                principalColumn: "Id");
        }
    }
}
