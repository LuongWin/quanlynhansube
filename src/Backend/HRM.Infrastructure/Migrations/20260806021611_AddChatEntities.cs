using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddChatEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TepDinhKem_TinNhan_TinNhanId",
                table: "TepDinhKem");

            migrationBuilder.DropTable(
                name: "TinNhan");

            migrationBuilder.DropIndex(
                name: "IX_TepDinhKem_TinNhanId",
                table: "TepDinhKem");

            migrationBuilder.DropColumn(
                name: "TinNhanId",
                table: "TepDinhKem");

            migrationBuilder.CreateTable(
                name: "CuocTroChuyen",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoaiCuocTroChuyen = table.Column<int>(type: "int", nullable: false),
                    TenCuocTroChuyen = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MieuTa = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NguoiTaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DaXoa = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CuocTroChuyen", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CuocTroChuyen_NhanVien_NguoiTaoId",
                        column: x => x.NguoiTaoId,
                        principalTable: "NhanVien",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ThanhVienCuocTroChuyen",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuocTroChuyenId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NhanVienId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VaiTroThanhVien = table.Column<int>(type: "int", nullable: false),
                    NgayRoiDi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NguoiTaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DaXoa = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThanhVienCuocTroChuyen", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ThanhVienCuocTroChuyen_CuocTroChuyen_CuocTroChuyenId",
                        column: x => x.CuocTroChuyenId,
                        principalTable: "CuocTroChuyen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ThanhVienCuocTroChuyen_NhanVien_NhanVienId",
                        column: x => x.NhanVienId,
                        principalTable: "NhanVien",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CuocTroChuyen_NguoiTaoId",
                table: "CuocTroChuyen",
                column: "NguoiTaoId");

            migrationBuilder.CreateIndex(
                name: "IX_ThanhVienCuocTroChuyen_CuocTroChuyenId",
                table: "ThanhVienCuocTroChuyen",
                column: "CuocTroChuyenId");

            migrationBuilder.CreateIndex(
                name: "IX_ThanhVienCuocTroChuyen_NhanVienId",
                table: "ThanhVienCuocTroChuyen",
                column: "NhanVienId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ThanhVienCuocTroChuyen");

            migrationBuilder.DropTable(
                name: "CuocTroChuyen");

            migrationBuilder.AddColumn<Guid>(
                name: "TinNhanId",
                table: "TepDinhKem",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TinNhan",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NguoiGuiId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NguoiNhanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DaDoc = table.Column<bool>(type: "bit", nullable: false),
                    DaXoa = table.Column<bool>(type: "bit", nullable: false),
                    LoaiNoiDung = table.Column<int>(type: "int", nullable: false),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NguoiTaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    NoiDung = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ThoiGianDoc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ThoiGianGui = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TinNhan", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TinNhan_NhanVien_NguoiGuiId",
                        column: x => x.NguoiGuiId,
                        principalTable: "NhanVien",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TinNhan_NhanVien_NguoiNhanId",
                        column: x => x.NguoiNhanId,
                        principalTable: "NhanVien",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TepDinhKem_TinNhanId",
                table: "TepDinhKem",
                column: "TinNhanId");

            migrationBuilder.CreateIndex(
                name: "IX_TinNhan_NguoiGuiId",
                table: "TinNhan",
                column: "NguoiGuiId");

            migrationBuilder.CreateIndex(
                name: "IX_TinNhan_NguoiNhanId",
                table: "TinNhan",
                column: "NguoiNhanId");

            migrationBuilder.AddForeignKey(
                name: "FK_TepDinhKem_TinNhan_TinNhanId",
                table: "TepDinhKem",
                column: "TinNhanId",
                principalTable: "TinNhan",
                principalColumn: "Id");
        }
    }
}
