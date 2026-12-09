using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddThongBaoNguoiNhan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ThongBao_NhanVien_NguoiNhanId",
                table: "ThongBao");

            migrationBuilder.DropIndex(
                name: "IX_ThongBao_NguoiNhanId",
                table: "ThongBao");

            migrationBuilder.DropColumn(
                name: "NguoiNhanId",
                table: "ThongBao");

            migrationBuilder.DropColumn(
                name: "ThoiGianTao",
                table: "ThongBao");

            migrationBuilder.DropColumn(
                name: "TrangThaiDoc",
                table: "ThongBao");

            migrationBuilder.AddColumn<Guid>(
                name: "NhanVienId",
                table: "ThongBao",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ThongBaoNguoiNhan",
                columns: table => new
                {
                    ThongBaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NhanVienId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DaDoc = table.Column<bool>(type: "bit", nullable: false),
                    NgayDoc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThongBaoNguoiNhan", x => new { x.ThongBaoId, x.NhanVienId });
                    table.ForeignKey(
                        name: "FK_ThongBaoNguoiNhan_NhanVien_NhanVienId",
                        column: x => x.NhanVienId,
                        principalTable: "NhanVien",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ThongBaoNguoiNhan_ThongBao_ThongBaoId",
                        column: x => x.ThongBaoId,
                        principalTable: "ThongBao",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ThongBao_NhanVienId",
                table: "ThongBao",
                column: "NhanVienId");

            migrationBuilder.CreateIndex(
                name: "IX_ThongBaoNguoiNhan_NhanVienId",
                table: "ThongBaoNguoiNhan",
                column: "NhanVienId");

            migrationBuilder.AddForeignKey(
                name: "FK_ThongBao_NhanVien_NhanVienId",
                table: "ThongBao",
                column: "NhanVienId",
                principalTable: "NhanVien",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ThongBao_NhanVien_NhanVienId",
                table: "ThongBao");

            migrationBuilder.DropTable(
                name: "ThongBaoNguoiNhan");

            migrationBuilder.DropIndex(
                name: "IX_ThongBao_NhanVienId",
                table: "ThongBao");

            migrationBuilder.DropColumn(
                name: "NhanVienId",
                table: "ThongBao");

            migrationBuilder.AddColumn<Guid>(
                name: "NguoiNhanId",
                table: "ThongBao",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<DateTime>(
                name: "ThoiGianTao",
                table: "ThongBao",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<bool>(
                name: "TrangThaiDoc",
                table: "ThongBao",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_ThongBao_NguoiNhanId",
                table: "ThongBao",
                column: "NguoiNhanId");

            migrationBuilder.AddForeignKey(
                name: "FK_ThongBao_NhanVien_NguoiNhanId",
                table: "ThongBao",
                column: "NguoiNhanId",
                principalTable: "NhanVien",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
