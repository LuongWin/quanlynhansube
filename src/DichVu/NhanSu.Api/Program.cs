using TepTin.DungChung;
using System.Text;
using FluentValidation;
using HRM.Api.BaoMat;
using HRM.Application.Interfaces;
using HRM.Application.Interfaces.Caching;
using HRM.Application.Interfaces.Services;
using HRM.Application.Services;
using HRM.Application.Validators.PhongBan;
using HRM.Infrastructure.Caching;
using HRM.Infrastructure.Data;
using HRM.Infrastructure.Repositories;
using HRM.Infrastructure.Security;
using HRM.Infrastructure.Services;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);
var dangKhoiTao = args.Contains("--khoi-tao-db");
builder.Services.AddDbContext<ApplicationDbContext>(cauHinh => cauHinh.UseSqlServer(
    builder.Configuration.GetConnectionString(dangKhoiTao ? "Migration" : "DefaultConnection")));
if (dangKhoiTao)
{
    await using var ungDungKhoiTao = builder.Build();
    using var phamVi = ungDungKhoiTao.Services.CreateScope();
    await KhoiTaoDuLieu.SeedAsync(phamVi.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    return;
}

builder.Services.AddControllers();
builder.Services.ThemTepTinDungChung();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c => c.OperationFilter<TaiLieuPhanQuyen>());
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<IDonViCongViec, DonViCongViec>();
builder.Services.AddScoped(typeof(IKhoLuuChung<>), typeof(KhoLuuChung<>));
builder.Services.AddScoped(typeof(IKhoLuuTrungBinh<>), typeof(KhoLuuChung<>));
builder.Services.AddScoped<IXacThucService, XacThucService>();
builder.Services.AddScoped<ITaiKhoanService, TaiKhoanService>();
builder.Services.AddScoped<INhanVienService, NhanVienService>();
builder.Services.AddScoped<IPhongBanService, PhongBanService>();
builder.Services.AddScoped<IChucVuService, ChucVuService>();
builder.Services.AddScoped<IVaiTroService, VaiTroService>();
builder.Services.AddScoped<ICauHinhToChucService, CauHinhToChucService>();
builder.Services.AddScoped<IXuatNhapExcelService, XuatNhapExcelService>();
builder.Services.AddTransient<IEmailService, EmailService>();
builder.Services.AddSingleton<IAntiVirusScanner, WindowsDefenderScanner>();
builder.Services.AddSingleton<IEncryptionService, EncryptionService>();
builder.Services.AddSingleton<IJwtKeyManager, JwtKeyManager>();
builder.Services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(
    builder.Configuration.GetConnectionString("Redis") ?? throw new InvalidOperationException("Thiếu Redis.")));
builder.Services.AddSingleton<ICacheService, RedisCacheService>();
builder.Services.AddStackExchangeRedisCache(cauHinh =>
{
    cauHinh.Configuration = builder.Configuration.GetConnectionString("Redis");
    cauHinh.InstanceName = "BonService_NhanSu_";
});
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(cauHinh =>
{
    cauHinh.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true, ValidateIssuer = true, ValidateAudience = true,
        ValidateLifetime = true, ClockSkew = TimeSpan.Zero,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Thiếu khóa JWT.")))
    };
    cauHinh.Events = new JwtBearerEvents
    {
        OnMessageReceived = nguCanh =>
        {
            if (!nguCanh.Request.Headers.ContainsKey("Authorization"))
                nguCanh.Token = nguCanh.Request.Cookies["AccessToken"];
            return Task.CompletedTask;
        },
        OnChallenge = async nguCanh =>
        {
            nguCanh.HandleResponse();
            nguCanh.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await nguCanh.Response.WriteAsJsonAsync(new { message = "Phiên đăng nhập đã hết hạn hoặc chưa xác thực." });
        },
        OnForbidden = async nguCanh =>
        {
            nguCanh.Response.StatusCode = StatusCodes.Status403Forbidden;
            await nguCanh.Response.WriteAsJsonAsync(new { message = "Bạn không có quyền truy cập chức năng này." });
        }
    };
});
builder.Services.ThemPhanQuyen();
builder.Services.AddValidatorsFromAssemblyContaining<TaoPhongBanRequestValidator>();
builder.Services.AddMassTransit(cauHinh =>
{
    cauHinh.AddEntityFrameworkOutbox<ApplicationDbContext>(outbox =>
    {
        outbox.UseSqlServer();
        outbox.UseBusOutbox();
    });
    cauHinh.UsingRabbitMq((nguCanh, bus) => bus.Host(
        builder.Configuration["RabbitMq:Host"]!,
        builder.Configuration.GetValue<ushort>("RabbitMq:Port"), "/", taiKhoan =>
        {
            taiKhoan.Username(builder.Configuration["RabbitMq:Username"]!);
            taiKhoan.Password(builder.Configuration["RabbitMq:Password"]!);
        }));
});
var app = builder.Build();
app.UseMiddleware<HRM.Api.Middleware.XuLyLoiMiddleware>();
app.UseMiddleware<HRM.Api.Middleware.ChanTokenMiddleware>();
Directory.CreateDirectory(Path.Combine(app.Environment.ContentRootPath, "wwwroot"));
app.UseStaticFiles(new StaticFileOptions { OnPrepareResponse = nguCanh => nguCanh.Context.Response.Headers["X-Content-Type-Options"] = "nosniff" });
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
async Task<IResult> KiemTraSanSangAsync(ApplicationDbContext duLieu)
{
    try
    {
        await duLieu.VaiTro.CountAsync();
        return Results.Ok(new { dichVu = "NhanSu", trangThai = "Healthy", database = duLieu.Database.GetDbConnection().Database });
    }
    catch { return Results.StatusCode(503); }
}
app.MapGet("/health", KiemTraSanSangAsync);
app.MapGet("/health/live", () => Results.Ok(new { dichVu = "NhanSu", trangThai = "DangChay" }));
app.MapGet("/health/ready", KiemTraSanSangAsync);
app.MapControllers();
app.Run();
