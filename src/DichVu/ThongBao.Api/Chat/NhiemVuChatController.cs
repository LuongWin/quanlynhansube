using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ThongBao.Api.UngDung;

namespace ThongBao.Api.Chat;

public sealed record NhiemVuChatResponse(Guid Id,string TieuDe,string TrangThai);
public sealed class CongViecChatClient(HttpClient http,IHttpContextAccessor nguCanh,IConfiguration cauHinh)
{
    public async Task<NhiemVuChatResponse?> DocAsync(Guid id,CancellationToken ct)
    {
        var goc=nguCanh.HttpContext!.Request;
        using var req=new HttpRequestMessage(HttpMethod.Get,new Uri(new Uri(cauHinh["LienService:DuAnUrl"]!),$"api/cong-viec/{id}"));
        var token=goc.Headers.Authorization.ToString();if(string.IsNullOrEmpty(token))token="Bearer "+goc.Cookies["AccessToken"];
        req.Headers.Authorization=AuthenticationHeaderValue.Parse(token);
        // Chính API Dự án quyết định quyền của người đang xem. Không dùng quyền hệ thống thay thế.
        try
        {
            using var res=await http.SendAsync(req,ct);
            if(res.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound)return null;
            if(res.StatusCode==HttpStatusCode.Unauthorized)throw new LoiNghiepVuException(401,"Phiên đăng nhập không còn hợp lệ.");
            if(!res.IsSuccessStatusCode)throw new LoiNghiepVuException(503,"Chưa xác nhận được quyền xem nhiệm vụ.");
            var duLieu=await res.Content.ReadFromJsonAsync<JsonElement>(ct);
            return new(id,duLieu.GetProperty("tieuDe").GetString()??"Nhiệm vụ",duLieu.TryGetProperty("trangThaiViec",out var tt)?tt.ToString():"");
        }
        catch(HttpRequestException){throw new LoiNghiepVuException(503,"Dịch vụ Dự án tạm thời không sẵn sàng.");}
        catch(TaskCanceledException)when(!ct.IsCancellationRequested){throw new LoiNghiepVuException(504,"Hết thời gian kiểm tra nhiệm vụ.");}
    }
}

[ApiController,Authorize,Route("api/chat/tin-nhan/{id:guid}/nhiem-vu")]
public sealed class NhiemVuChatController(ChatService chat,CongViecChatClient congViec):ControllerBase
{
    [HttpGet]
    public async Task<NhiemVuChatResponse[]> LayAsync(Guid id,CancellationToken ct)
    {
        var ids=await chat.NhiemVuAsync(id,ct);var ds=new List<NhiemVuChatResponse>();
        foreach(var ma in ids){var viec=await congViec.DocAsync(ma,ct);if(viec!=null)ds.Add(viec);}return ds.ToArray();
    }
    [HttpPost]
    public async Task<IActionResult> GanAsync(Guid id,LienKetNhiemVuChatRequest req,CancellationToken ct)
    {
        await chat.NhiemVuAsync(id,ct);
        if(await congViec.DocAsync(req.CongViecId,ct)==null)throw new LoiNghiepVuException(404,"Không tìm thấy nhiệm vụ trong phạm vi của bạn.");
        await chat.GanNhiemVuAsync(id,req.CongViecId,ct);return NoContent();
    }
}

public sealed partial class ChatService
{
    public async Task<Guid[]> NhiemVuAsync(Guid tinId,CancellationToken ct)
    {
        await XacNhanAsync([],ct);await LayTinDuocXemAsync(tinId,ct);
        return await db.Set<LienKetNhiemVuChat>().Where(l=>l.TinNhanId==tinId).Select(l=>l.CongViecId).Take(10).ToArrayAsync(ct);
    }
    public async Task GanNhiemVuAsync(Guid tinId,Guid viecId,CancellationToken ct)
    {
        db.ChangeTracker.Clear();await XacNhanAsync([],ct);var(h,tv,_)=await LayTinDuocXemAsync(tinId,ct);QuyTacChat.Ghi(h,tv,true);
        if(await db.Set<LienKetNhiemVuChat>().AnyAsync(l=>l.TinNhanId==tinId&&l.CongViecId==viecId,ct))return;
        if(await db.Set<LienKetNhiemVuChat>().CountAsync(l=>l.TinNhanId==tinId,ct)>=10)throw new LoiNghiepVuException(409,"Tối đa 10 nhiệm vụ mỗi tin nhắn.");
        db.Add(new LienKetNhiemVuChat{TinNhanId=tinId,CongViecId=viecId,NguoiLienKetId=UserId});await LuuAsync(h,"LienKetNhiemVu",tinId,null,ct);
    }
}
