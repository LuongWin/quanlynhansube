using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveShadowNhanVienIdFromThanhVienChat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_ThanhVienCuocTroChuyen_NhanVien_NhanVienId')
                BEGIN
                    ALTER TABLE [ThanhVienCuocTroChuyen] DROP CONSTRAINT [FK_ThanhVienCuocTroChuyen_NhanVien_NhanVienId];
                END

                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ThanhVienCuocTroChuyen_NhanVienId' AND object_id = OBJECT_ID('ThanhVienCuocTroChuyen'))
                BEGIN
                    DROP INDEX [IX_ThanhVienCuocTroChuyen_NhanVienId] ON [ThanhVienCuocTroChuyen];
                END

                IF EXISTS (SELECT 1 FROM sys.columns WHERE name = 'NhanVienId' AND object_id = OBJECT_ID('ThanhVienCuocTroChuyen'))
                BEGIN
                    ALTER TABLE [ThanhVienCuocTroChuyen] DROP COLUMN [NhanVienId];
                END
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "NhanVienId",
                table: "ThanhVienCuocTroChuyen",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ThanhVienCuocTroChuyen_NhanVienId",
                table: "ThanhVienCuocTroChuyen",
                column: "NhanVienId");

            migrationBuilder.AddForeignKey(
                name: "FK_ThanhVienCuocTroChuyen_NhanVien_NhanVienId",
                table: "ThanhVienCuocTroChuyen",
                column: "NhanVienId",
                principalTable: "NhanVien",
                principalColumn: "Id");
        }
    }
}
