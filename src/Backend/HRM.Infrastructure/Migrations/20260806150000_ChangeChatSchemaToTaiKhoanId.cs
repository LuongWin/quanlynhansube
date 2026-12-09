using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ChangeChatSchemaToTaiKhoanId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Drop existing foreign key to NhanVien
            migrationBuilder.DropForeignKey(
                name: "FK_ThanhVienCuocTroChuyen_NhanVien_NhanVienId",
                table: "ThanhVienCuocTroChuyen");

            // Drop index on NhanVienId
            migrationBuilder.DropIndex(
                name: "IX_ThanhVienCuocTroChuyen_NhanVienId",
                table: "ThanhVienCuocTroChuyen");

            // Add TaiKhoanId column (nullable first)
            migrationBuilder.AddColumn<Guid>(
                name: "TaiKhoanId",
                table: "ThanhVienCuocTroChuyen",
                type: "uniqueidentifier",
                nullable: true);

            // Copy data from NhanVienId to TaiKhoanId via join with NhanVien table
            // This SQL script migrates existing data
            migrationBuilder.Sql(@"
                UPDATE [ThanhVienCuocTroChuyen]
                SET [TaiKhoanId] = nv.[TaiKhoanId]
                FROM [ThanhVienCuocTroChuyen] tvc
                INNER JOIN [NhanVien] nv ON tvc.[NhanVienId] = nv.[Id]
                WHERE tvc.[TaiKhoanId] IS NULL
            ");

            // Make TaiKhoanId non-nullable now
            migrationBuilder.AlterColumn<Guid>(
                name: "TaiKhoanId",
                table: "ThanhVienCuocTroChuyen",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            // Add foreign key to TaiKhoan
            migrationBuilder.AddForeignKey(
                name: "FK_ThanhVienCuocTroChuyen_TaiKhoan_TaiKhoanId",
                table: "ThanhVienCuocTroChuyen",
                column: "TaiKhoanId",
                principalTable: "TaiKhoan",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            // Create index on TaiKhoanId
            migrationBuilder.CreateIndex(
                name: "IX_ThanhVienCuocTroChuyen_TaiKhoanId",
                table: "ThanhVienCuocTroChuyen",
                column: "TaiKhoanId");

            // Drop NhanVienId column
            migrationBuilder.DropColumn(
                name: "NhanVienId",
                table: "ThanhVienCuocTroChuyen");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Restore NhanVienId column
            migrationBuilder.AddColumn<Guid>(
                name: "NhanVienId",
                table: "ThanhVienCuocTroChuyen",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: Guid.Empty);

            // Copy data back from TaiKhoanId to NhanVienId
            migrationBuilder.Sql(@"
                UPDATE [ThanhVienCuocTroChuyen]
                SET [NhanVienId] = nv.[Id]
                FROM [ThanhVienCuocTroChuyen] tvc
                INNER JOIN [NhanVien] nv ON tvc.[TaiKhoanId] = nv.[TaiKhoanId]
            ");

            // Drop foreign key to TaiKhoan
            migrationBuilder.DropForeignKey(
                name: "FK_ThanhVienCuocTroChuyen_TaiKhoan_TaiKhoanId",
                table: "ThanhVienCuocTroChuyen");

            // Drop index on TaiKhoanId
            migrationBuilder.DropIndex(
                name: "IX_ThanhVienCuocTroChuyen_TaiKhoanId",
                table: "ThanhVienCuocTroChuyen");

            // Drop TaiKhoanId column
            migrationBuilder.DropColumn(
                name: "TaiKhoanId",
                table: "ThanhVienCuocTroChuyen");

            // Add back foreign key to NhanVien
            migrationBuilder.AddForeignKey(
                name: "FK_ThanhVienCuocTroChuyen_NhanVien_NhanVienId",
                table: "ThanhVienCuocTroChuyen",
                column: "NhanVienId",
                principalTable: "NhanVien",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Add back index on NhanVienId
            migrationBuilder.CreateIndex(
                name: "IX_ThanhVienCuocTroChuyen_NhanVienId",
                table: "ThanhVienCuocTroChuyen",
                column: "NhanVienId");
        }
    }
}
