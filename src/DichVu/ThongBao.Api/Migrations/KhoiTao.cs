using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace ThongBao.Api.Migrations;
/// <summary>Đánh dấu database độc lập sẵn sàng; chưa tạo bảng nghiệp vụ.</summary>
[DbContext(typeof(DuLieuDichVu))]
[Migration("202612140001_KhoiTaoThongBao")]
public class KhoiTao : Migration
{
    /// <summary>Chưa có bảng nghiệp vụ tại mốc khởi tạo khung.</summary>
    protected override void Up(MigrationBuilder migrationBuilder) { }
    /// <summary>Không có bảng nghiệp vụ cần hoàn tác.</summary>
    protected override void Down(MigrationBuilder migrationBuilder) { }
}
