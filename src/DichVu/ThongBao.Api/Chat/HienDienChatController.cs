using System.Collections.Concurrent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;

namespace ThongBao.Api.Chat;

public sealed record HienDienChatResponse(Guid[] TrucTuyen,Guid[] DangNhap);
public sealed record DangNhapChatRequest(bool DangNhap);
public sealed class NhipNhapChat
{
    private readonly ConcurrentDictionary<Guid,(Guid HoiThoaiId,DateTime HetHan)> ds=new();
    public void Ghi(Guid taiKhoanId,Guid hoiThoaiId,bool dangNhap)
    {
        if(!dangNhap){ds.TryRemove(taiKhoanId,out _);return;}
        foreach(var cu in ds.Where(x=>x.Value.HetHan<DateTime.UtcNow))ds.TryRemove(cu.Key,out _);
        ds[taiKhoanId]=(hoiThoaiId,DateTime.UtcNow.AddSeconds(8));
    }
    public bool CoNhap(Guid taiKhoanId,Guid hoiThoaiId)=>ds.TryGetValue(taiKhoanId,out var n)&&n.HoiThoaiId==hoiThoaiId&&n.HetHan>DateTime.UtcNow;
}
[ApiController,Authorize,Route("api/chat/cuoc-tro-chuyen/{id:guid}/hien-dien")]
public sealed class HienDienChatController(ChatService chat,KetNoiChat ketNoi,NhipNhapChat nhip,IDistributedCache cache):ControllerBase
{
    [HttpPut]
    public async Task<IActionResult> NhapAsync(Guid id,DangNhapChatRequest req,CancellationToken ct)
    {
        await chat.ChiTietAsync(id,ct);var(h,tv)=await chat.LayAsync(id,ct);
        if(req.DangNhap)QuyTacChat.Ghi(h,tv,true);
        nhip.Ghi(chat.UserId,id,req.DangNhap);return NoContent();
    }
    [HttpGet]
    public async Task<HienDienChatResponse> LayAsync(Guid id,CancellationToken ct)
    {
        var nhom=await chat.ChiTietAsync(id,ct);var ids=nhom.ThanhVien.Select(tv=>tv.TaiKhoanId).ToArray();var hopLe=new HashSet<Guid>();
        foreach(var kn in ketNoi.Lay(ids))
        {
            // Chỉ báo trạng thái trong hội thoại chung, bỏ ngay kết nối hết hạn/thu hồi.
            if(kn.HetHan<=DateTimeOffset.UtcNow.ToUnixTimeSeconds()||await cache.GetStringAsync("blacklist_"+kn.Hash,ct)!=null)
            {ketNoi.Xoa(kn.Context.ConnectionId);kn.Context.Abort();continue;}
            hopLe.Add(kn.TaiKhoanId);
        }
        return new(hopLe.ToArray(),ids.Where(i=>i!=chat.UserId&&hopLe.Contains(i)&&nhip.CoNhap(i,id)).ToArray());
    }
}
