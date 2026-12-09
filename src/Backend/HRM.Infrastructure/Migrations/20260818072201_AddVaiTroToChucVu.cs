using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddVaiTroToChucVu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "VaiTroId",
                table: "ChucVu",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChucVu_VaiTroId",
                table: "ChucVu",
                column: "VaiTroId");

            migrationBuilder.AddForeignKey(
                name: "FK_ChucVu_VaiTro_VaiTroId",
                table: "ChucVu",
                column: "VaiTroId",
                principalTable: "VaiTro",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChucVu_VaiTro_VaiTroId",
                table: "ChucVu");

            migrationBuilder.DropIndex(
                name: "IX_ChucVu_VaiTroId",
                table: "ChucVu");

            migrationBuilder.DropColumn(
                name: "VaiTroId",
                table: "ChucVu");
        }
    }
}
