using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NhanSu.Api.Migrations
{
    /// <inheritdoc />
    public partial class ThemPhanQuyenDuAn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_VaiTro_Quyen_HoatDong",
                table: "VaiTro_Quyen");

            migrationBuilder.AddColumn<int>(
                name: "PhienBanKhoiTaoQuyenDuAn",
                table: "VaiTro",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "PhamViVaiTroQuyenDuAn",
                columns: table => new
                {
                    VaiTroId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChucNangId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HoatDong = table.Column<int>(type: "int", nullable: false),
                    PhamVi = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhamViVaiTroQuyenDuAn", x => new { x.VaiTroId, x.ChucNangId, x.HoatDong });
                    table.CheckConstraint("CK_PhamViVaiTroQuyenDuAn_PhamVi", "[PhamVi] IN (1, 2, 3)");
                    table.ForeignKey(
                        name: "FK_PhamViVaiTroQuyenDuAn_VaiTro_Quyen_VaiTroId_ChucNangId_HoatDong",
                        columns: x => new { x.VaiTroId, x.ChucNangId, x.HoatDong },
                        principalTable: "VaiTro_Quyen",
                        principalColumns: new[] { "VaiTroId", "ChucNangId", "HoatDong" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_VaiTro_Quyen_HoatDong",
                table: "VaiTro_Quyen",
                sql: "[HoatDong] BETWEEN 1 AND 19");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PhamViVaiTroQuyenDuAn");

            migrationBuilder.DropCheckConstraint(
                name: "CK_VaiTro_Quyen_HoatDong",
                table: "VaiTro_Quyen");

            migrationBuilder.DropColumn(
                name: "PhienBanKhoiTaoQuyenDuAn",
                table: "VaiTro");

            migrationBuilder.AddCheckConstraint(
                name: "CK_VaiTro_Quyen_HoatDong",
                table: "VaiTro_Quyen",
                sql: "[HoatDong] IN (1, 2, 3, 4, 5, 6)");
        }
    }
}
