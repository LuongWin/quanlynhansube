using System;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using HRM.Application.Interfaces.Caching;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn BoNhoDemRedisService trong hệ thống HRM.
/// </summary>
namespace HRM.Infrastructure.Caching;

public class BoNhoDemRedisService : IBoNhoDemService, ICacheService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _database;
    private readonly ILogger<BoNhoDemRedisService> _logger;

    public BoNhoDemRedisService(IConnectionMultiplexer redis, ILogger<BoNhoDemRedisService> logger)
    {
        _redis = redis;
        _database = redis.GetDatabase();
        _logger = logger;
    }

    public async Task<T?> LayAsync<T>(string key)
    {
        key = "BonService_NhanSu:" + key;
        try
        {
            var value = await _database.StringGetAsync(key);
            if (value.IsNullOrEmpty) return default;
            return JsonSerializer.Deserialize<T>(value!);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Loi lay cache voi key: {Key}", key);
            return default;
        }
    }

    public async Task DatAsync<T>(string key, T value, TimeSpan? thoiGianHetHan = null)
    {
        key = "BonService_NhanSu:" + key;
        try
        {
            var json = JsonSerializer.Serialize(value);
            if (thoiGianHetHan.HasValue)
            {
                await _database.StringSetAsync(key, json, thoiGianHetHan.Value);
            }
            else
            {
                await _database.StringSetAsync(key, json);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Loi dat cache voi key: {Key}", key);
        }
    }

    public async Task<long> TangGiaTriAsync(string key, TimeSpan? thoiGianHetHan = null)
    {
        key = "BonService_NhanSu:" + key;
        try
        {
            var val = await _database.StringIncrementAsync(key);
            if (val == 1 && thoiGianHetHan.HasValue)
            {
                await _database.KeyExpireAsync(key, thoiGianHetHan.Value);
            }
            return val;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Loi tang gia tri cache key: {Key}", key);
            return 1;
        }
    }

    /// <summary>
    /// Thực thi phương thức: XoaAsync
    /// </summary>
    public async Task XoaAsync(string key)
    {
        key = "BonService_NhanSu:" + key;
        try
        {
            await _database.KeyDeleteAsync(key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Loi xoa cache voi key: {Key}", key);
        }
    }

    /// <summary>
    /// Thực thi phương thức: XoaTheoMauAsync
    /// </summary>
    public async Task XoaTheoMauAsync(string pattern)
    {
        try
        {
            var endpoints = _redis.GetEndPoints();
            foreach (var endpoint in endpoints)
            {
                var server = _redis.GetServer(endpoint);
                var keys = server.Keys(pattern: $"BonService_NhanSu:*{pattern}*").ToArray();
                foreach (var key in keys)
                {
                    await _database.KeyDeleteAsync(key);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Loi xoa cache theo mau: {Pattern}", pattern);
        }
    }

    public async Task<bool> TonTaiAsync(string key)
    {
        key = "BonService_NhanSu:" + key;
        try
        {
            return await _database.KeyExistsAsync(key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Loi kiem tra ton tai cache key: {Key}", key);
            return false;
        }
    }

    public Task<T?> GetAsync<T>(string key) => LayAsync<T>(key);
    public Task SetAsync<T>(string key, T value, TimeSpan? expirationTime = null) => DatAsync<T>(key, value, expirationTime);
    /// <summary>
    /// Thực thi phương thức: RemoveAsync
    /// </summary>
    public Task RemoveAsync(string key) => XoaAsync(key);
    /// <summary>
    /// Thực thi phương thức: RemoveByPatternAsync
    /// </summary>
    public Task RemoveByPatternAsync(string pattern) => XoaTheoMauAsync(pattern);
    public Task<bool> ExistsAsync(string key) => TonTaiAsync(key);
}

public class RedisCacheService : BoNhoDemRedisService
{
    public RedisCacheService(IConnectionMultiplexer redis, ILogger<BoNhoDemRedisService> logger) : base(redis, logger) { }
}
