using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DuAn.Api.Migrations
{
    /// <inheritdoc />
    public partial class ThemBaTangVaQuyenDuAn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "DuAnId",
                table: "LichSuDuAn",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<string>(
                name: "GhiChu",
                table: "LichSuDuAn",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "GiaiDoanId",
                table: "LichSuDuAn",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "DuAnId",
                table: "GiaoViec",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<Guid>(
                name: "GiaiDoanId",
                table: "GiaoViec",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PhongBanId",
                table: "GiaoViec",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "TuHoanTat",
                table: "GiaoViec",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "PhongBanChuTriId",
                table: "DuAn",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TenPhongBanChuTri",
                table: "DuAn",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "BangQuyenHeThong",
                columns: table => new
                {
                    VaiTroId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MaChucNang = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    HoatDong = table.Column<int>(type: "int", nullable: false),
                    MaVaiTro = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PhamVi = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BangQuyenHeThong", x => new { x.VaiTroId, x.MaChucNang, x.HoatDong });
                });

            migrationBuilder.CreateTable(
                name: "BangTaiKhoanQuyen",
                columns: table => new
                {
                    TaiKhoanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NhanVienId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HoatDong = table.Column<bool>(type: "bit", nullable: false),
                    LaAdminGoc = table.Column<bool>(type: "bit", nullable: false),
                    LaQuanTriHeThong = table.Column<bool>(type: "bit", nullable: false),
                    VaiTroIdsJson = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    PhongBanId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PhongBanPhuTrachIdsJson = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    PhienBanDongBo = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BangTaiKhoanQuyen", x => x.TaiKhoanId);
                });

            migrationBuilder.CreateTable(
                name: "GiaiDoanDuAn",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DuAnId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenGiaiDoan = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    ThuTu = table.Column<int>(type: "int", nullable: false),
                    NgayBatDau = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NgayHanChot = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TrangThai = table.Column<int>(type: "int", nullable: false),
                    LyDoMoLai = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DaXoa = table.Column<bool>(type: "bit", nullable: false),
                    NguoiTaoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PhienBan = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GiaiDoanDuAn", x => x.Id);
                    table.UniqueConstraint("AK_GiaiDoanDuAn_DuAnId_Id", x => new { x.DuAnId, x.Id });
                    table.ForeignKey(
                        name: "FK_GiaiDoanDuAn_DuAn_DuAnId",
                        column: x => x.DuAnId,
                        principalTable: "DuAn",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NhatKyQuyenDuAn",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaiKhoanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HanhDong = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DuLieuCu = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DuLieuMoi = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ThoiDiem = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NhatKyQuyenDuAn", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "QuyenVaiTroDuAn",
                columns: table => new
                {
                    VaiTroDuAn = table.Column<int>(type: "int", nullable: false),
                    MaChucNang = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    HoatDong = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuyenVaiTroDuAn", x => new { x.VaiTroDuAn, x.MaChucNang, x.HoatDong });
                });

            migrationBuilder.CreateTable(
                name: "TrangThaiDongBoQuyen",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    PhienBanCuoi = table.Column<long>(type: "bigint", nullable: false),
                    LanDongBoCuoi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PhienBanQuyenVaiTroDuAn = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TrangThaiDongBoQuyen", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LichSuDuAn_GiaiDoanId",
                table: "LichSuDuAn",
                column: "GiaiDoanId");

            migrationBuilder.CreateIndex(
                name: "IX_GiaoViec_DuAnId_GiaiDoanId",
                table: "GiaoViec",
                columns: new[] { "DuAnId", "GiaiDoanId" });

            migrationBuilder.CreateIndex(
                name: "IX_GiaoViec_GiaiDoanId_TrangThaiViec",
                table: "GiaoViec",
                columns: new[] { "GiaiDoanId", "TrangThaiViec" });

            migrationBuilder.CreateIndex(
                name: "IX_GiaoViec_PhongBanId_NgayTao",
                table: "GiaoViec",
                columns: new[] { "PhongBanId", "NgayTao" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_GiaoViec_DuAn_GiaiDoan",
                table: "GiaoViec",
                sql: "([DuAnId] IS NULL AND [GiaiDoanId] IS NULL) OR ([DuAnId] IS NOT NULL AND [GiaiDoanId] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_DuAn_PhongBanChuTriId",
                table: "DuAn",
                column: "PhongBanChuTriId");

            migrationBuilder.CreateIndex(
                name: "IX_BangTaiKhoanQuyen_NhanVienId",
                table: "BangTaiKhoanQuyen",
                column: "NhanVienId");

            migrationBuilder.CreateIndex(
                name: "IX_GiaiDoanDuAn_DuAnId_ThuTu",
                table: "GiaiDoanDuAn",
                columns: new[] { "DuAnId", "ThuTu" },
                unique: true,
                filter: "[DaXoa] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_GiaiDoanDuAn_DuAnId_TrangThai",
                table: "GiaiDoanDuAn",
                columns: new[] { "DuAnId", "TrangThai" });

            migrationBuilder.CreateIndex(
                name: "IX_NhatKyQuyenDuAn_ThoiDiem",
                table: "NhatKyQuyenDuAn",
                column: "ThoiDiem");

            migrationBuilder.AddForeignKey(
                name: "FK_GiaoViec_GiaiDoanDuAn_DuAnId_GiaiDoanId",
                table: "GiaoViec",
                columns: new[] { "DuAnId", "GiaiDoanId" },
                principalTable: "GiaiDoanDuAn",
                principalColumns: new[] { "DuAnId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LichSuDuAn_GiaiDoanDuAn_GiaiDoanId",
                table: "LichSuDuAn",
                column: "GiaiDoanId",
                principalTable: "GiaiDoanDuAn",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GiaoViec_GiaiDoanDuAn_DuAnId_GiaiDoanId",
                table: "GiaoViec");

            migrationBuilder.DropForeignKey(
                name: "FK_LichSuDuAn_GiaiDoanDuAn_GiaiDoanId",
                table: "LichSuDuAn");

            migrationBuilder.DropTable(
                name: "BangQuyenHeThong");

            migrationBuilder.DropTable(
                name: "BangTaiKhoanQuyen");

            migrationBuilder.DropTable(
                name: "GiaiDoanDuAn");

            migrationBuilder.DropTable(
                name: "NhatKyQuyenDuAn");

            migrationBuilder.DropTable(
                name: "QuyenVaiTroDuAn");

            migrationBuilder.DropTable(
                name: "TrangThaiDongBoQuyen");

            migrationBuilder.DropIndex(
                name: "IX_LichSuDuAn_GiaiDoanId",
                table: "LichSuDuAn");

            migrationBuilder.DropIndex(
                name: "IX_GiaoViec_DuAnId_GiaiDoanId",
                table: "GiaoViec");

            migrationBuilder.DropIndex(
                name: "IX_GiaoViec_GiaiDoanId_TrangThaiViec",
                table: "GiaoViec");

            migrationBuilder.DropIndex(
                name: "IX_GiaoViec_PhongBanId_NgayTao",
                table: "GiaoViec");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GiaoViec_DuAn_GiaiDoan",
                table: "GiaoViec");

            migrationBuilder.DropIndex(
                name: "IX_DuAn_PhongBanChuTriId",
                table: "DuAn");

            migrationBuilder.DropColumn(
                name: "GhiChu",
                table: "LichSuDuAn");

            migrationBuilder.DropColumn(
                name: "GiaiDoanId",
                table: "LichSuDuAn");

            migrationBuilder.DropColumn(
                name: "GiaiDoanId",
                table: "GiaoViec");

            migrationBuilder.DropColumn(
                name: "PhongBanId",
                table: "GiaoViec");

            migrationBuilder.DropColumn(
                name: "TuHoanTat",
                table: "GiaoViec");

            migrationBuilder.DropColumn(
                name: "PhongBanChuTriId",
                table: "DuAn");

            migrationBuilder.DropColumn(
                name: "TenPhongBanChuTri",
                table: "DuAn");

            migrationBuilder.AlterColumn<Guid>(
                name: "DuAnId",
                table: "LichSuDuAn",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "DuAnId",
                table: "GiaoViec",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);
        }
    }
}
