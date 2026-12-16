using ThongBao.Api.UngDung.Interfaces;
using System.Security.Claims;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using MassTransit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Caching.Distributed;
using ThongBao.Api.UngDung;
namespace ThongBao.Api.TiepNhan;

[Authorize]
public sealed class ThongBaoHub(BangKetNoiThongBao bangKetNoi) : Hub
{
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

    public override Task OnDisconnectedAsync(Exception? loi)
    {
        bangKetNoi.Xoa(Context.ConnectionId);
        return base.OnDisconnectedAsync(loi);
    }
}

public sealed class BangKetNoiThongBao
{
    public sealed record KetNoi(HubCallerContext NguCanh, Guid NhanVienId, string BamToken, long HanToken);
    private readonly ConcurrentDictionary<string, KetNoi> danhSach = new();
    public void Them(HubCallerContext nguCanh, Guid id, string bam, long han) => danhSach[nguCanh.ConnectionId] = new(nguCanh, id, bam, han);
    public void Xoa(string id) => danhSach.TryRemove(id, out _);
    public KetNoi[] LayNguoiNhan(Guid[] ids)
    {
        var tapId = ids.ToHashSet();
        return danhSach.Values.Where(k => tapId.Contains(k.NhanVienId)).ToArray();
    }
}

public sealed class HienThiThongBaoConsumer(IThongBaoRepository khoThongBao, IHubContext<ThongBaoHub> hub,
    BangKetNoiThongBao bangKetNoi, IDistributedCache cache,
    BoNhoDem.DungChung.CacheSoLieu cacheSoLieu) : IConsumer<ThongBaoDaLuuEvent>
{
    public async Task Consume(ConsumeContext<ThongBaoDaLuuEvent> nguCanh)
    {
        var id = nguCanh.Message.ThongBaoId;
        var nguoiNhan = await khoThongBao.LayNguoiNhanAsync(id, nguCanh.CancellationToken);
        // Sự kiện outbox chỉ đến đây sau khi hộp thư đã commit; áp dụng cả người dùng offline.
        await cacheSoLieu.VoHieuNhieuAsync(nguoiNhan.Select(n => "ThongBao:chua-doc:" + n.ToString("N")),
            nguCanh.CancellationToken);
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
