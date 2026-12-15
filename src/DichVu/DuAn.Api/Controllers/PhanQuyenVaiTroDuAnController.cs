using DuAn.Api.Mien;
using DuAn.Api.UngDung;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DuAn.Api.Controllers;

[ApiController, Authorize, Route("api/du-an/phan-quyen-vai-tro")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PhanQuyenVaiTroDuAnController(QuanLyQuyenVaiTroDuAnService dichVu) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> LayDanhMucAsync(CancellationToken huy) =>
        Ok(await dichVu.LayDanhMucAsync(huy));

    [HttpGet("{vaiTro}")]
    public async Task<IActionResult> LayTheoVaiTroAsync(VaiTroDuAn vaiTro, CancellationToken huy)
    {
        var (maTran, phienBan) = await dichVu.LayTheoVaiTroAsync(vaiTro, huy);
        Response.Headers.ETag = phienBan;
        return Ok(maTran);
    }

    [HttpPut("{vaiTro}")]
    public async Task<IActionResult> CapNhatAsync(
        VaiTroDuAn vaiTro, [FromBody] CapNhatQuyenVaiTroDuAnRequest yeuCau, CancellationToken huy)
    {
        var (maTran, phienBan) = await dichVu.CapNhatAsync(vaiTro, yeuCau, Request.Headers.IfMatch.ToString(), huy);
        Response.Headers.ETag = phienBan;
        return Ok(maTran);
    }

    [HttpPost("dong-bo")]
    public async Task<IActionResult> DongBoThuCongAsync(CancellationToken huy) =>
        Ok(await dichVu.DongBoThuCongAsync(huy));
}
