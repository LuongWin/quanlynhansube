var builder = WebApplication.CreateBuilder(args);
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));
builder.Services.AddCors(cauHinh => cauHinh.AddDefaultPolicy(chinhSach =>
    chinhSach.WithOrigins("http://localhost:4200").AllowAnyHeader().AllowAnyMethod()
        .WithExposedHeaders("ETag").AllowCredentials()));
var app = builder.Build();
app.UseCors();
app.MapGet("/health", () => Results.Ok(new { dichVu = "Gateway", trangThai = "Healthy" }));
app.MapGet("/health/live", () => Results.Ok(new { dichVu = "Gateway" }));
app.MapReverseProxy();
app.Run();
