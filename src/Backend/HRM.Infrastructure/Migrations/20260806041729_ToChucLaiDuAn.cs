using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ToChucLaiDuAn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GiaoViec_PhongBan_PhongBanId",
                table: "GiaoViec");

            migrationBuilder.RenameColumn(
                name: "PhongBanId",
                table: "GiaoViec",
                newName: "DuAnId");

            migrationBuilder.RenameIndex(
                name: "IX_GiaoViec_PhongBanId",
                table: "GiaoViec",
                newName: "IX_GiaoViec_DuAnId");

            migrationBuilder.CreateTable(
                name: "DuAn",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenDuAn = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NgayBatDau = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NgayKetThucDuKien = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NgayKetThucThucTe = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TrangThaiDuAn = table.Column<int>(type: "int", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NguoiTaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DaXoa = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DuAn", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ThanhVienDuAn",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DuAnId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NhanVienId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VaiTroDuAn = table.Column<int>(type: "int", nullable: false),
                    TyLePhanBo = table.Column<int>(type: "int", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NguoiTaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DaXoa = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThanhVienDuAn", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ThanhVienDuAn_DuAn_DuAnId",
                        column: x => x.DuAnId,
                        principalTable: "DuAn",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ThanhVienDuAn_NhanVien_NhanVienId",
                        column: x => x.NhanVienId,
                        principalTable: "NhanVien",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ThanhVienDuAn_DuAnId",
                table: "ThanhVienDuAn",
                column: "DuAnId");

            migrationBuilder.CreateIndex(
                name: "IX_ThanhVienDuAn_NhanVienId",
                table: "ThanhVienDuAn",
                column: "NhanVienId");

            migrationBuilder.AddForeignKey(
                name: "FK_GiaoViec_DuAn_DuAnId",
                table: "GiaoViec",
                column: "DuAnId",
                principalTable: "DuAn",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GiaoViec_DuAn_DuAnId",
                table: "GiaoViec");

            migrationBuilder.DropTable(
                name: "ThanhVienDuAn");

            migrationBuilder.DropTable(
                name: "DuAn");

            migrationBuilder.RenameColumn(
                name: "DuAnId",
                table: "GiaoViec",
                newName: "PhongBanId");

            migrationBuilder.RenameIndex(
                name: "IX_GiaoViec_DuAnId",
                table: "GiaoViec",
                newName: "IX_GiaoViec_PhongBanId");

            migrationBuilder.AddForeignKey(
                name: "FK_GiaoViec_PhongBan_PhongBanId",
                table: "GiaoViec",
                column: "PhongBanId",
                principalTable: "PhongBan",
                principalColumn: "Id");
        }
    }
}
