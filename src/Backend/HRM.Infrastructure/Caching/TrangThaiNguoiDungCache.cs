using System;
using System.Threading.Tasks;
using HRM.Application.Interfaces.Caching;
using StackExchange.Redis;

namespace HRM.Infrastructure.Caching
{
    public class TrangThaiNguoiDungCache : ITrangThaiNguoiDungCache
    {
        private readonly IDatabase _db;
        private const string RedisKeyPrefix = "UserPresence_";

        public TrangThaiNguoiDungCache(IConnectionMultiplexer connectionMultiplexer)
        {
            _db = connectionMultiplexer.GetDatabase();
        }

        public async Task SetUserOnlineAsync(Guid nhanVienId, string connectionId)
        {
            var key = $"{RedisKeyPrefix}{nhanVienId}";
            await _db.StringSetAsync(key, connectionId, TimeSpan.FromHours(24));
        }

        public async Task SetUserOfflineAsync(Guid nhanVienId, string connectionId)
        {
            var key = $"{RedisKeyPrefix}{nhanVienId}";
            var currentConnection = await _db.StringGetAsync(key);
            if (currentConnection == connectionId)
            {
                await _db.KeyDeleteAsync(key);
            }
        }

        public async Task<bool> IsUserOnlineAsync(Guid nhanVienId)
        {
            var key = $"{RedisKeyPrefix}{nhanVienId}";
            return await _db.KeyExistsAsync(key);
        }

        public async Task<string?> GetUserConnectionIdAsync(Guid nhanVienId)
        {
            var key = $"{RedisKeyPrefix}{nhanVienId}";
            return await _db.StringGetAsync(key);
        }
    }
}

