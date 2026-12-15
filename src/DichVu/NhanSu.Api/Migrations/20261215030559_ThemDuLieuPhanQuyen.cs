using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NhanSu.Api.Migrations
{
    /// <inheritdoc />
    public partial class ThemDuLieuPhanQuyen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PhienBanKhoiTaoQuyen",
                table: "VaiTro",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "ChucNang",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MaChucNang = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    TenChucNang = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ChucNangChaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DuongDan = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    BieuTuong = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ThuTu = table.Column<int>(type: "int", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NguoiTaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DaXoa = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChucNang", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChucNang_ChucNang_ChucNangChaId",
                        column: x => x.ChucNangChaId,
                        principalTable: "ChucNang",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VaiTro_Quyen",
                columns: table => new
                {
                    VaiTroId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChucNangId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HoatDong = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VaiTro_Quyen", x => new { x.VaiTroId, x.ChucNangId, x.HoatDong });
                    table.CheckConstraint("CK_VaiTro_Quyen_HoatDong", "[HoatDong] IN (1, 2, 3, 4, 5, 6)");
                    table.ForeignKey(
                        name: "FK_VaiTro_Quyen_ChucNang_ChucNangId",
                        column: x => x.ChucNangId,
                        principalTable: "ChucNang",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VaiTro_Quyen_VaiTro_VaiTroId",
                        column: x => x.VaiTroId,
                        principalTable: "VaiTro",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChucNang_ChucNangChaId",
                table: "ChucNang",
                column: "ChucNangChaId");

            migrationBuilder.CreateIndex(
                name: "IX_ChucNang_MaChucNang",
                table: "ChucNang",
                column: "MaChucNang",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VaiTro_Quyen_ChucNangId",
                table: "VaiTro_Quyen",
                column: "ChucNangId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VaiTro_Quyen");

            migrationBuilder.DropTable(
                name: "ChucNang");

            migrationBuilder.DropColumn(
                name: "PhienBanKhoiTaoQuyen",
                table: "VaiTro");
        }
    }
}
