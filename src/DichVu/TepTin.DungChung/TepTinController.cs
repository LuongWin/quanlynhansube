using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace TepTin.DungChung;

[ApiController, Authorize, Route("api/tep-tin")]
public sealed class TepTinController(IKhoTepTin kho) : ControllerBase
{
    private Guid NguoiDungId => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) && id != Guid.Empty
        ? id : throw new LoiTepTinException(401, "Phiên đăng nhập không hợp lệ.");
    private PhamViTepTin PhamVi => new("ca-nhan", NguoiDungId);

    [HttpPost, RequestSizeLimit(26 * 1024 * 1024)]
    public async Task<IActionResult> TaiLenAsync(IFormFile file, CancellationToken huy)
    {
        await using var noiDung = file.OpenReadStream();
        return StatusCode(201, await kho.LuuAsync(PhamVi, NguoiDungId, noiDung, file.FileName, file.Length, false, huy));
    }

    [HttpGet]
    public Task<TepTinResponse[]> LayDanhSachAsync(CancellationToken huy) => kho.LayDanhSachAsync(PhamVi, huy);

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> TaiXuongAsync(Guid id, CancellationToken huy)
    {
        var tep = await kho.MoAsync(PhamVi, id, huy);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.CacheControl = "private, no-store";
        return File(tep.NoiDung, tep.ThongTin.ContentType, tep.ThongTin.TenTep);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> XoaAsync(Guid id, CancellationToken huy)
    {
        await kho.XoaAsync(PhamVi, id, NguoiDungId, false, huy);
        return NoContent();
    }
}
