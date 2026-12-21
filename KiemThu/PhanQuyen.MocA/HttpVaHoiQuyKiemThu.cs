using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using FluentValidation;
using HRM.Api.BaoMat;
using HRM.Api.Controllers;
using HRM.Application.Constants;
using HRM.Application.Interfaces;
using HRM.Application.Interfaces.Caching;
using HRM.Application.Interfaces.Services;
using HRM.Application.Services;
using HRM.Domain.Entities;
using HRM.Domain.Enums;
using HRM.Infrastructure.Data;
using HRM.Infrastructure.Repositories;
using HRM.Infrastructure.Security;
using HRM.Infrastructure.Services;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using NUnit.Framework;

namespace KiemThu.PhanQuyen.MocA;

[TestFixture, NonParallelizable]
public sealed partial class HttpVaHoiQuyKiemThu : CoSoKiemThu
{
    private const string KHOA_THU = "KiemThuMocA_KhoaRieng_ChiDungTrongTest_2026";

    private TestServer TaoMayChu()
    {
        var cauHinh = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = KHOA_THU, ["Jwt:Issuer"] = "KiemThu", ["Jwt:Audience"] = "KiemThu",
            ["Jwt:AccessTokenExpirationMinutes"] = "15", ["Jwt:RefreshTokenExpirationDays"] = "7"
        }).Build();
        return new TestServer(new WebHostBuilder().UseEnvironment("Development").UseConfiguration(cauHinh)
            .ConfigureLogging(l => l.ClearProviders())
            .ConfigureServices(dichVu =>
            {
                dichVu.AddSingleton<IConfiguration>(cauHinh);
                dichVu.AddDbContext<ApplicationDbContext>(c => c.UseSqlServer(ChuoiKetNoi));
                dichVu.AddHttpContextAccessor();
                dichVu.AddScoped<ICurrentUserService, CurrentUserService>();
                dichVu.AddScoped<IDonViCongViec, DonViCongViec>();
                dichVu.AddScoped<IPhongBanService, PhongBanService>();
                dichVu.AddScoped<INhanVienService, NhanVienService>();
                dichVu.AddScoped<ITaiKhoanService, TaiKhoanService>();
                dichVu.AddScoped<IXacThucService, XacThucService>();
                dichVu.AddScoped<IChucVuService, ChucVuService>();
                dichVu.AddScoped<IVaiTroService, VaiTroService>();
                dichVu.AddSingleton<IEmailService, ThuKhongGui>();
                dichVu.AddSingleton<IJwtKeyManager, JwtKeyManager>();
                dichVu.AddScoped<IXuatNhapExcelService, XuatNhapExcelService>();
                dichVu.AddSingleton<ICacheService, BoNhoDemThu>();
                dichVu.AddSingleton<StackExchange.Redis.IConnectionMultiplexer>(_ => TaoRedisThu());
                dichVu.AddDistributedMemoryCache();
                dichVu.AddMassTransit(c => c.UsingInMemory((_, _) => { }));
                dichVu.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(c =>
                {
                    c.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuerSigningKey = true, ValidateIssuer = true, ValidateAudience = true,
                        ValidateLifetime = true, ClockSkew = TimeSpan.Zero,
                        ValidIssuer = "KiemThu", ValidAudience = "KiemThu",
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(KHOA_THU))
                    };
                    c.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = n =>
                        {
                            if (!n.Request.Headers.ContainsKey("Authorization")) n.Token = n.Request.Cookies["AccessToken"];
                            return Task.CompletedTask;
                        }
                    };
                });
                dichVu.ThemPhanQuyen();
                dichVu.AddValidatorsFromAssemblyContaining<HRM.Application.Validators.PhongBan.TaoPhongBanRequestValidator>();
                dichVu.AddAuthorization(c => c.AddPolicy("ChinhSachCu", p => p.RequireRole("ADMIN")));
                dichVu.AddControllers().AddApplicationPart(typeof(PhongBanController).Assembly)
                    .AddApplicationPart(typeof(KiemTraQuyenController).Assembly);
            })
            .Configure(app =>
            {
                app.UseMiddleware<HRM.Api.Middleware.XuLyLoiMiddleware>();
                app.UseMiddleware<HRM.Api.Middleware.ChanTokenMiddleware>();
                app.UseRouting();
                app.UseAuthentication();
                app.UseAuthorization();
                app.UseEndpoints(e => e.MapControllers());
            }));
    }

    private static string TaoToken(Guid taiKhoanId, string vaiTro, Guid? nhanVienId = null, Guid? phongBanId = null)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, taiKhoanId.ToString()), new(ClaimTypes.Role, vaiTro),
            new(ClaimTypes.Name, "kiem-thu"), new("jti", Guid.NewGuid().ToString())
        };
        if (nhanVienId.HasValue) claims.Add(new Claim("NhanVienId", nhanVienId.Value.ToString()));
        if (phongBanId.HasValue) claims.Add(new Claim("PhongBanId", phongBanId.Value.ToString()));
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("KiemThu", "KiemThu", claims,
            expires: DateTime.UtcNow.AddMinutes(15), signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(KHOA_THU)), SecurityAlgorithms.HmacSha256)));
    }

    [Test]
    public async Task PolicyMoi401403HopQuyenThuHoiVaAllowAnonymousAsync()
    {
        await KhoiTaoAsync();
        await using var duLieu = MoDuLieu();
        var manager = await TaoTaiKhoanAsync(duLieu, "MANAGER");
        using var mayChu = TaoMayChu();
        using var khach = mayChu.CreateClient();
        Assert.That((await khach.GetAsync("/kiem-thu-quyen/xem")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That((await khach.GetAsync("/kiem-thu-quyen/cong-khai")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        khach.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TaoToken(manager.Id, "ADMIN"));
        Assert.That((await khach.GetAsync("/kiem-thu-quyen/xem")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await khach.GetAsync("/kiem-thu-quyen/sua")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await khach.GetAsync("/kiem-thu-quyen/kep")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await khach.GetAsync("/kiem-thu-quyen/sai")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        var vaiTro = await duLieu.VaiTro.SingleAsync(v => v.MaVaiTro == "MANAGER");
        var cn = await duLieu.ChucNang.SingleAsync(c => c.MaChucNang == DanhMucChucNang.PHONG_BAN);
        duLieu.VaiTro_Quyen.Add(new VaiTro_Quyen { VaiTroId = vaiTro.Id, ChucNangId = cn.Id, HoatDong = HoatDong.Sua });
        await duLieu.SaveChangesAsync();
        Assert.That((await khach.GetAsync("/kiem-thu-quyen/kep")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        await duLieu.VaiTro_Quyen.Where(q => q.VaiTroId == vaiTro.Id && q.HoatDong == HoatDong.Xem).ExecuteDeleteAsync();
        Assert.That((await khach.GetAsync("/kiem-thu-quyen/sua")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task CrudPhongBanDungQuyenMoiVaPolicyCuVanDocLapAsync()
    {
        await KhoiTaoAsync();
        await using var duLieu = MoDuLieu();
        var admin = await TaoTaiKhoanAsync(duLieu, "ADMIN");
        var user = await TaoTaiKhoanAsync(duLieu, "USER");
        using var mayChu = TaoMayChu();
        using var khach = mayChu.CreateClient();
        Assert.That((await khach.GetAsync("/api/phong-ban")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        khach.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TaoToken(user.Id, "USER"));
        Assert.That((await khach.GetAsync("/api/phong-ban")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await khach.PostAsJsonAsync("/api/phong-ban", new { maPhongBan = "CAM", tenPhongBan = "Không được tạo" })).StatusCode,
            Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await khach.GetAsync("/kiem-thu-quyen/cu")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        khach.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TaoToken(admin.Id, "ADMIN"));
        Assert.That((await khach.GetAsync("/kiem-thu-quyen/cu")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var tao = await khach.PostAsJsonAsync("/api/phong-ban", new { maPhongBan = "MOCA", tenPhongBan = "Phòng thử mốc A" });
        Assert.That(tao.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var pb = await tao.Content.ReadFromJsonAsync<JsonElement>();
        var id = pb.GetProperty("id").GetString();
        Assert.That((await khach.PostAsJsonAsync("/api/phong-ban", new { maPhongBan = "MOCA", tenPhongBan = "Phòng thử mốc A" })).StatusCode,
            Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That((await khach.PutAsJsonAsync("/api/phong-ban/" + id, new { tenPhongBan = "Đã sửa", moTa = "Mốc A" })).StatusCode,
            Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await khach.DeleteAsync("/api/phong-ban/" + id)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        await duLieu.VaiTro_Quyen.ExecuteDeleteAsync();
        Assert.That((await khach.GetAsync("/api/phong-ban")).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        Assert.That((await khach.GetAsync("/kiem-thu-quyen/cu")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task DangNhapCookieRefreshDangXuatVaHoSoChinhChuVanDungAsync()
    {
        await KhoiTaoAsync();
        using var mayChu = TaoMayChu();
        using var khach = mayChu.CreateClient();
        var dangNhap = await khach.PostAsJsonAsync("/api/xac-thuc/dang-nhap", new { tenDangNhap = "admin", matKhau = "Admin@123" });
        Assert.That(dangNhap.StatusCode, Is.EqualTo(HttpStatusCode.OK), await dangNhap.Content.ReadAsStringAsync());
        var duLieu = await dangNhap.Content.ReadFromJsonAsync<JsonElement>();
        var token = duLieu.GetProperty("accessToken").GetString()!;
        var refresh = duLieu.GetProperty("refreshToken").GetString()!;
        Assert.That(new JwtSecurityTokenHandler().ReadJwtToken(token).Claims.Any(c => c.Type.StartsWith("Permission")), Is.False);
        Assert.That(dangNhap.Headers.GetValues("Set-Cookie").Count(), Is.GreaterThanOrEqualTo(2));
        khach.DefaultRequestHeaders.Add("Cookie", $"AccessToken={token}; RefreshToken={refresh}");
        Assert.That((await khach.GetAsync("/api/nhan-vien/ho-so-cua-toi")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var lamMoi = await khach.PostAsync("/api/xac-thuc/lam-moi-token", null);
        Assert.That(lamMoi.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var moi = await lamMoi.Content.ReadFromJsonAsync<JsonElement>();
        var tokenMoi = moi.GetProperty("accessToken").GetString()!;
        khach.DefaultRequestHeaders.Remove("Cookie");
        khach.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenMoi);
        Assert.That((await khach.GetAsync("/api/vai-tro")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await khach.PostAsync("/api/xac-thuc/dang-xuat", null)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await khach.GetAsync("/api/nhan-vien/ho-so-cua-toi")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task BanVaIdorChinhChuCungPhongVaKhacPhongVanDuocGiuAsync()
    {
        await KhoiTaoAsync();
        await using var duLieu = MoDuLieu();
        var pb = await duLieu.PhongBan.FirstAsync();
        var khac = await duLieu.PhongBan.FirstAsync(p => p.Id != pb.Id);
        var nv = await duLieu.NhanVien.SingleAsync();
        nv.PhongBanId = pb.Id;
        await duLieu.SaveChangesAsync();
        var nguoiThu = await TaoTaiKhoanAsync(duLieu, "USER");
        using var mayChu = TaoMayChu();
        using var khach = mayChu.CreateClient();
        khach.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TaoToken(nguoiThu.Id, "USER", Guid.NewGuid()));
        Assert.That((await khach.GetAsync("/api/nhan-vien/" + nv.Id)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        foreach (var duongDan in new[] { "ho-so", "anh-the", "anh-dai-dien" })
            Assert.That((await khach.PutAsJsonAsync($"/api/nhan-vien/{nv.Id}/{duongDan}", new { hoTen = "Không được sửa", duongDanAnh = "/thu.png" })).StatusCode,
                Is.EqualTo(HttpStatusCode.Forbidden), duongDan);
        khach.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TaoToken(nguoiThu.Id, "MANAGER", Guid.NewGuid(), khac.Id));
        Assert.That((await khach.GetAsync("/api/nhan-vien/" + nv.Id)).StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        khach.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TaoToken(nguoiThu.Id, "MANAGER", Guid.NewGuid(), pb.Id));
        Assert.That((await khach.GetAsync("/api/nhan-vien/" + nv.Id)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        khach.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TaoToken(nv.TaiKhoanId, "USER", nv.Id));
        Assert.That((await khach.GetAsync("/api/nhan-vien/" + nv.Id)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    private sealed class ThuKhongGui : IEmailService
    {
        public Task GuiThuAsync(string denDiaChi, string tieuDe, string noiDungHtml) =>
            throw new InvalidOperationException("Ca thử không được gửi thư ra ngoài.");
    }

    private sealed class BoNhoDemThu : ICacheService
    {
        private readonly ConcurrentDictionary<string, (string NoiDung, DateTime HetHan)> duLieu = new();
        public Task<T?> LayAsync<T>(string ma) => Task.FromResult(duLieu.TryGetValue(ma, out var v) && v.HetHan > DateTime.UtcNow
            ? JsonSerializer.Deserialize<T>(v.NoiDung) : default);
        public Task DatAsync<T>(string ma, T giaTri, TimeSpan? thoiGianHetHan = null)
        {
            duLieu[ma] = (JsonSerializer.Serialize(giaTri), DateTime.UtcNow + (thoiGianHetHan ?? TimeSpan.FromHours(1)));
            return Task.CompletedTask;
        }
        public async Task<long> TangGiaTriAsync(string ma, TimeSpan? thoiGianHetHan = null)
        {
            var giaTri = await LayAsync<long>(ma) + 1;
            await DatAsync(ma, giaTri, thoiGianHetHan);
            return giaTri;
        }
        public Task XoaAsync(string ma) { duLieu.TryRemove(ma, out _); return Task.CompletedTask; }
        public Task XoaTheoMauAsync(string mau)
        {
            foreach (var ma in duLieu.Keys.Where(m => m.StartsWith(mau.TrimEnd('*')))) duLieu.TryRemove(ma, out _);
            return Task.CompletedTask;
        }
        public Task<bool> TonTaiAsync(string ma) => Task.FromResult(duLieu.TryGetValue(ma, out var v) && v.HetHan > DateTime.UtcNow);
    }

    private static StackExchange.Redis.IConnectionMultiplexer TaoRedisThu()
    {
        var db = System.Reflection.DispatchProxy.Create<StackExchange.Redis.IDatabase, RedisDbThu>();
        var mux = System.Reflection.DispatchProxy.Create<StackExchange.Redis.IConnectionMultiplexer, RedisMuxThu>();
        ((RedisMuxThu)(object)mux).Db = db;
        return mux;
    }

    public class RedisMuxThu : System.Reflection.DispatchProxy
    {
        public StackExchange.Redis.IDatabase Db { get; set; } = null!;
        protected override object? Invoke(System.Reflection.MethodInfo? ham, object?[]? thamSo) => ham?.Name switch
        {
            "GetDatabase" => Db,
            "Dispose" => null,
            "DisposeAsync" => ValueTask.CompletedTask,
            _ => throw new NotImplementedException(ham?.Name)
        };
    }

    public class RedisDbThu : System.Reflection.DispatchProxy
    {
        private readonly ConcurrentDictionary<string, DateTime> khoa = new();
        protected override object? Invoke(System.Reflection.MethodInfo? ham, object?[]? thamSo)
        {
            if (ham?.Name == "StringSetAsync" && thamSo is { Length: >= 2 })
            {
                var key = thamSo[0]?.ToString() ?? string.Empty;
                var now = DateTime.UtcNow;
                var hetHan = thamSo.OfType<TimeSpan?>().FirstOrDefault(t => t.HasValue) ?? TimeSpan.FromSeconds(2);
                var thanhCong = true;
                khoa.AddOrUpdate(key, now + hetHan, (_, cu) =>
                {
                    if (cu > now) { thanhCong = false; return cu; }
                    return now + hetHan;
                });
                return Task.FromResult(thanhCong);
            }
            throw new NotImplementedException(ham?.Name);
        }
    }
}

// Chỉ được nạp trong TestServer, không nằm trong assembly API hoặc image triển khai.
[ApiController, Route("kiem-thu-quyen")]
public sealed class KiemTraQuyenController : ControllerBase
{
    [HttpGet("xem"), YeuCauQuyen(DanhMucChucNang.PHONG_BAN, HoatDong.Xem)]
    public IActionResult Xem() => Ok();
    [HttpGet("sua"), YeuCauQuyen(DanhMucChucNang.PHONG_BAN, HoatDong.Sua)]
    public IActionResult Sua() => Ok();
    [HttpGet("kep"), YeuCauQuyen(DanhMucChucNang.PHONG_BAN, HoatDong.Xem), YeuCauQuyen(DanhMucChucNang.PHONG_BAN, HoatDong.Sua)]
    public IActionResult Kep() => Ok();
    [HttpGet("sai"), Authorize(Policy = "Quyen:CHUA_CO:999")]
    public IActionResult Sai() => Ok();
    [HttpGet("cong-khai"), AllowAnonymous, YeuCauQuyen(DanhMucChucNang.PHONG_BAN, HoatDong.Sua)]
    public IActionResult CongKhai() => Ok();
    [HttpGet("cu"), Authorize(Policy = "ChinhSachCu")]
    public IActionResult Cu() => Ok();
}
