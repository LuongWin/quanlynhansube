using System;
using System.Threading.Tasks;

/// <summary>
/// Nhiệm vụ: Định nghĩa giao diện hợp đồng (Interface) cho IBoNhoDemService.
/// </summary>
namespace HRM.Application.Interfaces.Caching;

public interface IBoNhoDemService
{
    Task<T?> LayAsync<T>(string key);
    Task DatAsync<T>(string key, T value, TimeSpan? thoiGianHetHan = null);
    Task LuuAsync<T>(string key, T value, TimeSpan? thoiGianHetHan = null) => DatAsync(key, value, thoiGianHetHan);
    Task<long> TangGiaTriAsync(string key, TimeSpan? thoiGianHetHan = null);
    Task XoaAsync(string key);
    Task XoaTheoMauAsync(string pattern);
    Task<bool> TonTaiAsync(string key);
}

public interface ICacheService : IBoNhoDemService
{
    Task<T?> GetAsync<T>(string key) => LayAsync<T>(key);
    Task SetAsync<T>(string key, T value, TimeSpan? expirationTime = null) => DatAsync<T>(key, value, expirationTime);
    Task RemoveAsync(string key) => XoaAsync(key);
    Task RemoveByPatternAsync(string pattern) => XoaTheoMauAsync(pattern);
    Task<bool> ExistsAsync(string key) => TonTaiAsync(key);
}

