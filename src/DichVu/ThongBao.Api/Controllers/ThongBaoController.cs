using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ThongBao.Api.UngDung;
namespace ThongBao.Api.Controllers;

/// <summary>API hộp thư và gửi thông báo, xác thực độc lập với Gateway.</summary>
[ApiController, Authorize, Route("api/thong-bao")]
public sealed class ThongBaoController(ThongBaoService dichVu) : ControllerBase
{
    /// <summary>Gửi đến phạm vi đã được service nguồn xác nhận.</summary>
    [HttpPost("gui-tin")] public async Task<IActionResult> GuiAsync(GuiThongBaoRequest yeuCau, CancellationToken huy) => Ok(await dichVu.GuiAsync(yeuCau, huy));
    /// <summary>Timeline chỉ của người gửi/người nhận.</summary>
    [HttpGet] public async Task<IActionResult> LayAsync(CancellationToken huy, [FromQuery] Guid? duAnId, [FromQuery] Guid? phongBanId, [FromQuery] int trang = 1, [FromQuery] int soLuong = 10) => Ok(await dichVu.LayTheoBoLocAsync(duAnId, phongBanId, trang, soLuong, huy));
    /// <summary>Danh sách hộp thư của tôi.</summary>
    [HttpGet("cua-toi")] public async Task<IActionResult> LayCuaToiAsync(CancellationToken huy, [FromQuery] int trang = 1, [FromQuery] int soLuong = 10) => Ok(await dichVu.LayCuaToiAsync(trang, soLuong, huy));
    /// <summary>Lịch sử tin do chính người dùng gửi.</summary>
    [HttpGet("lich-su-gui")] public async Task<IActionResult> LayLichSuAsync(CancellationToken huy, [FromQuery] int trang = 1, [FromQuery] int soLuong = 10) => Ok(await dichVu.LayLichSuAsync(trang, soLuong, huy));
    /// <summary>Số tin chưa đọc được tính tại DB.</summary>
    [HttpGet("so-luong-chua-doc")] public async Task<IActionResult> DemAsync(CancellationToken huy) => Ok(new { unreadCount = await dichVu.DemChuaDocAsync(huy) });
    /// <summary>Đánh dấu đọc tin thuộc hộp thư người đăng nhập.</summary>
    [HttpPut("{id:guid}/da-doc")] public async Task<IActionResult> DanhDauAsync(Guid id, CancellationToken huy) { await dichVu.DanhDauAsync(id, huy); return Ok(new { message = "Đã đọc." }); }
    /// <summary>Đọc toàn bộ hộp thư cá nhân.</summary>
    [HttpPut("da-doc-tat-ca")] public async Task<IActionResult> DanhDauTatCaAsync(CancellationToken huy) => Ok(new { soLuong = await dichVu.DanhDauTatCaAsync(huy) });
}
