using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRM.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateCuocTroChuyenNguoiTaoFK : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CuocTroChuyen_NhanVien_NguoiTaoId",
                table: "CuocTroChuyen");

            migrationBuilder.AddForeignKey(
                name: "FK_CuocTroChuyen_TaiKhoan_NguoiTaoId",
                table: "CuocTroChuyen",
                column: "NguoiTaoId",
                principalTable: "TaiKhoan",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Do nothing on down so we can rollback successfully
        }
    }
}
