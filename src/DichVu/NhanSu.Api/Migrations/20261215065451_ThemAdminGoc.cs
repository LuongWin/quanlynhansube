using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NhanSu.Api.Migrations
{
    /// <inheritdoc />
    public partial class ThemAdminGoc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "LaAdminGoc",
                table: "TaiKhoan",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM TaiKhoan)
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM TaiKhoan t
                        JOIN TaiKhoan_VaiTro g ON g.TaiKhoanId = t.Id JOIN VaiTro v ON v.Id = g.VaiTroId
                        WHERE t.TenDangNhap = N'admin' AND t.DaXoa = 0 AND v.MaVaiTro = N'ADMIN' AND v.DaXoa = 0)
                        THROW 51002, N'Không xác định được tài khoản admin gốc có vai trò ADMIN. Cần đối chiếu dữ liệu trước khi nâng cấp.', 1;
                    UPDATE TaiKhoan SET LaAdminGoc = 1, TrangThai = 1, ThoiGianKhoa = NULL, SoLanDangNhapSai = 0
                        WHERE TenDangNhap = N'admin' AND DaXoa = 0;
                END
                """);
            migrationBuilder.Sql("""
                CREATE TRIGGER BaoVeTaiKhoanGoc ON TaiKhoan AFTER UPDATE, DELETE AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (SELECT 1 FROM deleted d LEFT JOIN inserted i ON d.Id = i.Id
                        WHERE d.LaAdminGoc = 1 AND (i.Id IS NULL OR i.LaAdminGoc = 0 OR i.TrangThai = 0
                            OR i.DaXoa = 1 OR i.ThoiGianKhoa IS NOT NULL
                            OR i.TenDangNhap COLLATE Latin1_General_100_BIN2 <> d.TenDangNhap COLLATE Latin1_General_100_BIN2))
                        THROW 51001, N'Không được khóa, xóa hoặc đổi định danh Admin gốc.', 1;
                END
                """);
            migrationBuilder.Sql("""
                CREATE TRIGGER BaoVeVaiTroAdminGoc ON TaiKhoan_VaiTro AFTER DELETE, UPDATE AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (SELECT 1 FROM deleted d JOIN TaiKhoan t ON t.Id = d.TaiKhoanId
                        JOIN VaiTro v ON v.Id = d.VaiTroId WHERE t.LaAdminGoc = 1 AND v.MaVaiTro = N'ADMIN'
                        AND NOT EXISTS (SELECT 1 FROM TaiKhoan_VaiTro g WHERE g.TaiKhoanId = t.Id AND g.VaiTroId = v.Id))
                        THROW 51001, N'Không được hạ quyền Admin gốc.', 1;
                END
                """);
            migrationBuilder.Sql("""
                CREATE TRIGGER BaoVeMaVaiTroAdminGoc ON VaiTro AFTER UPDATE, DELETE AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (SELECT 1 FROM deleted d LEFT JOIN inserted i ON d.Id = i.Id
                        WHERE d.MaVaiTro = N'ADMIN' AND EXISTS (SELECT 1 FROM TaiKhoan t WHERE t.LaAdminGoc = 1)
                        AND (i.Id IS NULL OR i.MaVaiTro <> N'ADMIN' OR i.DaXoa = 1))
                        THROW 51001, N'Không được vô hiệu hóa vai trò của Admin gốc.', 1;
                END
                """);
            migrationBuilder.CreateIndex(
                name: "IX_TaiKhoan_LaAdminGoc",
                table: "TaiKhoan",
                column: "LaAdminGoc",
                unique: true,
                filter: "[LaAdminGoc] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER BaoVeTaiKhoanGoc; DROP TRIGGER BaoVeVaiTroAdminGoc; DROP TRIGGER BaoVeMaVaiTroAdminGoc;");
            migrationBuilder.DropIndex(
                name: "IX_TaiKhoan_LaAdminGoc",
                table: "TaiKhoan");

            migrationBuilder.DropColumn(
                name: "LaAdminGoc",
                table: "TaiKhoan");
        }
    }
}
