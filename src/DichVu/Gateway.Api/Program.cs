var builder = WebApplication.CreateBuilder(args);
var batSwagger = builder.Configuration.GetValue("Swagger:Enabled", builder.Environment.IsDevelopment());
if (batSwagger) TaiLieuApi.DangKy(builder.Services, builder.Configuration);
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));
builder.Services.AddCors(cauHinh => cauHinh.AddDefaultPolicy(chinhSach =>
    chinhSach.WithOrigins("http://localhost:4200").AllowAnyHeader().AllowAnyMethod()
        .WithExposedHeaders("ETag").AllowCredentials()));
var app = builder.Build();
app.UseCors();
if (batSwagger) TaiLieuApi.AnhXa(app);
app.MapGet("/health", () => Results.Ok(new { dichVu = "Gateway", trangThai = "Healthy" }));
app.MapGet("/health/live", () => Results.Ok(new { dichVu = "Gateway" }));
app.MapReverseProxy();
app.Run();
