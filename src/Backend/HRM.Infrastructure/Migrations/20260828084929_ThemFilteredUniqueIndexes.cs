using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ThemFilteredUniqueIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TinNhanDaDoc_TinNhanId_TaiKhoanId",
                table: "TinNhanDaDoc");

            migrationBuilder.DropIndex(
                name: "IX_ThanhVienCuocTroChuyen_CuocTroChuyenId",
                table: "ThanhVienCuocTroChuyen");

            migrationBuilder.DropIndex(
                name: "IX_NhanVien_TaiKhoanId",
                table: "NhanVien");

            migrationBuilder.DropIndex(
                name: "IX_ChamCong_NhanVienId",
                table: "ChamCong");

            migrationBuilder.Sql(@"
                IF COL_LENGTH('ThanhVienDuAn', 'TyLePhanBo') IS NOT NULL
                BEGIN
                    DECLARE @var0 sysname;
                    SELECT @var0 = [d].[name]
                    FROM [sys].[default_constraints] [d]
                    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
                    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ThanhVienDuAn]') AND [c].[name] = N'TyLePhanBo');
                    IF @var0 IS NOT NULL EXEC(N'ALTER TABLE [ThanhVienDuAn] DROP CONSTRAINT [' + @var0 + '];');
                    ALTER TABLE [ThanhVienDuAn] DROP COLUMN [TyLePhanBo];
                END

                IF COL_LENGTH('ThanhVienDuAn', 'VaiTroDuAn') IS NOT NULL AND COL_LENGTH('ThanhVienDuAn', 'VaiTro') IS NULL
                BEGIN
                    EXEC sp_rename 'ThanhVienDuAn.VaiTroDuAn', 'VaiTro', 'COLUMN';
                END
            ");

            migrationBuilder.AlterColumn<string>(
                name: "TenVaiTro",
                table: "VaiTro",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "MaVaiTro",
                table: "VaiTro",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "TenDangNhap",
                table: "TaiKhoan",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "TaiKhoan",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "TenPhongBan",
                table: "PhongBan",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "MaPhongBan",
                table: "PhongBan",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "SoDienThoai",
                table: "NhanVien",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "MaNhanVien",
                table: "NhanVien",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "CCCD",
                table: "NhanVien",
                type: "nvarchar(450)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.Sql(@"
                IF COL_LENGTH('GiaoViec', 'BaoCaoKetQuaNen') IS NULL
                    ALTER TABLE [GiaoViec] ADD [BaoCaoKetQuaNen] varbinary(max) NULL;

                IF COL_LENGTH('DuAn', 'LoaiDuAn') IS NULL
                    ALTER TABLE [DuAn] ADD [LoaiDuAn] int NOT NULL DEFAULT 0;

                IF COL_LENGTH('DonTu', 'TaiKhoanIdNguoiDuyet') IS NULL
                    ALTER TABLE [DonTu] ADD [TaiKhoanIdNguoiDuyet] uniqueidentifier NULL;
            ");

            migrationBuilder.AlterColumn<string>(
                name: "TenChucVu",
                table: "ChucVu",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "MaChucVu",
                table: "ChucVu",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateIndex(
                name: "IX_VaiTro_MaVaiTro",
                table: "VaiTro",
                column: "MaVaiTro",
                unique: true,
                filter: "[DaXoa] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_VaiTro_TenVaiTro",
                table: "VaiTro",
                column: "TenVaiTro",
                unique: true,
                filter: "[DaXoa] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_TinNhanDaDoc_TinNhanId_TaiKhoanId",
                table: "TinNhanDaDoc",
                columns: new[] { "TinNhanId", "TaiKhoanId" },
                unique: true,
                filter: "[DaXoa] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ThanhVienCuocTroChuyen_CuocTroChuyenId_TaiKhoanId",
                table: "ThanhVienCuocTroChuyen",
                columns: new[] { "CuocTroChuyenId", "TaiKhoanId" },
                unique: true,
                filter: "[DaXoa] = 0 AND [NgayRoiDi] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TaiKhoan_Email",
                table: "TaiKhoan",
                column: "Email",
                unique: true,
                filter: "[DaXoa] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_TaiKhoan_TenDangNhap",
                table: "TaiKhoan",
                column: "TenDangNhap",
                unique: true,
                filter: "[DaXoa] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_PhongBan_MaPhongBan",
                table: "PhongBan",
                column: "MaPhongBan",
                unique: true,
                filter: "[DaXoa] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_PhongBan_TenPhongBan",
                table: "PhongBan",
                column: "TenPhongBan",
                unique: true,
                filter: "[DaXoa] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_NhanVien_CCCD",
                table: "NhanVien",
                column: "CCCD",
                unique: true,
                filter: "[DaXoa] = 0 AND [CCCD] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_NhanVien_MaNhanVien",
                table: "NhanVien",
                column: "MaNhanVien",
                unique: true,
                filter: "[DaXoa] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_NhanVien_SoDienThoai",
                table: "NhanVien",
                column: "SoDienThoai",
                unique: true,
                filter: "[DaXoa] = 0 AND [SoDienThoai] IS NOT NULL AND [SoDienThoai] <> ''");

            migrationBuilder.CreateIndex(
                name: "IX_NhanVien_TaiKhoanId",
                table: "NhanVien",
                column: "TaiKhoanId",
                unique: true,
                filter: "[DaXoa] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_DuAn_NguoiTaoId",
                table: "DuAn",
                column: "NguoiTaoId");

            migrationBuilder.CreateIndex(
                name: "IX_ChucVu_MaChucVu",
                table: "ChucVu",
                column: "MaChucVu",
                unique: true,
                filter: "[DaXoa] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ChucVu_TenChucVu",
                table: "ChucVu",
                column: "TenChucVu",
                unique: true,
                filter: "[DaXoa] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ChamCong_NhanVienId_NgayChamCong",
                table: "ChamCong",
                columns: new[] { "NhanVienId", "NgayChamCong" },
                unique: true,
                filter: "[DaXoa] = 0");

            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_DuAn_NhanVien_NguoiTaoId')
                BEGIN
                    ALTER TABLE [DuAn] WITH NOCHECK ADD CONSTRAINT [FK_DuAn_NhanVien_NguoiTaoId]
                    FOREIGN KEY ([NguoiTaoId]) REFERENCES [NhanVien] ([Id]);
                END
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DuAn_NhanVien_NguoiTaoId",
                table: "DuAn");

            migrationBuilder.DropIndex(
                name: "IX_VaiTro_MaVaiTro",
                table: "VaiTro");

            migrationBuilder.DropIndex(
                name: "IX_VaiTro_TenVaiTro",
                table: "VaiTro");

            migrationBuilder.DropIndex(
                name: "IX_TinNhanDaDoc_TinNhanId_TaiKhoanId",
                table: "TinNhanDaDoc");

            migrationBuilder.DropIndex(
                name: "IX_ThanhVienCuocTroChuyen_CuocTroChuyenId_TaiKhoanId",
                table: "ThanhVienCuocTroChuyen");

            migrationBuilder.DropIndex(
                name: "IX_TaiKhoan_Email",
                table: "TaiKhoan");

            migrationBuilder.DropIndex(
                name: "IX_TaiKhoan_TenDangNhap",
                table: "TaiKhoan");

            migrationBuilder.DropIndex(
                name: "IX_PhongBan_MaPhongBan",
                table: "PhongBan");

            migrationBuilder.DropIndex(
                name: "IX_PhongBan_TenPhongBan",
                table: "PhongBan");

            migrationBuilder.DropIndex(
                name: "IX_NhanVien_CCCD",
                table: "NhanVien");

            migrationBuilder.DropIndex(
                name: "IX_NhanVien_MaNhanVien",
                table: "NhanVien");

            migrationBuilder.DropIndex(
                name: "IX_NhanVien_SoDienThoai",
                table: "NhanVien");

            migrationBuilder.DropIndex(
                name: "IX_NhanVien_TaiKhoanId",
                table: "NhanVien");

            migrationBuilder.DropIndex(
                name: "IX_DuAn_NguoiTaoId",
                table: "DuAn");

            migrationBuilder.DropIndex(
                name: "IX_ChucVu_MaChucVu",
                table: "ChucVu");

            migrationBuilder.DropIndex(
                name: "IX_ChucVu_TenChucVu",
                table: "ChucVu");

            migrationBuilder.DropIndex(
                name: "IX_ChamCong_NhanVienId_NgayChamCong",
                table: "ChamCong");

            migrationBuilder.DropColumn(
                name: "BaoCaoKetQuaNen",
                table: "GiaoViec");

            migrationBuilder.DropColumn(
                name: "LoaiDuAn",
                table: "DuAn");

            migrationBuilder.DropColumn(
                name: "TaiKhoanIdNguoiDuyet",
                table: "DonTu");

            migrationBuilder.RenameColumn(
                name: "VaiTro",
                table: "ThanhVienDuAn",
                newName: "VaiTroDuAn");

            migrationBuilder.AlterColumn<string>(
                name: "TenVaiTro",
                table: "VaiTro",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "MaVaiTro",
                table: "VaiTro",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AddColumn<int>(
                name: "TyLePhanBo",
                table: "ThanhVienDuAn",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<string>(
                name: "TenDangNhap",
                table: "TaiKhoan",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "TaiKhoan",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "TenPhongBan",
                table: "PhongBan",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "MaPhongBan",
                table: "PhongBan",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "SoDienThoai",
                table: "NhanVien",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "MaNhanVien",
                table: "NhanVien",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "CCCD",
                table: "NhanVien",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "TenChucVu",
                table: "ChucVu",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "MaChucVu",
                table: "ChucVu",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.CreateIndex(
                name: "IX_TinNhanDaDoc_TinNhanId_TaiKhoanId",
                table: "TinNhanDaDoc",
                columns: new[] { "TinNhanId", "TaiKhoanId" });

            migrationBuilder.CreateIndex(
                name: "IX_ThanhVienCuocTroChuyen_CuocTroChuyenId",
                table: "ThanhVienCuocTroChuyen",
                column: "CuocTroChuyenId");

            migrationBuilder.CreateIndex(
                name: "IX_NhanVien_TaiKhoanId",
                table: "NhanVien",
                column: "TaiKhoanId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChamCong_NhanVienId",
                table: "ChamCong",
                column: "NhanVienId");
        }
    }
}
