using System.Security.Cryptography;
using System.Text;
using HRM.Api.Controllers;
using HRM.Application.Interfaces.Services;
using HRM.Infrastructure.Caching;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using StackExchange.Redis;

namespace KiemThu.Redis;

[TestFixture, NonParallelizable]
public class RedisThatKiemThu
{
    private ConnectionMultiplexer redis = null!;
    private readonly List<RedisKey> khoaThu = new();

    [OneTimeSetUp]
    public async Task KhoiTao()
    {
        var ketNoi = Environment.GetEnvironmentVariable("REDIS_KIEM_THU");
        if (string.IsNullOrWhiteSpace(ketNoi)) Assert.Ignore("Đặt REDIS_KIEM_THU trỏ Redis riêng để chạy kiểm thử tích hợp.");
        redis = await ConnectionMultiplexer.ConnectAsync(ketNoi!);
    }

    [OneTimeTearDown]
    public async Task DonDep()
    {
        if (redis == null) return;
        foreach (var key in khoaThu) await redis.GetDatabase().KeyDeleteAsync(key);
        await redis.CloseAsync(); redis.Dispose();
    }

    [Test]
    public async Task BoDemDongThoiCoTtlVaSuaDuocKhoaCuThieuTtl()
    {
        var cache = new RedisCacheService(redis, NullLogger<BoNhoDemRedisService>.Instance);
        var id = "kiemthu:" + Guid.NewGuid().ToString("N"); var key = (RedisKey)("BonService_NhanSu:" + id);
        khoaThu.Add(key);
        var ketQua = await Task.WhenAll(Enumerable.Range(0, 100).Select(_ => cache.TangGiaTriAsync(id, TimeSpan.FromMinutes(15))));
        Assert.That(ketQua.Distinct().Count(), Is.EqualTo(100));
        Assert.That((long)await redis.GetDatabase().StringGetAsync(key), Is.EqualTo(100));
        Assert.That(await redis.GetDatabase().KeyTimeToLiveAsync(key), Is.GreaterThan(TimeSpan.FromMinutes(14)));
        await redis.GetDatabase().KeyPersistAsync(key);
        await cache.TangGiaTriAsync(id, TimeSpan.FromMinutes(15));
        Assert.That(await redis.GetDatabase().KeyTimeToLiveAsync(key), Is.Not.Null);
    }

    [Test]
    public async Task RefreshDongThoiChiMotRequestQuaRedis()
    {
        var refresh = Guid.NewGuid().ToString("N"); var daVao = 0;
        var service = ProxyThu.Tao<IXacThucService>((m, _) =>
        {
            if (m.Name != "LamMoiTokenAsync") throw new NotSupportedException(m.Name);
            Interlocked.Increment(ref daVao);
            throw new InvalidOperationException("Đã qua khóa, dừng trước SQL trong kiểm thử");
        });
        var hash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(refresh)));
        var key = (RedisKey)("BonService_NhanSu_rt_lock_" + hash); khoaThu.Add(key);
        var ketQua = await Task.WhenAll(Enumerable.Range(0, 20).Select(async _ =>
        {
            var controller = new XacThucController(service, new ConfigurationBuilder().Build(), null!, redis);
            var context = new DefaultHttpContext(); context.Request.Headers.Cookie = "RefreshToken=" + refresh;
            controller.ControllerContext = new ControllerContext { HttpContext = context };
            try { return (await controller.LamMoiToken() as ObjectResult)?.StatusCode; }
            catch (InvalidOperationException) { return (int?)200; }
        }));
        Assert.That(daVao, Is.EqualTo(1));
        Assert.That(ketQua.Count(s => s == 429), Is.EqualTo(19));
        Assert.That(await redis.GetDatabase().KeyTimeToLiveAsync(key), Is.Not.Null);
    }
}
