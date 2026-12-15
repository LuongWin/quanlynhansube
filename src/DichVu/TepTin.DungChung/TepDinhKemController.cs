using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace TepTin.DungChung;

[ApiController, Authorize]
public abstract class TepDinhKemController(IKhoTepTin kho) : ControllerBase
{
    protected abstract string NhomTep { get; }
    protected abstract Task<QuyenTepDinhKemResponse> KiemTraQuyenAsync(Guid id, bool canGhi, CancellationToken huy);

    private Guid NguoiDungId => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) && id != Guid.Empty
        ? id : throw new LoiTepTinException(401, "Phiên đăng nhập không hợp lệ.");

    [HttpGet("quyen")]
    public Task<QuyenTepDinhKemResponse> LayQuyenAsync(Guid id, CancellationToken huy) => KiemTraQuyenAsync(id, false, huy);

    [HttpPost, RequestSizeLimit(26 * 1024 * 1024)]
    public async Task<IActionResult> TaiLenAsync(Guid id, IFormFile file, CancellationToken huy)
    {
        await KiemTraQuyenAsync(id, true, huy);
        await using var noiDung = file.OpenReadStream();
        var tep = await kho.LuuAsync(new(NhomTep, id), NguoiDungId, noiDung, file.FileName, file.Length, false, huy,
            async kiemTraHuy => { await KiemTraQuyenAsync(id, true, kiemTraHuy); });
        return StatusCode(201, tep);
    }

    [HttpGet]
    public async Task<TepTinResponse[]> LayDanhSachAsync(Guid id, CancellationToken huy)
    {
        await KiemTraQuyenAsync(id, false, huy);
        return await kho.LayDanhSachAsync(new(NhomTep, id), huy);
    }

    [HttpGet("{tepId:guid}")]
    public async Task<IActionResult> TaiXuongAsync(Guid id, Guid tepId, CancellationToken huy)
    {
        await KiemTraQuyenAsync(id, false, huy);
        var tep = await kho.MoAsync(new(NhomTep, id), tepId, huy);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.CacheControl = "private, no-store";
        return File(tep.NoiDung, tep.ThongTin.ContentType, tep.ThongTin.TenTep);
    }

    [HttpDelete("{tepId:guid}")]
    public async Task<IActionResult> XoaAsync(Guid id, Guid tepId, CancellationToken huy)
    {
        await KiemTraQuyenAsync(id, true, huy);
        // Nghiệp vụ đã xác nhận quyền quản lý tệp của đúng bản ghi, không suy từ role chung.
        await kho.XoaAsync(new(NhomTep, id), tepId, NguoiDungId, true, huy);
        return NoContent();
    }
}
