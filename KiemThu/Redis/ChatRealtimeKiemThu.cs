using System.Security.Claims;
using KiemThu.Redis;
using MassTransit;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Caching.Distributed;
using NUnit.Framework;
using ThongBao.Api.Chat;

namespace KiemThu.Chat;

[TestFixture]
public class ChatRealtimeKiemThu
{
    public sealed class ContextThu(string id, Guid user) : HubCallerContext
    {
        public bool DaHuy;
        public override string ConnectionId => id;
        public override string UserIdentifier => user.ToString();
        public override ClaimsPrincipal User => new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, user.ToString())], "thu"));
        public override IDictionary<object, object?> Items { get; } = new Dictionary<object, object?>();
        public override IFeatureCollection Features { get; } = new FeatureCollection();
        public override CancellationToken ConnectionAborted => default;
        public override void Abort() => DaHuy = true;
    }

    [Test]
    public async Task ChiGuiTinHieuChoNguoiNhanHopLeVaChanPhienDaThuHoi()
    {
        var a = Guid.NewGuid(); var b = Guid.NewGuid(); var ngoai = Guid.NewGuid();
        var ds = new KetNoiChat(); var ca = new ContextThu("a", a); var cb = new ContextThu("b", b);
        ds.Them(new(ca, a, "hash-a", DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeSeconds()));
        ds.Them(new(cb, b, "hash-b", DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeSeconds()));
        ds.Them(new(new ContextThu("ngoai", ngoai), ngoai, "hash-ngoai", DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeSeconds()));
        var cache = new CacheThu(); await cache.SetStringAsync("blacklist_hash-b", "true");
        var gui = new List<string>(); var noiDung = new List<string>();
        var clients = ProxyThu.Tao<IHubClients>((m, args) =>
        {
            Assert.That(m.Name, Is.EqualTo("Client")); var id = (string)args![0]!;
            return ProxyThu.Tao<ISingleClientProxy>((_, payload) => { gui.Add(id); noiDung.Add(System.Text.Json.JsonSerializer.Serialize(payload![1])); return Task.CompletedTask; });
        });
        var hub = ProxyThu.Tao<IHubContext<ChatHub>>((m, _) => m.Name == "get_Clients" ? clients : throw new NotSupportedException(m.Name));
        var evt = new ChatThayDoiEvent(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "TinMoi", [a, b]);
        var context = ProxyThu.Tao<ConsumeContext<ChatThayDoiEvent>>((m, _) => m.Name switch
        { "get_Message" => evt, "get_CancellationToken" => CancellationToken.None, _ => throw new NotSupportedException(m.Name) });
        await new ChatThayDoiConsumer(hub, ds, cache).Consume(context);
        Assert.That(gui, Is.EqualTo(new[] { "a" })); Assert.That(cb.DaHuy, Is.True);
        Assert.That(noiDung[0], Does.Not.Contain("NoiDung"));
    }
}
