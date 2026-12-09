using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPhongBanIdToThongBao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PhongBanId",
                table: "ThongBao",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ThongBao_PhongBanId",
                table: "ThongBao",
                column: "PhongBanId");

            migrationBuilder.AddForeignKey(
                name: "FK_ThongBao_PhongBan_PhongBanId",
                table: "ThongBao",
                column: "PhongBanId",
                principalTable: "PhongBan",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ThongBao_PhongBan_PhongBanId",
                table: "ThongBao");

            migrationBuilder.DropIndex(
                name: "IX_ThongBao_PhongBanId",
                table: "ThongBao");

            migrationBuilder.DropColumn(
                name: "PhongBanId",
                table: "ThongBao");
        }
    }
}
