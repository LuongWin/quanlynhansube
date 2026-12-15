using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TepTin.DungChung;

namespace HRM.Api.Controllers;

[ApiController, Authorize, Route("api/file")]
public sealed class FileUploadController(IKhoTepTin kho, IWebHostEnvironment moiTruong) : ControllerBase
{
    [HttpPost("upload-anh-the"), RequestSizeLimit(6 * 1024 * 1024)]
    public Task<IActionResult> UploadAnhThe(IFormFile file, CancellationToken huy) => TaiAnhAsync(file, "employee-cards", huy);

    [HttpPost("upload-anh-dai-dien"), RequestSizeLimit(6 * 1024 * 1024)]
    public Task<IActionResult> UploadAnhDaiDien(IFormFile file, CancellationToken huy) => TaiAnhAsync(file, "employee-avatars", huy);

    private async Task<IActionResult> TaiAnhAsync(IFormFile file, string nhomAnh, CancellationToken huy)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var nguoiDungId))
            return Unauthorized();
        await using var noiDung = file.OpenReadStream();
        var duongDan = await kho.LuuAnhCongKhaiAsync(nguoiDungId, noiDung, file.FileName, file.Length, nhomAnh, huy);
        return Ok(new { success = true, message = "Tải ảnh thành công.", filePath = duongDan, fileName = Path.GetFileName(duongDan) });
    }

    [HttpDelete("delete/{*filePath}"), Authorize(Roles = "ADMIN,Admin,Quản trị viên")]
    public IActionResult DeleteFile(string filePath)
    {
        var cacPhan = filePath.Split('/');
        if (cacPhan.Length != 3 || cacPhan[0] != "uploads" || cacPhan[1] is not ("employee-avatars" or "employee-cards")
            || cacPhan[2].Contains('\\') || cacPhan[2].Contains(':')
            || !Guid.TryParse(Path.GetFileNameWithoutExtension(cacPhan[2]), out _)
            || Path.GetExtension(cacPhan[2]).ToLowerInvariant() is not (".jpg" or ".jpeg" or ".png" or ".webp"))
            return BadRequest(new { message = "Chỉ được xóa ảnh hồ sơ có đường dẫn hợp lệ." });
        var dich = Path.Combine(moiTruong.WebRootPath ?? Path.Combine(moiTruong.ContentRootPath, "wwwroot"), "uploads", cacPhan[1], cacPhan[2]);
        if (!System.IO.File.Exists(dich)) return NotFound();
        System.IO.File.Delete(dich);
        return Ok(new { success = true, message = "Đã xóa ảnh.", filePath });
    }
}
