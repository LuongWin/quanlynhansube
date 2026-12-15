using System;
using System.Security.Claims;
using System.Threading.Tasks;
using HRM.Application.Interfaces.Caching;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace HRM.Api.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly ITrangThaiNguoiDungCache _trangThaiNguoiDungCache;

        public ChatHub(ITrangThaiNguoiDungCache trangThaiNguoiDungCache)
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

        // Client có thể gọi hàm này để join vào room của 1 cuộc trò chuyện
        public async Task JoinChat(string cuocTroChuyenId)
        {
            //GOM KẾT NỐI WEBSOCKET CỦA BẠN VÀO ĐÚNG PHÒNG CHAT NÀY:
            await Groups.AddToGroupAsync(Context.ConnectionId, cuocTroChuyenId);
        }

        public async Task LeaveChat(string cuocTroChuyenId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, cuocTroChuyenId);
        }
    }
}

