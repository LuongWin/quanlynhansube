using System.Collections.Concurrent;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using MassTransit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace ThongBao.Api.Chat;

public sealed class KetNoiChat
{
    public sealed record KetNoi(HubCallerContext Context, Guid TaiKhoanId, string Hash, long HetHan);
    private readonly ConcurrentDictionary<string, KetNoi> ds = new();
    public void Them(KetNoi value) => ds[value.Context.ConnectionId] = value;
    public void Xoa(string id) => ds.TryRemove(id, out _);
    public KetNoi[] Lay(Guid[] ids) { var tap = ids.ToHashSet(); return ds.Values.Where(x => tap.Contains(x.TaiKhoanId)).ToArray(); }
}

[Authorize]
public sealed class ChatHub(DuLieuDichVu db, KetNoiChat ds, IDistributedCache cache) : Hub
{
    public override Task OnConnectedAsync()
    {
        if (!Guid.TryParse(Context.User?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ||
            !long.TryParse(Context.User?.FindFirstValue("exp"), out var exp)) { Context.Abort(); return Task.CompletedTask; }
        var request = Context.GetHttpContext()!.Request;
        var token = request.Headers.Authorization.FirstOrDefault()?.Split(' ').Last() ?? request.Cookies["AccessToken"];
        if (string.IsNullOrEmpty(token)) { Context.Abort(); return Task.CompletedTask; }
        ds.Them(new(Context, id, Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(token))), exp));
        return base.OnConnectedAsync();
    }
    public override Task OnDisconnectedAsync(Exception? exception) { ds.Xoa(Context.ConnectionId); return base.OnDisconnectedAsync(exception); }
    public async Task JoinChat(Guid id)
    {
        var user = Guid.Parse(Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (!await db.Set<HoiThoaiChat>().AnyAsync(h => h.Id == id && !h.GiaiTan &&
            h.ThanhVien.Any(t => t.TaiKhoanId == user && t.HoatDong), Context.ConnectionAborted)) throw new HubException("Bạn không phải thành viên hội thoại.");
        var connection = ds.Lay([user]).SingleOrDefault(c => c.Context.ConnectionId == Context.ConnectionId);
        if (connection == null || connection.HetHan <= DateTimeOffset.UtcNow.ToUnixTimeSeconds() ||
            await cache.GetStringAsync("blacklist_" + connection.Hash, Context.ConnectionAborted) != null)
        { Context.Abort(); throw new HubException("Phiên đã hết hạn hoặc bị thu hồi."); }
        // Chỉ gửi tín hiệu theo tài khoản đã xác thực, không cho client chọn nhóm phát nội dung.
    }
    public Task LeaveChat(Guid id) => Task.CompletedTask;
}

public sealed class ChatThayDoiConsumer(IHubContext<ChatHub> hub, KetNoiChat ds, IDistributedCache cache) : IConsumer<ChatThayDoiEvent>
{
    public async Task Consume(ConsumeContext<ChatThayDoiEvent> context)
    {
        var evt = context.Message;
        foreach (var con in ds.Lay(evt.NguoiNhanIds))
        {
            if (con.HetHan <= DateTimeOffset.UtcNow.ToUnixTimeSeconds() ||
                await cache.GetStringAsync("blacklist_" + con.Hash, context.CancellationToken) != null)
            { ds.Xoa(con.Context.ConnectionId); con.Context.Abort(); continue; }
            // Không đưa nội dung tin nhắn/quote/tệp vào RabbitMQ hoặc Redis.
            // Client đọc lại API; thành viên vừa bị xóa chỉ nhận tín hiệu thu hồi quyền.
            await hub.Clients.Client(con.Context.ConnectionId).SendAsync("ChatCapNhat",
                new { evt.MaSuKien, CuocTroChuyenId = evt.HoiThoaiId, evt.TinNhanId, evt.HanhDong }, context.CancellationToken);
        }
    }
}
