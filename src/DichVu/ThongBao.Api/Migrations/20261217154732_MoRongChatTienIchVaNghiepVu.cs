using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ThongBao.Api.Migrations
{
    /// <inheritdoc />
    public partial class MoRongChatTienIchVaNghiepVu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "LaChuyenTiep",
                table: "Chat_TinNhan",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "Chat_BieuCam",
                columns: table => new
                {
                    TinNhanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaiKhoanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Ma = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chat_BieuCam", x => new { x.TinNhanId, x.TaiKhoanId, x.Ma });
                    table.ForeignKey(
                        name: "FK_Chat_BieuCam_Chat_TinNhan_TinNhanId",
                        column: x => x.TinNhanId,
                        principalTable: "Chat_TinNhan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Chat_BinhChon",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TinNhanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HoiThoaiId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NguoiTaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TieuDeBaoVe = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NhieuLuaChon = table.Column<bool>(type: "bit", nullable: false),
                    ChoThemLuaChon = table.Column<bool>(type: "bit", nullable: false),
                    DaDong = table.Column<bool>(type: "bit", nullable: false),
                    HanChot = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chat_BinhChon", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Chat_BinhChon_Chat_TinNhan_TinNhanId",
                        column: x => x.TinNhanId,
                        principalTable: "Chat_TinNhan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Chat_GhimTin",
                columns: table => new
                {
                    HoiThoaiId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TinNhanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NguoiGhimId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NgayGhim = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chat_GhimTin", x => new { x.HoiThoaiId, x.TinNhanId });
                    table.ForeignKey(
                        name: "FK_Chat_GhimTin_Chat_HoiThoai_HoiThoaiId",
                        column: x => x.HoiThoaiId,
                        principalTable: "Chat_HoiThoai",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Chat_GhimTin_Chat_TinNhan_TinNhanId",
                        column: x => x.TinNhanId,
                        principalTable: "Chat_TinNhan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Chat_LienKetNhiemVu",
                columns: table => new
                {
                    TinNhanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CongViecId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NguoiLienKetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chat_LienKetNhiemVu", x => new { x.TinNhanId, x.CongViecId });
                    table.ForeignKey(
                        name: "FK_Chat_LienKetNhiemVu_Chat_TinNhan_TinNhanId",
                        column: x => x.TinNhanId,
                        principalTable: "Chat_TinNhan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Chat_MauTin",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaiKhoanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Ten = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NoiDungBaoVe = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chat_MauTin", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Chat_NhacHen",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaiKhoanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NhanVienId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HoiThoaiId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TinNhanId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    NoiDungBaoVe = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    GioNhac = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DaGui = table.Column<bool>(type: "bit", nullable: false),
                    DaHuy = table.Column<bool>(type: "bit", nullable: false),
                    PhienBan = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chat_NhacHen", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Chat_NhacHen_Chat_HoiThoai_HoiThoaiId",
                        column: x => x.HoiThoaiId,
                        principalTable: "Chat_HoiThoai",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Chat_Nhan",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaiKhoanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Ten = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Mau = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chat_Nhan", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Chat_TepTin",
                columns: table => new
                {
                    TepId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TinNhanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenTep = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    DungLuong = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chat_TepTin", x => x.TepId);
                    table.ForeignKey(
                        name: "FK_Chat_TepTin_Chat_TinNhan_TinNhanId",
                        column: x => x.TinNhanId,
                        principalTable: "Chat_TinNhan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Chat_TuyChon",
                columns: table => new
                {
                    HoiThoaiId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaiKhoanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Ghim = table.Column<bool>(type: "bit", nullable: false),
                    TatThongBao = table.Column<bool>(type: "bit", nullable: false),
                    ChuaDocThuCong = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chat_TuyChon", x => new { x.HoiThoaiId, x.TaiKhoanId });
                    table.ForeignKey(
                        name: "FK_Chat_TuyChon_Chat_HoiThoai_HoiThoaiId",
                        column: x => x.HoiThoaiId,
                        principalTable: "Chat_HoiThoai",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Chat_LuaChonBinhChon",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BinhChonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NoiDungBaoVe = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chat_LuaChonBinhChon", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Chat_LuaChonBinhChon_Chat_BinhChon_BinhChonId",
                        column: x => x.BinhChonId,
                        principalTable: "Chat_BinhChon",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Chat_NhanHoiThoai",
                columns: table => new
                {
                    NhanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HoiThoaiId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chat_NhanHoiThoai", x => new { x.NhanId, x.HoiThoaiId });
                    table.ForeignKey(
                        name: "FK_Chat_NhanHoiThoai_Chat_HoiThoai_HoiThoaiId",
                        column: x => x.HoiThoaiId,
                        principalTable: "Chat_HoiThoai",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Chat_NhanHoiThoai_Chat_Nhan_NhanId",
                        column: x => x.NhanId,
                        principalTable: "Chat_Nhan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Chat_PhieuBinhChon",
                columns: table => new
                {
                    LuaChonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaiKhoanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chat_PhieuBinhChon", x => new { x.LuaChonId, x.TaiKhoanId });
                    table.ForeignKey(
                        name: "FK_Chat_PhieuBinhChon_Chat_LuaChonBinhChon_LuaChonId",
                        column: x => x.LuaChonId,
                        principalTable: "Chat_LuaChonBinhChon",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Chat_BinhChon_TinNhanId",
                table: "Chat_BinhChon",
                column: "TinNhanId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Chat_GhimTin_TinNhanId",
                table: "Chat_GhimTin",
                column: "TinNhanId");

            migrationBuilder.CreateIndex(
                name: "IX_Chat_LuaChonBinhChon_BinhChonId",
                table: "Chat_LuaChonBinhChon",
                column: "BinhChonId");

            migrationBuilder.CreateIndex(
                name: "IX_Chat_MauTin_TaiKhoanId",
                table: "Chat_MauTin",
                column: "TaiKhoanId");

            migrationBuilder.CreateIndex(
                name: "IX_Chat_NhacHen_DaGui_DaHuy_GioNhac",
                table: "Chat_NhacHen",
                columns: new[] { "DaGui", "DaHuy", "GioNhac" });

            migrationBuilder.CreateIndex(
                name: "IX_Chat_NhacHen_HoiThoaiId",
                table: "Chat_NhacHen",
                column: "HoiThoaiId");

            migrationBuilder.CreateIndex(
                name: "IX_Chat_Nhan_TaiKhoanId",
                table: "Chat_Nhan",
                column: "TaiKhoanId");

            migrationBuilder.CreateIndex(
                name: "IX_Chat_NhanHoiThoai_HoiThoaiId",
                table: "Chat_NhanHoiThoai",
                column: "HoiThoaiId");

            migrationBuilder.CreateIndex(
                name: "IX_Chat_TepTin_TinNhanId",
                table: "Chat_TepTin",
                column: "TinNhanId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Chat_BieuCam");

            migrationBuilder.DropTable(
                name: "Chat_GhimTin");

            migrationBuilder.DropTable(
                name: "Chat_LienKetNhiemVu");

            migrationBuilder.DropTable(
                name: "Chat_MauTin");

            migrationBuilder.DropTable(
                name: "Chat_NhacHen");

            migrationBuilder.DropTable(
                name: "Chat_NhanHoiThoai");

            migrationBuilder.DropTable(
                name: "Chat_PhieuBinhChon");

            migrationBuilder.DropTable(
                name: "Chat_TepTin");

            migrationBuilder.DropTable(
                name: "Chat_TuyChon");

            migrationBuilder.DropTable(
                name: "Chat_Nhan");

            migrationBuilder.DropTable(
                name: "Chat_LuaChonBinhChon");

            migrationBuilder.DropTable(
                name: "Chat_BinhChon");

            migrationBuilder.DropColumn(
                name: "LaChuyenTiep",
                table: "Chat_TinNhan");
        }
    }
}
