using TepTin.DungChung;
using ThongBao.Api.Chat;
using Microsoft.AspNetCore.DataProtection;
using ThongBao.Api.UngDung.Interfaces;
using ThongBao.Api.HaTang;
using ThongBao.Api.HaTang.Repositories;
using System.Security.Cryptography;
using System.Text;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.IdentityModel.Tokens;
using ThongBao.Api;
using ThongBao.Api.UngDung;
using ThongBao.Api.TiepNhan;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<BoNhoDem.DungChung.CacheSoLieu>();
var dangKhoiTao = args.Contains("--khoi-tao-db");
builder.Services.AddDbContext<DuLieuDichVu>(cauHinh => cauHinh.UseSqlServer(
    builder.Configuration.GetConnectionString(dangKhoiTao ? "Migration" : "DefaultConnection")));
if (dangKhoiTao)
{
    await using var khoiTao = builder.Build();
    using var phamVi = khoiTao.Services.CreateScope();
    await phamVi.ServiceProvider.GetRequiredService<DuLieuDichVu>().Database.MigrateAsync();
    return;
}
builder.Services.AddScoped<IThongBaoRepository, ThongBaoRepository>();
builder.Services.AddScoped<IDonViCongViec, DonViCongViec>();
builder.Services.AddControllers();
builder.Services.ThemTepTinDungChung();
builder.Services.AddSignalR();
builder.Services.AddSingleton<BangKetNoiThongBao>();
builder.Services.AddScoped<ILuuThongBaoSuKien, LuuThongBaoSuKien>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ChatService>();
builder.Services.AddScoped<NhacHenChatXuLy>();
builder.Services.AddHostedService<NhacHenChatNen>();
builder.Services.AddSingleton<KetNoiChat>();
builder.Services.AddSingleton<NhipNhapChat>();
builder.Services.AddHttpClient<CongViecChatClient>(c=>c.Timeout=TimeSpan.FromSeconds(5));
builder.Services.AddHttpClient<IDanhBaChatClient, DanhBaChatClient>(c => c.Timeout = TimeSpan.FromSeconds(5));
builder.Services.AddDataProtection().SetApplicationName("NhanSuMoi.TruyenThong")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "DuLieuTep", "KhoaChat")));
builder.Services.AddScoped<IThongBaoService, ThongBaoService>();
builder.Services.AddHttpClient<INguoiNhanClient, NguoiNhanClient>(http =>
{
    http.Timeout = TimeSpan.FromSeconds(5);
});
// Cùng namespace thu hồi token với issuer Nhân sự; không dùng cache tài khoản của service khác.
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
        ValidIssuer = builder.Configuration["Jwt:Issuer"], ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Thiếu khóa JWT.")))
    };
    cauHinh.Events = new JwtBearerEvents
    {
        OnMessageReceived = nguCanh =>
        {
            if (!nguCanh.Request.Headers.ContainsKey("Authorization")) nguCanh.Token = nguCanh.Request.Cookies["AccessToken"];
            return Task.CompletedTask;
        }
    };
});
builder.Services.AddAuthorization();
builder.Services.AddMassTransit(cauHinh =>
{
    cauHinh.AddConsumer<DonTuConsumer>();
    cauHinh.AddConsumer<DuAnConsumer>();
    cauHinh.AddConsumer<NhanSuConsumer>();
    cauHinh.AddConsumer<HienThiThongBaoConsumer>();
    cauHinh.AddConsumer<ChatThayDoiConsumer>();
    cauHinh.AddEntityFrameworkOutbox<DuLieuDichVu>(outbox =>
    {
        outbox.UseSqlServer(); outbox.UseBusOutbox(); outbox.QueryDelay = TimeSpan.FromSeconds(1);
    });
    cauHinh.UsingRabbitMq((nguCanh, bus) =>
    {
        bus.Host(builder.Configuration["RabbitMq:Host"]!, builder.Configuration.GetValue<ushort>("RabbitMq:Port"), "/", taiKhoan =>
        {
            taiKhoan.Username(builder.Configuration["RabbitMq:Username"]!);
            taiKhoan.Password(builder.Configuration["RabbitMq:Password"]!);
        });
        // Hàng đợi cố định, durable; inbox/outbox nằm trong cùng transaction consumer.
        bus.ReceiveEndpoint("nhansu-moi-chat-hienthi", hangDoi =>
        {
            hangDoi.UseMessageRetry(r => r.Intervals(200, 1000, 3000));
            hangDoi.ConfigureConsumer<ChatThayDoiConsumer>(nguCanh);
        });
        bus.ReceiveEndpoint("nhansu-moi-thongbao-nghiphep", hangDoi =>
        {
            hangDoi.UseMessageRetry(r => r.Intervals(200, 1000, 3000));
            hangDoi.UseEntityFrameworkOutbox<DuLieuDichVu>(nguCanh);
            hangDoi.ConfigureConsumer<DonTuConsumer>(nguCanh);
        });
        bus.ReceiveEndpoint("nhansu-moi-thongbao-duan", hangDoi =>
        {
            hangDoi.UseMessageRetry(r => r.Intervals(200, 1000, 3000));
            hangDoi.UseEntityFrameworkOutbox<DuLieuDichVu>(nguCanh);
            hangDoi.ConfigureConsumer<DuAnConsumer>(nguCanh);
        });
        bus.ReceiveEndpoint("nhansu-moi-thongbao-nhansu", hangDoi =>
        {
            hangDoi.UseMessageRetry(r => r.Intervals(200, 1000, 3000));
            hangDoi.UseEntityFrameworkOutbox<DuLieuDichVu>(nguCanh);
            hangDoi.ConfigureConsumer<NhanSuConsumer>(nguCanh);
        });
        bus.ReceiveEndpoint("nhansu-moi-thongbao-hienthi", hangDoi =>
        {
            hangDoi.UseMessageRetry(r => r.Intervals(200, 1000, 3000));
            hangDoi.ConfigureConsumer<HienThiThongBaoConsumer>(nguCanh);
        });
    });
});
var app = builder.Build();
app.Use(async (nguCanh, tiepTheo) =>
{
    try { await tiepTheo(); }
    catch (LoiNghiepVuException loi)
    {
        nguCanh.Response.StatusCode = loi.MaHttp;
        await nguCanh.Response.WriteAsJsonAsync(new { message = loi.Message });
    }
    catch (LoiXungDotDuLieuException)
    {
        nguCanh.Response.StatusCode = 409;
        await nguCanh.Response.WriteAsJsonAsync(new { message = "Dữ liệu vừa thay đổi. Hãy tải lại." });
    }
    catch (LoiTrungDuLieuException)
    {
        nguCanh.Response.StatusCode = 409;
        await nguCanh.Response.WriteAsJsonAsync(new { message = "Dữ liệu đã tồn tại hoặc vừa được xử lý. Hãy tải lại." });
    }
    catch (StackExchange.Redis.RedisException)
    {
        nguCanh.Response.StatusCode = 503;
        await nguCanh.Response.WriteAsJsonAsync(new { message = "Không xác nhận được trạng thái phiên đăng nhập." });
    }
    catch (Exception loi)
    {
        app.Logger.LogError(loi, "Không xử lý được yêu cầu Thông báo.");
        nguCanh.Response.StatusCode = 500;
        await nguCanh.Response.WriteAsJsonAsync(new { message = "Lỗi xử lý thông báo." });
    }
});
app.UseAuthentication();
app.Use(async (nguCanh, tiepTheo) =>
{
    if (nguCanh.User.Identity?.IsAuthenticated == true)
    {
        var token = nguCanh.Request.Headers.Authorization.FirstOrDefault()?.Split(' ').Last()
            ?? nguCanh.Request.Cookies["AccessToken"];
        if (token != null)
        {
            var cache = nguCanh.RequestServices.GetRequiredService<IDistributedCache>();
            var bam = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
            if (await cache.GetStringAsync("blacklist_" + bam) != null)
            { nguCanh.Response.StatusCode = 401; return; }
        }
    }
    await tiepTheo();
});
app.UseAuthorization();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
async Task<IResult> KiemTraSanSangAsync(DuLieuDichVu duLieu)
{
    try
    {
        await duLieu.ThongBao.CountAsync();
        return Results.Ok(new { dichVu = "ThongBao", trangThai = "Healthy", database = duLieu.Database.GetDbConnection().Database });
    }
    catch { return Results.StatusCode(503); }
}
app.MapGet("/health", KiemTraSanSangAsync);
app.MapGet("/health/live", () => Results.Ok(new { dichVu = "ThongBao" }));
app.MapGet("/health/ready", KiemTraSanSangAsync);
app.MapHub<ThongBaoHub>("/thongbaohub", tuyChon => tuyChon.CloseOnAuthenticationExpiration = true);
app.MapHub<ChatHub>("/chathub", tuyChon => tuyChon.CloseOnAuthenticationExpiration = true);
app.MapControllers();
app.Run();

