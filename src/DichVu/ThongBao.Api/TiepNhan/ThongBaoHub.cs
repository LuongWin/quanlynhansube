using System.Security.Claims;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using MassTransit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using ThongBao.Api.UngDung;
namespace ThongBao.Api.TiepNhan;

/// <summary>Nhóm cá nhân lấy từ JWT; client không có API tự gia nhập nhóm người khác.</summary>
[Authorize]
public sealed class ThongBaoHub(BangKetNoiThongBao bangKetNoi) : Hub
{
    /// <summary>Chỉ gắn kết nối vào nhóm của NhanVienId đã xác thực.</summary>
    public override async Task OnConnectedAsync()
    {
        if (!Guid.TryParse(Context.User?.FindFirstValue("NhanVienId"), out var id) || id == Guid.Empty)
        { Context.Abort(); return; }
        var yeuCau = Context.GetHttpContext()!.Request;
        var token = yeuCau.Headers.Authorization.FirstOrDefault()?.Split(' ').Last() ?? yeuCau.Cookies["AccessToken"];
        if (string.IsNullOrEmpty(token) || !long.TryParse(Context.User?.FindFirstValue("exp"), out var han))
        { Context.Abort(); return; }
        bangKetNoi.Them(Context, id, Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(token))), han);
        await Groups.AddToGroupAsync(Context.ConnectionId, "nhan-vien:" + id);
        await base.OnConnectedAsync();
    }

    /// <summary>Xóa kết nối đã đóng để không giữ trạng thái người dùng cũ.</summary>
    public override Task OnDisconnectedAsync(Exception? loi)
    {
        bangKetNoi.Xoa(Context.ConnectionId);
        return base.OnDisconnectedAsync(loi);
    }
}

/// <summary>Giữ định danh và hash token của kết nối tại instance hiện tại, không lưu token rõ.</summary>
public sealed class BangKetNoiThongBao
{
    public sealed record KetNoi(HubCallerContext NguCanh, Guid NhanVienId, string BamToken, long HanToken);
    private readonly ConcurrentDictionary<string, KetNoi> danhSach = new();
    /// <summary>Gắn kết nối đã xác thực vào danh sách cục bộ.</summary>
    public void Them(HubCallerContext nguCanh, Guid id, string bam, long han) => danhSach[nguCanh.ConnectionId] = new(nguCanh, id, bam, han);
    /// <summary>Xóa đúng connection ID khi đăng xuất hoặc ngắt kết nối.</summary>
    public void Xoa(string id) => danhSach.TryRemove(id, out _);
    /// <summary>Chụp danh sách kết nối của những người nhận hợp lệ từ hộp thư.</summary>
    public KetNoi[] LayNguoiNhan(Guid[] ids)
    {
        var tapId = ids.ToHashSet();
        return danhSach.Values.Where(k => tapId.Contains(k.NhanVienId)).ToArray();
    }
}

/// <summary>Phát tín hiệu sau khi hộp thư đã commit; mất kết nối vẫn đọc lại được qua HTTP.</summary>
public sealed class HienThiThongBaoConsumer(DuLieuDichVu duLieu, IHubContext<ThongBaoHub> hub,
    BangKetNoiThongBao bangKetNoi, IDistributedCache cache) : IConsumer<ThongBaoDaLuuEvent>
{
    /// <summary>Chỉ gửi tín hiệu ID tới đúng nhóm cá nhân, FE tải lại số đếm từ DB.</summary>
    public async Task Consume(ConsumeContext<ThongBaoDaLuuEvent> nguCanh)
    {
        var id = nguCanh.Message.ThongBaoId;
        var nguoiNhan = await duLieu.ThongBaoNguoiNhan.AsNoTracking().Where(n => n.ThongBaoId == id)
            .Select(n => n.NhanVienId).ToArrayAsync(nguCanh.CancellationToken);
        foreach (var ketNoi in bangKetNoi.LayNguoiNhan(nguoiNhan))
        {
            if (ketNoi.HanToken <= DateTimeOffset.UtcNow.ToUnixTimeSeconds() ||
                await cache.GetStringAsync("blacklist_" + ketNoi.BamToken, nguCanh.CancellationToken) != null)
            {
                bangKetNoi.Xoa(ketNoi.NguCanh.ConnectionId);
                ketNoi.NguCanh.Abort();
                continue;
            }
            await hub.Clients.Client(ketNoi.NguCanh.ConnectionId).SendAsync("ThongBaoMoi", new { thongBaoId = id }, nguCanh.CancellationToken);
        }
    }
}
