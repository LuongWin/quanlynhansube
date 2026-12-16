using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ThongBao.Api.Migrations
{
    /// <inheritdoc />
    public partial class ThemChatVpdt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Chat_HoiThoai",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LaNhom = table.Column<bool>(type: "bit", nullable: false),
                    CapTrucTiep = table.Column<string>(type: "nvarchar(65)", maxLength: 65, nullable: true),
                    Ten = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    LuuTru = table.Column<bool>(type: "bit", nullable: false),
                    GiaiTan = table.Column<bool>(type: "bit", nullable: false),
                    ChiQuanTriNhanTin = table.Column<bool>(type: "bit", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LanThayDoi = table.Column<long>(type: "bigint", nullable: false),
                    PhienBan = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chat_HoiThoai", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Chat_NhatKy",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HoiThoaiId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NguoiThucHienId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DoiTuongId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    HanhDong = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Ngay = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chat_NhatKy", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Chat_NhatKy_Chat_HoiThoai_HoiThoaiId",
                        column: x => x.HoiThoaiId,
                        principalTable: "Chat_HoiThoai",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Chat_ThanhVien",
                columns: table => new
                {
                    HoiThoaiId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaiKhoanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HoTen = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    VaiTro = table.Column<int>(type: "int", nullable: false),
                    HoatDong = table.Column<bool>(type: "bit", nullable: false),
                    NgayThamGia = table.Column<DateTime>(type: "datetime2", nullable: false),
                    XemLichSuCu = table.Column<bool>(type: "bit", nullable: false),
                    DaDocDen = table.Column<long>(type: "bigint", nullable: false),
                    PhienBan = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chat_ThanhVien", x => new { x.HoiThoaiId, x.TaiKhoanId });
                    table.ForeignKey(
                        name: "FK_Chat_ThanhVien_Chat_HoiThoai_HoiThoaiId",
                        column: x => x.HoiThoaiId,
                        principalTable: "Chat_HoiThoai",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Chat_TinNhan",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ThuTu = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HoiThoaiId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NguoiGuiId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenNguoiGui = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    NoiDungBaoVe = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TraLoiId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TepId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TenTep = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    DungLuong = table.Column<long>(type: "bigint", nullable: true),
                    MaYeuCau = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    DauVanTay = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    NgayGui = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NgaySua = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ThuHoi = table.Column<bool>(type: "bit", nullable: false),
                    PhienBan = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chat_TinNhan", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Chat_TinNhan_Chat_HoiThoai_HoiThoaiId",
                        column: x => x.HoiThoaiId,
                        principalTable: "Chat_HoiThoai",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Chat_HoiThoai_CapTrucTiep",
                table: "Chat_HoiThoai",
                column: "CapTrucTiep",
                unique: true,
                filter: "[CapTrucTiep] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Chat_NhatKy_HoiThoaiId_Ngay",
                table: "Chat_NhatKy",
                columns: new[] { "HoiThoaiId", "Ngay" });

            migrationBuilder.CreateIndex(
                name: "IX_Chat_ThanhVien_TaiKhoanId_HoatDong",
                table: "Chat_ThanhVien",
                columns: new[] { "TaiKhoanId", "HoatDong" });

            migrationBuilder.CreateIndex(
                name: "IX_Chat_TinNhan_HoiThoaiId_ThuTu",
                table: "Chat_TinNhan",
                columns: new[] { "HoiThoaiId", "ThuTu" });

            migrationBuilder.CreateIndex(
                name: "IX_Chat_TinNhan_NguoiGuiId_MaYeuCau",
                table: "Chat_TinNhan",
                columns: new[] { "NguoiGuiId", "MaYeuCau" },
                unique: true,
                filter: "[MaYeuCau] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Chat_TinNhan_TepId",
                table: "Chat_TinNhan",
                column: "TepId",
                unique: true,
                filter: "[TepId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Chat_TinNhan_ThuTu",
                table: "Chat_TinNhan",
                column: "ThuTu",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Chat_NhatKy");

            migrationBuilder.DropTable(
                name: "Chat_ThanhVien");

            migrationBuilder.DropTable(
                name: "Chat_TinNhan");

            migrationBuilder.DropTable(
                name: "Chat_HoiThoai");
        }
    }
}
