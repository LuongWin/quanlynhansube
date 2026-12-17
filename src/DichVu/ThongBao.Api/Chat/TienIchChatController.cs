using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ThongBao.Api.Chat;

[ApiController,Authorize,Route("api/chat")]
public sealed class TienIchChatController(ChatService chat):ControllerBase
{
    [HttpGet("cuoc-tro-chuyen/{id:guid}/tim-kiem")] public Task<TrangTinChatResponse> TimAsync(Guid id,CancellationToken ct,string? q=null,string loai="noi-dung",long? sau=null,int soLuong=20)=>chat.TimTinAsync(id,q,loai,sau,soLuong,ct);
    [HttpGet("tin-nhan/{id:guid}/ngu-canh")] public Task<NguCanhTinChatResponse> NguCanhAsync(Guid id,CancellationToken ct)=>chat.NguCanhAsync(id,ct);
    [HttpPut("tin-nhan/{id:guid}/bieu-cam")] public Task<BieuCamChatResponse[]> BieuCamAsync(Guid id,DoiBieuCamChatRequest req,CancellationToken ct)=>chat.DoiBieuCamAsync(id,req.Ma,ct);
    [HttpPut("tin-nhan/{id:guid}/ghim")] public async Task<IActionResult> GhimAsync(Guid id,DoiGhimChatRequest req,CancellationToken ct){await chat.GhimTinAsync(id,req.Ghim,ct);return NoContent();}
    [HttpGet("cuoc-tro-chuyen/{id:guid}/tin-ghim")] public Task<TinChatDto[]> TinGhimAsync(Guid id,CancellationToken ct)=>chat.TinGhimAsync(id,ct);
    [HttpPut("cuoc-tro-chuyen/{id:guid}/tuy-chon")] public Task<HoiThoaiChatDto> TuyChonAsync(Guid id,TuyChonChatRequest req,CancellationToken ct)=>chat.TuyChonAsync(id,req,ct);
    [HttpPost("chuyen-tiep")] public Task<KetQuaChuyenTiepChatResponse[]> ChuyenTiepAsync(ChuyenTiepChatRequest req,CancellationToken ct)=>chat.ChuyenTiepAsync(req,ct);
    [HttpGet("nhan")] public Task<NhanChatResponse[]> NhanAsync(CancellationToken ct)=>chat.NhanRiengAsync(ct);
    [HttpPost("nhan")] public Task<NhanChatResponse> TaoNhanAsync(NhanChatRequest req,CancellationToken ct)=>chat.LuuNhanAsync(null,req,ct);
    [HttpPut("nhan/{id:guid}")] public Task<NhanChatResponse> SuaNhanAsync(Guid id,NhanChatRequest req,CancellationToken ct)=>chat.LuuNhanAsync(id,req,ct);
    [HttpDelete("nhan/{id:guid}")] public async Task<IActionResult> XoaNhanAsync(Guid id,CancellationToken ct){await chat.XoaNhanAsync(id,ct);return NoContent();}
    [HttpPut("cuoc-tro-chuyen/{id:guid}/nhan")] public async Task<IActionResult> GanNhanAsync(Guid id,GanNhanChatRequest req,CancellationToken ct){await chat.GanNhanAsync(id,req.NhanIds,ct);return NoContent();}
    [HttpGet("mau-tin")] public Task<MauTinChatResponse[]> MauAsync(CancellationToken ct)=>chat.MauTinAsync(ct);
    [HttpPost("mau-tin")] public Task<MauTinChatResponse> TaoMauAsync(MauTinChatRequest req,CancellationToken ct)=>chat.LuuMauAsync(null,req,ct);
    [HttpPut("mau-tin/{id:guid}")] public Task<MauTinChatResponse> SuaMauAsync(Guid id,MauTinChatRequest req,CancellationToken ct)=>chat.LuuMauAsync(id,req,ct);
    [HttpDelete("mau-tin/{id:guid}")] public async Task<IActionResult> XoaMauAsync(Guid id,CancellationToken ct){await chat.XoaMauAsync(id,ct);return NoContent();}
    [HttpGet("nhac-hen")] public Task<NhacHenChatResponse[]> NhacAsync(CancellationToken ct)=>chat.NhacHenAsync(ct);
    [HttpPost("nhac-hen")] public Task<NhacHenChatResponse> TaoNhacAsync(NhacHenChatRequest req,CancellationToken ct)=>chat.TaoNhacHenAsync(req,ct);
    [HttpDelete("nhac-hen/{id:guid}")] public async Task<IActionResult> HuyNhacAsync(Guid id,CancellationToken ct){await chat.HuyNhacHenAsync(id,ct);return NoContent();}
    [HttpGet("cuoc-tro-chuyen/{id:guid}/binh-chon")] public Task<BinhChonChatResponse[]> CacBinhChonAsync(Guid id,CancellationToken ct)=>chat.DanhSachBinhChonAsync(id,ct);
    [HttpPost("binh-chon")] public Task<BinhChonChatResponse> TaoBinhChonAsync(TaoBinhChonChatRequest req,CancellationToken ct)=>chat.TaoBinhChonAsync(req,ct);
    [HttpGet("binh-chon/{id:guid}")] public Task<BinhChonChatResponse> BinhChonAsync(Guid id,CancellationToken ct)=>chat.BinhChonAsync(id,ct);
    [HttpPut("binh-chon/{id:guid}/bo-phieu")] public Task<BinhChonChatResponse> BoPhieuAsync(Guid id,BoPhieuChatRequest req,CancellationToken ct)=>chat.BoPhieuAsync(id,req.LuaChonIds,ct);
    [HttpPost("binh-chon/{id:guid}/lua-chon")] public Task<BinhChonChatResponse> ThemLuaChonAsync(Guid id,ThemLuaChonChatRequest req,CancellationToken ct)=>chat.ThemLuaChonAsync(id,req.NoiDung,ct);
    [HttpPut("binh-chon/{id:guid}/dong")] public Task<BinhChonChatResponse> DongBinhChonAsync(Guid id,CancellationToken ct)=>chat.DongBinhChonAsync(id,ct);
}
