using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using NUnit.Framework;
using ThongBao.Api.Chat;
using ThongBao.Api.UngDung;

namespace KiemThu.Chat;

[TestFixture]
public class CongViecChatClientKiemThu
{
    private sealed class MayChuThu(Func<HttpRequestMessage,HttpResponseMessage> traLoi):HttpMessageHandler
    {protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken ct)=>Task.FromResult(traLoi(req));}
    private static CongViecChatClient Tao(Func<HttpRequestMessage,HttpResponseMessage> traLoi)
    {
        var ctx=new DefaultHttpContext();ctx.Request.Headers.Authorization="Bearer token-nguoi-dang-xem";
        var cauHinh=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"LienService:DuAnUrl","http://duan:8080/"}}).Build();
        return new(new HttpClient(new MayChuThu(traLoi)),new HttpContextAccessor{HttpContext=ctx},cauHinh);
    }
    [Test]
    public async Task ChuyenDungDanhTinhVaChiTraTomTatNhiemVu()
    {
        var id=Guid.NewGuid();var client=Tao(req=>{Assert.That(req.Headers.Authorization!.Parameter,Is.EqualTo("token-nguoi-dang-xem"));Assert.That(req.RequestUri!.AbsolutePath,Is.EqualTo("/api/cong-viec/"+id));
            return new(HttpStatusCode.OK){Content=JsonContent.Create(new{tieuDe="Việc được phép xem",trangThaiViec="DangLam",moTa="Nội dung dài không đưa vào chat"})};});
        var viec=await client.DocAsync(id,default);Assert.That(viec!.TieuDe,Is.EqualTo("Việc được phép xem"));
        Assert.That(System.Text.Json.JsonSerializer.Serialize(viec),Does.Not.Contain("Nội dung dài"));
    }
    [TestCase(HttpStatusCode.Forbidden),TestCase(HttpStatusCode.NotFound)]
    public async Task QuyenKhacNhauKhongLamLoTieuDeCongViec(HttpStatusCode ma)
    {Assert.That(await Tao(_=>new(ma)).DocAsync(Guid.NewGuid(),default),Is.Null);}
    [Test]
    public void DichVuLoiKhongTuCapQuyenHoacTraDuLieuCu()
    {Assert.That(Assert.ThrowsAsync<LoiNghiepVuException>(()=>Tao(_=>new(HttpStatusCode.ServiceUnavailable)).DocAsync(Guid.NewGuid(),default))!.MaHttp,Is.EqualTo(503));}
}
