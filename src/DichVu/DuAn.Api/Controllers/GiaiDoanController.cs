using DuAn.Api.UngDung;
using DuAn.Api.UngDung.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DuAn.Api.Controllers;

[ApiController, Authorize, Route("api/du-an/{duAnId:guid}/giai-doan")]
public sealed class GiaiDoanController(IDuAnService dichVu) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> LayDanhSachAsync(Guid duAnId, CancellationToken huy) =>
        Ok(await dichVu.LayDanhSachGiaiDoanAsync(duAnId, huy));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> LayChiTietAsync(Guid duAnId, Guid id, CancellationToken huy) =>
        Ok(await dichVu.LayChiTietGiaiDoanAsync(duAnId, id, huy));

    [HttpPost]
    public async Task<IActionResult> TaoAsync(Guid duAnId, TaoGiaiDoanRequest yeuCau, CancellationToken huy) =>
        StatusCode(201, await dichVu.TaoGiaiDoanAsync(duAnId, yeuCau, huy));

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> CapNhatAsync(Guid duAnId, Guid id, CapNhatGiaiDoanRequest yeuCau, CancellationToken huy) =>
        Ok(await dichVu.CapNhatGiaiDoanAsync(duAnId, id, yeuCau, huy));

    [HttpPost("{id:guid}/tam-dung")]
    public async Task<IActionResult> TamDungAsync(Guid duAnId, Guid id, CancellationToken huy) =>
        Ok(await dichVu.TamDungGiaiDoanAsync(duAnId, id, huy));

    [HttpPost("{id:guid}/dong")]
    public async Task<IActionResult> DongAsync(Guid duAnId, Guid id, CancellationToken huy) =>
        Ok(await dichVu.DongGiaiDoanAsync(duAnId, id, huy));

    [HttpPost("{id:guid}/mo-lai")]
    public async Task<IActionResult> MoLaiAsync(Guid duAnId, Guid id, MoLaiGiaiDoanRequest yeuCau, CancellationToken huy) =>
        Ok(await dichVu.MoLaiGiaiDoanAsync(duAnId, id, yeuCau, huy));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> XoaAsync(Guid duAnId, Guid id, CancellationToken huy)
    {
        await dichVu.XoaGiaiDoanAsync(duAnId, id, huy);
        return NoContent();
    }
}
