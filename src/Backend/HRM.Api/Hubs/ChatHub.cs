using System;
using System.Security.Claims;
using System.Threading.Tasks;
using HRM.Application.Interfaces.Caching;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

/// <summary>
/// Nhiệm vụ: Quản lý kết nối thời gian thực WebSocket / SignalR cho ChatHub.
/// </summary>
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

        // Client có thể gọi hàm này để join vào room của 1 cuộc trò chuyện
        /// <summary>
        /// Thực thi phương thức: JoinChat
        /// </summary>
        public async Task JoinChat(string cuocTroChuyenId)
        {
            //GOM KẾT NỐI WEBSOCKET CỦA BẠN VÀO ĐÚNG PHÒNG CHAT NÀY:
            await Groups.AddToGroupAsync(Context.ConnectionId, cuocTroChuyenId);
        }

        /// <summary>
        /// Thực thi phương thức: LeaveChat
        /// </summary>
        public async Task LeaveChat(string cuocTroChuyenId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, cuocTroChuyenId);
        }
    }
}

