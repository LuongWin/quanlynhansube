using System;
using System.Threading.Tasks;
using HRM.Api.Hubs;
using HRM.Application.Interfaces.Caching;
using HRM.Domain.Events;
using MassTransit;
using Microsoft.AspNetCore.SignalR;

/// <summary>
/// Nhiệm vụ: Thành phần xử lý mã nguồn TinNhanMoiEventConsumer trong hệ thống HRM.
/// </summary>
namespace HRM.Api.Consumers
{
    /// <summary>
    /// Consumer tiêu thụ sự kiện tin nhắn mới từ RabbitMQ, đồng bộ Redis Cache và phát sóng SignalR
    /// </summary>
    public class TinNhanMoiEventConsumer : IConsumer<TinNhanMoiEvent>
    {
        private readonly IHubContext<ChatHub> _hubContext;
        private readonly ICacheService _cacheService;

        public TinNhanMoiEventConsumer(IHubContext<ChatHub> hubContext, ICacheService cacheService)
        {
            _hubContext = hubContext;
            _cacheService = cacheService;
        }

        /// <summary>
        /// Tiếp nhận và xử lý sự kiện bất đồng bộ từ hàng đợi Message Queue (MassTransit Event Consumer)
        /// </summary>
        public async Task Consume(ConsumeContext<TinNhanMoiEvent> context)
        {
            var message = context.Message;

            // 1. Đồng bộ tin nhắn mới nhất vào Redis Cache (TTL: 7 ngày)
            var latestMsgKey = $"chat:conv:{message.CuocTroChuyenId}:latest";
            await _cacheService.LuuAsync(latestMsgKey, new
            {
                Id = message.TinNhanId,
                TinNhanId = message.TinNhanId,
                CuocTroChuyenId = message.CuocTroChuyenId.ToString(),
                NguoiGuiId = message.NguoiGuiId.ToString(),
                NoiDung = message.NoiDung,
                LoaiNoiDung = message.LoaiNoiDung,
                FileUrl = message.FileUrl,
                FileName = message.FileName,
                FileSize = message.FileSize,
                ThoiGianGui = message.ThoiGianGui,
                DaThuHoi = false
            }, TimeSpan.FromDays(7));

            // 2. Gửi tin nhắn mới đến tất cả client đang join trong room (Group) của Cuộc trò chuyện này
            await _hubContext.Clients.Group(message.CuocTroChuyenId.ToString()).SendAsync("NhanTinNhanMoi", new
            {
                Id = message.TinNhanId,
                TinNhanId = message.TinNhanId,
                CuocTroChuyenId = message.CuocTroChuyenId.ToString(),
                NguoiGuiId = message.NguoiGuiId.ToString(),
                NoiDung = message.NoiDung, // Nội dung gốc (chưa mã hóa)
                LoaiNoiDung = message.LoaiNoiDung,
                FileUrl = message.FileUrl,
                FileName = message.FileName,
                FileSize = message.FileSize,
                ThoiGianGui = message.ThoiGianGui,
                DaThuHoi = false
            });
        }
    }
}

