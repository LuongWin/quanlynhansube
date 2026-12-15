using System.Security.Claims;
using DuAn.Api.UngDung.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TepTin.DungChung;

namespace DuAn.Api.Controllers;

[ApiController, Authorize, Route("api/giaoviec/{id:guid}/tep-dinh-kem")]
public sealed class TepCongViecController(IDuAnService dichVu, IKhoTepTin kho) : ControllerBase
{
    private Guid NguoiDungId => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id)
        ? id : throw new LoiTepTinException(401, "Phiên đăng nhập không hợp lệ.");

    [HttpPost, RequestSizeLimit(26 * 1024 * 1024)]
    public async Task<IActionResult> TaiLenAsync(Guid id, IFormFile file, CancellationToken huy)
    {
        await dichVu.KiemTraQuyenTepViecAsync(id, true, huy);
        await using var noiDung = file.OpenReadStream();
        var tep = await kho.LuuAsync(new("cong-viec", id), NguoiDungId, noiDung, file.FileName, file.Length, false, huy);
        return StatusCode(201, tep);
    }

    [HttpGet]
    public async Task<TepTinResponse[]> LayDanhSachAsync(Guid id, CancellationToken huy)
    {
        await dichVu.KiemTraQuyenTepViecAsync(id, false, huy);
        return await kho.LayDanhSachAsync(new("cong-viec", id), huy);
    }

    [HttpGet("{tepId:guid}")]
    public async Task<IActionResult> TaiXuongAsync(Guid id, Guid tepId, CancellationToken huy)
    {
        await dichVu.KiemTraQuyenTepViecAsync(id, false, huy);
        var tep = await kho.MoAsync(new("cong-viec", id), tepId, huy);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.CacheControl = "private, no-store";
        return File(tep.NoiDung, tep.ThongTin.ContentType, tep.ThongTin.TenTep);
    }

    [HttpDelete("{tepId:guid}")]
    public async Task<IActionResult> XoaAsync(Guid id, Guid tepId, CancellationToken huy)
    {
        var quanLy = await dichVu.KiemTraQuyenTepViecAsync(id, true, huy);
        await kho.XoaAsync(new("cong-viec", id), tepId, NguoiDungId, quanLy, huy);
        return NoContent();
    }
}
