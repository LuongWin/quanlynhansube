using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TepTin.DungChung;
using ThongBao.Api.UngDung;

namespace ThongBao.Api.Chat;

[ApiController, Authorize, Route("api/chat")]
public sealed class TepChatController(ChatService chat, DuLieuDichVu db, IKhoTepTin kho) : ControllerBase
{
    [HttpPost("upload"), RequestSizeLimit(26 * 1024 * 1024)]
    public async Task<object> TaiLen([FromForm] Guid conversationId, IFormFile file, CancellationToken ct)
    {
        await KiemTraGhi(conversationId, ct);
        await using var stream = file.OpenReadStream();
        var meta = await kho.LuuAsync(new("chat", conversationId), chat.UserId, stream, file.FileName, file.Length, false, ct,
            huy => KiemTraGhi(conversationId, huy));
        return new { tepId = meta.Id, fileName = meta.TenTep, fileSize = meta.DungLuong };
    }
    private async Task KiemTraGhi(Guid id, CancellationToken ct)
    {
        await chat.XacNhanTaiKhoanAsync(ct);
        db.ChangeTracker.Clear();
        var (h, tv) = await chat.LayAsync(id, ct); QuyTacChat.Ghi(h, tv, true);
    }
    [HttpGet("cuoc-tro-chuyen/{id:guid}/tep/{tepId:guid}")]
    public async Task<IActionResult> TaiXuong(Guid id, Guid tepId, CancellationToken ct)
    {
        await chat.XacNhanTaiKhoanAsync(ct);
        var (_, tv) = await chat.LayAsync(id, ct);
        var tin = await db.Set<TinNhanChat>().AsNoTracking().SingleOrDefaultAsync(t => t.HoiThoaiId == id &&
            (t.TepId == tepId || db.Set<TepTinChat>().Any(tep=>tep.TinNhanId==t.Id && tep.TepId==tepId)), ct);
        if (tin == null || tin.ThuHoi || !QuyTacChat.XemTin(tv, tin)) throw new LoiNghiepVuException(404, "Tệp không tồn tại hoặc không được phép xem.");
        var tep = await kho.MoAsync(new("chat", id), tepId, ct);
        Response.Headers.CacheControl = "private, no-store"; Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(tep.NoiDung, tep.ThongTin.ContentType, tep.ThongTin.TenTep);
    }
}
