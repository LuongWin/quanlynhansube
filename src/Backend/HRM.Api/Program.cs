using System.Text;
using FluentValidation;
using HRM.Api.Authorization;
using HRM.Api.Middleware;
using HRM.Api.Services;
using HRM.Application.Interfaces;
using HRM.Application.Interfaces.Caching;
using HRM.Application.Interfaces.Repositories;
using HRM.Application.Interfaces.Services;
using HRM.Application.Services;
using HRM.Application.Services.RecipientResolvers;
using HRM.Application.Validators.PhongBan;
using HRM.Infrastructure.Caching;
using HRM.Infrastructure.Data;
using HRM.Infrastructure.Repositories;
using HRM.Infrastructure.Security;
using HRM.Infrastructure.Services;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

//  1. Load encrypted secrets from environment variable
string? masterKey = Environment.GetEnvironmentVariable("SECRETS_MASTER_KEY");

if (string.IsNullOrEmpty(masterKey) && !builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException(" SECRETS_MASTER_KEY environment variable not set. Please set it before running the app.");
}

//  2. Load configuration
builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true);

var secretsPath = Path.Combine(Directory.GetParent(Directory.GetCurrentDirectory())!.FullName, "appsettings.secrets.encrypted");

if (!string.IsNullOrEmpty(masterKey))
{
    // Chỉ nạp file mã hóa nếu có Master Key
    builder.Configuration.AddEncryptedSecretsFile(masterKey, secretsPath);
    //  3. Register SecretsManager in DI container
    builder.Services.AddSecretsManager(masterKey, secretsPath);
}
else
{
    // Nếu chạy Local (Dev) và không có key, ta sử dụng file appsettings.json thuần tuý
    Console.WriteLine(" WARNING: SECRETS_MASTER_KEY is not set. Running with unencrypted appsettings.json configurations.");
}

// Thêm các dịch vụ vào DI container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Cấu hình phản hồi lỗi kiểm tra dữ liệu ModelState
builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(e => e.Value?.Errors.Count > 0)
            .Select(e => new
            {
                field = e.Key,
                messages = e.Value!.Errors.Select(x => x.ErrorMessage).ToList()
            })
            .ToList();

        return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(new
        {
            message = "Dữ liệu không hợp lệ",
            errors = errors.ToDictionary(e => e.field, e => e.messages.ToArray())
        });
    };
});

// Cấu hình Swagger hỗ trợ JWT Bearer Token
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "HRM API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. \r\n\r\n Enter 'Bearer' [space] and then your token in the text input below.\r\n\r\nExample: 'Bearer 12345abcdef'",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement()
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                },
                Scheme = "oauth2",
                Name = "Bearer",
                In = ParameterLocation.Header,
            },
            new List<string>()
        }
    });
});

// Database config
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        b => b.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName)));

// Redis Cache config
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("Redis");
    options.InstanceName = "HRM_Cache_";
});
// Đăng ký IConnectionMultiplexer cho các Cache service custom
builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
    ConnectionMultiplexer.Connect(builder.Configuration.GetConnectionString("Redis")!));


// Authentication & JWT Config
var jwtConfig = builder.Configuration.GetSection("Jwt");

// Đăng ký JwtKeyManager
builder.Services.AddSingleton<IJwtKeyManager, JwtKeyManager>();

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        ValidateIssuer = true,
        ValidIssuer = jwtConfig["Issuer"],
        ValidateAudience = true,
        ValidAudience = jwtConfig["Audience"],
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,
        IssuerSigningKeyResolver = (token, securityToken, kid, parameters) =>
        {
            var keyManager = builder.Services.BuildServiceProvider().GetRequiredService<IJwtKeyManager>();
            return keyManager.GetAllKeys();
        }
    };
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            // First priority: Authorization header (for Swagger)
            var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();
            if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
            {
                context.Token = authHeader.Substring("Bearer ".Length).Trim();
                return Task.CompletedTask;
            }

            // Second priority: Cookie (for Frontend)
            if (context.Request.Cookies.TryGetValue("AccessToken", out var token))
            {
                context.Token = token;
                return Task.CompletedTask;
            }

            // Third priority: Query String for SignalR WebSockets
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && (path.StartsWithSegments("/chathub") || path.StartsWithSegments("/callhub")))
            {
                context.Token = accessToken;
            }

            return Task.CompletedTask;
        }
    };
});

// DI config
builder.Services.AddScoped<IDonViCongViec, DonViCongViec>();
builder.Services.AddScoped(typeof(IKhoLuuChung<>), typeof(KhoLuuChung<>));
builder.Services.AddScoped(typeof(IKhoLuuTrungBinh<>), typeof(KhoLuuChung<>));
builder.Services.AddScoped<IXacThucService, XacThucService>();
builder.Services.AddScoped<ITaiKhoanService, TaiKhoanService>();
builder.Services.AddScoped<IPhongBanService, PhongBanService>();
builder.Services.AddScoped<IChucVuService, ChucVuService>();
builder.Services.AddScoped<IVaiTroService, VaiTroService>();
builder.Services.AddScoped<INhanVienService, NhanVienService>();
builder.Services.AddScoped<ICauHinhToChucService, CauHinhToChucService>();
builder.Services.AddScoped<IApproverResolver, DirectManagerApproverResolver>();
builder.Services.AddScoped<IDonTuService, DonTuService>();
builder.Services.AddScoped<IDuAnService, DuAnService>();
builder.Services.AddScoped<IGiaoViecService, GiaoViecService>();
builder.Services.AddScoped<IThongBaoChungService, ThongBaoChungService>();
builder.Services.AddScoped<IThongKeService, ThongKeService>();
builder.Services.AddScoped<ISaoLuuService, SaoLuuService>();
builder.Services.AddHostedService<SaoLuuTuDongBackgroundService>();
builder.Services.AddScoped<IXuatNhapExcelService, XuatNhapExcelService>();
builder.Services.AddTransient<IEmailService, EmailService>();
builder.Services.AddSingleton<IAntiVirusScanner, WindowsDefenderScanner>();

// Chat Module Services (Thuần SQL Server)
builder.Services.AddScoped<ICuocTroChuyenRepository, CuocTroChuyenRepository>();
builder.Services.AddScoped<ITinNhanRepository, TinNhanRepository>();
builder.Services.AddScoped<INhanVienRepository, NhanVienRepository>();
builder.Services.AddScoped<IPhongBanRepository, PhongBanRepository>();
builder.Services.AddScoped<IChamCongRepository, ChamCongRepository>();
builder.Services.AddScoped<IDuAnRepository, DuAnRepository>();
builder.Services.AddScoped<IGiaoViecRepository, GiaoViecRepository>();
builder.Services.AddScoped<IDonTuRepository, DonTuRepository>();
builder.Services.AddScoped<IThongBaoRepository, ThongBaoRepository>();
builder.Services.AddScoped<ITaiKhoanRepository, TaiKhoanRepository>();
builder.Services.AddSingleton<IEncryptionService, EncryptionService>();

var redisConfig = builder.Configuration.GetConnectionString("Redis")
    ?? throw new InvalidOperationException("Chưa cấu hình Redis. Chạy Scripts/KhoiTaoMoiTruong.ps1 trước.");
builder.Services.AddSingleton<IConnectionMultiplexer>(sp => ConnectionMultiplexer.Connect(redisConfig));
builder.Services.AddScoped<ITrangThaiNguoiDungCache, TrangThaiNguoiDungCache>();
builder.Services.AddSingleton<ICacheService, RedisCacheService>();
builder.Services.AddScoped<IChatService, ChatService>();

// Đăng ký CurrentUserService
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

// Đăng ký các Resolvers
builder.Services.AddScoped<IRecipientResolver, ToanCongTyRecipientResolver>();
builder.Services.AddScoped<IRecipientResolver, PhongBanRecipientResolver>();
builder.Services.AddScoped<IRecipientResolver, DuAnRecipientResolver>();

// Đăng ký Custom Authorization
builder.Services.AddScoped<IAuthorizationHandler, ProjectManagerAuthorizationHandler>();
builder.Services.AddScoped<IAuthorizationHandler, DuAnAccessAuthorizationHandler>();
builder.Services.AddScoped<IAuthorizationHandler, DuAnPMAuthorizationHandler>();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireProjectManager", policy =>
        policy.Requirements.Add(new ProjectManagerRequirement()));

    //  NEW: DuAn authorization policies
    options.AddPolicy("DuAnMember", policy =>
        policy.Requirements.Add(new RequireDuAnMemberRequirement()));

    options.AddPolicy("DuAnPM", policy =>
        policy.Requirements.Add(new RequireDuAnPMRequirement()));
});

// MassTransit config
builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<HRM.Api.Consumers.TinNhanMoiEventConsumer>();
    x.AddConsumer<HRM.Api.Consumers.ThanhVienDuAnMoiEventConsumer>();
    x.AddConsumer<HRM.Api.Consumers.TaiKhoanMoiDuocTaoEventConsumer>();

    x.AddEntityFrameworkOutbox<ApplicationDbContext>(o =>
    {
        o.UseSqlServer();
        // Không dùng UseBusOutbox() để IPublishEndpoint.Publish() gửi trực tiếp đến RabbitMQ
        // UseBusOutbox() khiến mọi publish đi qua Outbox table SQL Server → bị trễ / không gửi được
    });

    x.UsingRabbitMq((context, cfg) =>
    {
        var rmqHost = builder.Configuration["RabbitMq:Host"] ?? "localhost";
        var rmqUser = builder.Configuration["RabbitMq:Username"] ?? "guest";
        var rmqPass = builder.Configuration["RabbitMq:Password"] ?? "guest";

        var congRabbitMq = builder.Configuration.GetValue<ushort>("RabbitMq:Port", 5672);
        cfg.Host(rmqHost, congRabbitMq, "/", h =>
        {
            h.Username(rmqUser);
            h.Password(rmqPass);
        });

        cfg.ReceiveEndpoint("chat-messages", e =>
        {
            e.ConfigureConsumer<HRM.Api.Consumers.TinNhanMoiEventConsumer>(context);
        });

        cfg.ReceiveEndpoint("project-events", e =>
        {
            e.ConfigureConsumer<HRM.Api.Consumers.ThanhVienDuAnMoiEventConsumer>(context);
        });

        cfg.ReceiveEndpoint("account-events", e =>
        {
            e.ConfigureConsumer<HRM.Api.Consumers.TaiKhoanMoiDuocTaoEventConsumer>(context);
        });

        cfg.ConfigureEndpoints(context);
    });
});

builder.Services.AddSignalR();

// Đăng ký các bộ kiểm tra tính hợp lệ dữ liệu FluentValidation
builder.Services.AddValidatorsFromAssemblyContaining<TaoPhongBanRequestValidator>();

// CORS Config for Angular Frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularDev", policy =>
    {
        // Danh sách Domain Frontend được cấp phép:
        policy.WithOrigins("http://localhost:4200", "http://localhost:64437")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials(); // Bắt buộc để nhận Cookie Token
    });
});

var app = builder.Build();

// Cấu hình đường ống xử lý HTTP Request (Pipeline)
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<HRM.Api.Middleware.XuLyLoiMiddleware>();
app.UseMiddleware<HRM.Api.Middleware.ChanTokenMiddleware>();

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseCors("AllowAngularDev");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<HRM.Api.Hubs.ChatHub>("/chathub");
app.MapHub<HRM.Api.Hubs.CuocGoiHub>("/callhub");
app.MapHub<HRM.Api.Hubs.CuocGoiHub>("/cuocgoihub");
app.MapHub<HRM.Api.Hubs.ThongBaoHub>("/thongbaohub");

// Run DB Seeding & Đồng bộ Quản lý trực tiếp
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await KhoiTaoDuLieu.SeedAsync(context);

    try
    {
        var cauHinhToChucService = scope.ServiceProvider.GetRequiredService<HRM.Application.Interfaces.Services.ICauHinhToChucService>();
        await cauHinhToChucService.DongBoQuanLyTrucTiepAsync();
    }
    catch (Exception ex)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogWarning(ex, "Lỗi đồng bộ quản lý trực tiếp khi khởi động.");
    }
}

app.Run();



