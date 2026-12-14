using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NghiPhep.Api.Migrations
{
    /// <inheritdoc />
    public partial class ThemTienTrinhThongBao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TienTrinhThongBaoDonTu",
                columns: table => new
                {
                    MaSuKien = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DonTuId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HanhDong = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TrangThai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NoiDungSuKien = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LanGuiCuoi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SoLanGui = table.Column<int>(type: "int", nullable: false),
                    ThongBaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ThoiDiemDaLuu = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NgayHoanTat = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PhienBan = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TienTrinhThongBaoDonTu", x => x.MaSuKien);
                    table.ForeignKey(
                        name: "FK_TienTrinhThongBaoDonTu_DonTu_DonTuId",
                        column: x => x.DonTuId,
                        principalTable: "DonTu",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TienTrinhThongBaoDonTu_DonTuId_NgayTao",
                table: "TienTrinhThongBaoDonTu",
                columns: new[] { "DonTuId", "NgayTao" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TienTrinhThongBaoDonTu");
        }
    }
}
