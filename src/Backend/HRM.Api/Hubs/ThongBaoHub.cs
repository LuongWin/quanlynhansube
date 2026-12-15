using System;
using System.Security.Claims;
using System.Threading.Tasks;
using HRM.Application.Interfaces.Caching;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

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

        public override async Task OnConnectedAsync()
        {
            var userIdStr = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (Guid.TryParse(userIdStr, out Guid userId))
            {
                await _trangThaiNguoiDungCache.SetUserOnlineAsync(userId, Context.ConnectionId);
            }

            await base.OnConnectedAsync();
        }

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

