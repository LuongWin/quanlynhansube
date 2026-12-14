using System.Security.Claims;
using MassTransit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using ThongBao.Api.UngDung;
namespace ThongBao.Api.TiepNhan;

/// <summary>Nhóm cá nhân lấy từ JWT; client không có API tự gia nhập nhóm người khác.</summary>
[Authorize]
public sealed class ThongBaoHub : Hub
{
    /// <summary>Chỉ gắn kết nối vào nhóm của NhanVienId đã xác thực.</summary>
    public override async Task OnConnectedAsync()
    {
        if (!Guid.TryParse(Context.User?.FindFirstValue("NhanVienId"), out var id) || id == Guid.Empty)
        { Context.Abort(); return; }
        await Groups.AddToGroupAsync(Context.ConnectionId, "nhan-vien:" + id);
        await base.OnConnectedAsync();
    }
}

/// <summary>Phát tín hiệu sau khi hộp thư đã commit; mất kết nối vẫn đọc lại được qua HTTP.</summary>
public sealed class HienThiThongBaoConsumer(DuLieuDichVu duLieu, IHubContext<ThongBaoHub> hub) : IConsumer<ThongBaoDaLuuEvent>
{
    /// <summary>Chỉ gửi tín hiệu ID tới đúng nhóm cá nhân, FE tải lại số đếm từ DB.</summary>
    public async Task Consume(ConsumeContext<ThongBaoDaLuuEvent> nguCanh)
    {
        var id = nguCanh.Message.ThongBaoId;
        var nguoiNhan = await duLieu.ThongBaoNguoiNhan.AsNoTracking().Where(n => n.ThongBaoId == id)
            .Select(n => n.NhanVienId).ToArrayAsync(nguCanh.CancellationToken);
        foreach (var nhanVienId in nguoiNhan)
            await hub.Clients.Group("nhan-vien:" + nhanVienId).SendAsync("ThongBaoMoi", new { thongBaoId = id }, nguCanh.CancellationToken);
    }
}
