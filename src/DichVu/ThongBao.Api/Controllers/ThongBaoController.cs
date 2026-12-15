using ThongBao.Api.UngDung.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ThongBao.Api.UngDung;
namespace ThongBao.Api.Controllers;

[ApiController, Authorize, Route("api/thong-bao")]
public sealed class ThongBaoController(IThongBaoService dichVu) : ControllerBase
{
    [HttpPost("gui-tin")] public async Task<IActionResult> GuiAsync(GuiThongBaoRequest yeuCau, CancellationToken huy) => Ok(await dichVu.GuiAsync(yeuCau, huy));
    [HttpGet] public async Task<IActionResult> LayAsync(CancellationToken huy, [FromQuery] Guid? duAnId, [FromQuery] Guid? phongBanId, [FromQuery] int trang = 1, [FromQuery] int soLuong = 10) => Ok(await dichVu.LayTheoBoLocAsync(duAnId, phongBanId, trang, soLuong, huy));
    [HttpGet("cua-toi")] public async Task<IActionResult> LayCuaToiAsync(CancellationToken huy, [FromQuery] int trang = 1, [FromQuery] int soLuong = 10) => Ok(await dichVu.LayCuaToiAsync(trang, soLuong, huy));
    [HttpGet("lich-su-gui")] public async Task<IActionResult> LayLichSuAsync(CancellationToken huy, [FromQuery] int trang = 1, [FromQuery] int soLuong = 10) => Ok(await dichVu.LayLichSuAsync(trang, soLuong, huy));
    [HttpGet("so-luong-chua-doc")] public async Task<IActionResult> DemAsync(CancellationToken huy) => Ok(new { unreadCount = await dichVu.DemChuaDocAsync(huy) });
    [HttpPut("{id:guid}/da-doc")] public async Task<IActionResult> DanhDauAsync(Guid id, CancellationToken huy) { await dichVu.DanhDauAsync(id, huy); return Ok(new { message = "Đã đọc." }); }
    [HttpPut("da-doc-tat-ca")] public async Task<IActionResult> DanhDauTatCaAsync(CancellationToken huy) => Ok(new { soLuong = await dichVu.DanhDauTatCaAsync(huy) });
}
