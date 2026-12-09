using System;
using System.Security.Claims;
using System.Threading.Tasks;
using HRM.Application.Interfaces.Caching;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

/// <summary>
/// Nhiệm vụ: Quản lý kết nối thời gian thực WebSocket / SignalR cho ThongBaoHub.
/// </summary>
namespace HRM.Api.Hubs
{
    [Authorize]
    public class ThongBaoHub : Hub
    {
        private readonly ITrangThaiNguoiDungCache _trangThaiNguoiDungCache;

        public ThongBaoHub(ITrangThaiNguoiDungCache trangThaiNguoiDungCache)
        {
            _trangThaiNguoiDungCache = trangThaiNguoiDungCache;
        }

        /// <summary>
        /// Sự kiện: Xử lý khi Client vừa thiết lập kết nối WebSocket / SignalR thành công (Cập nhật trạng thái Online vào Redis)
        /// </summary>
        public override async Task OnConnectedAsync()
        {
            var userIdStr = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (Guid.TryParse(userIdStr, out Guid userId))
            {
                await _trangThaiNguoiDungCache.SetUserOnlineAsync(userId, Context.ConnectionId);
            }

            await base.OnConnectedAsync();
        }

        /// <summary>
        /// Sự kiện: Xử lý khi Client ngắt kết nối hoặc đóng trình duyệt (Xóa trạng thái Online khỏi Redis)
        /// </summary>
        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var userIdStr = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (Guid.TryParse(userIdStr, out Guid userId))
            {
                await _trangThaiNguoiDungCache.SetUserOfflineAsync(userId, Context.ConnectionId);
            }

            await base.OnDisconnectedAsync(exception);
        }
    }
}

