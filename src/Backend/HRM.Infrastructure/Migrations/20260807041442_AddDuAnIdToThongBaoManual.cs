using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDuAnIdToThongBaoManual : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DuAnId",
                table: "ThongBao",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ThongBao_DuAnId",
                table: "ThongBao",
                column: "DuAnId");

            migrationBuilder.AddForeignKey(
                name: "FK_ThongBao_DuAn_DuAnId",
                table: "ThongBao",
                column: "DuAnId",
                principalTable: "DuAn",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ThongBao_DuAn_DuAnId",
                table: "ThongBao");

            migrationBuilder.DropIndex(
                name: "IX_ThongBao_DuAnId",
                table: "ThongBao");

            migrationBuilder.DropColumn(
                name: "DuAnId",
                table: "ThongBao");
        }
    }
}
