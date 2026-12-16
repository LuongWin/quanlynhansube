using System.Collections.Concurrent;
using System.Reflection;
using BoNhoDem.DungChung;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace KiemThu.Redis;

public class ProxyThu : DispatchProxy
{
    public Func<MethodInfo, object?[]?, object?> XuLy = null!;
    protected override object? Invoke(MethodInfo? method, object?[]? args) => XuLy(method!, args);
    public static T Tao<T>(Func<MethodInfo, object?[]?, object?> xuLy) where T : class
    {
        var proxy = Create<T, ProxyThu>();
        ((ProxyThu)(object)proxy).XuLy = xuLy;
        return proxy;
    }
}

public sealed class CacheThu : IDistributedCache
{
    public readonly ConcurrentDictionary<string, (byte[] Value, DateTimeOffset Expiry)> DuLieu = new();
    public bool Loi;
    public TimeSpan TienThoiGian;
    public readonly List<TimeSpan?> Ttls = new();
    private void KiemTra() { if (Loi) throw new IOException("Redis thử nghiệm bị ngắt"); }
    public byte[]? Get(string key)
    {
        KiemTra();
        return DuLieu.TryGetValue(key, out var v) && v.Expiry > DateTimeOffset.UtcNow + TienThoiGian ? v.Value : null;
    }
    public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => Task.FromResult(Get(key));
    public void Set(string key, byte[] value, DistributedCacheEntryOptions options)
    {
        KiemTra();
        lock (Ttls) Ttls.Add(options.AbsoluteExpirationRelativeToNow);
        DuLieu[key] = (value, DateTimeOffset.UtcNow + TienThoiGian + (options.AbsoluteExpirationRelativeToNow ?? TimeSpan.FromDays(1)));
    }
    public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
    { Set(key, value, options); return Task.CompletedTask; }
    public void Refresh(string key) { KiemTra(); }
    public Task RefreshAsync(string key, CancellationToken token = default) { Refresh(key); return Task.CompletedTask; }
    public void Remove(string key) { KiemTra(); DuLieu.TryRemove(key, out _); }
    public Task RemoveAsync(string key, CancellationToken token = default) { Remove(key); return Task.CompletedTask; }
    public CacheSoLieu Tao() => new(this, NullLogger<CacheSoLieu>.Instance);
}

[TestFixture]
public class CacheSoLieuKiemThu
{
    [Test]
    public async Task DocLapLaiVaHetHan()
    {
        var redis = new CacheThu(); var cache = redis.Tao(); var doc = 0;
        Task<int> Sql() => Task.FromResult(++doc);
        Assert.That(await cache.LayAsync("nhom", "id", Sql, default), Is.EqualTo(1));
        Assert.That(await cache.LayAsync("nhom", "id", Sql, default), Is.EqualTo(1));
        Assert.That(redis.Ttls, Does.Contain(TimeSpan.FromSeconds(30)));
        redis.TienThoiGian = TimeSpan.FromSeconds(31);
        Assert.That(await cache.LayAsync("nhom", "id", Sql, default), Is.EqualTo(2));
    }

    [Test]
    public async Task VoHieuTrongLucTruyVanKhongGhiDePhienBanMoi()
    {
        var redis = new CacheThu(); var cache = redis.Tao();
        var batDau = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tiepTuc = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cu = cache.LayAsync("nhom", "id", async () => { batDau.SetResult(); await tiepTuc.Task; return 1; }, default);
        await batDau.Task;
        await cache.VoHieuAsync("nhom", default);
        Assert.That(await cache.LayAsync("nhom", "id", () => Task.FromResult(2), default), Is.EqualTo(2));
        tiepTuc.SetResult(); await cu;
        Assert.That(await cache.LayAsync("nhom", "id", () => Task.FromResult(3), default), Is.EqualTo(2));
    }

    [Test]
    public async Task RedisLoiThiDocSqlVaKhongLamHongThaoTacGhi()
    {
        var redis = new CacheThu { Loi = true }; var cache = redis.Tao();
        Assert.That(await cache.LayAsync("nhom", "id", () => Task.FromResult(7), default), Is.EqualTo(7));
        Assert.DoesNotThrowAsync(() => cache.VoHieuAsync("nhom", default));
    }

    [Test]
    public void LoiSqlKhongBiNuot()
    {
        var cache = new CacheThu().Tao();
        Assert.ThrowsAsync<InvalidOperationException>(() => cache.LayAsync<int>("nhom", "id",
            () => throw new InvalidOperationException("SQL lỗi"), default));
    }

    [Test]
    public async Task CacheHongDuocDocLaiTuSql()
    {
        var redis = new CacheThu(); var cache = redis.Tao();
        await redis.SetStringAsync("solieu:v1:nhom:0:id", "json-hong");
        Assert.That(await cache.LayAsync("nhom", "id", () => Task.FromResult(4), default), Is.EqualTo(4));
    }

    [Test]
    public async Task ChiTruyVanLoThieuVaCacheCaGiaTriKhong()
    {
        var cache = new CacheThu().Tao(); var lo = new List<string[]>();
        Task<Dictionary<string, int>> Sql(string[] ids) { lo.Add(ids); return Task.FromResult(ids.ToDictionary(id => id, _ => 0)); }
        await cache.LayNhieuAsync("nhom", ["a", "b"], Sql, default);
        await cache.LayNhieuAsync("nhom", ["a", "b", "c"], Sql, default);
        Assert.That(lo.Count, Is.EqualTo(2)); Assert.That(lo[1], Is.EqualTo(new[] { "c" }));
    }

    [Test]
    public void HuyRequestDuocTruyenRa()
    {
        using var huy = new CancellationTokenSource(); huy.Cancel();
        Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await new CacheThu().Tao().LayAsync("nhom", "id", () => Task.FromResult(1), huy.Token));
    }
}
