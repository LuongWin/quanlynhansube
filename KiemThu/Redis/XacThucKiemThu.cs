using System.IdentityModel.Tokens.Jwt;
using System.Linq.Expressions;
using HRM.Application.DTOs.XacThuc;
using HRM.Application.Interfaces;
using HRM.Application.Interfaces.Caching;
using HRM.Application.Interfaces.Services;
using HRM.Application.Services;
using HRM.Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using NUnit.Framework;

namespace KiemThu.Redis;

[TestFixture]
public class XacThucKiemThu
{
    [Test]
    public void RedisLoiVanThuHoiRefreshTokenTrongSqlVaKhongBaoThanhCong()
    {
        var thuHoi = false;
        var sql = ProxyThu.Tao<IDonViCongViec>((m, _) =>
        {
            if (m.Name == "ExecuteSqlRawAsync") { thuHoi = true; return Task.FromResult(1); }
            throw new NotSupportedException(m.Name);
        });
        var cache = new CacheThu { Loi = true };
        var service = new XacThucService(sql, null!, cache, null!, null!, null!);
        var token = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(expires: DateTime.UtcNow.AddMinutes(5)));
        Assert.ThrowsAsync<IOException>(() => service.DangXuatAsync(token, "refresh-thu"));
        Assert.That(thuHoi, Is.True);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void DangNhapKhongDocCacheMatKhauVaTrangThaiCu(bool taiKhoanBiKhoa)
    {
        var taiKhoan = new TaiKhoan
        {
            Id = Guid.NewGuid(), TenDangNhap = "nhanvien", Email = "nhanvien@example.test",
            MatKhauHash = BCrypt.Net.BCrypt.HashPassword("MatKhauMoi@123", 4), TrangThai = !taiKhoanBiKhoa
        };
        var lanDocSql = 0;
        var kho = ProxyThu.Tao<IKhoLuuChung<TaiKhoan>>((m, args) =>
        {
            if (m.Name == "GetAsync")
            {
                lanDocSql++;
                var dieuKien = ((Expression<Func<TaiKhoan, bool>>)args![0]!).Compile();
                IReadOnlyList<TaiKhoan> ds = new[] { taiKhoan }.Where(dieuKien).ToArray();
                return Task.FromResult(ds);
            }
            throw new NotSupportedException(m.Name);
        });
        var sql = new DonViXacThucThu(kho);
        var cacheDaDoc = false;
        var cache = ProxyThu.Tao<ICacheService>((m, _) => m.Name switch
        {
            "TonTaiAsync" => Task.FromResult(false),
            "TangGiaTriAsync" => Task.FromResult(1L),
            "XoaAsync" => Task.CompletedTask,
            _ => CacheKhongDuocDoc(m.Name)
        });
        object CacheKhongDuocDoc(string ten) { cacheDaDoc = true; throw new InvalidOperationException(ten); }
        var service = new XacThucService(sql, new ConfigurationBuilder().Build(), new CacheThu(), null!, null!, cache);
        var loi = Assert.ThrowsAsync<Exception>(() => service.DangNhapAsync(new DangNhapRequest
        { TenDangNhap = "nhanvien", MatKhau = "MatKhauCu@123" }));
        Assert.That(loi!.Message, Does.Contain(taiKhoanBiKhoa ? "vô hiệu hóa" : "không chính xác"));
        Assert.That(lanDocSql, Is.GreaterThanOrEqualTo(2));
        Assert.That(cacheDaDoc, Is.False);
    }

    [Test]
    public async Task MiddlewareDangXuatChoPhepThuHoiSqlKhiRedisLoi()
    {
        var daChayEndpoint = false;
        var middleware = new HRM.Api.Middleware.ChanTokenMiddleware(_ =>
        { daChayEndpoint = true; return Task.CompletedTask; });
        var context = new DefaultHttpContext();
        context.Request.Method = "POST"; context.Request.Path = "/api/xac-thuc/dang-xuat";
        context.Request.Headers.Authorization = "Bearer token-thu";
        await middleware.Invoke(context, new CacheThu { Loi = true });
        Assert.That(daChayEndpoint, Is.True);
    }

    [Test]
    public void MiddlewareEndpointKhacKhongBoQuaKiemTraThuHoiKhiRedisLoi()
    {
        var middleware = new HRM.Api.Middleware.ChanTokenMiddleware(_ => throw new AssertionException("Không được đi tiếp"));
        var context = new DefaultHttpContext(); context.Request.Path = "/api/nhan-vien";
        context.Request.Headers.Authorization = "Bearer token-thu";
        Assert.ThrowsAsync<IOException>(() => middleware.Invoke(context, new CacheThu { Loi = true }));
    }

    private sealed class DonViXacThucThu(IKhoLuuChung<TaiKhoan> kho) : IDonViCongViec
    {
        public IKhoLuuChung<T> LayKhoLuu<T>() where T : ThucTheCoSo =>
            typeof(T) == typeof(TaiKhoan) ? (IKhoLuuChung<T>)(object)kho : null!;
        public Task<int> LuuThayDoiAsync() => Task.FromResult(1);
        public Task<int> ThucThiSqlThoAsync(string sql, params object[] parameters) => Task.FromResult(1);
        public Task BatDauGiaoDichAsync() => Task.CompletedTask;
        public Task XacNhanGiaoDichAsync() => Task.CompletedTask;
        public Task HuyGiaoDichAsync() => Task.CompletedTask;
        public void Dispose() { }
    }
}
