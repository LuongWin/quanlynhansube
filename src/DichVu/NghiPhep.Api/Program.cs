using Microsoft.EntityFrameworkCore;
using NghiPhep.Api;
var builder = WebApplication.CreateBuilder(args);
var dangKhoiTao = args.Contains("--khoi-tao-db");
builder.Services.AddDbContext<DuLieuDichVu>(cauHinh => cauHinh.UseSqlServer(
    builder.Configuration.GetConnectionString(dangKhoiTao ? "Migration" : "DefaultConnection")));
var app = builder.Build();
if (dangKhoiTao)
{
    using var phamVi = app.Services.CreateScope();
    await phamVi.ServiceProvider.GetRequiredService<DuLieuDichVu>().Database.MigrateAsync();
    return;
}
app.MapGet("/health/live", () => Results.Ok(new { dichVu = "NghiPhep", trangThai = "KhungChuaTachNghiepVu" }));
app.MapGet("/health/ready", async (DuLieuDichVu duLieu) =>
{
    try
    {
        await duLieu.Database.ExecuteSqlRawAsync("SELECT 1 FROM [__EFMigrationsHistory]");
        return Results.Ok(new { dichVu = "NghiPhep", database = duLieu.Database.GetDbConnection().Database });
    }
    catch { return Results.StatusCode(503); }
});
app.Map("/api/{**duongDan}", () => Results.Json(new { message = "Nghiệp vụ NghiPhep chưa chuyển ở mốc tách Nhân sự." }, statusCode: 501));
app.Run();
