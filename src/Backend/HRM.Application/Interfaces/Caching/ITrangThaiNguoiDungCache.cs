using System;
using System.Threading.Tasks;

namespace HRM.Application.Interfaces.Caching
{
    public interface ITrangThaiNguoiDungCache
    {
        Task SetUserOnlineAsync(Guid nhanVienId, string connectionId);
        Task SetUserOfflineAsync(Guid nhanVienId, string connectionId);
        Task<bool> IsUserOnlineAsync(Guid nhanVienId);
        Task<string?> GetUserConnectionIdAsync(Guid nhanVienId);
    }
}

